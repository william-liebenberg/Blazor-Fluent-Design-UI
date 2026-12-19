using FluentWorkspace.Demo.Contracts;

namespace FluentWorkspace.Demo.Api;

/// <summary>The same sample content as the Interactive Server demo, anchored to the browser's local date and time.</summary>
internal static class SampleData
{
    public static List<Project> Projects(DateOnly today) =>
    [
        new("Platform v2", 78, "Jamie Doe", ProjectStatus.OnTrack, today.AddDays(21), "Modernise the core API and roll out the new tenant model."),
        new("Design system", 54, "Alex Morgan", ProjectStatus.AtRisk, today.AddDays(35), "Unify tokens, components and documentation across products."),
        new("Cloud migration", 92, "Sam Taylor", ProjectStatus.OnTrack, today.AddDays(7), "Move remaining workloads from the data centre to Azure."),
        new("Mobile onboarding", 31, "Priya Shah", ProjectStatus.Blocked, today.AddDays(49), "Redesign first-run onboarding for iOS and Android.")
    ];

    public static List<WorkItem> Tasks(DateOnly today) =>
    [
        new("task-1", "Review API design", today, "Platform v2", TaskPriority.High, "Jamie Doe", false),
        new("task-2", "Update architecture diagram", today, "Platform v2", TaskPriority.Medium, "Sam Taylor", false),
        new("task-3", "Prepare sprint demo", today.AddDays(2), "Design system", TaskPriority.Medium, "Alex Morgan", false),
        new("task-4", "Review pull requests", today.AddDays(3), "Platform v2", TaskPriority.Low, "Jamie Doe", false),
        new("task-5", "Audit colour contrast", today.AddDays(4), "Design system", TaskPriority.High, "Alex Morgan", false),
        new("task-6", "Migrate staging database", today.AddDays(6), "Cloud migration", TaskPriority.High, "Sam Taylor", false),
        new("task-7", "Confirm push notification copy", today.AddDays(-1), "Mobile onboarding", TaskPriority.Medium, "Priya Shah", false),
        new("task-8", "Publish release notes", today.AddDays(-1), "Platform v2", TaskPriority.Low, "Jamie Doe", true),
        new("task-9", "Update DNS runbook", today.AddDays(-2), "Cloud migration", TaskPriority.Medium, "Sam Taylor", true)
    ];

    public static List<TeamMember> Team() =>
    [
        new("Jamie Doe", "Product lead", "jamie.doe@example.com", Availability.Available),
        new("Alex Morgan", "Design lead", "alex.morgan@example.com", Availability.Busy),
        new("Sam Taylor", "Platform engineer", "sam.taylor@example.com", Availability.Available),
        new("Priya Shah", "Mobile engineer", "priya.shah@example.com", Availability.Away),
        new("Chris Lee", "Quality engineer", "chris.lee@example.com", Availability.Offline)
    ];

    public static List<CalendarEvent> Events(DateOnly today, DateTime now)
    {
        var midnight = today.ToDateTime(TimeOnly.MinValue);
        DateTime At(int day, double hour) => midnight.AddDays(day).AddHours(hour);
        CalendarEvent Days(string id, string title, int first, int last, EventCategory category, string location) =>
            new(id, title, At(first, 0), At(last, 0), location) { AllDay = true, Category = category };

        var soon = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute)).AddMinutes(2);
        List<CalendarEvent> events =
        [
            Days("sprint-42", "Sprint 42", -3, 10, EventCategory.Planning, "Platform v2") with { Notes = "Two-week sprint: tenant model, API review follow-ups and the production cut-over." },
            Days("conference", "Fluent Dev Conference", 7, 9, EventCategory.OutOfOffice, "Melbourne") with { Notes = "Alex and Jamie are speaking on day two.", Alarm = At(6, 17) },
            Days("holiday", "Public holiday", 11, 11, EventCategory.OutOfOffice, "Office closed"),
            Days("leave-alex", "Annual leave · Alex", 14, 20, EventCategory.OutOfOffice, "Out of office"),
            new("on-call", "On-call rotation · Sam", At(-2, 8), At(5, 8), "Pager") { Category = EventCategory.Operations, Notes = "Hand over in the operations channel at 8:00." },
            new("retro", "Retrospective", At(-3, 16), At(-3, 17), "Studio") { Category = EventCategory.Meeting },
            new("api-review", "API design review", At(0, 13), At(0, 14), "Room 4.02") { Category = EventCategory.Review, Alarm = At(0, 12.75), Notes = "Bring the tenant model proposal and open questions." },
            new("arch-sync", "Architecture sync", At(0, 13.5), At(0, 14.5), "Teams") { Category = EventCategory.Meeting },
            new("stretch", "Stretch break", soon, soon, "Wherever you are") { Category = EventCategory.Deadline, Alarm = soon, Notes = "A zero-length reminder with an alarm two minutes after the session started." },
            new("critique", "Design critique", At(1, 10), At(1, 11), "Studio") { Category = EventCategory.Review },
            new("workshop", "Architecture workshop", At(1, 13), At(1, 17), "Room 4.02") { Category = EventCategory.Review, Notes = "Half-day workshop on multi-tenant data isolation." },
            new("go-no-go", "Migration go/no-go", At(2, 15), At(2, 15.5), "Teams") { Category = EventCategory.Operations, Alarm = At(2, 14.75) },
            new("cutover", "Production cut-over", At(2, 22), At(3, 2), "Operations bridge") { Category = EventCategory.Operations, Alarm = At(2, 21), Notes = "Overnight change window. Rollback decision at 01:30." },
            new("one-on-one", "1:1 with Alex", At(3, 11), At(3, 11.5), "Café") { Category = EventCategory.Meeting },
            new("sprint-demo", "Sprint demo", At(4, 14), At(4, 15), "Town hall") { Category = EventCategory.Meeting, Alarm = At(4, 13.5) },
            new("planning", "Sprint planning", At(10, 10), At(10, 12), "Room 4.02") { Category = EventCategory.Planning },
            new("a11y-clinic", "Accessibility clinic", At(12, 14), At(12, 15), "Teams") { Category = EventCategory.Review }
        ];
        for (var day = -7; day <= 21; day++)
        {
            if (midnight.AddDays(day).DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            events.Add(new($"standup-{day}", "Team stand-up", At(day, 9.5), At(day, 9.75), "Teams") { Category = EventCategory.Meeting });
        }
        return events;
    }

    public static WorkspaceInsights Insights(DateOnly today)
    {
        // Deterministic sample contributions: busier mid-week, quieter weekends, with a ramp towards today.
        var random = new Random(26);
        var contributions = Enumerable.Range(0, 26 * 7).Select(offset =>
        {
            var date = today.AddDays(-offset);
            var weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var ramp = 1 + (26 * 7 - offset) / 120.0;
            var value = random.NextDouble() < (weekend ? 0.65 : 0.12) ? 0 : Math.Round(random.Next(1, weekend ? 4 : 9) * ramp);
            return new ContributionDay(date, value);
        }).ToArray();

        return new(
            CompletionHistory: [8, 11, 10, 14, 15, 19, 18],
            OverdueHistory: [3, 4, 2, 3, 1, 2, 2],
            WeeklyActivity: [new("Mon", 38), new("Tue", 72), new("Wed", 57), new("Thu", 94), new("Fri", 79), new("Sat", 30), new("Sun", 45)],
            Contributions: contributions);
    }
}
