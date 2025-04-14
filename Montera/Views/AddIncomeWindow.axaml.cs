using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Montera.ViewModels;

namespace Montera.Views;

public partial class AddIncomeWindow : Window
{
    public AddIncomeWindow()
    {
        InitializeComponent();
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
    }
    
    private void SaveOnClick(object? sender, RoutedEventArgs e)
    {
        var addExpenseWindowViewModel = (AddIncomeWindowViewModel)DataContext!;
        addExpenseWindowViewModel.SaveOnClick();
    }

    private void DeleteOnClick(object? sender, RoutedEventArgs e)
    {
        var addExpenseWindowViewModel = (AddIncomeWindowViewModel)DataContext!;
        addExpenseWindowViewModel.DeleteOnClick();
    }
}