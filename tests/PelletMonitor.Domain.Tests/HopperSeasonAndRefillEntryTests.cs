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

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RegularEntryRejectsInvalidBagWeight(int bagWeightKg)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RefillEntry.Regular(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1),
            1,
            bagWeightKg));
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
        Assert.False(start.IsHopperFull);
        Assert.Equal(0, start.TotalKg);
    }

    [Fact]
    public void SeasonStartDistinguishesFullHopperFromZeroInitialQuantity()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var full = RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate);
        var empty = RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate, 0, false);

        Assert.True(full.IsHopperFull);
        Assert.False(empty.IsHopperFull);
        Assert.Equal(0, full.InitialQuantityKg);
        Assert.Equal(0, empty.InitialQuantityKg);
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

    [Fact]
    public void ClosingSeasonConvertsTheLastRegularEntryWithoutChangingItsRefill()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var firstRefill = RefillEntry.Regular(Guid.NewGuid(), seasonId, startDate.AddDays(2), 1, 15);
        var lastRefill = RefillEntry.Regular(Guid.NewGuid(), seasonId, startDate.AddDays(5), 2, 20);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);
        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate));
        season.AddEntry(firstRefill);
        season.AddEntry(lastRefill);

        var seasonEnd = season.CloseWithLastRegularEntry();

        Assert.Same(lastRefill, seasonEnd);
        Assert.False(season.IsActive);
        Assert.Equal(lastRefill.Date, season.EndDate);
        Assert.Equal(RefillEntryType.SeasonEnd, lastRefill.Type);
        Assert.Equal(2, lastRefill.BagCount);
        Assert.Equal(20, lastRefill.BagWeightKg);
        Assert.Equal(40, lastRefill.TotalKg);
        Assert.Equal(3, season.Entries.Count);
        Assert.Equal(RefillEntryType.Regular, firstRefill.Type);
    }

    [Fact]
    public void ClosingSeasonWithoutRegularEntryIsRejectedWithoutClosingIt()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);
        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate));

        Assert.Throws<InvalidOperationException>(() => season.CloseWithLastRegularEntry());

        Assert.True(season.IsActive);
        Assert.Single(season.Entries);
    }

    [Fact]
    public void SeasonChangesStartAndEndOnlyWithinItsChronology()
    {
        var seasonId = Guid.NewGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var startDate = today.AddDays(-20);
        var regularDate = today.AddDays(-10);
        var endDate = today.AddDays(-5);
        var season = new Season(seasonId, Guid.NewGuid(), "Original", startDate);

        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate));
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), seasonId, regularDate, 1, 15));
        season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), seasonId, endDate, 1, 15));

        var earlierStart = startDate.AddDays(-1);
        season.ChangeStart(earlierStart, 40, false);
        var laterEnd = endDate.AddDays(1);
        season.ChangeEndDate(laterEnd);

        Assert.Equal(earlierStart, season.StartDate);
        Assert.Equal(Season.CreateName(earlierStart), season.Name);
        Assert.Equal(earlierStart, season.Entries.Single(entry => entry.Type == RefillEntryType.SeasonStart).Date);
        Assert.Equal(40, season.Entries.Single(entry => entry.Type == RefillEntryType.SeasonStart).InitialQuantityKg);
        Assert.Equal(laterEnd, season.EndDate);

        Assert.Throws<InvalidOperationException>(() => season.ChangeStart(regularDate, 20, false));
        Assert.Throws<InvalidOperationException>(() => season.ChangeEndDate(regularDate));
    }

    [Fact]
    public void RegularEntryCanBeEditedWithinItsSeasonAndRecalculatesTotal()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-20);
        var regularDate = startDate.AddDays(5);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);
        var regular = RefillEntry.Regular(Guid.NewGuid(), seasonId, regularDate, 2, 15);
        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate));
        season.AddEntry(regular);

        season.ChangeRegularEntry(regular.Id, regularDate.AddDays(1), 3, 20);

        Assert.Equal(regularDate.AddDays(1), regular.Date);
        Assert.Equal(3, regular.BagCount);
        Assert.Equal(20, regular.BagWeightKg);
        Assert.Equal(60, regular.TotalKg);
    }

    [Fact]
    public void RegularEntryEditRejectsDuplicateAndSeasonBoundaryDatesWithoutMutation()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-20);
        var regularDate = startDate.AddDays(5);
        var otherRegularDate = startDate.AddDays(8);
        var endDate = startDate.AddDays(12);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);
        var regular = RefillEntry.Regular(Guid.NewGuid(), seasonId, regularDate, 2, 15);
        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate));
        season.AddEntry(regular);
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), seasonId, otherRegularDate, 1, 15));
        season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), seasonId, endDate, 1, 15));

        Assert.Throws<InvalidOperationException>(() =>
            season.ChangeRegularEntry(regular.Id, otherRegularDate, 3, 20));
        Assert.Throws<InvalidOperationException>(() =>
            season.ChangeRegularEntry(regular.Id, startDate, 3, 20));
        Assert.Throws<InvalidOperationException>(() =>
            season.ChangeRegularEntry(regular.Id, endDate, 3, 20));
        Assert.Throws<OverflowException>(() =>
            season.ChangeRegularEntry(regular.Id, regularDate.AddDays(1), int.MaxValue, 2));

        Assert.Equal(regularDate, regular.Date);
        Assert.Equal(2, regular.BagCount);
        Assert.Equal(15, regular.BagWeightKg);
        Assert.Equal(30, regular.TotalKg);
    }

    [Fact]
    public void RemovingLastRegularEntryKeepsSeasonEnd()
    {
        var seasonId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);
        var regular = RefillEntry.Regular(Guid.NewGuid(), seasonId, startDate.AddDays(3), 1, 15);
        var end = RefillEntry.SeasonEnd(Guid.NewGuid(), seasonId, startDate.AddDays(5), 1, 15);
        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), seasonId, startDate));
        season.AddEntry(regular);
        season.AddEntry(end);

        season.RemoveRegularEntry(regular.Id);

        Assert.False(season.IsActive);
        Assert.Equal(end.Date, season.EndDate);
        Assert.Equal(
            new[] { RefillEntryType.SeasonStart, RefillEntryType.SeasonEnd },
            season.Entries.Select(entry => entry.Type));
    }
}
