namespace BlazorApp.Components;

/// <summary>
/// Tracks the hosting context so components can conditionally apply render modes
/// that are only valid in specific hosts (e.g. InteractiveServer is not supported
/// in BlazorWebView / Hybrid apps).
/// Set <see cref="IsHybrid"/> to <c>true</c> before the Blazor UI starts when
/// running inside a native host such as WPF or MAUI.
/// </summary>
public static class BlazorHostEnvironment
{
    /// <summary>
    /// <c>true</c> when running inside a BlazorWebView (Hybrid) host;
    /// <c>false</c> when running as a normal Blazor web application.
    /// </summary>
    public static bool IsHybrid { get; set; }
}
