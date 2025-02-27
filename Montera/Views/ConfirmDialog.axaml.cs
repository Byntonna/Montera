using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Montera.Data;

namespace Montera.Views;

public partial class ConfirmDialog : Window
{
    private readonly LiteDbData _db;

    public ConfirmDialog(LiteDbData db)
    {
        InitializeComponent();
        _db = db;
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            this.Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
        
        Closing += Window_Closing;
    }

    private static void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = true;
    }
    
    private void YesButton_Click(object sender, RoutedEventArgs e)
    {
        _db.DeleteDatabase();

        var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
        if (exePath != null)
        {
            System.Diagnostics.Process.Start(exePath);
            Environment.Exit(0);
        }

        Close(true);
    }

    private void NoButton_Click(object sender, RoutedEventArgs e)
    {
        Close(false);
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

}