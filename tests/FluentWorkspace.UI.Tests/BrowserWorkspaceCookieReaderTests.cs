using Microsoft.JSInterop;

namespace FluentWorkspace.UI.Tests;

public class BrowserWorkspaceCookieReaderTests
{
    [Theory]
    [InlineData("fluent-workspace-theme=1.1.ember", "1.1.ember")]
    [InlineData("a=1; fluent-workspace-theme=0.1.aurora; b=2", "0.1.aurora")]
    [InlineData("  fluent-workspace-theme = 0.0.ocean  ", "0.0.ocean")]
    [InlineData("fluent-workspace-theme=1.1.custom%2D01", "1.1.custom-01")]
    [InlineData("fluent-workspace-theme=", "")]
    [InlineData("other-fluent-workspace-theme=1.1.ember", null)]
    [InlineData("fluent-workspace-theme-wasm=1.1.ember", null)]
    [InlineData("=1.1.ember; novalue", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Find_returns_the_decoded_value_of_the_exact_cookie(string? cookies, string? expected) =>
        Assert.Equal(expected, BrowserWorkspaceCookieReader.Find(cookies, "fluent-workspace-theme"));

    [Fact]
    public void Read_returns_the_cookie_from_an_in_process_runtime()
    {
        var reader = new BrowserWorkspaceCookieReader(new InProcessRuntime(() => "x=1; shell=1.1.ember"));

        Assert.Equal("1.1.ember", reader.Read("shell"));
    }

    [Fact]
    public void Read_returns_null_when_the_runtime_is_not_in_process()
    {
        var reader = new BrowserWorkspaceCookieReader(new OutOfProcessRuntime());

        Assert.Null(reader.Read("shell"));
    }

    [Fact]
    public void Read_returns_null_when_the_cookie_cannot_be_read()
    {
        var reader = new BrowserWorkspaceCookieReader(new InProcessRuntime(() => throw new JSException("SecurityError: cookies are disabled")));

        Assert.Null(reader.Read("shell"));
    }

    private sealed class OutOfProcessRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => throw new NotSupportedException();
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => throw new NotSupportedException();
    }

    private sealed class InProcessRuntime(Func<string?> cookie) : IJSInProcessRuntime
    {
        public TValue GetValue<TValue>(string identifier)
        {
            Assert.Equal("document.cookie", identifier);
            return (TValue)(object?)cookie()!;
        }

        public TResult Invoke<TResult>(string identifier, params object?[]? args) => throw new NotSupportedException();
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => throw new NotSupportedException();
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => throw new NotSupportedException();
    }
}
