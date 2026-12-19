using FluentWorkspace.UI.Testing;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace FluentWorkspace.UI.Tests;

public class BrowserWorkspaceThemeStoreTests
{
    private readonly FakeLocalStorageRuntime js = new();

    private BrowserWorkspaceThemeStore CreateStore(string? key = null)
    {
        var options = new WorkspaceThemeOptions();
        if (key is not null) options.StorageKey = key;
        return new BrowserWorkspaceThemeStore(js, Options.Create(options));
    }

    [Fact]
    public async Task LoadAsync_returns_null_when_nothing_is_saved() =>
        Assert.Null(await CreateStore().LoadAsync(TestContext.Current.CancellationToken));

    [Fact]
    public async Task SaveAsync_round_trips_custom_themes_and_active_id()
    {
        var theme = InMemoryWorkspaceThemeStore.CustomTheme(modes: WorkspaceThemeModes.Dark);

        await CreateStore().SaveAsync(new([theme], theme.Id), TestContext.Current.CancellationToken);
        var loaded = await CreateStore().LoadAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(loaded);
        Assert.Equal(theme.Id, loaded.ActiveThemeId);
        Assert.Equal(theme, Assert.Single(loaded.CustomThemes));
        Assert.Equal(1, loaded.Version);
    }

    [Fact]
    public async Task SaveAsync_writes_readable_json_under_the_configured_key()
    {
        var theme = InMemoryWorkspaceThemeStore.CustomTheme(modes: WorkspaceThemeModes.Light) with { IsReadOnly = true };

        await CreateStore("my-app-themes").SaveAsync(new([theme], null), TestContext.Current.CancellationToken);

        var json = Assert.Contains("my-app-themes", js.Storage);
        Assert.Contains("\"modes\":\"Light\"", json);
        Assert.DoesNotContain("isReadOnly", json);
        Assert.DoesNotContain("\"dark\"", json);
        Assert.DoesNotContain("activeThemeId", json);
    }

    [Fact]
    public async Task Disconnected_circuit_is_ignored()
    {
        js.Disconnected = true;
        var store = CreateStore();

        Assert.Null(await store.LoadAsync(TestContext.Current.CancellationToken));
        await store.SaveAsync(new([], "aurora"), TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(WorkspaceThemeStyle.Glass)]
    [InlineData(WorkspaceThemeStyle.Solid)]
    [InlineData(WorkspaceThemeStyle.Flat)]
    [InlineData(WorkspaceThemeStyle.Neon)]
    public async Task Theme_styles_round_trip(WorkspaceThemeStyle style)
    {
        var theme = InMemoryWorkspaceThemeStore.CustomTheme() with { Style = style };
        await CreateStore().SaveAsync(new([theme], null), TestContext.Current.CancellationToken);

        Assert.Contains($"\"style\":\"{style}\"", js.Storage["fluent-workspace-themes"]);
        Assert.Equal(theme, Assert.Single((await CreateStore().LoadAsync(TestContext.Current.CancellationToken))!.CustomThemes));
    }

    [Theory]
    [InlineData("", WorkspaceThemeStyle.Glass)]
    [InlineData(",\"glass\":true", WorkspaceThemeStyle.Glass)]
    [InlineData(",\"glass\":false", WorkspaceThemeStyle.Solid)]
    public async Task Themes_saved_before_styles_existed_keep_their_glass_setting(string glassJson, WorkspaceThemeStyle expected)
    {
        await CreateStore().SaveAsync(new([InMemoryWorkspaceThemeStore.CustomTheme()], null), TestContext.Current.CancellationToken);
        var json = System.Text.RegularExpressions.Regex.Replace(js.Storage["fluent-workspace-themes"], ",?\"(style|glass)\":(\"\\w+\"|true|false)", "");
        Assert.DoesNotContain("style", json);
        js.Storage["fluent-workspace-themes"] = json.Replace("\"radius\":", glassJson.TrimStart(',') + (glassJson.Length > 0 ? "," : "") + "\"radius\":");

        Assert.Equal(expected, Assert.Single((await CreateStore().LoadAsync(TestContext.Current.CancellationToken))!.CustomThemes).Style);
    }

    [Fact]
    public async Task Older_readers_see_non_glass_styles_as_glass_off()
    {
        await CreateStore().SaveAsync(new([InMemoryWorkspaceThemeStore.CustomTheme() with { Style = WorkspaceThemeStyle.Neon }], null), TestContext.Current.CancellationToken);

        Assert.Contains("\"glass\":false", js.Storage["fluent-workspace-themes"]);
    }

    [Fact]
    public async Task Corrupt_json_surfaces_as_an_exception_for_the_service_to_handle()
    {
        js.Storage["fluent-workspace-themes"] = "{not json";

        await Assert.ThrowsAnyAsync<System.Text.Json.JsonException>(() => CreateStore().LoadAsync(TestContext.Current.CancellationToken).AsTask());
    }

    private sealed class FakeLocalStorageRuntime : IJSRuntime
    {
        public Dictionary<string, string> Storage { get; } = [];
        public bool Disconnected { get; set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (Disconnected) throw new JSDisconnectedException("Circuit disconnected.");
            switch (identifier)
            {
                case "localStorage.getItem":
                    return ValueTask.FromResult((TValue)(object?)Storage.GetValueOrDefault((string)args![0]!)!);
                case "localStorage.setItem":
                    Storage[(string)args![0]!] = (string)args[1]!;
                    return ValueTask.FromResult(default(TValue)!);
                default:
                    throw new NotSupportedException(identifier);
            }
        }
    }
}
