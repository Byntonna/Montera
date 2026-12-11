using Avalonia.Controls;
using Montera.Data;

namespace Montera.Views;

public partial class MainWindow : Window
{
    private readonly LiteDbData _db;
    public MainWindow()
    {
        InitializeComponent();

        _db = new LiteDbData();

        Opened += (_, _) => ShowFirstUserDialog();
    }

    public void ShowFirstUserDialog()
    {
        if (_db.IsUsersEmpty())
            _ = new EnterNameWindow(_db).ShowDialog(this);
    }
}
