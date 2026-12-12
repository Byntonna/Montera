using System;
using Avalonia;
using Avalonia.Platform;
using LiveChartsCore.SkiaSharpView;
using SkiaSharp;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using Montera.ViewModels;
using Montera.Views;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Montera.Data;

namespace Montera;

public class App : Application
{
    private IServiceProvider? _serviceProvider;
    
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        LiveChartsSkiaSharp.DefaultSKTypeface = SKTypeface.FromStream(
            AssetLoader.Open(new Uri("avares://Montera/Assets/Fonts/Inter-Regular.ttf")));
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        services.AddSingleton<LiteDbData>();
        services.AddTransient<HomePageViewModel>();
        services.AddTransient<HistoryPageViewModel>();
        services.AddTransient<GoalsPageViewModel>();
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<AnalyticsPageViewModel>();
        _serviceProvider = services.BuildServiceProvider();
        
        CultureInfo.CurrentCulture = new CultureInfo("ru-RU");
        CultureInfo.CurrentUICulture = new CultureInfo("ru-RU");
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit. 
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();
            desktop.MainWindow = new MainWindow
            {
                // DataContext = new MainWindowViewModel(_db)
                DataContext = _serviceProvider.GetRequiredService<MainWindowViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}