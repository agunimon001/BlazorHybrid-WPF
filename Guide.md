# Guide: Making a Blazor App into a WPF Blazor Hybrid App

This guide covers every step needed to host an existing Blazor web app inside a WPF
desktop application using `BlazorWebView`. The Blazor project is treated as a
component/class library — its source is left largely intact and the WPF project does
the hosting work.

---

## Prerequisites

| Requirement | Notes |
|---|---|
| .NET 10+ SDK | `net10.0-windows10.0.17763.0` or later (Windows 10 1803 / build 17763 minimum) |
| WebView2 Runtime | Installed automatically via the NuGet package on first run |
| Existing Blazor web app project | The project that contains your components, pages, and static assets |
| Existing WPF app project | The native desktop shell that will host the Blazor UI |
| Both projects in the same solution | Required so the WPF project can reference the Blazor project |

---

## Step 1 — Configure the WPF Project File

The WPF project needs three things:

1. **SDK changed** to `Microsoft.NET.Sdk.Razor` so it can consume Razor components and
   inherit static web assets from the Blazor project reference.
2. **Target framework** updated to a Windows-specific TFM with a minimum OS version.
3. **NuGet package** `Microsoft.AspNetCore.Components.WebView.Wpf` added.

`WpfApp/WpfApp.csproj`
```xml
<Project Sdk="Microsoft.NET.Sdk.Razor">

  <ItemGroup>
    <ProjectReference Include="..\BlazorApp\BlazorApp.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Components.WebView.Wpf" Version="10.0.0" />
  </ItemGroup>

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows10.0.17763.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>
  </PropertyGroup>

</Project>
```

> **Why `Microsoft.NET.Sdk.Razor`?**  
> Without it the build pipeline does not process Razor components or propagate the
> static web assets (CSS, JS, images) from the referenced Blazor project into the
> WPF output. `UseWPF` is still required alongside it.

---

## Step 2 — Set Up the Dependency Injection Service Provider

`BlazorWebView` requires a service provider that has been configured with Blazor
WebView services. Build one in `App.xaml.cs` and expose it as a static property so
the XAML binding in the next step can reference it.

`WpfApp/App.xaml.cs`
```csharp
using System.Windows;
using Microsoft.Extensions.DependencyInjection;

namespace WpfApp;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public App()
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddWpfBlazorWebView();

#if DEBUG
        serviceCollection.AddBlazorWebViewDeveloperTools();
#endif

        Services = serviceCollection.BuildServiceProvider();
    }
}
```

> `AddBlazorWebViewDeveloperTools()` enables the right-click DevTools context menu in
> debug builds. Remove or guard it for production.

---

## Step 3 — Embed BlazorWebView in the Main Window

Replace the window's content with a `BlazorWebView` control. Wire it to the service
provider from Step 2 and declare a root component that maps to the Blazor project's
router component.

`WpfApp/MainWindow.xaml`
```xml
<Window x:Class="WpfApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        xmlns:blazor="clr-namespace:Microsoft.AspNetCore.Components.WebView.Wpf;assembly=Microsoft.AspNetCore.Components.WebView.Wpf"
        xmlns:components="clr-namespace:BlazorApp.Components;assembly=BlazorApp"
        xmlns:local="clr-namespace:WpfApp"
        mc:Ignorable="d"
        Title="Blazor Hybrid" Height="720" Width="1200">
    <Grid>
        <blazor:BlazorWebView HostPage="wwwroot/index.html"
                              Services="{x:Static local:App.Services}">
            <blazor:BlazorWebView.RootComponents>
                <blazor:RootComponent Selector="#app"
                                      ComponentType="{x:Type components:Routes}" />
            </blazor:BlazorWebView.RootComponents>
        </blazor:BlazorWebView>
    </Grid>
</Window>
```

Key attributes:

| Attribute | Value | Purpose |
|---|---|---|
| `HostPage` | `wwwroot/index.html` | HTML bootstrap page loaded by the WebView2 control |
| `Services` | `{x:Static local:App.Services}` | DI container built in Step 2 |
| `Selector` | `#app` | CSS selector that must match a `<div>` in the host page |
| `ComponentType` | `{x:Type components:Routes}` | Entry-point Razor component (typically the router) |

---

## Step 4 — Add the Host Page

`BlazorWebView` loads a local HTML file as its starting document. This page must:

- Contain a `<div>` whose `id` matches the `Selector` in Step 3.
- Load `_framework/blazor.webview.js` — this is the bootstrap script that mounts the
  root component and starts the in-process Blazor runtime.
- Link any CSS the Blazor app needs (these paths are served from the static web assets
  inherited from the Blazor project reference).

Create `WpfApp/wwwroot/index.html`:
```html
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <base href="/" />
    <title>Blazor Hybrid</title>
    <link rel="stylesheet" href="lib/bootstrap/dist/css/bootstrap.min.css" />
    <link rel="stylesheet" href="app.css" />
    <link rel="stylesheet" href="BlazorApp.styles.css" />
    <style>
        html, body { margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden; }
        #app { width: 100%; height: 100%; }
    </style>
</head>
<body>
    <div id="app">Loading...</div>
    <script src="_framework/blazor.webview.js"></script>
</body>
</html>
```

> **Where do the CSS files come from?**  
> Because the WPF project uses `Microsoft.NET.Sdk.Razor` and has a project reference
> to the Blazor app, the static web assets (bootstrap, `app.css`,
> `BlazorApp.styles.css`) are automatically made available to `BlazorWebView` at
> runtime via the static assets manifest — no manual file copying is required.

> **Why `blazor.webview.js` and not `blazor.web.js`?**  
> `blazor.webview.js` is the bootstrap script specific to the Hybrid in-process
> renderer, shipped in the `Microsoft.AspNetCore.Components.WebView` NuGet package.
> `blazor.web.js` (used in normal Blazor web apps) targets the ASP.NET server
> infrastructure and will not work here. Without this script, the page stays on
> "Loading..." indefinitely.

---

## Step 5 — Handle Render Mode Incompatibilities

`BlazorWebView` runs all components in-process and they are always interactive. It
does **not** support `InteractiveServer` render mode (which requires a SignalR circuit)
or `InteractiveWebAssembly`. Any component decorated with `@rendermode InteractiveServer`
will throw a `NotSupportedException` at runtime.

### Option A — Remove the directive (simplest, Hybrid-only)
If the Blazor project will only ever run in the WPF host, simply delete the
`@rendermode` line from affected components.

### Option B — Conditional render mode (recommended for dual-host scenarios)
When the same Blazor project must work both as a web app and inside WPF, use a
runtime flag:

**1. Add a static host-environment flag in the Blazor project:**

`BlazorApp/Components/BlazorHostEnvironment.cs`
```csharp
namespace BlazorApp.Components;

public static class BlazorHostEnvironment
{
    /// <summary>
    /// Set to true before the Blazor UI starts when running in a Hybrid host
    /// (WPF, MAUI, etc.). Defaults to false so web hosting is unaffected.
    /// </summary>
    public static bool IsHybrid { get; set; }
}
```

**2. Make the render mode conditional in each affected component:**

```razor
@rendermode @(BlazorHostEnvironment.IsHybrid ? null : RenderMode.InteractiveServer)
```

`null` tells the Hybrid runtime to use its default in-process rendering. The web host
receives `InteractiveServer` as normal.

**3. Set the flag before the window launches (in WpfApp):**

```csharp
// App.xaml.cs — set this as the very first line in the App constructor
BlazorHostEnvironment.IsHybrid = true;
```

---

## Summary of Files Changed

| File | Change |
|---|---|
| `WpfApp/WpfApp.csproj` | SDK → `Microsoft.NET.Sdk.Razor`; TFM → Windows-specific; added `Microsoft.AspNetCore.Components.WebView.Wpf` package |
| `WpfApp/App.xaml.cs` | Build `IServiceProvider` with `AddWpfBlazorWebView()`; expose as `static App.Services` |
| `WpfApp/MainWindow.xaml` | Replace window content with `BlazorWebView` control wired to service provider and root component |
| `WpfApp/wwwroot/index.html` | *(new)* Host page with `#app` mount point, CSS links, and `blazor.webview.js` bootstrap |
| `BlazorApp/Components/BlazorHostEnvironment.cs` | *(new, optional)* Static flag enabling conditional render modes across hosting contexts |
| `BlazorApp/Components/Pages/Counter.razor` | *(optional)* Replace `@rendermode InteractiveServer` with conditional expression |
