using FluentWorkspace.UI;

namespace FluentWorkspace.Demo.Server;

// Lets the workspace shell read its remembered display preference from the request while prerendering, so the first frame paints the
// saved mode and theme. Interactive (WebSocket) renders have no reliable HttpContext; they receive the value through persisted state.
internal sealed class RequestCookieReader(IHttpContextAccessor accessor) : IWorkspaceCookieReader
{
    public string? Read(string name) =>
        accessor.HttpContext is { } context && !context.WebSockets.IsWebSocketRequest ? context.Request.Cookies[name] : null;
}
