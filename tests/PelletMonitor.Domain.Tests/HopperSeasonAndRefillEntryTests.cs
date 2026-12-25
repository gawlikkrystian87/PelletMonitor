using PelletMonitor.Domain;

namespace PelletMonitor.Domain.Tests;

public sealed class HopperSeasonAndRefillEntryTests
{
    [Fact]
    public void HopperRejectsInvalidCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Hopper(Guid.NewGuid(), 0));
    }

    [Fact]
    public void RegularEntryCalculatesTotalKg()
    {
        var entry = RefillEntry.Regular(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1),
            3,
            15);

        Assert.Equal(45, entry.TotalKg);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RegularEntryRejectsInvalidBagCount(int bagCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RefillEntry.Regular(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1),
            bagCount,
            15));
    }

    [Fact]
    public void RefillEntryRejectsFutureDate()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RefillEntry.Regular(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            1,
            15));
    }

    [Fact]
    public void SeasonStartIsTheOnlyStartAndCanBeFull()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);
        var start = RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate);

        season.AddEntry(start);

        Assert.Single(season.Entries);
        Assert.Equal(0, start.InitialQuantityKg);
        Assert.True(season.IsActive);
        Assert.Throws<InvalidOperationException>(() =>
            season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate.AddDays(1))));
    }

    [Fact]
    public void SeasonStartPreservesOptionalInitialQuantity()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var start = RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate, 80);

        Assert.Equal(80, start.InitialQuantityKg);
        Assert.Equal(0, start.TotalKg);
    }

    [Fact]
    public void SeasonRequiresMatchingSeasonIdForEntries()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);
        var start = RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate);

        season.AddEntry(start);
        Assert.Single(season.Entries);
        Assert.Equal(startDate, season.StartDate);
    }

    [Fact]
    public void SeasonRejectsDuplicateEntryDates()
    {
        var seasonId = Guid.NewGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var startDate = today.AddDays(-10);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);

        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate));
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), seasonId, startDate.AddDays(5), 1, 15));

        Assert.Throws<InvalidOperationException>(() =>
            season.AddEntry(RefillEntry.Regular(
                Guid.NewGuid(),
                seasonId,
                startDate.AddDays(5),
                2,
                15)));
    }

    [Fact]
    public void SeasonClosesWithExactlyOneEndEntry()
    {
        var seasonId = Guid.NewGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var startDate = today.AddDays(-10);
        var endDate = today.AddDays(-1);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);

        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate));
        season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), seasonId, endDate, 2, 15));

        Assert.False(season.IsActive);
        Assert.Equal(endDate, season.EndDate);
        Assert.Throws<InvalidOperationException>(() =>
            season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), seasonId, today, 1, 15)));
    }
}
