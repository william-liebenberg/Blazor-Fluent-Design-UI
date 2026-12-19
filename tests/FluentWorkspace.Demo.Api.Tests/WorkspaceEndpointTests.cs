using FluentWorkspace.Demo.Contracts;

namespace FluentWorkspace.Demo.Api.Tests;

public sealed class WorkspaceEndpointTests(DemoApiHost host) : IClassFixture<DemoApiHost>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<WorkspaceApiException> FailsWith(int status, Func<Task> call)
    {
        var error = await Assert.ThrowsAsync<WorkspaceApiException>(call);
        Assert.Equal(status, error.Status);
        return error;
    }

    [Fact]
    public async Task Added_task_gets_next_id_trimmed_values_and_appears_in_the_workspace()
    {
        var client = await host.StartSessionAsync();
        var today = (await client.GetWorkspaceAsync(Ct)).Today;

        var task = await client.AddTaskAsync(new NewTaskRequest { Name = "  Write release notes  ", Due = today, Project = "Platform v2", Priority = TaskPriority.High }, Ct);

        Assert.Equal(new WorkItem("task-10", "Write release notes", today, "Platform v2", TaskPriority.High, "Jamie Doe", false), task);
        Assert.Equal(task, (await client.GetWorkspaceAsync(Ct)).Tasks[^1]);
    }

    [Fact]
    public async Task Task_validation_rejects_blank_names_and_past_due_dates()
    {
        var client = await host.StartSessionAsync();
        var today = (await client.GetWorkspaceAsync(Ct)).Today;

        var error = await FailsWith(400, () => client.AddTaskAsync(new NewTaskRequest { Name = "", Due = today.AddDays(-1) }, Ct));

        Assert.Contains(nameof(NewTaskRequest.Name), error.Errors.Keys);
        Assert.Contains(nameof(NewTaskRequest.Due), error.Errors.Keys);
        Assert.Equal(9, (await client.GetWorkspaceAsync(Ct)).Tasks.Count);
    }

    [Fact]
    public async Task Task_can_be_completed_and_reopened()
    {
        var client = await host.StartSessionAsync();
        var open = (await client.GetWorkspaceAsync(Ct)).Tasks.First(t => !t.Done);

        Assert.True((await client.SetTaskDoneAsync(open.Id, true, Ct)).Done);
        Assert.True((await client.GetWorkspaceAsync(Ct)).Tasks.Single(t => t.Id == open.Id).Done);
        Assert.False((await client.SetTaskDoneAsync(open.Id, false, Ct)).Done);
        await FailsWith(404, () => client.SetTaskDoneAsync("task-missing", true, Ct));
    }

    [Fact]
    public async Task Deleted_task_can_be_restored_at_its_original_position()
    {
        var client = await host.StartSessionAsync();
        var before = (await client.GetWorkspaceAsync(Ct)).Tasks;
        var removed = before[3];

        await client.DeleteTaskAsync(removed.Id, Ct);
        Assert.DoesNotContain((await client.GetWorkspaceAsync(Ct)).Tasks, t => t.Id == removed.Id);
        await FailsWith(404, () => client.DeleteTaskAsync(removed.Id, Ct));

        var restored = await client.RestoreTaskAsync(removed, 3, Ct);

        Assert.Equal(removed, restored);
        Assert.Equal(before, (await client.GetWorkspaceAsync(Ct)).Tasks);
    }

    [Fact]
    public async Task Restoring_an_existing_task_replaces_it_in_place_and_ids_must_match()
    {
        var client = await host.StartSessionAsync();
        var task = (await client.GetWorkspaceAsync(Ct)).Tasks[0];

        await client.RestoreTaskAsync(task with { Name = "Renamed" }, cancellationToken: Ct);
        var tasks = (await client.GetWorkspaceAsync(Ct)).Tasks;

        Assert.Equal("Renamed", tasks[0].Name);
        Assert.Equal(9, tasks.Count);

        using var http = host.CreateHttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Put, "api/tasks/task-2") { Content = System.Net.Http.Json.JsonContent.Create(task) };
        request.Headers.Add(WorkspaceApiClient.SessionHeader, client.SessionId);
        using var response = await http.SendAsync(request, Ct);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Projects_need_a_future_target_date_and_a_unique_name()
    {
        var client = await host.StartSessionAsync();
        var workspace = await client.GetWorkspaceAsync(Ct);

        var project = await client.AddProjectAsync(new NewProjectRequest { Name = "Mobile app", Owner = "Ava Chen", Due = workspace.Today.AddDays(30) }, Ct);

        Assert.Equal(new Project("Mobile app", 0, "Ava Chen", ProjectStatus.OnTrack, workspace.Today.AddDays(30), "No summary yet."), project);
        var duplicate = await FailsWith(409, () => client.AddProjectAsync(new NewProjectRequest { Name = workspace.Projects[0].Name.ToUpperInvariant(), Owner = "Ava Chen", Due = workspace.Today.AddDays(30) }, Ct));
        Assert.Equal("Project not created", duplicate.Title);
        var pastDue = await FailsWith(400, () => client.AddProjectAsync(new NewProjectRequest { Name = "Late", Owner = "Ava Chen", Due = workspace.Today }, Ct));
        Assert.Contains(nameof(NewProjectRequest.Due), pastDue.Errors.Keys);
    }

    [Fact]
    public async Task Members_need_a_valid_unique_email()
    {
        var client = await host.StartSessionAsync();
        var existing = (await client.GetWorkspaceAsync(Ct)).Team[0];

        var member = await client.AddMemberAsync(new NewMemberRequest { Name = "Sam Lee", Role = "Designer", Email = " sam@example.com " }, Ct);

        Assert.Equal(new TeamMember("Sam Lee", "Designer", "sam@example.com", Availability.Offline), member);
        await FailsWith(409, () => client.AddMemberAsync(new NewMemberRequest { Name = "Copy", Role = "Designer", Email = existing.Email.ToUpperInvariant() }, Ct));
        var invalid = await FailsWith(400, () => client.AddMemberAsync(new NewMemberRequest { Name = "Bad", Role = "Designer", Email = "not-an-email" }, Ct));
        Assert.Contains(nameof(NewMemberRequest.Email), invalid.Errors.Keys);
    }

    [Fact]
    public async Task Events_can_be_added_updated_and_deleted_with_wall_clock_times()
    {
        var client = await host.StartSessionAsync();
        var start = new DateTime(2030, 5, 6, 9, 30, 0, DateTimeKind.Local);

        var added = await client.AddEventAsync(new CalendarEventRequest { Title = " Planning ", Start = start, End = start.AddHours(2), Alarm = start.AddMinutes(-15), Category = EventCategory.Planning }, Ct);

        Assert.StartsWith("event-", added.Id);
        Assert.Equal("Planning", added.Title);
        Assert.Equal("No location", added.Location);
        Assert.Equal(new DateTime(2030, 5, 6, 9, 30, 0), added.Start);
        Assert.Equal(new DateTime(2030, 5, 6, 9, 15, 0), added.Alarm);
        Assert.Equal(EventCategory.Planning, added.Category);

        var updated = await client.UpdateEventAsync(added.Id, new CalendarEventRequest { Title = "Offsite", Start = start, End = start.AddDays(2), AllDay = true, Location = "Room 4", Notes = "  " }, Ct);

        Assert.Equal(added.Id, updated.Id);
        Assert.True(updated.AllDay);
        Assert.Equal(new DateTime(2030, 5, 6), updated.Start);
        Assert.Equal(new DateTime(2030, 5, 8), updated.End);
        Assert.Null(updated.Notes);
        Assert.Equal(updated, (await client.GetWorkspaceAsync(Ct)).Events.Single(e => e.Id == added.Id));

        await client.DeleteEventAsync(added.Id, Ct);
        Assert.DoesNotContain((await client.GetWorkspaceAsync(Ct)).Events, e => e.Id == added.Id);
        await FailsWith(404, () => client.UpdateEventAsync(added.Id, new CalendarEventRequest { Title = "Gone", Start = start, End = start }, Ct));
    }

    [Fact]
    public async Task Event_cannot_end_before_it_starts()
    {
        var client = await host.StartSessionAsync();
        var start = DateTime.Now;

        var error = await FailsWith(400, () => client.AddEventAsync(new CalendarEventRequest { Title = "Backwards", Start = start, End = start.AddMinutes(-1) }, Ct));

        Assert.Contains(nameof(CalendarEventRequest.End), error.Errors.Keys);
    }

    [Fact]
    public async Task Settings_are_trimmed_validated_and_saved()
    {
        var client = await host.StartSessionAsync();

        var saved = await client.SaveSettingsAsync(new WorkspaceSettings { WorkspaceName = "  Studio  ", DisplayName = " Ava ", WeekStartsOn = "Sunday", WeeklySummary = true }, Ct);

        Assert.Equal("Studio", saved.WorkspaceName);
        Assert.Equal("Ava", saved.DisplayName);
        Assert.Equal(saved, (await client.GetWorkspaceAsync(Ct)).Settings);

        var error = await FailsWith(400, () => client.SaveSettingsAsync(new WorkspaceSettings { WorkspaceName = "   ", WeekStartsOn = "Friday" }, Ct));
        Assert.Contains(nameof(WorkspaceSettings.WorkspaceName), error.Errors.Keys);
        Assert.Contains(nameof(WorkspaceSettings.WeekStartsOn), error.Errors.Keys);
        Assert.Equal("Studio", (await client.GetWorkspaceAsync(Ct)).Settings.WorkspaceName);
    }
}
