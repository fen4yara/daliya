using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Lavka_Matie.Data;

/// <summary>
/// Если sequence отстаёт от MAX(id), INSERT даёт 23505 — выравниваем через setval.
/// </summary>
public static class PostgresSequenceFix
{
    public static async Task TrySyncServicesIdSequenceAsync(AppDbContext db)
    {
        await trySyncSequenceAsync(db, "services", "id_service", "id_service");
    }

    public static async Task TrySyncServicePhotosIdSequenceAsync(AppDbContext db)
    {
        await trySyncSequenceAsync(db, "service_photos", "id_ser_photo", "id_ser_photo");
    }

    public static async Task TrySyncServiceCollectionIdSequenceAsync(AppDbContext db)
    {
        await trySyncSequenceAsync(db, "service_collection", "id_ser_col", "id_ser_col");
    }

    private static async Task trySyncSequenceAsync(
        AppDbContext db,
        string tableUnquoted,
        string idColumn,
        string maxSelectColumn)
    {
        var sql = $"""
            SELECT setval(
                pg_get_serial_sequence('{tableUnquoted}', '{idColumn}'),
                COALESCE((SELECT MAX({maxSelectColumn}) FROM {tableUnquoted}), 0)
            );
            """;
        try
        {
            await db.Database.ExecuteSqlRawAsync(sql);
        }
        catch
        {
            try
            {
                var sqlPublic = $"""
                    SELECT setval(
                        pg_get_serial_sequence('public.{tableUnquoted}', '{idColumn}'),
                        COALESCE((SELECT MAX({maxSelectColumn}) FROM public.{tableUnquoted}), 0)
                    );
                    """;
                await db.Database.ExecuteSqlRawAsync(sqlPublic);
            }
            catch
            {
                /* нет sequence */
            }
        }
    }
}
