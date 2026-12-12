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
    
        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(text) && Decimal.TryParse(text, out decimal startedBalance))
        {
            _db.InsertUser(new DataModel.User()
            {
                Name = name,
                Balance = startedBalance
            });
        
            RestartApplication.Restart();
        }
        else
        {
            Validation.Text = "Укажите имя и начальный баланс числом.";
            Validation.IsVisible = true;
        }
    }
}