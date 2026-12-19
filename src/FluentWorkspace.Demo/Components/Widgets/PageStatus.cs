using Microsoft.FluentUI.AspNetCore.Components;

namespace FluentWorkspace.Components.Widgets;

public sealed record PageStatus(MessageIntent Intent, string Title, string Detail = "")
{
    public static PageStatus Success(string title, string detail = "") => new(MessageIntent.Success, title, detail);
    public static PageStatus Error(string title, string detail = "") => new(MessageIntent.Error, title, detail);
}
