using System.Globalization;
using PelletMonitor.Domain;

namespace PelletMonitor.Presentation.ViewModels;

public sealed class SeasonEntryViewModel
{
    private SeasonEntryViewModel(
        Guid entryId,
        string type,
        DateOnly date,
        string amount,
        bool isRegular,
        int bagCount,
        int bagWeightKg)
    {
        EntryId = entryId;
        Type = type;
        Date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Amount = amount;
        IsRegular = isRegular;
        BagCount = bagCount;
        BagWeightKg = bagWeightKg;
    }

    public Guid EntryId { get; }

    public string Type { get; }

    public string Date { get; }

    public string Amount { get; }

    public bool IsRegular { get; }

    public int BagCount { get; }

    public int BagWeightKg { get; }

    public static SeasonEntryViewModel From(RefillEntry entry)
    {
        var type = entry.Type switch
        {
            RefillEntryType.SeasonStart => UiText.SeasonStart,
            RefillEntryType.Regular => UiText.Regular,
            RefillEntryType.SeasonEnd => UiText.SeasonEnd,
            _ => throw new ArgumentOutOfRangeException(nameof(entry), "Unknown refill entry type.")
        };
        var amount = entry.Type == RefillEntryType.SeasonStart
            ? entry.IsHopperFull
                ? UiText.FullHopper
                : $"{entry.InitialQuantityKg.ToString(CultureInfo.CurrentCulture)} {UiText.Kg}"
            : $"{entry.TotalKg.ToString(CultureInfo.CurrentCulture)} {UiText.Kg}";

        return new SeasonEntryViewModel(
            entry.Id,
            type,
            entry.Date,
            amount,
            entry.Type == RefillEntryType.Regular,
            entry.BagCount,
            entry.BagWeightKg);
    }
}
