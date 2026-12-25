namespace PelletMonitor.Domain;

public sealed record ConsumptionPeriod
{
    internal ConsumptionPeriod(DateOnly startDate, DateOnly endDate, decimal consumptionKg)
    {
        if (endDate <= startDate)
        {
            throw new ArgumentException("A consumption period must span at least one day.", nameof(endDate));
        }

        if (consumptionKg < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(consumptionKg), "Consumption cannot be negative.");
        }

        StartDate = startDate;
        EndDate = endDate;
        ConsumptionKg = consumptionKg;
    }

    public DateOnly StartDate { get; }

    public DateOnly EndDate { get; }

    public decimal ConsumptionKg { get; }

    public int DayCount => EndDate.DayNumber - StartDate.DayNumber;

    public decimal AverageDailyConsumptionKg => ConsumptionKg / DayCount;

    public decimal CalculateConsumptionInRange(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("The range end must not precede its start.", nameof(endDate));
        }

        var firstConsumptionDay = StartDate.DayNumber + 1;
        var overlapStart = Math.Max(firstConsumptionDay, startDate.DayNumber);
        var overlapEnd = Math.Min(EndDate.DayNumber, endDate.DayNumber);
        var overlapDays = overlapEnd - overlapStart + 1;
        return overlapDays > 0
            ? ConsumptionKg * overlapDays / DayCount
            : 0;
    }
}

public sealed class SeasonConsumption
{
    internal SeasonConsumption(
        IEnumerable<ConsumptionPeriod> periods,
        decimal totalConsumptionKg,
        decimal? averageDailyConsumptionKg)
    {
        Periods = Array.AsReadOnly(periods.ToArray());
        TotalConsumptionKg = totalConsumptionKg;
        AverageDailyConsumptionKg = averageDailyConsumptionKg;
    }

    public IReadOnlyList<ConsumptionPeriod> Periods { get; }

    public decimal TotalConsumptionKg { get; }

    public decimal? AverageDailyConsumptionKg { get; }
}
