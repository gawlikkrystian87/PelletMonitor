using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace PelletMonitor.Presentation;

public sealed class UiText : INotifyPropertyChanged
{
    private static readonly ResourceManager ResourceManager =
        new("PelletMonitor.Presentation.UiText", typeof(UiText).Assembly);
    private CultureInfo _culture = CultureInfo.GetCultureInfo("pl-PL");
    private string _languageCode = "pl";

    private UiText()
    {
    }

    public static UiText Current { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public string LanguageCode => _languageCode;

    public string AppTitle => Get(nameof(AppTitle));
    public string SetupHeading => Get(nameof(SetupHeading));
    public string HopperName => Get(nameof(HopperName));
    public string CapacityKg => Get(nameof(CapacityKg));
    public string CreateHopper => Get(nameof(CreateHopper));
    public string SeasonManagement => Get(nameof(SeasonManagement));
    public string Dashboard => Get(nameof(Dashboard));
    public string NavigationDashboard => Get(nameof(NavigationDashboard));
    public string NavigationSeasons => Get(nameof(NavigationSeasons));
    public string NavigationEntries => Get(nameof(NavigationEntries));
    public string NavigationStatistics => Get(nameof(NavigationStatistics));
    public string NavigationSettings => Get(nameof(NavigationSettings));
    public string TotalConsumption => Get(nameof(TotalConsumption));
    public string AverageDailyConsumption => Get(nameof(AverageDailyConsumption));
    public string KgPerDay => Get(nameof(KgPerDay));
    public string LastRefill => Get(nameof(LastRefill));
    public string RefillDate => Get(nameof(RefillDate));
    public string RefillAmount => Get(nameof(RefillAmount));
    public string HopperState => Get(nameof(HopperState));
    public string TotalWeightKg => Get(nameof(TotalWeightKg));
    public string NoActiveSeason => Get(nameof(NoActiveSeason));
    public string NotApplicable => Get(nameof(NotApplicable));
    public string NoRefillsYet => Get(nameof(NoRefillsYet));
    public string NewSeason => Get(nameof(NewSeason));
    public string ActiveSeasonExists => Get(nameof(ActiveSeasonExists));
    public string StartDate => Get(nameof(StartDate));
    public string FullHopper => Get(nameof(FullHopper));
    public string InitialQuantity => Get(nameof(InitialQuantity));
    public string CreateSeason => Get(nameof(CreateSeason));
    public string Seasons => Get(nameof(Seasons));
    public string SelectSeason => Get(nameof(SelectSeason));
    public string CloseSeason => Get(nameof(CloseSeason));
    public string EndDate => Get(nameof(EndDate));
    public string BagCount => Get(nameof(BagCount));
    public string BagWeightKg => Get(nameof(BagWeightKg));
    public string DefaultBagWeight => Get(nameof(DefaultBagWeight));
    public string SaveDefaultBagWeight => Get(nameof(SaveDefaultBagWeight));
    public string AddRegular => Get(nameof(AddRegular));
    public string SaveRegular => Get(nameof(SaveRegular));
    public string EditRegular => Get(nameof(EditRegular));
    public string DeleteRegular => Get(nameof(DeleteRegular));
    public string ConfirmDeleteRegular => Get(nameof(ConfirmDeleteRegular));
    public string Close => Get(nameof(Close));
    public string EditStart => Get(nameof(EditStart));
    public string SaveStart => Get(nameof(SaveStart));
    public string EditEnd => Get(nameof(EditEnd));
    public string SaveEndDate => Get(nameof(SaveEndDate));
    public string ChangeSeasonEndToRegular => Get(nameof(ChangeSeasonEndToRegular));
    public string SeasonEndConversionBlocked => Get(nameof(SeasonEndConversionBlocked));
    public string DeleteSeason => Get(nameof(DeleteSeason));
    public string ConfirmDelete => Get(nameof(ConfirmDelete));
    public string Entries => Get(nameof(Entries));
    public string RefillHistory => Get(nameof(RefillHistory));
    public string RefillTitle => Get(nameof(RefillTitle));
    public string AddRefillButton => Get(nameof(AddRefillButton));
    public string SeasonRefillCount => Get(nameof(SeasonRefillCount));
    public string Actions => Get(nameof(Actions));
    public string Cancel => Get(nameof(Cancel));
    public string AllSeasons => Get(nameof(AllSeasons));
    public string TableView => Get(nameof(TableView));
    public string TimelineView => Get(nameof(TimelineView));
    public string Season => Get(nameof(Season));
    public string EntryType => Get(nameof(EntryType));
    public string Statistics => Get(nameof(Statistics));
    public string SeasonComparison => Get(nameof(SeasonComparison));
    public string SeasonTotalConsumption => Get(nameof(SeasonTotalConsumption));
    public string SeasonAverageDailyConsumption => Get(nameof(SeasonAverageDailyConsumption));
    public string InsufficientData => Get(nameof(InsufficientData));
    public string DateRangeConsumption => Get(nameof(DateRangeConsumption));
    public string FromDate => Get(nameof(FromDate));
    public string ToDate => Get(nameof(ToDate));
    public string Calculate => Get(nameof(Calculate));
    public string Settings => Get(nameof(Settings));
    public string SaveSettings => Get(nameof(SaveSettings));
    public string HopperCapacity => Get(nameof(HopperCapacity));
    public string Language => Get(nameof(Language));
    public string Polish => Get(nameof(Polish));
    public string English => Get(nameof(English));
    public string Theme => Get(nameof(Theme));
    public string DataBackup => Get(nameof(DataBackup));
    public string ExportBackup => Get(nameof(ExportBackup));
    public string ImportBackup => Get(nameof(ImportBackup));
    public string ImportReplacesAllData => Get(nameof(ImportReplacesAllData));
    public string BackupExported => Get(nameof(BackupExported));
    public string BackupImported => Get(nameof(BackupImported));
    public string InvalidBackupFile => Get(nameof(InvalidBackupFile));
    public string UnsupportedBackupVersion => Get(nameof(UnsupportedBackupVersion));
    public string LightTheme => Get(nameof(LightTheme));
    public string DarkTheme => Get(nameof(DarkTheme));
    public string SystemTheme => Get(nameof(SystemTheme));
    public string Active => Get(nameof(Active));
    public string Closed => Get(nameof(Closed));
    public string Error => Get(nameof(Error));
    public string NoSeasons => Get(nameof(NoSeasons));
    public string SeasonStart => Get(nameof(SeasonStart));
    public string Regular => Get(nameof(Regular));
    public string SeasonEnd => Get(nameof(SeasonEnd));
    public string Kg => Get(nameof(Kg));

    public void ChangeLanguage(string language)
    {
        var culture = language switch
        {
            "pl" => CultureInfo.GetCultureInfo("pl-PL"),
            "en" => CultureInfo.GetCultureInfo("en-US"),
            _ => throw new ArgumentException("Language must be 'pl' or 'en'.", nameof(language))
        };
        _languageCode = language;
        _culture = culture;
        CultureInfo.CurrentUICulture = culture;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }

    private string Get(string name)
    {
        return ResourceManager.GetString(name, _culture) ?? name;
    }
}
