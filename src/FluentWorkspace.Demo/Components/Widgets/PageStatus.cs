using Microsoft.FluentUI.AspNetCore.Components;

namespace FluentWorkspace.Components.Widgets;

public sealed record PageStatus(MessageBarIntent Intent, string Title, string Detail = "")
{
    public static PageStatus Success(string title, string detail = "") => new(MessageBarIntent.Success, title, detail);
    public static PageStatus Error(string title, string detail = "") => new(MessageBarIntent.Error, title, detail);
}
