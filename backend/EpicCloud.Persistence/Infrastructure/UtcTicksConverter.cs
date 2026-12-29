using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EpicCloud.Persistence.Infrastructure;

/// <summary>Stores instants as UTC ticks so SQLite ordering and comparison work.</summary>
public sealed class UtcTicksConverter : ValueConverter<DateTimeOffset, long>
{
    public UtcTicksConverter()
        : base(value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero))
    {
    }
}
