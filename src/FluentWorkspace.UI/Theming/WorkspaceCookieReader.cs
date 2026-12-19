using Microsoft.JSInterop;

namespace FluentWorkspace.UI;

/// <summary>
/// Reads a cookie before the shell's first render, so it can paint the remembered display preference (the cookie named by
/// <c>WorkspaceShell.StorageKey</c>) instead of flashing the default mode and theme. <c>AddFluentWorkspace()</c> registers a reader
/// that uses <c>document.cookie</c> under WebAssembly and returns null elsewhere. Hosts that prerender on the server register their own
/// implementation that reads the request cookies (see docs/components.md); it is used whether registered before or after <c>AddFluentWorkspace()</c>.
/// </summary>
public interface IWorkspaceCookieReader
{
    /// <summary>Returns the decoded cookie value, or null when it is missing or cannot be read synchronously.</summary>
    string? Read(string name);
}

/// <summary>Reads <c>document.cookie</c> synchronously when the JS runtime is in-process (WebAssembly).</summary>
internal sealed class BrowserWorkspaceCookieReader(IJSRuntime js) : IWorkspaceCookieReader
{
    public string? Read(string name)
    {
        if (js is not IJSInProcessRuntime browser) return null;
        try { return Find(browser.GetValue<string?>("document.cookie"), name); }
        catch (Exception e) when (e is JSException or InvalidOperationException or NotSupportedException or NotImplementedException) { return null; }
    }

    internal static string? Find(string? cookies, string name)
    {
        if (string.IsNullOrEmpty(cookies)) return null;
        foreach (var pair in cookies.Split(';'))
        {
            var separator = pair.IndexOf('=');
            if (separator > 0 && Uri.UnescapeDataString(pair[..separator].Trim()) == name) return Uri.UnescapeDataString(pair[(separator + 1)..].Trim());
        }
        return null;
    }
}
