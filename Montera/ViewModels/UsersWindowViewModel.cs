using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;
using CommunityToolkit.Mvvm.Input;
using Montera.Data;
using Montera.Models;
using STJ = System.Text.Json;

namespace Montera.ViewModels;

public partial class UsersWindowViewModel : ViewModelBase
{
    private readonly LiteDbData _db;

    public ObservableCollection<DataModel.User> Users { get; } = new();

    private DataModel.User? _selectedUser;
    public DataModel.User? SelectedUser
    {
        get => _selectedUser;
        set => SetProperty(ref _selectedUser, value);
    }

    private string _newUserName = string.Empty;
    public string NewUserName
    {
        get => _newUserName;
        set => SetProperty(ref _newUserName, value);
    }

    private string _newUserBalance = string.Empty;
    public string NewUserBalance
    {
        get => _newUserBalance;
        set => SetProperty(ref _newUserBalance, value);
    }

    public UsersWindowViewModel(LiteDbData db)
    {
        _db = db;
        ReloadUsers();
    }

    private void ReloadUsers()
    {
        Users.Clear();
        var all = _db.GetAllUsers();
        foreach (var user in all)
        {
            Users.Add(user);
        }
    }

    [RelayCommand]
    private void AddUser()
    {
        if (string.IsNullOrWhiteSpace(NewUserName) ||
            string.IsNullOrWhiteSpace(NewUserBalance))
            return;

        if (!decimal.TryParse(NewUserBalance, out var balance))
            return;

        _db.InsertUser(new DataModel.User
        {
            Name = NewUserName,
            Balance = balance
        });
        ReloadUsers();

        NewUserName = string.Empty;
        NewUserBalance = string.Empty;
    }

    [RelayCommand]
    private void DeleteUser()
    {
        if (SelectedUser is null) return;

        var userId = SelectedUser.Id;
        var isActiveUser = AppSettingsManager.ResolveCurrentUser(_db)?.Id == userId;
        _db.DeleteUser(userId);
        if (isActiveUser)
        {
            AppSettingsManager.SaveSettings(new AppSettingsModel
            {
                SelectedUserId = AppSettingsManager.ResolveCurrentUser(_db)?.Id.ToString()
            });
        }
        ReloadUsers();
    }

    [RelayCommand]
    private void SelectUser()
    {
        if (SelectedUser is null) return;
        
        var settings = AppSettingsManager.LoadSettings();
        settings.SelectedUserId = SelectedUser.Id.ToString();
        AppSettingsManager.SaveSettings(settings);

        RestartApplication.Restart();
    }
}

public class AppSettingsModel
{
    public string? SelectedUserId { get; set; }
}

public static class AppSettingsManager
{
    private const string SettingsFile = "appsettings.json";

    public static void SaveSettings(AppSettingsModel settings)
    {
        var temporaryFile = $"{SettingsFile}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryFile, STJ.JsonSerializer.Serialize(settings));
            File.Move(temporaryFile, SettingsFile, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryFile);
        }
    }

    public static AppSettingsModel LoadSettings()
    {
        try
        {
            return STJ.JsonSerializer.Deserialize<AppSettingsModel>(File.ReadAllText(SettingsFile))
                   ?? new AppSettingsModel();
        }
        catch (FileNotFoundException)
        {
            return new AppSettingsModel();
        }
        catch (STJ.JsonException)
        {
            return new AppSettingsModel();
        }
    }

    public static DataModel.User? ResolveCurrentUser(LiteDbData db)
    {
        var selectedUserId = LoadSettings().SelectedUserId;
        var users = db.GetAllUsers();
        return users.FirstOrDefault(user =>
                   string.Equals(user.Id.ToString(), selectedUserId, StringComparison.OrdinalIgnoreCase))
               ?? users.FirstOrDefault();
    }

    public static void DeleteSettings()
    {
        if (File.Exists(SettingsFile))
            File.Delete(SettingsFile);
    }
}
