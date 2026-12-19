// Paints the loading screen in the remembered light/dark mode before .NET starts. The shell writes the cookie as
// "preferDark.dark.themeId" (see WorkspaceDisplayPreference); only the dark flag is read here.
(function () {
    var match = document.cookie.match(/(?:^|;\s*)fluent-workspace-wasm=(\d)\.(\d)\./);
    var dark = match ? match[2] === "1" : window.matchMedia("(prefers-color-scheme: dark)").matches;
    document.documentElement.classList.add(dark ? "fw-boot-dark" : "fw-boot-light");
})();
