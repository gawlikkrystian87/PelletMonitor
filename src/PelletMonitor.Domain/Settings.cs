namespace PelletMonitor.Domain;

public sealed class Settings
{
    public Settings(
        Guid id,
        int defaultBagWeightKg,
        int hopperCapacityKg,
        string language = "pl",
        string theme = "System")
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Settings id cannot be empty.", nameof(id));
        }

        if (defaultBagWeightKg <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(defaultBagWeightKg), "Default bag weight must be positive.");
        }

        if (hopperCapacityKg <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hopperCapacityKg), "Hopper capacity must be positive.");
        }

        if (language is not ("pl" or "en"))
        {
            throw new ArgumentException("Language must be 'pl' or 'en'.", nameof(language));
        }

        if (theme is not ("Light" or "Dark" or "System"))
        {
            throw new ArgumentException("Theme must be Light, Dark, or System.", nameof(theme));
        }

        Id = id;
        DefaultBagWeightKg = defaultBagWeightKg;
        HopperCapacityKg = hopperCapacityKg;
        Language = language;
        Theme = theme;
    }

    public Guid Id { get; }

    public int DefaultBagWeightKg { get; private set; }

    public int HopperCapacityKg { get; private set; }

    public string Language { get; private set; }

    public string Theme { get; private set; }

    public void ChangeDefaultBagWeight(int defaultBagWeightKg)
    {
        if (defaultBagWeightKg <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultBagWeightKg),
                "Default bag weight must be positive.");
        }

        DefaultBagWeightKg = defaultBagWeightKg;
    }

    public void ChangeHopperCapacity(int hopperCapacityKg)
    {
        if (hopperCapacityKg <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(hopperCapacityKg),
                "Hopper capacity must be positive.");
        }

        HopperCapacityKg = hopperCapacityKg;
    }

    public void ChangeLanguage(string language)
    {
        if (language is not ("pl" or "en"))
        {
            throw new ArgumentException("Language must be 'pl' or 'en'.", nameof(language));
        }

        Language = language;
    }

    public void ChangeTheme(string theme)
    {
        if (theme is not ("Light" or "Dark" or "System"))
        {
            throw new ArgumentException("Theme must be Light, Dark, or System.", nameof(theme));
        }

        Theme = theme;
    }
}
