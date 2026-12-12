using System;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Resources;
using Avalonia.Controls.ApplicationLifetimes;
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


    public string Profile { get; private set; }
    public string Initial => Profile.Length > 0 ? Profile[..1].ToUpper() : "М";
    public void ShowHistory() => SelectedItem = Items[1];
    public void ShowGoals() => SelectedItem = Items[2];

    public MainWindowViewModel(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _db = _serviceProvider.GetRequiredService<LiteDbData>();
        var homePage = _serviceProvider.GetRequiredService<HomePageViewModel>();
        _currentPage = homePage;
        CurrentUserId = homePage.CurrentUserId;
        Profile = homePage.UserName ?? "Профиль";
        _selectedItem = Items[0];
    }
    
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
            if (CurrentPage is HomePageViewModel homePage)
            {
                CurrentUserId = homePage.CurrentUserId;
                Profile = homePage.UserName ?? "Профиль";
                OnPropertyChanged(nameof(Profile));
                OnPropertyChanged(nameof(Initial));
            }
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

    }

    public void OpenCategoriesCommand()
    {
        if (CurrentUserId is null) return;

        var categoryWindow = new CategoriesWindow(_db, CurrentUserId);
        
        categoryWindow.ShowDialog(
            (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }

    public async void OpenUsersWindowCommand()
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop
            || desktop.MainWindow is not MainWindow mainWindow)
            return;

        var usersWindow = new UsersWindow(_db);
        await usersWindow.ShowDialog(mainWindow);

        if (AppSettingsManager.ResolveCurrentUser(_db)?.Id == CurrentUserId)
            return;

        if (SelectedItem == Items[0])
            OnSelectedItemChanged(Items[0]);
        else
            SelectedItem = Items[0];
        mainWindow.ShowFirstUserDialog();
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

        Icon = Avalonia.Media.Geometry.Parse(itemName switch
        {
            "Home" => "M2 2H9V9H2Z M14 2H21V9H14Z M2 14H9V21H2Z M14 14H21V21H14Z",
            "History" => "M3 10A9 9 0 1 1 4 17 M2 5V11H8 M12 6V12L16 14",
            "Goals" => "M21 12A9 9 0 1 1 12 3 M17 12A5 5 0 1 1 12 7 M12 12L21 3 M17 3V7H21",
            _ => "M3 21H22 M5 17V10H8V17Z M12 17V3H15V17Z M19 17V7H22V17Z"
        });
    }
    
    public string Label { get; set; }
    public Avalonia.Media.Geometry Icon { get; set; }
    public Type ModelType { get; set; }
}