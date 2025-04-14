using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Media;
using Montera.Data;
using Montera.ViewModels;

namespace Montera.Views;

public partial class UsersWindow : Window
{
    private LiteDbData _db;

    public UsersWindow(LiteDbData db)
    {
        InitializeComponent();
        _db = db;
        DataContext = new UsersWindowViewModel(_db);
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
    }
}