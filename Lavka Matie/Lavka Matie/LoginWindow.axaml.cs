using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Lavka_Matie.Auth;
using Lavka_Matie.Data;
using Lavka_Matie.Windows;
using Microsoft.EntityFrameworkCore;

namespace Lavka_Matie;

public partial class LoginWindow : Window
{
    private bool allowClose;

    public LoginWindow()
    {
        InitializeComponent();
        Closing += loginWindowOnClosing;
    }

    private void showError(string message)
    {
        errorText.Text = message;
        errorText.IsVisible = true;
    }

    private async void loginOnClick(object? sender, RoutedEventArgs e)
    {
        await tryLoginAsync();
    }

    private async Task tryLoginAsync()
    {
        errorText.IsVisible = false;
        var login = loginBox.Text?.Trim();
        var password = passwordBox.Text ?? "";
        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
        {
            showError("Введите логин и пароль.");
            return;
        }

        try
        {
            await using var db = new AppDbContext();
            var user = await db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Login == login);
            if (user == null || user.Password != password)
            {
                showError("Неверный логин или пароль.");
                return;
            }

            Session.currentUser = user;

            var main = new MainWindow();
            if (Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            {
                showError("Не удалось открыть главное окно.");
                return;
            }

            desktop.MainWindow = main;
            main.Show();
            await Task.Yield();
            allowClose = true;
            Close();
        }
        catch (Exception ex)
        {
            showError("Ошибка входа: " + ex.Message);
        }
    }

    private async void registerOnClick(object? sender, RoutedEventArgs e)
    {
        var info = new Window
        {
            Title = "Регистрация",
            Width = 360,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new TextBlock
            {
                Text = "Регистрация будет доступна в следующей версии приложения.",
                Margin = new Avalonia.Thickness(20),
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            }
        };
        await info.ShowDialog(this);
    }

    private void minimizeOnClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private async void closeOnClick(object? sender, RoutedEventArgs e)
    {
        await tryShutdownAsync();
    }

    private async Task tryShutdownAsync()
    {
        var dialog = new ConfirmWindow();
        dialog.setMessage("Закрыть приложение?");
        await dialog.ShowDialog(this);
        if (!dialog.result)
            return;
        allowClose = true;
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    private async void loginWindowOnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (allowClose)
            return;
        e.Cancel = true;
        var dialog = new ConfirmWindow();
        dialog.setMessage("Закрыть приложение?");
        await dialog.ShowDialog(this);
        if (!dialog.result)
            return;
        allowClose = true;
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    private void titleBarOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private async void fieldOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await tryLoginAsync();
    }
}
