using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Lavka_Matie.Auth;
using Lavka_Matie.Controls;
using Lavka_Matie.Data;
using Lavka_Matie.Windows;
using Microsoft.EntityFrameworkCore;

namespace Lavka_Matie;

public partial class MainWindow : Window
{
    private bool allowClose;
    private bool isCosplayTab;
    private bool suppressCollectionEvent;
    private int currentPage = 1;
    private const int pageSize = 3;
    private int? selectedCollectionId;
    private bool sortNameDescending;
    private bool suppressSortEvent;

    public MainWindow()
    {
        InitializeComponent();
        loadLogo();
        var u = Session.currentUser;
        if (userGreeting != null)
        {
            userGreeting.Text = u != null
                ? $"{u.FullName ?? ""}\n({u.Role?.Name ?? "роль"})"
                : "";
        }
        Closing += mainWindowOnClosing;
        Loaded += async (_, _) => await startupAsync();
    }

    private void loadLogo()
    {
        if (logoImage == null)
            return;
        var paths = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Assats", "Logo.png"),
            Path.Combine(AppContext.BaseDirectory, "Ресурсы", "Logo.png"),
            @"F:\moe\квалик типо демо\2 квалик\Assats\Logo.png"
        };
        foreach (var path in paths)
        {
            if (!File.Exists(path))
                continue;
            try
            {
                logoImage.Source = new Bitmap(path);
                return;
            }
            catch
            {
            }
        }
    }

    private async Task startupAsync()
    {
        suppressSortEvent = true;
        updateTabStyles();
        await loadCollectionsAsync();
        if (sortCombo != null)
        {
            sortCombo.SelectedIndex = 0;
            sortNameDescending = false;
        }
        suppressSortEvent = false;
        await reloadServicesAsync();
    }

    private sealed class CollectionComboItem
    {
        public string display { get; init; } = "";
        public int? collectionId { get; init; }

        public override string ToString() => display;
    }

    private async Task loadCollectionsAsync()
    {
        try
        {
            if (collectionCombo == null)
                return;
            await using var db = new AppDbContext();
            var cols = await db.Collections.OrderBy(c => c.Name).ToListAsync();
            var options = new List<CollectionComboItem>
            {
                new() { display = "Все", collectionId = null }
            };
            foreach (var c in cols)
            {
                options.Add(new CollectionComboItem
                {
                    display = c.Name,
                    collectionId = c.IdCollection
                });
            }
            suppressCollectionEvent = true;
            collectionCombo.ItemsSource = options;
            collectionCombo.SelectedIndex = 0;
            selectedCollectionId = null;
            suppressCollectionEvent = false;
        }
        catch (Exception ex)
        {
            await showErrorDialogAsync("Не удалось загрузить коллекции: " + ex.Message);
        }
    }

    private async Task reloadServicesAsync()
    {
        if (servicesStack == null || pageInfoText == null || searchBox == null)
            return;
        servicesStack.Children.Clear();
        try
        {
            syncFiltersFromUi();
            await using var db = new AppDbContext();
            var query = db.Services
                .Include(s => s.ServicePhotos)
                .Include(s => s.ServiceCollections).ThenInclude(sc => sc.Collection)
                .Include(s => s.MasterServices).ThenInclude(ms => ms.Master!).ThenInclude(m => m!.User)
                .AsQueryable();

            if (isCosplayTab)
                query = query.Where(s => s.IsCosplay == true);
            else
                query = query.Where(s => s.IsCustomization == true);

            if (selectedCollectionId.HasValue)
            {
                var cid = selectedCollectionId.Value;
                query = query.Where(s =>
                    db.ServiceCollections.Any(sc =>
                        sc.ServiceId == s.IdService && sc.CollectionId == cid));
            }

            var term = searchBox.Text?.Trim();
            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(s =>
                    s.Name.Contains(term) ||
                    (s.Description != null && s.Description.Contains(term)));
            }

            var rawList = await query.ToListAsync();
            var ru = StringComparer.Create(CultureInfo.GetCultureInfo("ru-RU"), ignoreCase: true);
            var ordered = sortNameDescending
                ? rawList.OrderByDescending(s => s.Name, ru).ToList()
                : rawList.OrderBy(s => s.Name, ru).ToList();
            var total = ordered.Count;
            var maxPage = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            if (currentPage > maxPage)
                currentPage = maxPage;
            if (currentPage < 1)
                currentPage = 1;

            var from = total == 0 ? 0 : (currentPage - 1) * pageSize + 1;
            var to = Math.Min(currentPage * pageSize, total);
            pageInfoText.Text = total == 0 ? "0 из 0" : $"{from}-{to} из {total}";

            var pageItems = ordered
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            foreach (var s in pageItems)
            {
                var card = new ServiceCardView();
                var photoUrl = s.ServicePhotos.OrderBy(p => p.IdSerPhoto).FirstOrDefault()?.PhotoUrl;
                card.bindService(s, resolvePhotoPath(photoUrl));
                card.cardClicked += async id => await openEditorAsync(id);
                servicesStack.Children.Add(card);
            }
        }
        catch (Exception ex)
        {
            await showErrorDialogAsync("Ошибка загрузки услуг: " + ex.Message);
        }
    }

    private static string? resolvePhotoPath(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;
        if (File.Exists(url))
            return url;
        var combined = Path.Combine(AppContext.BaseDirectory, url);
        if (File.Exists(combined))
            return combined;
        return url;
    }

    private async Task openEditorAsync(int serviceId)
    {
        var editor = new ServiceEditorWindow(serviceId);
        await editor.ShowDialog(this);
        if (editor.saved)
            await reloadServicesAsync();
    }

    private void updateTabStyles()
    {
        if (customTabButton == null || cosplayTabButton == null)
            return;
        var active = new SolidColorBrush(Color.Parse("#B3D9FF"));
        var inactive = Brushes.White;
        customTabButton.Background = isCosplayTab ? inactive : active;
        cosplayTabButton.Background = isCosplayTab ? active : inactive;
    }

    private void customTabOnClick(object? sender, RoutedEventArgs e)
    {
        if (!isCosplayTab)
            return;
        isCosplayTab = false;
        currentPage = 1;
        updateTabStyles();
        _ = reloadServicesAsync();
    }

    private void cosplayTabOnClick(object? sender, RoutedEventArgs e)
    {
        if (isCosplayTab)
            return;
        isCosplayTab = true;
        currentPage = 1;
        updateTabStyles();
        _ = reloadServicesAsync();
    }

    private async void addServiceOnClick(object? sender, RoutedEventArgs e)
    {
        var editor = new ServiceEditorWindow(null);
        await editor.ShowDialog(this);
        if (editor.saved)
            await reloadServicesAsync();
    }

    private async void qualificationOnClick(object? sender, RoutedEventArgs e)
    {
        var w = new MasterQualificationWindow();
        await w.ShowDialog(this);
    }

    private void refreshOnClick(object? sender, RoutedEventArgs e)
    {
        currentPage = 1;
        _ = reloadServicesAsync();
    }

    private async void exitOnClick(object? sender, RoutedEventArgs e)
    {
        await tryCloseApplicationAsync();
    }

    private void minimizeOnClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private async void closeOnClick(object? sender, RoutedEventArgs e)
    {
        await tryCloseApplicationAsync();
    }

    private async Task tryCloseApplicationAsync()
    {
        var dialog = new ConfirmWindow();
        dialog.setMessage("Закрыть приложение?");
        await dialog.ShowDialog(this);
        if (!dialog.result)
            return;
        allowClose = true;
        Session.currentUser = null;
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    private async void mainWindowOnClosing(object? sender, WindowClosingEventArgs e)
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
        Session.currentUser = null;
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    private static async Task showErrorDialogAsync(string message)
    {
        var w = new Window
        {
            Title = "Ошибка",
            Width = 420,
            Height = 180,
            Content = new TextBlock
            {
                Text = message,
                Margin = new Avalonia.Thickness(16),
                TextWrapping = TextWrapping.Wrap
            },
            WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        var owner = GetMainWindowStatic();
        if (owner != null)
            await w.ShowDialog(owner);
        else
            w.Show();
    }

    private static Window? GetMainWindowStatic()
    {
        return Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d
            ? d.MainWindow
            : null;
    }

    private void titleBarOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void filtersOnChanged(object? sender, RoutedEventArgs e)
    {
        currentPage = 1;
        _ = reloadServicesAsync();
    }

    private void searchOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            currentPage = 1;
            _ = reloadServicesAsync();
        }
    }

    private void syncFiltersFromUi()
    {
        selectedCollectionId = readSelectedCollectionId();
        sortNameDescending = sortCombo?.SelectedIndex == 1;
    }

    private int? readSelectedCollectionId()
    {
        if (collectionCombo == null)
            return null;
        if (collectionCombo.SelectedItem is CollectionComboItem byItem)
            return byItem.collectionId;
        var idx = collectionCombo.SelectedIndex;
        if (idx < 0)
            return null;
        if (collectionCombo.ItemsSource is IList rawList && idx < rawList.Count)
        {
            if (rawList[idx] is CollectionComboItem row)
                return row.collectionId;
        }
        return null;
    }

    private void collectionOnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (suppressCollectionEvent)
            return;
        selectedCollectionId = readSelectedCollectionId();
        currentPage = 1;
        _ = reloadServicesAsync();
    }

    private void sortOnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (suppressSortEvent)
            return;
        sortNameDescending = sortCombo?.SelectedIndex == 1;
        currentPage = 1;
        _ = reloadServicesAsync();
    }

    private void prevPageOnClick(object? sender, RoutedEventArgs e)
    {
        if (currentPage > 1)
            currentPage--;
        _ = reloadServicesAsync();
    }

    private void nextPageOnClick(object? sender, RoutedEventArgs e)
    {
        currentPage++;
        _ = reloadServicesAsync();
    }
}
