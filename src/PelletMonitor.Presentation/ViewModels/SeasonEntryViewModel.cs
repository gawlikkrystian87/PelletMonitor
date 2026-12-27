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
        RefillEntryType entryType,
        DateOnly date,
        string amount,
        int bagCount,
        int bagWeightKg,
        int totalKg)
    {
        EntryId = entryId;
        SeasonId = seasonId;
        SeasonName = seasonName;
        Type = type;
        EntryType = entryType;
        EntryDate = date;
        Date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Amount = amount;
        BagCount = bagCount;
        BagWeightKg = bagWeightKg;
        TotalKg = totalKg;
    }

    public Guid EntryId { get; }

    public Guid SeasonId { get; }

    public string SeasonName { get; }

    public string Type { get; }

    public RefillEntryType EntryType { get; }

    public DateOnly EntryDate { get; }

    public string Date { get; }

    public string Amount { get; }

    public bool IsRegular => EntryType == RefillEntryType.Regular;

    public bool IsSeasonStart => EntryType == RefillEntryType.SeasonStart;

    public bool IsSeasonEnd => EntryType == RefillEntryType.SeasonEnd;

    public int BagCount { get; }

    public int BagWeightKg { get; }

    public int TotalKg { get; }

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
            entry.Type,
            entry.Date,
            amount,
            entry.BagCount,
            entry.BagWeightKg,
            entry.TotalKg);
    }
}
