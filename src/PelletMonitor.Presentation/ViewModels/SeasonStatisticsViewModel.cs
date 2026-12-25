using PelletMonitor.Domain;

namespace PelletMonitor.Presentation.ViewModels;

public sealed class SeasonStatisticsViewModel
{
    private SeasonStatisticsViewModel(
        string seasonName,
        string totalConsumptionKg,
        string averageDailyConsumptionKg,
        double totalConsumptionPercent)
    {
        SeasonName = seasonName;
        TotalConsumptionKg = totalConsumptionKg;
        AverageDailyConsumptionKg = averageDailyConsumptionKg;
        TotalConsumptionPercent = totalConsumptionPercent;
    }

    public string SeasonName { get; }

    public string TotalConsumptionKg { get; }

    public string AverageDailyConsumptionKg { get; }

    public double TotalConsumptionPercent { get; }

    public static SeasonStatisticsViewModel From(
        Season season,
        DateOnly today,
        decimal maximumSeasonConsumptionKg)
    {
        var consumption = season.CalculateConsumption(today);
        var hasAverage = consumption.AverageDailyConsumptionKg is not null;
        var totalPercent = maximumSeasonConsumptionKg > 0
            ? (double)(consumption.TotalConsumptionKg / maximumSeasonConsumptionKg * 100)
            : 0;

        return new SeasonStatisticsViewModel(
            season.Name,
            NumericTextFormatter.Format(consumption.TotalConsumptionKg),
            hasAverage
                ? NumericTextFormatter.Format(consumption.AverageDailyConsumptionKg!.Value)
                : UiText.Current.InsufficientData,
            totalPercent);
    }
}
