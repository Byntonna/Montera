using System.Linq;
using Montera.Data;

namespace Montera.ViewModels;

public class HomePageViewModel : ViewModelBase
{
    private readonly LiteDbData _db;

    // Свойство для отображения имени пользователя
    private string? _userName;
    public string? UserName
    {
        get => _userName;
        set => SetProperty(ref _userName, value);
    }

    public HomePageViewModel(LiteDbData db)
    {
        _db = db;
        LoadUserName();
    }

    private void LoadUserName()
    {
        // Получаем первого пользователя из базы данных
        var firstUser = _db.GetAllUsers().FirstOrDefault();
        UserName = firstUser?.Name ?? "Null";
    }
}