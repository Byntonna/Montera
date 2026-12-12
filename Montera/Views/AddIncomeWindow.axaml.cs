using Avalonia.Controls;
using Avalonia.Interactivity;
using Montera.ViewModels;

namespace Montera.Views;

public partial class AddIncomeWindow : Window
{
    public AddIncomeWindow()
    {
        InitializeComponent();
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