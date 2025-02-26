using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Media;

namespace Montera.Views;

public partial class BalanceWindow : Window
{
    public BalanceWindow()
    {
        InitializeComponent();
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            this.Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
    }
}