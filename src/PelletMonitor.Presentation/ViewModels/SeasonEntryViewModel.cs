using System.Globalization;
using PelletMonitor.Domain;

namespace PelletMonitor.Presentation.ViewModels;

public sealed class SeasonEntryViewModel
{
    private SeasonEntryViewModel(
        Guid entryId,
        Guid seasonId,
        string seasonName,
        string type,
        DateOnly date,
        string amount,
        bool isRegular,
        int bagCount,
        int bagWeightKg)
    {
        EntryId = entryId;
        SeasonId = seasonId;
        SeasonName = seasonName;
        Type = type;
        Date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Amount = amount;
        IsRegular = isRegular;
        BagCount = bagCount;
        BagWeightKg = bagWeightKg;
    }

    public Guid EntryId { get; }

    public Guid SeasonId { get; }

    public string SeasonName { get; }

    public string Type { get; }

    public string Date { get; }

    public string Amount { get; }

    public bool IsRegular { get; }

    public int BagCount { get; }

    public int BagWeightKg { get; }

    public static SeasonEntryViewModel From(Season season, RefillEntry entry)
    {
        var type = entry.Type switch
        {
            RefillEntryType.SeasonStart => UiText.Current.SeasonStart,
            RefillEntryType.Regular => UiText.Current.Regular,
            RefillEntryType.SeasonEnd => UiText.Current.SeasonEnd,
            _ => throw new ArgumentOutOfRangeException(nameof(entry), "Unknown refill entry type.")
        };
        var amount = entry.Type == RefillEntryType.SeasonStart
            ? entry.IsHopperFull
                ? UiText.Current.FullHopper
                : $"{NumericTextFormatter.Format(entry.InitialQuantityKg)} {UiText.Current.Kg}"
            : $"{NumericTextFormatter.Format(entry.TotalKg)} {UiText.Current.Kg}";

        return new SeasonEntryViewModel(
            entry.Id,
            season.Id,
            season.Name,
            type,
            entry.Date,
            amount,
            entry.Type == RefillEntryType.Regular,
            entry.BagCount,
            entry.BagWeightKg);
    }
}
