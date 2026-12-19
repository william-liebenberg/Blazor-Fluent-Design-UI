namespace FluentWorkspace.UI.Tests;

public class WorkspaceDisplayPreferenceTests
{
    [Theory]
    [InlineData(false, false, "aurora", "0.0.aurora")]
    [InlineData(true, true, "custom-0123456789ab", "1.1.custom-0123456789ab")]
    [InlineData(false, true, "midnight", "0.1.midnight")]
    public void Round_trips_through_the_cookie_format(bool prefersDark, bool dark, string id, string expected)
    {
        var preference = new WorkspaceDisplayPreference(prefersDark, dark, id);

        Assert.Equal(expected, preference.ToString());
        Assert.Equal(preference, WorkspaceDisplayPreference.Parse(expected));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1.1")]
    [InlineData("1.1.aurora.extra")]
    [InlineData("2.1.aurora")]
    [InlineData("true.1.aurora")]
    [InlineData("1.1.Aurora")]
    [InlineData("1.1.<script>")]
    [InlineData("1.1.-aurora")]
    public void Rejects_malformed_values(string? value) => Assert.Null(WorkspaceDisplayPreference.Parse(value));

    [Fact]
    public void Rejects_oversized_values() => Assert.Null(WorkspaceDisplayPreference.Parse("1.1." + new string('a', 80)));
}
