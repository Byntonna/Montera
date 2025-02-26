using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Montera.ViewModels;

namespace Montera.Views;

public partial class AddGoalWindow : Window
{
    public AddGoalWindow()
    {
        InitializeComponent();

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            this.Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
    }


    private void OnKeyDownOnlyNumbers(object? sender, KeyEventArgs e)
    {
        bool isDigit = (e.Key >= Key.D0 && e.Key <= Key.D9)
                       || (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9);

        bool isCommaOrDot = e.Key == Key.OemComma;
    
        bool isControl = e.Key == Key.Back
                         || e.Key == Key.Delete
                         || e.Key == Key.Return
                         || e.Key == Key.Left
                         || e.Key == Key.Right
                         || e.Key == Key.Home
                         || e.Key == Key.End;

        if (!(isDigit || isCommaOrDot || isControl))
        {
            e.Handled = true;
        }
    }


    private void SaveOnClick(object? sender, RoutedEventArgs e)
    {
        var addGoalWindowViewModel = (AddGoalWindowViewModel)this.DataContext!;
        var goalName = GoalName.Text;
        var goalAmount = GoalAmount.Text;
        
        Debug.WriteLine($"goalName: {goalName} and goalAmount: {goalAmount}");
        addGoalWindowViewModel.SaveOnClick(goalName, goalAmount);
    }
}