using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Resources;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Montera.Data;
using Montera.Views;

namespace Montera.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IServiceProvider _serviceProvider;
    private readonly LiteDbData _db;
    
    [ObservableProperty]
    private bool _isPaneOpen = true;

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private ListItemTemplate? _selectedItem;
    
    public ObjectId? CurrentUserId { get; private set; }


    [ObservableProperty] private Bitmap _logo = LogoCollection[0];

    public MainWindowViewModel(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _db = _serviceProvider.GetRequiredService<LiteDbData>();
        _currentPage = _serviceProvider.GetRequiredService<HomePageViewModel>();

        SelectedItem = Items.FirstOrDefault(item => item.ModelType == typeof(HomePageViewModel));

        if (CurrentPage is HomePageViewModel homePageVm)
        {
            CurrentUserId = homePageVm.CurrentUserId;
        }
    }
    
    private static readonly Lazy<ObservableCollection<Bitmap>> LazyLogoCollection =
        new(() =>
        [
            new Bitmap(AssetLoader.Open(new Uri("avares://Montera/Assets/logo_compact.png"))),
            new Bitmap(AssetLoader.Open(new Uri("avares://Montera/Assets/logo_compact.png")))
        ]);
    private static ObservableCollection<Bitmap> LogoCollection => LazyLogoCollection.Value;

    partial void OnSelectedItemChanged(ListItemTemplate? value)
    {
        if (value is null)
            return;

        if (value.ModelType == typeof(HistoryPageViewModel))
        {
            var db = _serviceProvider.GetRequiredService<LiteDbData>();
        
            var historyVm = new HistoryPageViewModel(db, CurrentUserId);
        
            CurrentPage = historyVm;
        }
        else
        {
            CurrentPage = (ViewModelBase)_serviceProvider.GetRequiredService(value.ModelType);
        }
    }
    
    public ObservableCollection<ListItemTemplate> Items { get; } =
    [
        new ListItemTemplate(typeof(HomePageViewModel)),
        new ListItemTemplate(typeof(HistoryPageViewModel)),
        new ListItemTemplate(typeof(GoalsPageViewModel)),
        new ListItemTemplate(typeof(AnalyticsPageViewModel))
    ];
    
    [RelayCommand]
    private void TriggerPane()
    {
        IsPaneOpen = !IsPaneOpen;
        Logo = IsPaneOpen ? LogoCollection[0] : LogoCollection[1];
    }

    public void OpenCategoriesCommand()
    {
        var categoryWindow = new CategoriesWindow(_db, CurrentUserId);
        
        categoryWindow.ShowDialog(
            (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }

    public void OpenUsersWindowCommand()
    {
        // var openUsersWindowViewModel = new UsersWindowViewModel(_db);
        var usersWindow = new UsersWindow(_db);
        usersWindow.ShowDialog(
            (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow
                : null)!
        );

    }

    public void ReloadCommand()
    {
        var confirmDialogWindow = new ConfirmDialog(_db);
        confirmDialogWindow.ShowDialog(
            (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );

    }

}

public class ListItemTemplate
{
    private static readonly ResourceManager ResourceManager = 
        new ResourceManager("Montera.Lang.Resources", Assembly.GetExecutingAssembly());

    public ListItemTemplate(Type type)
    {
        ModelType = type;

        var itemName = type.Name.Replace("PageViewModel", "");

        Label = ResourceManager.GetString($"navigation{itemName}Text") ?? itemName;

        ImageLink = new Bitmap(AssetLoader.Open(new Uri($"avares://Montera/Assets/{itemName.ToLower()}_icon.png")));
    }
    
    public string Label { get; set; }
    public Bitmap ImageLink { get; set; }
    public Type ModelType { get; set; }
}