using System.Globalization;
using System.Resources;

namespace PelletMonitor.Presentation;

public static class UiText
{
    private static readonly ResourceManager ResourceManager =
        new("PelletMonitor.Presentation.UiText", typeof(UiText).Assembly);

    public static string AppTitle => Get(nameof(AppTitle));
    public static string SetupHeading => Get(nameof(SetupHeading));
    public static string HopperName => Get(nameof(HopperName));
    public static string CapacityKg => Get(nameof(CapacityKg));
    public static string CreateHopper => Get(nameof(CreateHopper));
    public static string SeasonManagement => Get(nameof(SeasonManagement));
    public static string Dashboard => Get(nameof(Dashboard));
    public static string CurrentSeason => Get(nameof(CurrentSeason));
    public static string TotalConsumption => Get(nameof(TotalConsumption));
    public static string AverageDailyConsumption => Get(nameof(AverageDailyConsumption));
    public static string KgPerDay => Get(nameof(KgPerDay));
    public static string FullDaysSinceRefill => Get(nameof(FullDaysSinceRefill));
    public static string LastRefill => Get(nameof(LastRefill));
    public static string RefillDate => Get(nameof(RefillDate));
    public static string RefillAmount => Get(nameof(RefillAmount));
    public static string NoActiveSeason => Get(nameof(NoActiveSeason));
    public static string NoRefillsYet => Get(nameof(NoRefillsYet));
    public static string NewSeason => Get(nameof(NewSeason));
    public static string StartDate => Get(nameof(StartDate));
    public static string FullHopper => Get(nameof(FullHopper));
    public static string InitialQuantity => Get(nameof(InitialQuantity));
    public static string CreateSeason => Get(nameof(CreateSeason));
    public static string Seasons => Get(nameof(Seasons));
    public static string SelectSeason => Get(nameof(SelectSeason));
    public static string CloseSeason => Get(nameof(CloseSeason));
    public static string EndDate => Get(nameof(EndDate));
    public static string BagCount => Get(nameof(BagCount));
    public static string BagWeightKg => Get(nameof(BagWeightKg));
    public static string DefaultBagWeight => Get(nameof(DefaultBagWeight));
    public static string SaveDefaultBagWeight => Get(nameof(SaveDefaultBagWeight));
    public static string AddRegular => Get(nameof(AddRegular));
    public static string SaveRegular => Get(nameof(SaveRegular));
    public static string EditRegular => Get(nameof(EditRegular));
    public static string DeleteRegular => Get(nameof(DeleteRegular));
    public static string ConfirmDeleteRegular => Get(nameof(ConfirmDeleteRegular));
    public static string Close => Get(nameof(Close));
    public static string EditStart => Get(nameof(EditStart));
    public static string SaveStart => Get(nameof(SaveStart));
    public static string EditEnd => Get(nameof(EditEnd));
    public static string SaveEndDate => Get(nameof(SaveEndDate));
    public static string DeleteSeason => Get(nameof(DeleteSeason));
    public static string ConfirmDelete => Get(nameof(ConfirmDelete));
    public static string Entries => Get(nameof(Entries));
    public static string RefillHistory => Get(nameof(RefillHistory));
    public static string AllSeasons => Get(nameof(AllSeasons));
    public static string TableView => Get(nameof(TableView));
    public static string TimelineView => Get(nameof(TimelineView));
    public static string Season => Get(nameof(Season));
    public static string EntryType => Get(nameof(EntryType));
    public static string Statistics => Get(nameof(Statistics));
    public static string SeasonComparison => Get(nameof(SeasonComparison));
    public static string SeasonTotalConsumption => Get(nameof(SeasonTotalConsumption));
    public static string SeasonAverageDailyConsumption => Get(nameof(SeasonAverageDailyConsumption));
    public static string InsufficientData => Get(nameof(InsufficientData));
    public static string DateRangeConsumption => Get(nameof(DateRangeConsumption));
    public static string FromDate => Get(nameof(FromDate));
    public static string ToDate => Get(nameof(ToDate));
    public static string Calculate => Get(nameof(Calculate));
    public static string Active => Get(nameof(Active));
    public static string Closed => Get(nameof(Closed));
    public static string Error => Get(nameof(Error));
    public static string NoSeasons => Get(nameof(NoSeasons));
    public static string SeasonStart => Get(nameof(SeasonStart));
    public static string Regular => Get(nameof(Regular));
    public static string SeasonEnd => Get(nameof(SeasonEnd));
    public static string Kg => Get(nameof(Kg));

    private static string Get(string name)
    {
        return ResourceManager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
    }
}
