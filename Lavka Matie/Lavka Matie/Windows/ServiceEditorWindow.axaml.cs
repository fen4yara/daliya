using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Lavka_Matie.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lavka_Matie.Windows;

public partial class ServiceEditorWindow : Window
{
    private int? editingServiceId;
    private readonly List<(CheckBox box, int collectionId)> collectionChecks = new();
    private List<MasterListItem> allMasters = new();

    public bool saved { get; private set; }

    public ServiceEditorWindow() : this(null)
    {
    }

    public ServiceEditorWindow(int? initialServiceId)
    {
        editingServiceId = initialServiceId;
        InitializeComponent();
        Title = initialServiceId.HasValue ? "Изменение услуги" : "Новая услуга";
        Opened += async (_, _) => await loadAsync();
    }

    private sealed class MasterListItem
    {
        public int userId { get; init; }
        public string display { get; init; } = "";

        public override string ToString() => display;
    }

    /// <summary>Строка списка привязанных мастеров (для шаблона и отвязки по id).</summary>
    private sealed class MasterLinkRow
    {
        public int idMasSer { get; init; }
        public string label { get; init; } = "";
    }

    private async Task loadAsync()
    {
        await using var db = new AppDbContext();
        var collections = await db.Collections.OrderBy(c => c.Name).ToListAsync();
        foreach (var col in collections)
        {
            var cb = new CheckBox { Content = col.Name, Tag = col.IdCollection };
            collectionsPanel.Children.Add(cb);
            collectionChecks.Add((cb, col.IdCollection));
        }

        allMasters = await db.Masters
            .Include(m => m.User)
            .OrderBy(m => m.User!.FullName)
            .Select(m => new MasterListItem
            {
                userId = m.UserId,
                display = m.User!.FullName + " (id " + m.UserId + ")"
            })
            .ToListAsync();
        masterCombo.ItemsSource = allMasters;

        if (!editingServiceId.HasValue)
            return;

        var service = await db.Services
            .Include(s => s.ServicePhotos)
            .Include(s => s.ServiceCollections)
            .Include(s => s.MasterServices)
            .FirstOrDefaultAsync(s => s.IdService == editingServiceId.Value);
        if (service == null)
            return;

        nameBox.Text = service.Name;
        descriptionBox.Text = service.Description ?? "";
        priceBox.Text = service.Price.ToString(CultureInfo.InvariantCulture);
        durationBox.Text = service.DurationMinutes.ToString(CultureInfo.InvariantCulture);
        customCheck.IsChecked = service.IsCustomization == true;
        cosplayCheck.IsChecked = service.IsCosplay == true;
        photoPathBox.Text = service.ServicePhotos.OrderBy(p => p.IdSerPhoto).FirstOrDefault()?.PhotoUrl ?? "";

        var selectedColIds = service.ServiceCollections
            .Select(sc => sc.CollectionId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToHashSet();
        foreach (var (box, colId) in collectionChecks)
            box.IsChecked = selectedColIds.Contains(colId);

        await refreshMastersListAsync(db, service.IdService);
    }

    private async Task refreshMastersListAsync(AppDbContext db, int forServiceId)
    {
        var links = await db.MasterServices
            .AsNoTracking()
            .Where(ms => ms.ServiceId == forServiceId)
            .Include(ms => ms.Master!)
            .ThenInclude(m => m.User)
            .OrderBy(ms => ms.IdMasSer)
            .ToListAsync();

        var rows = links.Select(ms =>
        {
            var name = ms.Master?.User?.FullName ?? "Мастер " + ms.MasterId;
            return new MasterLinkRow
            {
                idMasSer = ms.IdMasSer,
                label = $"{name}  ·  связь #{ms.IdMasSer}"
            };
        }).ToList();
        mastersList.ItemsSource = new ObservableCollection<MasterLinkRow>(rows);
    }

    private void linkMasterOnClick(object? sender, RoutedEventArgs e)
    {
        if (masterCombo.SelectedItem is not MasterListItem item)
            return;
        _ = linkMasterAsync(item.userId);
    }

    private async Task linkMasterAsync(int masterUserId)
    {
        await using var db = new AppDbContext();
        if (!editingServiceId.HasValue)
            await saveNewInternalAsync(db, closeAfter: false);

        if (!editingServiceId.HasValue)
            return;

        var sid = editingServiceId.Value;
        var exists = await db.MasterServices.AnyAsync(ms =>
            ms.ServiceId == sid && ms.MasterId == masterUserId);
        if (exists)
            return;

        db.MasterServices.Add(new MasterService
        {
            MasterId = masterUserId,
            ServiceId = sid
        });
        await db.SaveChangesAsync();
        await refreshMastersListAsync(db, sid);
    }

    private async void unlinkMasterOnClick(object? sender, RoutedEventArgs e)
    {
        if (mastersList.SelectedItem is not MasterLinkRow row)
        {
            await showErrorAsync("Выберите строку в списке привязанных мастеров.");
            return;
        }

        await using var db = new AppDbContext();
        var tracked = await db.MasterServices.FindAsync(row.idMasSer);
        if (tracked != null)
            db.MasterServices.Remove(tracked);
        await db.SaveChangesAsync();
        if (editingServiceId.HasValue)
            await refreshMastersListAsync(db, editingServiceId.Value);
    }

    private async void saveOnClick(object? sender, RoutedEventArgs e)
    {
        await using var db = new AppDbContext();
        if (editingServiceId.HasValue)
            await saveEditAsync(db);
        else
            await saveNewInternalAsync(db, closeAfter: true);
    }

    private async Task saveNewInternalAsync(AppDbContext db, bool closeAfter)
    {
        if (!tryParseService(out var dto))
        {
            await showErrorAsync("Проверьте поля: название, цена и длительность.");
            return;
        }

        await PostgresSequenceFix.TrySyncServicesIdSequenceAsync(db);

        var entity = new Service
        {
            Name = dto.name,
            Description = dto.description,
            Price = dto.price,
            DurationMinutes = dto.duration,
            IsCustomization = customCheck.IsChecked == true,
            IsCosplay = cosplayCheck.IsChecked == true,
            CreatedAt = PgTimestamp.Now
        };
        db.Services.Add(entity);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (isPostgresUniqueViolation(ex))
        {
            await PostgresSequenceFix.TrySyncServicesIdSequenceAsync(db);
            await db.SaveChangesAsync();
        }

        await syncCollectionsAsync(db, entity.IdService);
        await syncPhotoAsync(db, entity.IdService);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (isPostgresUniqueViolation(ex))
        {
            await PostgresSequenceFix.TrySyncServicesIdSequenceAsync(db);
            await PostgresSequenceFix.TrySyncServicePhotosIdSequenceAsync(db);
            await PostgresSequenceFix.TrySyncServiceCollectionIdSequenceAsync(db);
            await db.SaveChangesAsync();
        }

        editingServiceId = entity.IdService;
        saved = true;
        if (closeAfter)
            Close();
        else
            await refreshMastersListAsync(db, entity.IdService);
    }

    private async Task saveEditAsync(AppDbContext db)
    {
        if (!editingServiceId.HasValue)
            return;
        var entity = await db.Services
            .Include(s => s.ServicePhotos)
            .Include(s => s.ServiceCollections)
            .FirstOrDefaultAsync(s => s.IdService == editingServiceId.Value);
        if (entity == null)
            return;

        if (!tryParseService(out var dto))
        {
            await showErrorAsync("Проверьте поля: название, цена и длительность.");
            return;
        }

        entity.Name = dto.name;
        entity.Description = dto.description;
        entity.Price = dto.price;
        entity.DurationMinutes = dto.duration;
        entity.IsCustomization = customCheck.IsChecked == true;
        entity.IsCosplay = cosplayCheck.IsChecked == true;
        entity.CreatedAt = PgTimestamp.Now;

        db.ServiceCollections.RemoveRange(entity.ServiceCollections);
        await syncCollectionsAsync(db, entity.IdService);
        await syncPhotoAsync(db, entity.IdService);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (isPostgresUniqueViolation(ex))
        {
            await PostgresSequenceFix.TrySyncServicesIdSequenceAsync(db);
            await PostgresSequenceFix.TrySyncServicePhotosIdSequenceAsync(db);
            await PostgresSequenceFix.TrySyncServiceCollectionIdSequenceAsync(db);
            await db.SaveChangesAsync();
        }

        saved = true;
        Close();
    }

    private bool tryParseService(out (string name, string? description, decimal price, int duration) dto)
    {
        dto = default;
        if (!decimal.TryParse(priceBox.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
            return false;
        if (!int.TryParse(durationBox.Text, out var duration) || duration <= 0)
            return false;
        if (string.IsNullOrWhiteSpace(nameBox.Text))
            return false;

        dto = (
            nameBox.Text.Trim(),
            string.IsNullOrWhiteSpace(descriptionBox.Text) ? null : descriptionBox.Text.Trim(),
            price,
            duration);
        return true;
    }

    private async Task syncCollectionsAsync(AppDbContext db, int forServiceId)
    {
        var selectedIds = collectionChecks
            .Where(t => t.box.IsChecked == true)
            .Select(t => t.collectionId)
            .ToList();
        if (selectedIds.Count > 0)
            await PostgresSequenceFix.TrySyncServiceCollectionIdSequenceAsync(db);
        foreach (var cid in selectedIds)
        {
            db.ServiceCollections.Add(new ServiceCollection
            {
                ServiceId = forServiceId,
                CollectionId = cid
            });
        }
    }

    private async Task syncPhotoAsync(AppDbContext db, int forServiceId)
    {
        var path = photoPathBox.Text?.Trim();
        var existing = await db.ServicePhotos.Where(p => p.ServiceId == forServiceId).ToListAsync();
        db.ServicePhotos.RemoveRange(existing);
        if (!string.IsNullOrWhiteSpace(path))
        {
            await PostgresSequenceFix.TrySyncServicePhotosIdSequenceAsync(db);
            db.ServicePhotos.Add(new ServicePhoto
            {
                ServiceId = forServiceId,
                PhotoUrl = path
            });
        }
    }

    private async Task showErrorAsync(string message)
    {
        var w = new Window
        {
            Title = "Ошибка",
            Width = 380,
            Height = 160,
            Content = new TextBlock
            {
                Text = message,
                Margin = new Avalonia.Thickness(16),
                TextWrapping = TextWrapping.Wrap
            },
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        await w.ShowDialog(this);
    }

    private void cancelOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private static bool isPostgresUniqueViolation(DbUpdateException ex)
    {
        for (Exception? e = ex; e != null; e = e.InnerException)
        {
            if (e is PostgresException pg && pg.SqlState == "23505")
                return true;
        }
        return false;
    }
}
