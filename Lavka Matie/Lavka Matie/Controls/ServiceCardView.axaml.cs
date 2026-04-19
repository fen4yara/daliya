using System;
using System.IO;
using System.Net.Http;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Lavka_Matie.Data;

namespace Lavka_Matie.Controls;

public partial class ServiceCardView : UserControl
{
    private static readonly HttpClient httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    /// <summary>Заглушка, если у услуги нет фото или файл не найден.</summary>
    private const string defaultServicePhotoUrl =
        "https://strufa.ru/bitrix/templates/Shablon/img/empty/index.jpg";

    private int serviceId;

    public ServiceCardView()
    {
        InitializeComponent();
    }

    public event Action<int>? cardClicked;

    public void bindService(Service service, string? photoPathOrUrl)
    {
        serviceId = service.IdService;
        infoTextBlock.Text = buildInfoText(service);

        Bitmap? bmp = tryLoadPrimary(photoPathOrUrl);
        if (bmp == null)
            bmp = tryLoadFromUrl(defaultServicePhotoUrl);
        photoImage.Source = bmp;
    }

    private static Bitmap? tryLoadPrimary(string? photoPathOrUrl)
    {
        if (string.IsNullOrWhiteSpace(photoPathOrUrl))
            return null;
        try
        {
            if (File.Exists(photoPathOrUrl))
                return new Bitmap(photoPathOrUrl);

            if (!Uri.TryCreate(photoPathOrUrl.Trim(), UriKind.Absolute, out var uri))
                return null;

            if (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                return tryLoadFromUrl(uri.AbsoluteUri);

            return new Bitmap(uri.AbsoluteUri);
        }
        catch
        {
            return null;
        }
    }

    private static Bitmap? tryLoadFromUrl(string url)
    {
        try
        {
            var bytes = httpClient.GetByteArrayAsync(url).GetAwaiter().GetResult();
            return new Bitmap(new MemoryStream(bytes));
        }
        catch
        {
            return null;
        }
    }

    private static string buildInfoText(Service service)
    {
        var dir = "";
        if (service.IsCustomization == true)
            dir += "Кастом · ";
        if (service.IsCosplay == true)
            dir += "Косплей · ";
        if (dir.Length > 0)
            dir = dir.TrimEnd(' ', '·', ' ') + "\n";

        var stamp = ServiceLastModified.GetLastModifiedAt(service);
        var dateLine = ServiceLastModified.FormatLastModifiedLine(stamp);

        return $"{dir}{service.Name}\n" +
               $"{dateLine}" +
               $"Цена: {service.Price:N2} ₽ · {service.DurationMinutes} мин\n" +
               $"{service.Description}";
    }

    private void rootBorderOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(rootBorder).Properties.IsLeftButtonPressed)
            cardClicked?.Invoke(serviceId);
    }
}
