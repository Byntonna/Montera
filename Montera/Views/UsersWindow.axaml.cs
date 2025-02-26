using Avalonia.Controls;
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
    }
}