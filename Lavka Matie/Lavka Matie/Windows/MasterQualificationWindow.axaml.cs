using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Lavka_Matie.Data;
using Microsoft.EntityFrameworkCore;

namespace Lavka_Matie.Windows;

public partial class MasterQualificationWindow : Window
{
    private List<Master> loaded = new();

    public MasterQualificationWindow()
    {
        InitializeComponent();
        Opened += async (_, _) => await loadAsync();
        mastersList.SelectionChanged += mastersListOnSelectionChanged;
    }

    private async Task loadAsync()
    {
        await using var db = new AppDbContext();
        await reloadMastersAsync(db, preserveSelectionUserId: null);
    }

    private static readonly StringComparer nameComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("ru-RU"), ignoreCase: true);

    /// <param name="preserveSelectionUserId">После сохранения — id мастера, чью строку оставить выбранной.</param>
    private async Task reloadMastersAsync(AppDbContext db, int? preserveSelectionUserId)
    {
        var list = await db.Masters
            .Include(m => m.User)
            .ToListAsync();
        loaded = list.OrderBy(m => m.User?.FullName ?? "", nameComparer).ToList();

        mastersList.ItemsSource = loaded.Select(formatMasterLine).ToList();
        mastersList.Tag = loaded;

        var idx = 0;
        if (preserveSelectionUserId.HasValue)
        {
            var i = loaded.FindIndex(m => m.UserId == preserveSelectionUserId.Value);
            if (i >= 0)
                idx = i;
        }
        if (loaded.Count > 0)
        {
            mastersList.SelectedIndex = idx;
            applyFields(loaded[idx]);
        }
    }

    private static string formatMasterLine(Master m) =>
        (m.User?.FullName ?? "?") + " · уровень " + m.QualificationLevel;

    private void mastersListOnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (mastersList.SelectedIndex < 0 || mastersList.SelectedIndex >= loaded.Count)
            return;
        applyFields(loaded[mastersList.SelectedIndex]);
    }

    private void applyFields(Master m)
    {
        levelBox.Text = m.QualificationLevel.ToString();
        nameBox.Text = m.QualificationName ?? "";
    }

    private async void saveOnClick(object? sender, RoutedEventArgs e)
    {
        if (mastersList.SelectedIndex < 0 || mastersList.SelectedIndex >= loaded.Count)
            return;
        if (!int.TryParse(levelBox.Text, out var level) || level < 0)
            return;

        var master = loaded[mastersList.SelectedIndex];
        var userId = master.UserId;
        await using var db = new AppDbContext();
        var tracked = await db.Masters.FirstOrDefaultAsync(x => x.UserId == master.UserId);
        if (tracked == null)
            return;
        tracked.QualificationLevel = level;
        tracked.QualificationName = string.IsNullOrWhiteSpace(nameBox.Text) ? null : nameBox.Text.Trim();
        await db.SaveChangesAsync();

        await reloadMastersAsync(db, preserveSelectionUserId: userId);
    }

    private void closeOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
