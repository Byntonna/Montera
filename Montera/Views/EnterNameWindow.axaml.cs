using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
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
    
        if (string.IsNullOrWhiteSpace(name) || !decimal.TryParse(text, out var startedBalance))
        {
            Validation.Text = "Укажите имя и начальный баланс числом.";
            Validation.IsVisible = true;
            return;
        }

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

        RestartApplication.Restart();
    }
}