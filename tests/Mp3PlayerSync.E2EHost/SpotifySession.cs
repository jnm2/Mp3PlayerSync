using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;

namespace Mp3PlayerSync.E2EHost;

/// <summary>
/// Gives the app's WebView2 a signed-in Spotify session, for the weekly live check (TEST-4): Spotify's login cookie,
/// <c>sp_dc</c>, set as soon as the WebView2 is ready, which is long before the app starts exportify's sign-in. Spotify
/// then skips its sign-in page, and the app goes through exportify's own sign-in and Spotify's authorize and consent
/// pages as it always does.
/// </summary>
internal static class SpotifySession
{
    private const string Variable = "MP3PLAYERSYNC_TEST_SPOTIFY_SESSION";

    /// <summary>
    /// The session from <c>MP3PLAYERSYNC_TEST_SPOTIFY_SESSION</c>, if it's set. It's taken out of the environment, so
    /// the WebView2's own processes don't get it.
    /// </summary>
    public static string? TakeFromEnvironment()
    {
        var value = Environment.GetEnvironmentVariable(Variable);
        Environment.SetEnvironmentVariable(Variable, null);
        return value is { Length: > 0 } ? value : null;
    }

    public static void Give(Window window, string session)
    {
        // The app's page is created with its window, so its WebView2 is there now, before it's initialized.
        var frame = (window.Content as FrameworkElement)?.FindName("RootFrame") as Frame;
        var webView = (frame?.Content as FrameworkElement)?.FindName("ExportifyWebView") as WebView2
            ?? throw new InvalidOperationException("The app's WebView2 wasn't found, so the Spotify session can't be given to it.");

        if (webView.CoreWebView2 is { } core) SetCookie(core, session);
        else webView.CoreWebView2Initialized += (sender, args) =>
        {
            if (args.Exception is null) SetCookie(sender.CoreWebView2, session);
        };
    }

    private static void SetCookie(CoreWebView2 core, string session)
    {
        var cookie = core.CookieManager.CreateCookie("sp_dc", session, ".spotify.com", "/");
        cookie.IsSecure = true;
        cookie.IsHttpOnly = true;
        cookie.SameSite = CoreWebView2CookieSameSiteKind.Lax;
        core.CookieManager.AddOrUpdateCookie(cookie);
    }
}
