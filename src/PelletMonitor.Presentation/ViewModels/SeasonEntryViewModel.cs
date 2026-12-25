using System.Globalization;
using PelletMonitor.Domain;

namespace PelletMonitor.Presentation.ViewModels;

public sealed class SeasonEntryViewModel
{
    private SeasonEntryViewModel(string type, DateOnly date, string amount)
    {
        Type = type;
        Date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Amount = amount;
    }

    public string Type { get; }

    public string Date { get; }

    public string Amount { get; }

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

        return new SeasonEntryViewModel(type, entry.Date, amount);
    }
}
