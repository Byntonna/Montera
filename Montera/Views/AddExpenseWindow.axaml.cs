using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Media;

namespace Montera.Views;

public partial class AddExpenseWindow : Window
{
    
    public AddExpenseWindow()
    {
        InitializeComponent();
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
    }
}