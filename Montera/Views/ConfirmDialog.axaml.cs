using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Montera.Data;
using Montera.ViewModels;

namespace Montera.Views;

public partial class ConfirmDialog : Window
{
    private readonly LiteDbData _db;
    private bool _allowClose;

    public ConfirmDialog(LiteDbData db)
    {
        InitializeComponent();
        _db = db;
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
        
        Closing += Window_Closing;
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
        }
    }
    
    private void YesButton_Click(object sender, RoutedEventArgs e)
    {
        _db.DeleteDatabase();

        RestartApplication.Restart();

        _allowClose = true;
        Close(true);
    }

    private void NoButton_Click(object sender, RoutedEventArgs e)
    {
        _allowClose = true;
        Close(false);
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

}