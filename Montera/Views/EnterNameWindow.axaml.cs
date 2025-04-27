using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Montera.Data;
using Montera.Models;
using Montera.ViewModels;

namespace Montera.Views;

public partial class EnterNameWindow : Window
{
    private readonly LiteDbData _db;
    
    public EnterNameWindow(LiteDbData db)
    {
        InitializeComponent();
        _db = db;
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }

        Closing += Window_Closing;
    }

    private static void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = true;
    }
    
    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        var name = this.FindControl<TextBox>("NameTextBox")?.Text;
        var text = this.FindControl<TextBox>("BalanceTextBox")?.Text;

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(text) ||
            !decimal.TryParse(text, out var startedBalance)) return;
        var user = new DataModel.User
        {
            Name    = name,
            Balance = startedBalance
        };
        _db.InsertUser(user);

        _db.InsertTransaction(new DataModel.Transaction
        {
            UserId      = user.Id,
            Date        = DateTime.Now,
            Amount      = startedBalance,
            Type        = "Доход",
            Category    = "Начальный баланс",
            Description = "Стартовый остаток"
        });

        AnalyticsPageViewModel.BalancePoints.Add((double)startedBalance);

        RestartApplication.Restart();
    }
}