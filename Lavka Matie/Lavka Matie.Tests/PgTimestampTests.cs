using System;
using Lavka_Matie.Data;
using Xunit;

namespace Lavka_Matie.Tests;

public class PgTimestampTests
{
    [Fact]
    public void ToUnspecifiedFromUtc_produces_Unspecified_kind()
    {
        var utc = new DateTime(2024, 12, 1, 15, 45, 30, DateTimeKind.Utc);

        var result = PgTimestamp.ToUnspecifiedFromUtc(utc);

        Assert.Equal(DateTimeKind.Unspecified, result.Kind);
    }

    [Fact]
    public void ToUnspecifiedFromUtc_preserves_utc_instant_ticks()
    {
        var utc = new DateTime(2024, 7, 20, 8, 0, 0, DateTimeKind.Utc);

        var result = PgTimestamp.ToUnspecifiedFromUtc(utc);

        Assert.Equal(utc.Ticks, result.Ticks);
    }

    [Fact]
    public void ToUnspecifiedFromUtc_converts_local_to_utc_then_unspecified()
    {
        var local = new DateTime(2024, 1, 2, 12, 0, 0, DateTimeKind.Local);

        var result = PgTimestamp.ToUnspecifiedFromUtc(local);

        Assert.Equal(DateTimeKind.Unspecified, result.Kind);
        var expectedTicks = local.ToUniversalTime().Ticks;
        Assert.Equal(expectedTicks, result.Ticks);
    }
}
