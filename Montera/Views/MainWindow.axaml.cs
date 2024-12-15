using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Montera.Data;
using Montera.ViewModels;

namespace Montera.Views;

public partial class MainWindow : Window
{
    private readonly LiteDbData _db;
    public MainWindow()
    {
        InitializeComponent();

        _db = new LiteDbData();

        this.Opened += OnMainWindowOpened;
    }

    private async void OnMainWindowOpened(object? sender, EventArgs e)
    {
        if (_db.IsUsersEmpty())
        {
            
            var enterNameWindow = new EnterNameWindow(_db);
            enterNameWindow.ShowDialog(this);
        }
    } 

    // private void Button_Users(object? sender, RoutedEventArgs e)
    // {
    //     var usersWindow = new UsersWindow();
    //     usersWindow.Show();
    // }
}