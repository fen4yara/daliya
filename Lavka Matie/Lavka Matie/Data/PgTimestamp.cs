using System;

namespace Lavka_Matie.Data;

/// <summary>
/// Для колонок PostgreSQL <c>timestamp without time zone</c> Npgsql требует
/// <see cref="DateTimeKind.Unspecified"/>, иначе при записи <see cref="DateTimeKind.Utc"/> возникает ошибка.
/// </summary>
public static class PgTimestamp
{
    public static DateTime Now => ToUnspecifiedFromUtc(DateTime.UtcNow);

    /// <summary>Переводит момент времени в UTC в <see cref="DateTimeKind.Unspecified"/> (для Npgsql / unit-тестов).</summary>
    public static DateTime ToUnspecifiedFromUtc(DateTime utcMoment)
    {
        var utc = utcMoment.Kind == DateTimeKind.Utc
            ? utcMoment
            : utcMoment.ToUniversalTime();
        return new DateTime(utc.Ticks, DateTimeKind.Unspecified);
    }
}
