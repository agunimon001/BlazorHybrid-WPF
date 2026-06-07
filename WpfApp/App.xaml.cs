using System.Windows;
using BlazorApp.Components;
using Microsoft.Extensions.DependencyInjection;

namespace WpfApp;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public App()
    {
        BlazorHostEnvironment.IsHybrid = true;

        var serviceCollection = new ServiceCollection();
        serviceCollection.AddWpfBlazorWebView();

#if DEBUG
        serviceCollection.AddBlazorWebViewDeveloperTools();
#endif

        Services = serviceCollection.BuildServiceProvider();
    }
}

