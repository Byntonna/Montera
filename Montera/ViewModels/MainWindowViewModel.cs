using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection;
using System.Resources;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Montera.Data;

namespace Montera.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IServiceProvider _servicePprovider;
    private readonly LiteDbData _db;
    
    [ObservableProperty]
    private bool _isPaneOpen = true;

    [ObservableProperty]
    private ViewModelBase _currentPage;
    //private ViewModelBase _currentPage = new HomePageViewModel(new LiteDbData());

    [ObservableProperty]
    private ListItemTemplate? _selectedItem;

    [ObservableProperty] private Bitmap logo = LogoCollection[0];

    public MainWindowViewModel(IServiceProvider serviceProvider)
    {
        _servicePprovider = serviceProvider;
        _db = _servicePprovider.GetRequiredService<LiteDbData>();
        _currentPage = _servicePprovider.GetRequiredService<HomePageViewModel>();
        _currentPage = _servicePprovider.GetRequiredService<HomePageViewModel>();
    }
    
    private static readonly Lazy<ObservableCollection<Bitmap>> LazyLogoCollection =
        new(() =>
        {
            return new ObservableCollection<Bitmap>
            {
                new Bitmap(AssetLoader.Open(new Uri("avares://Montera/Assets/logo.png"))),
                new Bitmap(AssetLoader.Open(new Uri("avares://Montera/Assets/logo_compact.png")))
            };
        });
    private static ObservableCollection<Bitmap> LogoCollection => LazyLogoCollection.Value;

    partial void OnSelectedItemChanged(ListItemTemplate? item)
    {
        if (item is null) return;

        CurrentPage = (ViewModelBase)_servicePprovider.GetRequiredService(item.ModelType);
        // var instance = Activator.CreateInstance(item.ModelType);
        // if (instance is null) return;
        // CurrentPage = (ViewModelBase)instance;
    }
    
    public ObservableCollection<ListItemTemplate> Items { get; } = new()
    {
        new ListItemTemplate(typeof(HomePageViewModel)),
        new ListItemTemplate(typeof(HistoryPageViewModel))
    };
    
    [RelayCommand]
    private void TriggerPane()
    {
        IsPaneOpen = !IsPaneOpen;
        Logo = IsPaneOpen ? LogoCollection[0] : LogoCollection[1];
    }
    private static Bitmap LoadBitmap(string uriString)
    {
        using var stream = AssetLoader.Open(new Uri(uriString));
        return new Bitmap(stream);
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
        
        // Устанавливаем локализованную метку или имя по умолчанию
        Label = ResourceManager.GetString($"navigation{itemName}Text") ?? itemName;

        // Обработка пути к иконке (если не передан, формируется по умолчанию)
        ImageLink = new Bitmap(AssetLoader.Open(new Uri($"avares://Montera/Assets/{itemName.ToLower()}_icon.png")));
    }
    
    public string Label { get; set; }
    public Bitmap ImageLink { get; set; }
    public Type ModelType { get; set; }
}

