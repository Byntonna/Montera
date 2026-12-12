using Avalonia.Controls;
using Avalonia.Interactivity;
using LiteDB;
using Montera.ViewModels;

namespace Montera.Views;

public partial class AddExpenseWindow : Window
{
    
    public AddExpenseWindow()
    {
        InitializeComponent();
    }

    private void SaveOnClick(object? sender, RoutedEventArgs e)
    {
        var addExpenseWindowViewModel = (AddExpenseWindowViewModel)DataContext!;
        addExpenseWindowViewModel.SaveOnClick();
    }

    private void DeleteOnClick(object? sender, RoutedEventArgs e)
    {
        var addExpenseWindowViewModel = (AddExpenseWindowViewModel)DataContext!;
        addExpenseWindowViewModel.DeleteOnClick();
    }
}