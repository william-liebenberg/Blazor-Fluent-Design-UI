namespace FluentWorkspace.UI;
public sealed record WorkspaceLink(string Name, string Path, string Icon = "•");
public sealed record ProgressItem(string Name, int Value);
public sealed record ChartPoint(string Label, double Value);
