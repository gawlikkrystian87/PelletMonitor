using PelletMonitor.Domain;

namespace PelletMonitor.Domain.Tests;

public sealed class SeasonConsumptionTests
{
    [Fact]
    public void CalculateConsumptionAssignsRefillsToTheirPeriodsAndExcludesInitialQuantity()
    {
        var today = Today();
        var startDate = today.AddDays(-10);
        var season = CreateSeason(startDate, initialQuantityKg: 80);
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), season.Id, startDate.AddDays(4), 2, 15));
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), season.Id, startDate.AddDays(7), 3, 15));
        season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), season.Id, today, 1, 15));

        var consumption = season.CalculateConsumption(today);

        Assert.Equal(90m, consumption.TotalConsumptionKg);
        Assert.Equal(9m, consumption.AverageDailyConsumptionKg);
        Assert.Collection(
            consumption.Periods,
            period =>
            {
                Assert.Equal(startDate, period.StartDate);
                Assert.Equal(startDate.AddDays(4), period.EndDate);
                Assert.Equal(30m, period.ConsumptionKg);
                Assert.Equal(4, period.DayCount);
                Assert.Equal(7.5m, period.AverageDailyConsumptionKg);
            },
            period =>
            {
                Assert.Equal(startDate.AddDays(4), period.StartDate);
                Assert.Equal(startDate.AddDays(7), period.EndDate);
                Assert.Equal(45m, period.ConsumptionKg);
                Assert.Equal(3, period.DayCount);
            },
            period =>
            {
                Assert.Equal(startDate.AddDays(7), period.StartDate);
                Assert.Equal(today, period.EndDate);
                Assert.Equal(15m, period.ConsumptionKg);
                Assert.Equal(3, period.DayCount);
            });
    }

    [Fact]
    public void ActiveSeasonUsesAsOfDateAndDoesNotShowAverageBeforeOneElapsedDay()
    {
        var today = Today();
        var startDate = today.AddDays(-14);
        var season = CreateSeason(startDate);
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), season.Id, today.AddDays(-1), 19, 5));
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), season.Id, today, 1, 15));

        var beforeTodayConsumption = season.CalculateConsumption(today.AddDays(-1));
        var consumption = season.CalculateConsumption(today);
        var sameDayConsumption = CreateSeason(today).CalculateConsumption(today);
        var oneDayConsumption = CreateSeason(today.AddDays(-1)).CalculateConsumption(today);

        Assert.Equal(95m, beforeTodayConsumption.TotalConsumptionKg);
        Assert.Equal(95m / 13, beforeTodayConsumption.AverageDailyConsumptionKg);
        Assert.Equal(110m, consumption.TotalConsumptionKg);
        Assert.Equal(110m / 14, consumption.AverageDailyConsumptionKg);
        Assert.Null(sameDayConsumption.AverageDailyConsumptionKg);
        Assert.Equal(0m, sameDayConsumption.TotalConsumptionKg);
        Assert.Equal(0m, oneDayConsumption.AverageDailyConsumptionKg);
    }

    [Fact]
    public void HistoricalEditsAndDeletesRecalculateAllAffectedPeriods()
    {
        var today = Today();
        var startDate = today.AddDays(-12);
        var season = CreateSeason(startDate);
        var first = RefillEntry.Regular(Guid.NewGuid(), season.Id, startDate.AddDays(4), 2, 15);
        var second = RefillEntry.Regular(Guid.NewGuid(), season.Id, startDate.AddDays(8), 3, 15);
        season.AddEntry(first);
        season.AddEntry(second);
        season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), season.Id, today, 1, 15));

        Assert.Equal(90m, season.CalculateConsumption(today).TotalConsumptionKg);

        season.ChangeRegularEntry(first.Id, startDate.AddDays(5), 4, 15);
        var afterEdit = season.CalculateConsumption(today);

        Assert.Equal(120m, afterEdit.TotalConsumptionKg);
        Assert.Equal(startDate.AddDays(5), afterEdit.Periods[0].EndDate);
        Assert.Equal(startDate.AddDays(5), afterEdit.Periods[1].StartDate);
        Assert.Equal(startDate.AddDays(8), afterEdit.Periods[1].EndDate);

        season.RemoveRegularEntry(second.Id);
        var afterDelete = season.CalculateConsumption(today);

        Assert.Equal(75m, afterDelete.TotalConsumptionKg);
        Assert.Equal(2, afterDelete.Periods.Count);
        Assert.Equal(startDate.AddDays(5), afterDelete.Periods[1].StartDate);
        Assert.Equal(today, afterDelete.Periods[1].EndDate);
        Assert.Equal(15m, afterDelete.Periods[1].ConsumptionKg);
    }

    [Fact]
    public void CalculateConsumptionInRangeAllocatesInclusiveDaysAndExcludesFutureDays()
    {
        var today = Today();
        var startDate = today.AddDays(-10);
        var season = CreateSeason(startDate);
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), season.Id, startDate.AddDays(4), 2, 20));
        season.AddEntry(RefillEntry.Regular(Guid.NewGuid(), season.Id, startDate.AddDays(7), 3, 15));
        season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), season.Id, today, 1, 15));

        var partialRange = season.CalculateConsumptionInRange(
            startDate.AddDays(3),
            startDate.AddDays(6),
            today);
        var singleDay = season.CalculateConsumptionInRange(
            startDate.AddDays(4),
            startDate.AddDays(4),
            today);
        var rangeIncludingFuture = season.CalculateConsumptionInRange(
            startDate,
            today.AddDays(3),
            today);
        var futureOnlyRange = season.CalculateConsumptionInRange(
            today.AddDays(1),
            today.AddDays(3),
            today);

        Assert.Equal(50m, partialRange);
        Assert.Equal(10m, singleDay);
        Assert.Equal(100m, rangeIncludingFuture);
        Assert.Equal(0m, futureOnlyRange);
    }

    [Fact]
    public void CalculateConsumptionRequiresASeasonStartEntry()
    {
        var season = new Season(Guid.NewGuid(), Guid.NewGuid(), "Winter", Today().AddDays(-1));

        Assert.Throws<InvalidOperationException>(() => season.CalculateConsumption(Today()));
    }

    private static Season CreateSeason(DateOnly startDate, int initialQuantityKg = 0)
    {
        var seasonId = Guid.NewGuid();
        var season = new Season(seasonId, Guid.NewGuid(), "Winter", startDate);
        season.AddEntry(RefillEntry.SeasonStart(
            Guid.NewGuid(),
            seasonId,
            startDate,
            initialQuantityKg,
            isHopperFull: false));
        return season;
    }

    private static DateOnly Today()
    {
        return DateOnly.FromDateTime(DateTime.UtcNow);
    }
}
