using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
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

        _db.DeleteUser(SelectedUser.Id);
        ReloadUsers();
    }

    [RelayCommand]
    private void SelectUser()
    {
        if (SelectedUser is null) return;

        // Можно записать в файл (JSON) или статический класс, см. ниже
        var settings = AppSettingsManager.LoadSettings();
        settings.SelectedUserId = SelectedUser.Id.ToString();
        AppSettingsManager.SaveSettings(settings);

        // Или сохранить в статический класс
        // AppSettings.SelectedUserId = SelectedUser.Id;

        RestartApplication();
    }

    private void RestartApplication()
    {
        var exePath = Process.GetCurrentProcess().MainModule?.FileName;
        if (exePath != null)
        {
            Process.Start(exePath);
            Environment.Exit(0);
        }
    }
}

// Ниже — простая реализация классов, чтобы сохранить current user в json:

public class AppSettingsModel
{
    public string? SelectedUserId { get; set; }
}

public static class AppSettingsManager
{
    private const string SettingsFile = "appsettings.json";

    public static void SaveSettings(AppSettingsModel settings)
    {
        var json = STJ.JsonSerializer.Serialize(settings); // System.Text.Json
        File.WriteAllText(SettingsFile, json);
    }

    public static AppSettingsModel LoadSettings()
    {
        if (!File.Exists(SettingsFile))
            return new AppSettingsModel();
        
        var json = File.ReadAllText(SettingsFile);
        return STJ.JsonSerializer.Deserialize<AppSettingsModel>(json)
               ?? new AppSettingsModel();
    }

    public static void DeleteSettings()
    {
        if (File.Exists(SettingsFile))
            File.Delete(SettingsFile);
    }
}
