using FluentWorkspace.UI.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;

namespace FluentWorkspace.UI.ComponentTests;

public class StatusAndChecklistTests : WorkspaceTestContext
{
    private static readonly ChecklistItem[] Sample =
    [
        new("a", "Write brief", Meta: "Today"),
        new("b", "Review copy", Done: true, Meta: "Yesterday"),
        new("c", "Publish", Meta: null)
    ];

    [Fact]
    public void StatusMessage_without_value_renders_only_the_live_region()
    {
        var cut = Render<StatusMessage>();

        var region = cut.Find(".fw-status");
        Assert.Equal("status", region.GetAttribute("role"));
        Assert.Equal("polite", region.GetAttribute("aria-live"));
        Assert.Empty(cut.FindAll(".fw-status-row"));
    }

    [Fact]
    public void StatusMessage_shows_title_detail_and_actions()
    {
        var cut = Render<StatusMessage>(p => p
            .Add(x => x.Value, PageStatus.Error("Task not saved", "The server is unavailable."))
            .Add(x => x.Actions, "<button>Retry</button>"));

        var bar = cut.FindComponent<FluentMessageBar>();
        Assert.Equal(MessageBarIntent.Error, bar.Instance.Intent);
        Assert.Equal("Task not saved", bar.Instance.Title);
        Assert.Contains("The server is unavailable.", cut.Markup);
        Assert.Equal("Retry", cut.Find(".fw-status-row button").TextContent);
    }

    [Fact]
    public void StatusMessage_dismiss_button_is_shown_only_with_a_callback()
    {
        var dismissed = 0;
        var without = Render<StatusMessage>(p => p.Add(x => x.Value, PageStatus.Success("Saved")));
        var with = Render<StatusMessage>(p => p
            .Add(x => x.Value, PageStatus.Info("Heads up"))
            .Add(x => x.OnDismiss, () => dismissed++));

        Assert.False(HasButton(without, "Dismiss message"));
        Button(with, "Dismiss message").Click();
        Assert.Equal(1, dismissed);
    }

    [Theory]
    [InlineData("success", MessageBarIntent.Success)]
    [InlineData("error", MessageBarIntent.Error)]
    [InlineData("warning", MessageBarIntent.Warning)]
    [InlineData("info", MessageBarIntent.Info)]
    public void PageStatus_factories_set_the_intent(string kind, MessageBarIntent expected)
    {
        var status = kind switch
        {
            "success" => PageStatus.Success("t", "d"),
            "error" => PageStatus.Error("t", "d"),
            "warning" => PageStatus.Warning("t", "d"),
            _ => PageStatus.Info("t", "d")
        };

        Assert.Equal(new PageStatus(expected, "t", "d"), status);
    }

    [Fact]
    public void ChecklistCard_renders_items_with_state_and_meta()
    {
        var cut = Render<ChecklistCard>(p => p.Add(x => x.Title, "My tasks").Add(x => x.Items, Sample));

        Assert.Equal("My tasks", cut.Find("h2").TextContent);
        var rows = cut.FindAll("li.task-row");
        Assert.Equal(3, rows.Count);
        Assert.Equal(["Write brief", "Review copy", "Publish"], rows.Select(r => r.QuerySelector(".fw-checklist-text")!.TextContent));
        Assert.Equal("Review copy", Assert.Single(cut.FindAll(".done")).TextContent);
        Assert.Equal(["Today", "Yesterday"], cut.FindAll(".due").Select(d => d.TextContent));
        Assert.Equal(["Write brief", "Review copy", "Publish"], cut.FindComponents<FluentCheckbox>().Select(c => c.Instance.AriaLabel));
    }

    [Fact]
    public void ChecklistCard_shows_empty_and_loading_text()
    {
        var empty = Render<ChecklistCard>(p => p.Add(x => x.Items, null!).Add(x => x.EmptyText, "No tasks yet."));
        var loading = Render<ChecklistCard>(p => p.Add(x => x.Loading, true));

        Assert.Equal("No tasks yet.", empty.Find(".fw-checklist-empty").TextContent);
        Assert.Equal("Loading…", loading.Find("p[role=status]").TextContent);
        Assert.Empty(loading.FindAll(".fw-checklist-empty"));
    }

    [Fact]
    public void ChecklistCard_limits_items_and_links_to_the_full_list()
    {
        var cut = Render<ChecklistCard>(p => p
            .Add(x => x.Items, Sample)
            .Add(x => x.MaxItems, 2)
            .Add(x => x.ViewAllHref, "tasks")
            .Add(x => x.ViewAllText, "View all {0} tasks"));

        Assert.Equal(2, cut.FindAll("li.task-row").Count);
        var link = cut.Find(".fw-checklist-more a");
        Assert.Equal("tasks", link.GetAttribute("href"));
        Assert.Equal("View all 3 tasks", link.TextContent);

        cut.Render(p => p.Add(x => x.MaxItems, 3));
        Assert.Empty(cut.FindAll(".fw-checklist-more"));
    }

    [Fact]
    public async Task ChecklistCard_raises_toggle_without_changing_items()
    {
        ChecklistItemToggle? raised = null;
        var cut = Render<ChecklistCard>(p => p.Add(x => x.Items, Sample).Add(x => x.OnToggle, (ChecklistItemToggle t) => raised = t));

        var checkbox = cut.FindComponents<FluentCheckbox>().Single(c => c.Instance.AriaLabel == "Publish");
        Assert.False(checkbox.Instance.Disabled);
        await cut.InvokeAsync(() => checkbox.Instance.ValueChanged.InvokeAsync(true));

        Assert.Equal(new ChecklistItemToggle(Sample[2], true), raised);
        Assert.False(Sample[2].Done);
    }

    [Fact]
    public void ChecklistCard_is_read_only_without_callbacks()
    {
        var cut = Render<ChecklistCard>(p => p.Add(x => x.Items, Sample));

        Assert.All(cut.FindComponents<FluentCheckbox>(), c => Assert.True(c.Instance.Disabled));
        Assert.False(HasButton(cut, "＋ Add"));
    }

    [Fact]
    public async Task ChecklistCard_adds_trimmed_text_and_closes_the_add_row()
    {
        var added = new List<string>();
        var cut = Render<ChecklistCard>(p => p.Add(x => x.OnAdd, (ChecklistAddEventArgs e) => added.Add(e.Text)).Add(x => x.AddLabel, "Task name"));

        var toggle = Button(cut, "＋ Add");
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        toggle.Click();
        Assert.Equal("true", Button(cut, "＋ Add").GetAttribute("aria-expanded"));
        Assert.True(Button(cut, "Add").HasAttribute("disabled"));

        await TypeAsync(cut, "  Ship it  ");
        Button(cut, "Add").Click();

        Assert.Equal(["Ship it"], added);
        Assert.Empty(cut.FindAll(".fw-checklist-add"));
    }

    [Fact]
    public async Task ChecklistCard_keeps_text_when_the_consumer_cancels_the_add()
    {
        var cut = Render<ChecklistCard>(p => p
            .Add(x => x.OnAdd, (ChecklistAddEventArgs e) => e.Cancel = true)
            .Add(x => x.AddLabel, "Task name"));

        Button(cut, "＋ Add").Click();
        await TypeAsync(cut, "Ship it");
        cut.Find(".fw-checklist-add").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        Assert.Single(cut.FindAll(".fw-checklist-add"));
        Assert.Equal("Ship it", cut.FindComponent<FluentTextInput>().Instance.Value);
    }

    [Fact]
    public async Task ChecklistCard_blocks_duplicate_adds_while_the_handler_runs()
    {
        var pending = new TaskCompletionSource();
        var calls = 0;
        var cut = Render<ChecklistCard>(p => p.Add(x => x.OnAdd, async (ChecklistAddEventArgs _) => { calls++; await pending.Task; }));

        Button(cut, "＋ Add").Click();
        await TypeAsync(cut, "Ship it");
        Button(cut, "Add").Click();

        var adding = Button(cut, "Adding…");
        Assert.True(adding.HasAttribute("disabled"));
        Assert.True(cut.FindComponent<FluentTextInput>().Instance.ReadOnly);
        cut.Find(".fw-checklist-add").KeyDown(new KeyboardEventArgs { Key = "Enter" });
        Assert.Equal(1, calls);

        await cut.InvokeAsync(pending.SetResult);
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".fw-checklist-add")));
    }

    [Fact]
    public async Task ChecklistCard_escape_closes_the_add_row()
    {
        var cut = Render<ChecklistCard>(p => p.Add(x => x.OnAdd, (ChecklistAddEventArgs _) => { }));

        Button(cut, "＋ Add").Click();
        await TypeAsync(cut, "Draft");
        cut.Find(".fw-checklist-add").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(cut.FindAll(".fw-checklist-add"));
        var toggleId = Button(cut, "＋ Add").Id;
        Assert.StartsWith("fw-checklist-add-", toggleId);
        Assert.Contains(JSInterop.Invocations, i => i.Arguments.Contains(toggleId));
    }

    [Fact]
    public void ChecklistCard_announces_errors()
    {
        var cut = Render<ChecklistCard>(p => p.Add(x => x.Items, Sample).Add(x => x.Error, "Task not added."));

        var alert = cut.Find(".fw-checklist-error");
        Assert.Equal("alert", alert.GetAttribute("role"));
        Assert.Equal("Task not added.", alert.TextContent);
    }

    private static Task TypeAsync(IRenderedComponent<ChecklistCard> cut, string text)
    {
        var input = cut.FindComponent<FluentTextInput>();
        return cut.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync(text));
    }
}
