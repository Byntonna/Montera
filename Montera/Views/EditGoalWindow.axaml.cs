using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Media;

namespace Montera.Views;

public partial class EditGoalWindow : Window
{
    public EditGoalWindow()
    {
        InitializeComponent();
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
    }
}
