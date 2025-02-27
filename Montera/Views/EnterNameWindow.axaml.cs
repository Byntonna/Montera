using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Montera.Data;
using Montera.Models;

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
            this.Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }

        Closing += Window_Closing;
    }
    
    private void RestartApplication()
    {
        var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
        if (exePath != null)
        {
            System.Diagnostics.Process.Start(exePath); // Запуск нового экземпляра приложения
            Environment.Exit(0); // Завершение текущего процесса
        }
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
        
            RestartApplication();
        }
    }
}