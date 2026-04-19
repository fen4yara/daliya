using System;
using System.Globalization;

namespace Lavka_Matie.Data;

/// <summary>
/// Логика «времени последнего изменения» услуги: в БД оно хранится в колонке <c>created_at</c>
/// (при каждом редактировании значение обновляется).
/// </summary>
public static class ServiceLastModified
{
    /// <summary>Возвращает момент последнего изменения услуги для отображения и проверок.</summary>
    public static DateTime? GetLastModifiedAt(Service service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.CreatedAt;
    }

    /// <summary>Строка блока «Дата: …» для карточки услуги или пустая строка.</summary>
    public static string FormatLastModifiedLine(DateTime? stamp)
    {
        return stamp.HasValue
            ? string.Format(CultureInfo.InvariantCulture, "Дата: {0:dd.MM.yyyy HH:mm}\n", stamp.Value)
            : "";
    }
}
