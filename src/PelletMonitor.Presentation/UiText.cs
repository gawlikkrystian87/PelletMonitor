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
