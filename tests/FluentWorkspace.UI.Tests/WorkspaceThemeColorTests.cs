namespace FluentWorkspace.UI.Tests;

public class WorkspaceThemeColorTests
{
    [Theory]
    [InlineData("#abc", true)]
    [InlineData("#AABBCC", true)]
    [InlineData("#abcd", false)]
    [InlineData("abcabc", false)]
    [InlineData("#ggg", false)]
    [InlineData(" #abc", false)]
    [InlineData(null, false)]
    public void IsValid_accepts_only_short_or_long_hex(string? value, bool expected) =>
        Assert.Equal(expected, WorkspaceThemeColor.IsValid(value));

    [Theory]
    [InlineData("#ABC", "#aabbcc")]
    [InlineData(" #6D5DFC ", "#6d5dfc")]
    [InlineData("red", null)]
    [InlineData("#12345", null)]
    [InlineData(null, null)]
    public void Normalize_returns_lowercase_long_hex_or_null(string? value, string? expected) =>
        Assert.Equal(expected, WorkspaceThemeColor.Normalize(value));

    [Theory]
    [InlineData(50, "#ffffff80")]
    [InlineData(60, "#ffffff99")]
    [InlineData(0, "#ffffff00")]
    [InlineData(-5, "#ffffff00")]
    [InlineData(100, "#ffffff")]
    [InlineData(150, "#ffffff")]
    public void WithOpacity_appends_rounded_alpha_channel(int opacity, string expected) =>
        Assert.Equal(expected, WorkspaceThemeColor.WithOpacity("#fff", opacity));

    [Fact]
    public void WithOpacity_returns_null_for_invalid_colour() =>
        Assert.Null(WorkspaceThemeColor.WithOpacity("not-a-colour", 50));

    [Theory]
    [InlineData(0, "#000000")]
    [InlineData(0.5, "#808080")]
    [InlineData(1, "#ffffff")]
    [InlineData(2, "#ffffff")]
    [InlineData(-1, "#000000")]
    public void Mix_interpolates_and_clamps_amount(double amount, string expected) =>
        Assert.Equal(expected, WorkspaceThemeColor.Mix("#000000", "#ffffff", amount));

    [Fact]
    public void Mix_returns_null_when_either_colour_is_invalid()
    {
        Assert.Null(WorkspaceThemeColor.Mix("#000000", "white", 0.5));
        Assert.Null(WorkspaceThemeColor.Mix(null, "#ffffff", 0.5));
    }

    [Fact]
    public void Composite_blends_colour_over_backdrop_by_opacity()
    {
        Assert.Equal("#808080", WorkspaceThemeColor.Composite("#ffffff", 50, "#000000"));
        Assert.Equal("#ffffff", WorkspaceThemeColor.Composite("#ffffff", 100, "#000000"));
        Assert.Equal("#000000", WorkspaceThemeColor.Composite("#ffffff", 0, "#000000"));
    }

    [Theory]
    [InlineData("#000000", "#ffffff", 21)]
    [InlineData("#ffffff", "#000000", 21)]
    [InlineData("#777777", "#777777", 1)]
    [InlineData("#767676", "#ffffff", 4.54)]
    public void Contrast_matches_wcag_ratio(string foreground, string background, double expected) =>
        Assert.Equal(expected, WorkspaceThemeColor.Contrast(foreground, background), 2);

    [Fact]
    public void Contrast_is_zero_for_invalid_colours() =>
        Assert.Equal(0, WorkspaceThemeColor.Contrast("#000000", "black"));
}
