using System.Collections.ObjectModel;
using System.Data.Common;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PelletMonitor.Application;
using PelletMonitor.Domain;

namespace PelletMonitor.Presentation.ViewModels;

public partial class MainViewModel(ISeasonManagementService seasonManagementService) : ViewModelBase
{
    private Guid? _currentHopperId;

    [ObservableProperty]
    public partial ObservableCollection<Season> Seasons { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<SeasonEntryViewModel> SelectedEntries { get; set; } = new();

    [ObservableProperty]
    public partial Season? SelectedSeason { get; set; }

    [ObservableProperty]
    public partial string HopperNameInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string HopperCapacityInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewSeasonStartDate { get; set; } = TodayText();

    [ObservableProperty]
    public partial bool NewSeasonIsFull { get; set; } = true;

    [ObservableProperty]
    public partial string NewSeasonInitialQuantity { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CloseSeasonEndDate { get; set; } = TodayText();

    [ObservableProperty]
    public partial string CloseSeasonBagCount { get; set; } = "1";

    [ObservableProperty]
    public partial string CloseSeasonBagWeight { get; set; } = "15";

    [ObservableProperty]
    public partial string EditSeasonStartDate { get; set; } = TodayText();

    [ObservableProperty]
    public partial bool EditSeasonIsFull { get; set; }

    [ObservableProperty]
    public partial string EditSeasonInitialQuantity { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditSeasonEndDate { get; set; } = TodayText();

    [ObservableProperty]
    public partial bool ConfirmDelete { get; set; }

    [ObservableProperty]
    public partial bool HopperSetupNeeded { get; set; }

    [ObservableProperty]
    public partial bool NoSeasonsVisible { get; set; }

    [ObservableProperty]
    public partial bool HopperManagementVisible { get; set; }

    [ObservableProperty]
    public partial bool HasSelectedSeason { get; set; }

    [ObservableProperty]
    public partial bool SelectedSeasonActive { get; set; }

    [ObservableProperty]
    public partial bool SelectedSeasonClosed { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public async Task InitializeAsync()
    {
        try
        {
            await ReloadAsync();
        }
        catch (BusinessRuleException exception)
        {
            SetError(exception);
        }
        catch (PersistenceException exception)
        {
            SetError(exception);
        }
        catch (DbException exception)
        {
            SetError(exception);
        }
        catch (InvalidOperationException exception)
        {
            SetError(exception);
        }
    }

    [RelayCommand]
    private async Task CreateHopperAsync()
    {
        if (!int.TryParse(HopperCapacityInput, NumberStyles.None, CultureInfo.CurrentCulture, out var capacityKg))
        {
            ErrorMessage = $"{UiText.Error}: {UiText.CapacityKg}";
            return;
        }

        await RunOperationAsync(async () =>
        {
            await seasonManagementService.CreateHopperAsync(HopperNameInput, capacityKg);
        });
    }

    [RelayCommand]
    private async Task CreateSeasonAsync()
    {
        if (!TryParseDate(NewSeasonStartDate, out var startDate) ||
            !TryParseQuantity(NewSeasonInitialQuantity, NewSeasonIsFull, out var quantity) ||
            _currentHopperId is not { } hopperId)
        {
            ErrorMessage = $"{UiText.Error}: {UiText.StartDate}";
            return;
        }

        await RunOperationAsync(async () =>
        {
            await seasonManagementService.CreateSeasonAsync(hopperId, startDate, quantity, NewSeasonIsFull);
        });
    }

    [RelayCommand]
    private async Task CloseSeasonAsync()
    {
        if (SelectedSeason is null ||
            !TryParseDate(CloseSeasonEndDate, out var endDate) ||
            !TryParsePositiveInteger(CloseSeasonBagCount, out var bagCount) ||
            !TryParsePositiveInteger(CloseSeasonBagWeight, out var bagWeightKg))
        {
            ErrorMessage = $"{UiText.Error}: {UiText.CloseSeason}";
            return;
        }

        var seasonId = SelectedSeason.Id;
        await RunOperationAsync(async () =>
        {
            await seasonManagementService.CloseSeasonAsync(seasonId, endDate, bagCount, bagWeightKg);
        });
    }

    [RelayCommand]
    private async Task SaveSeasonStartAsync()
    {
        if (SelectedSeason is null ||
            !TryParseDate(EditSeasonStartDate, out var startDate) ||
            !TryParseQuantity(EditSeasonInitialQuantity, EditSeasonIsFull, out var quantity))
        {
            ErrorMessage = $"{UiText.Error}: {UiText.EditStart}";
            return;
        }

        var seasonId = SelectedSeason.Id;
        await RunOperationAsync(async () =>
        {
            await seasonManagementService.ChangeSeasonStartAsync(
                seasonId,
                startDate,
                quantity,
                EditSeasonIsFull);
        });
    }

    [RelayCommand]
    private async Task SaveSeasonEndDateAsync()
    {
        if (SelectedSeason is null || !TryParseDate(EditSeasonEndDate, out var endDate))
        {
            ErrorMessage = $"{UiText.Error}: {UiText.EditEnd}";
            return;
        }

        var seasonId = SelectedSeason.Id;
        await RunOperationAsync(async () =>
        {
            await seasonManagementService.ChangeSeasonEndDateAsync(seasonId, endDate);
        });
    }

    [RelayCommand]
    private async Task DeleteSeasonAsync()
    {
        if (SelectedSeason is null)
        {
            return;
        }

        var seasonId = SelectedSeason.Id;
        await RunOperationAsync(async () =>
        {
            await seasonManagementService.DeleteSeasonAsync(seasonId, ConfirmDelete);
            ConfirmDelete = false;
        });
    }

    partial void OnSelectedSeasonChanged(Season? value)
    {
        HasSelectedSeason = value is not null;
        SelectedSeasonActive = value?.IsActive ?? false;
        SelectedSeasonClosed = value is not null && !value.IsActive;
        ConfirmDelete = false;
        if (value is null)
        {
            SelectedEntries.Clear();
            return;
        }

        EditSeasonStartDate = DateText(value.StartDate);
        EditSeasonEndDate = value.EndDate is { } endDate ? DateText(endDate) : TodayText();
        var startEntry = value.Entries.SingleOrDefault(entry => entry.Type == RefillEntryType.SeasonStart);
        EditSeasonIsFull = startEntry?.IsHopperFull ?? false;
        EditSeasonInitialQuantity = EditSeasonIsFull ? string.Empty : startEntry?.InitialQuantityKg.ToString(CultureInfo.CurrentCulture) ?? "0";
        SelectedEntries = new ObservableCollection<SeasonEntryViewModel>(
            value.Entries.OrderBy(entry => entry.Date).Select(SeasonEntryViewModel.From));
    }

    private async Task ReloadAsync()
    {
        var currentSeasonId = SelectedSeason?.Id;
        var hoppers = await seasonManagementService.GetHoppersAsync();
        HopperSetupNeeded = hoppers.Count == 0;
        HopperManagementVisible = !HopperSetupNeeded;
        if (HopperSetupNeeded)
        {
            _currentHopperId = null;
            Seasons.Clear();
            SelectedSeason = null;
            NoSeasonsVisible = false;
            return;
        }

        _currentHopperId = hoppers[0].Id;
        var seasons = await seasonManagementService.GetSeasonsAsync(_currentHopperId.Value);
        Seasons = new ObservableCollection<Season>(seasons);
        NoSeasonsVisible = seasons.Count == 0;
        SelectedSeason = seasons.FirstOrDefault(season => season.Id == currentSeasonId) ?? seasons.LastOrDefault();
    }

    private async Task RunOperationAsync(Func<Task> action)
    {
        ErrorMessage = string.Empty;
        try
        {
            await action();
            await ReloadAsync();
        }
        catch (BusinessRuleException exception)
        {
            SetError(exception);
        }
        catch (PersistenceException exception)
        {
            SetError(exception);
        }
        catch (DbException exception)
        {
            SetError(exception);
        }
        catch (ArgumentException exception)
        {
            SetError(exception);
        }
        catch (InvalidOperationException exception)
        {
            SetError(exception);
        }
    }

    private void SetError(Exception exception)
    {
        ErrorMessage = $"{UiText.Error}: {exception.Message}";
    }

    private static bool TryParseDate(string value, out DateOnly date)
    {
        return DateOnly.TryParseExact(
            value,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date);
    }

    private static bool TryParseQuantity(string input, bool isFull, out int quantity)
    {
        if (isFull)
        {
            quantity = 0;
            return true;
        }

        return int.TryParse(input, NumberStyles.None, CultureInfo.CurrentCulture, out quantity) && quantity >= 0;
    }

    private static bool TryParsePositiveInteger(string input, out int value)
    {
        return int.TryParse(input, NumberStyles.None, CultureInfo.CurrentCulture, out value) && value > 0;
    }

    private static string TodayText()
    {
        return DateText(DateOnly.FromDateTime(DateTime.UtcNow));
    }

    private static string DateText(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
