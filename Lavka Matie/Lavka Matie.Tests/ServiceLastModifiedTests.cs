using System;
using Lavka_Matie.Data;
using Xunit;

namespace Lavka_Matie.Tests;

public class ServiceLastModifiedTests
{
    [Fact]
    public void GetLastModifiedAt_returns_CreatedAt_from_service()
    {
        var expected = new DateTime(2025, 3, 10, 14, 30, 0, DateTimeKind.Unspecified);
        var service = new Service
        {
            IdService = 1,
            Name = "Тест",
            Price = 100,
            DurationMinutes = 60,
            CreatedAt = expected
        };

        var actual = ServiceLastModified.GetLastModifiedAt(service);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GetLastModifiedAt_returns_null_when_CreatedAt_null()
    {
        var service = new Service
        {
            IdService = 2,
            Name = "Без даты",
            Price = 0,
            DurationMinutes = 1,
            CreatedAt = null
        };

        Assert.Null(ServiceLastModified.GetLastModifiedAt(service));
    }

    [Fact]
    public void GetLastModifiedAt_throws_when_service_null()
    {
        Assert.Throws<ArgumentNullException>(() => ServiceLastModified.GetLastModifiedAt(null!));
    }

    [Fact]
    public void FormatLastModifiedLine_formats_stamp()
    {
        var stamp = new DateTime(2024, 6, 15, 9, 5, 0, DateTimeKind.Unspecified);
        var line = ServiceLastModified.FormatLastModifiedLine(stamp);
        Assert.Equal("Дата: 15.06.2024 09:05\n", line);
    }

    [Fact]
    public void FormatLastModifiedLine_empty_when_stamp_null()
    {
        Assert.Equal("", ServiceLastModified.FormatLastModifiedLine(null));
    }
}
