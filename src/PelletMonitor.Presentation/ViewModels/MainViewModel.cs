using System.Collections.ObjectModel;
using System.Data.Common;
using System.Globalization;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PelletMonitor.Application;
using PelletMonitor.Domain;

namespace PelletMonitor.Presentation.ViewModels;

public partial class MainViewModel(
    ISeasonManagementService seasonManagementService,
    IBackupService? backupService = null) : ViewModelBase
{
    private Guid? _currentHopperId;
    private int _hopperCapacityKg;

    [ObservableProperty]
    public partial ObservableCollection<Season> Seasons { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<SeasonNavigationItemViewModel> SeasonNavigationItems { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<SeasonStatisticsViewModel> SeasonStatistics { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<SeasonEntryViewModel> SelectedEntries { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<SeasonEntryViewModel> HistoryEntries { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<HistorySeasonFilterViewModel> HistorySeasonOptions { get; set; } = new();

    [ObservableProperty]
    public partial HistorySeasonFilterViewModel? SelectedHistorySeason { get; set; }

    [ObservableProperty]
    public partial SeasonEntryViewModel? SelectedHistoryEntry { get; set; }

    [ObservableProperty]
    public partial bool HistoryTimelineVisible { get; set; } = OperatingSystem.IsAndroid();

    [ObservableProperty]
    public partial Season? SelectedSeason { get; set; }

    [ObservableProperty]
    public partial SeasonEntryViewModel? SelectedEntry { get; set; }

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
    public partial bool NewSeasonFormVisible { get; set; }

    [ObservableProperty]
    public partial bool CanCreateSeason { get; set; }

    [ObservableProperty]
    public partial string DefaultBagWeight { get; set; } = "15";

    [ObservableProperty]
    public partial string HopperCapacitySetting { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OperationMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ObservableCollection<SettingsOptionViewModel> LanguageOptions { get; set; } = new();

    [ObservableProperty]
    public partial SettingsOptionViewModel? SelectedLanguage { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<SettingsOptionViewModel> ThemeOptions { get; set; } = new();

    [ObservableProperty]
    public partial SettingsOptionViewModel? SelectedTheme { get; set; }

    [ObservableProperty]
    public partial string NewRegularDate { get; set; } = TodayText();

    [ObservableProperty]
    public partial string NewRegularBagCount { get; set; } = "1";

    [ObservableProperty]
    public partial string NewRegularBagWeight { get; set; } = "15";

    [ObservableProperty]
    public partial string EditRegularDate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditRegularBagCount { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditRegularBagWeight { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditSeasonStartDate { get; set; } = TodayText();

    [ObservableProperty]
    public partial bool EditSeasonIsFull { get; set; }

    [ObservableProperty]
    public partial string EditSeasonInitialQuantity { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditSeasonEndDate { get; set; } = TodayText();

    [ObservableProperty]
    public partial string EditSeasonEndBagCount { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditSeasonEndBagWeight { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ConfirmDelete { get; set; }

    [ObservableProperty]
    public partial bool ConfirmDeleteRegular { get; set; }

    [ObservableProperty]
    public partial bool HopperSetupNeeded { get; set; }

    [ObservableProperty]
    public partial bool NoSeasonsVisible { get; set; }

    [ObservableProperty]
    public partial bool ActiveSeasonDashboardVisible { get; set; }

    [ObservableProperty]
    public partial bool NoActiveSeasonVisible { get; set; }

    [ObservableProperty]
    public partial bool DashboardAverageDailyConsumptionVisible { get; set; }

    [ObservableProperty]
    public partial bool DashboardHopperStateVisible { get; set; }

    [ObservableProperty]
    public partial bool DashboardHopperStateKgVisible { get; set; }

    [ObservableProperty]
    public partial bool DashboardHopperStateProgressVisible { get; set; }

    [ObservableProperty]
    public partial string DashboardSeasonName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DashboardTotalConsumption { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DashboardAverageDailyConsumption { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DashboardLastRefillDate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DashboardHopperStateValue { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double DashboardHopperStateProgress { get; set; }

    [ObservableProperty]
    public partial string SelectedSeasonTotalConsumption { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SelectedSeasonRefillCount { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SelectedSeasonAverageDailyConsumption { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SelectedSeasonAverageDailyConsumptionVisible { get; set; }

    [ObservableProperty]
    public partial string StatisticsRangeStart { get; set; } = DateText(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-30));

    [ObservableProperty]
    public partial string StatisticsRangeEnd { get; set; } = TodayText();

    [ObservableProperty]
    public partial string StatisticsRangeConsumption { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool StatisticsRangeResultVisible { get; set; }

    [ObservableProperty]
    public partial bool HopperManagementVisible { get; set; }

    [ObservableProperty]
    public partial MainScreen CurrentScreen { get; set; } = MainScreen.Entries;

    [ObservableProperty]
    public partial bool DashboardScreenVisible { get; set; } = true;

    [ObservableProperty]
    public partial bool SeasonsScreenVisible { get; set; }

    [ObservableProperty]
    public partial bool EntriesScreenVisible { get; set; }

    [ObservableProperty]
    public partial bool StatisticsScreenVisible { get; set; }

    [ObservableProperty]
    public partial bool SettingsScreenVisible { get; set; }

    [ObservableProperty]
    public partial bool SelectedSeasonDetailsVisible { get; set; }

    [ObservableProperty]
    public partial bool EntryManagementVisible { get; set; }

    [ObservableProperty]
    public partial bool AddRefillFormVisible { get; set; }

    [ObservableProperty]
    public partial bool RefillSeasonOverviewVisible { get; set; }

    [ObservableProperty]
    public partial bool RefillPageBrowseVisible { get; set; }

    [ObservableProperty]
    public partial bool EditRefillFormVisible { get; set; }

    [ObservableProperty]
    public partial string NewRegularAmount { get; set; } = "15 kg";

    [ObservableProperty]
    public partial bool HasSelectedSeason { get; set; }

    [ObservableProperty]
    public partial bool SelectedSeasonActive { get; set; }

    [ObservableProperty]
    public partial bool SelectedSeasonClosed { get; set; }

    [ObservableProperty]
    public partial bool CanCloseSelectedSeason { get; set; }

    [ObservableProperty]
    public partial bool SelectedEntryIsRegular { get; set; }

    [ObservableProperty]
    public partial bool SelectedEntryIsSeasonStart { get; set; }

    [ObservableProperty]
    public partial bool SelectedEntryIsSeasonEnd { get; set; }

    [ObservableProperty]
    public partial bool CanConvertSeasonEndToRegular { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public bool IsAndroid => OperatingSystem.IsAndroid();

    public bool IsDesktop => !IsAndroid;

    public bool ShowDesktopNavigation => IsDesktop && HopperManagementVisible;

    public bool ShowAndroidNavigation => IsAndroid && HopperManagementVisible;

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
        catch (Exception exception)
        {
            PelletMonitor.Presentation.App.LogUnexpectedException(exception);
            SetError(exception);
        }
    }

    [RelayCommand]
    private void NavigateToDashboard()
    {
        CurrentScreen = MainScreen.Dashboard;
    }

    [RelayCommand]
    private void NavigateToSeasons()
    {
        CurrentScreen = MainScreen.Seasons;
    }

    [RelayCommand]
    private void NavigateToEntries()
    {
        CurrentScreen = MainScreen.Entries;
    }

    [RelayCommand(CanExecute = nameof(CanSelectSeason))]
    private void SelectSeason(Season season)
    {
        SelectedSeason = season;
    }

    private bool CanSelectSeason(Season season) => SelectedSeason?.Id != season.Id;

    [RelayCommand]
    private void ShowAddRefillForm()
    {
        if (SelectedSeason is not { IsActive: true })
        {
            return;
        }

        NewRegularDate = TodayText();
        NewRegularBagCount = "1";
        NewRegularBagWeight = DefaultBagWeight;
        AddRefillFormVisible = true;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void HideAddRefillForm()
    {
        AddRefillFormVisible = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void CloseEditRefillForm()
    {
        EditRefillFormVisible = false;
        SelectedHistoryEntry = null;
        SelectedEntry = null;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void NavigateToStatistics()
    {
        CurrentScreen = MainScreen.Statistics;
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        CurrentScreen = MainScreen.Settings;
    }

    [RelayCommand]
    private async Task CreateHopperAsync()
    {
        if (!int.TryParse(HopperCapacityInput, NumberStyles.None, CultureInfo.CurrentCulture, out var capacityKg))
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.CapacityKg}";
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
        if (!CanCreateSeason)
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.ActiveSeasonExists}";
            return;
        }

        if (!TryParseDate(NewSeasonStartDate, out var startDate) ||
            !TryParseQuantity(NewSeasonInitialQuantity, NewSeasonIsFull, out var quantity) ||
            _currentHopperId is not { } hopperId)
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.StartDate}";
            return;
        }

        Season? createdSeason = null;
        await RunOperationAsync(async () =>
        {
            createdSeason = await seasonManagementService.CreateSeasonAsync(
                hopperId,
                startDate,
                quantity,
                NewSeasonIsFull);
        });

        if (string.IsNullOrEmpty(ErrorMessage))
        {
            if (createdSeason is not null)
            {
                SelectedSeason = Seasons.Single(season => season.Id == createdSeason.Id);
            }

            NewSeasonFormVisible = false;
        }
    }

    [RelayCommand]
    private void ShowNewSeasonForm()
    {
        if (!CanCreateSeason)
        {
            return;
        }

        NewSeasonStartDate = TodayText();
        NewSeasonIsFull = true;
        NewSeasonInitialQuantity = string.Empty;
        NewSeasonFormVisible = true;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void HideNewSeasonForm()
    {
        NewSeasonFormVisible = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private async Task CloseSeasonAsync()
    {
        if (SelectedSeason is not { IsActive: true } season || !CanCloseSelectedSeason)
        {
            return;
        }

        await RunOperationAsync(async () =>
        {
            await seasonManagementService.CloseSeasonAsync(season.Id);
        });
    }

    [RelayCommand]
    private async Task SaveDefaultBagWeightAsync()
    {
        if (!TryParsePositiveInteger(DefaultBagWeight, out var bagWeightKg))
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.DefaultBagWeight}";
            return;
        }

        await RunOperationAsync(async () =>
        {
            await seasonManagementService.ChangeDefaultBagWeightKgAsync(bagWeightKg);
        });
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        if (!TryParsePositiveInteger(DefaultBagWeight, out var defaultBagWeightKg) ||
            !TryParsePositiveInteger(HopperCapacitySetting, out var hopperCapacityKg) ||
            SelectedLanguage is null ||
            SelectedTheme is null)
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.Settings}";
            return;
        }

        var language = SelectedLanguage.Value;
        var theme = SelectedTheme.Value;
        await RunOperationAsync(async () =>
        {
            await seasonManagementService.UpdateSettingsAsync(
                defaultBagWeightKg,
                hopperCapacityKg,
                language,
                theme);
        });
    }

    public async Task ExportBackupAsync(Stream destination)
    {
        await RunOperationAsync(
            () => GetBackupService().ExportAsync(destination),
            reloadAfterSuccess: false);
        if (string.IsNullOrEmpty(ErrorMessage))
        {
            OperationMessage = UiText.Current.BackupExported;
        }
    }

    public async Task ImportBackupAsync(Stream source)
    {
        await RunOperationAsync(() => GetBackupService().ImportAsync(source));
        if (string.IsNullOrEmpty(ErrorMessage))
        {
            OperationMessage = UiText.Current.BackupImported;
        }
    }

    public void ReportExternalError(Exception exception)
    {
        PelletMonitor.Presentation.App.LogUnexpectedException(exception);
        SetError(exception);
    }

    [RelayCommand]
    private async Task CreateRegularEntryAsync()
    {
        if (SelectedSeason is not { IsActive: true } ||
            !TryParseDate(NewRegularDate, out var date) ||
            !TryParsePositiveInteger(NewRegularBagCount, out var bagCount) ||
            !TryParsePositiveInteger(NewRegularBagWeight, out var bagWeightKg))
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.AddRegular}";
            return;
        }

        var seasonId = SelectedSeason.Id;
        await RunOperationAsync(async () =>
        {
            await seasonManagementService.CreateRegularEntryAsync(seasonId, date, bagCount, bagWeightKg);
        });

        if (string.IsNullOrEmpty(ErrorMessage))
        {
            AddRefillFormVisible = false;
        }
    }

    [RelayCommand]
    private async Task SaveRegularEntryAsync()
    {
        if (SelectedEntry is not { IsRegular: true } entry ||
            !TryParseDate(EditRegularDate, out var date) ||
            !TryParsePositiveInteger(EditRegularBagCount, out var bagCount) ||
            !TryParsePositiveInteger(EditRegularBagWeight, out var bagWeightKg))
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.EditRegular}";
            return;
        }

        await RunOperationAsync(async () =>
        {
            await seasonManagementService.ChangeRegularEntryAsync(
                entry.EntryId,
                date,
                bagCount,
                bagWeightKg);
        });
        if (string.IsNullOrEmpty(ErrorMessage))
        {
            CloseEditRefillForm();
        }
    }

    [RelayCommand]
    private async Task DeleteRegularEntryAsync()
    {
        if (SelectedEntry is not { IsRegular: true } entry)
        {
            return;
        }

        await RunOperationAsync(async () =>
        {
            await seasonManagementService.DeleteRegularEntryAsync(
                entry.EntryId,
                ConfirmDeleteRegular);
            ConfirmDeleteRegular = false;
        });
        if (string.IsNullOrEmpty(ErrorMessage))
        {
            CloseEditRefillForm();
        }
    }

    [RelayCommand]
    private async Task SaveSeasonStartAsync()
    {
        if (SelectedEntry is not { IsSeasonStart: true } ||
            SelectedSeason is null ||
            !TryParseDate(EditSeasonStartDate, out var startDate) ||
            !TryParseQuantity(EditSeasonInitialQuantity, EditSeasonIsFull, out var quantity))
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.EditStart}";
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
        if (string.IsNullOrEmpty(ErrorMessage))
        {
            CloseEditRefillForm();
        }
    }

    [RelayCommand]
    private async Task SaveSeasonEndDateAsync()
    {
        if (SelectedEntry is not { IsSeasonEnd: true } ||
            SelectedSeason is null ||
            !TryParseDate(EditSeasonEndDate, out var endDate) ||
            !TryParsePositiveInteger(EditSeasonEndBagCount, out var bagCount) ||
            !TryParsePositiveInteger(EditSeasonEndBagWeight, out var bagWeightKg))
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.EditEnd}";
            return;
        }

        var seasonId = SelectedSeason.Id;
        await RunOperationAsync(async () =>
        {
            await seasonManagementService.ChangeSeasonEndAsync(seasonId, endDate, bagCount, bagWeightKg);
        });
        if (string.IsNullOrEmpty(ErrorMessage))
        {
            CloseEditRefillForm();
        }
    }

    [RelayCommand]
    private async Task ChangeSeasonEndToRegularAsync()
    {
        if (SelectedEntry is not { IsSeasonEnd: true } ||
            SelectedSeason is null ||
            !TryParseDate(EditSeasonEndDate, out var endDate) ||
            !TryParsePositiveInteger(EditSeasonEndBagCount, out var bagCount) ||
            !TryParsePositiveInteger(EditSeasonEndBagWeight, out var bagWeightKg))
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.EditEnd}";
            return;
        }

        var seasonId = SelectedSeason.Id;
        await RunOperationAsync(async () =>
        {
            await seasonManagementService.ChangeSeasonEndToRegularAsync(
                seasonId,
                endDate,
                bagCount,
                bagWeightKg);
        });
        if (string.IsNullOrEmpty(ErrorMessage))
        {
            CloseEditRefillForm();
        }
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

    [RelayCommand]
    private void ShowHistoryTable()
    {
        HistoryTimelineVisible = false;
    }

    [RelayCommand]
    private void ShowHistoryTimeline()
    {
        HistoryTimelineVisible = true;
    }

    [RelayCommand]
    private void CalculateStatisticsRange()
    {
        ErrorMessage = string.Empty;
        StatisticsRangeResultVisible = false;
        if (!TryParseDate(StatisticsRangeStart, out var startDate) ||
            !TryParseDate(StatisticsRangeEnd, out var endDate))
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.DateRangeConsumption}";
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (endDate < startDate || startDate > today || endDate > today)
        {
            ErrorMessage = $"{UiText.Current.Error}: {UiText.Current.DateRangeConsumption}";
            return;
        }

        try
        {
            var totalConsumptionKg = Seasons.Sum(
                season => season.CalculateConsumptionInRange(startDate, endDate, today));
            StatisticsRangeConsumption = NumericTextFormatter.Format(totalConsumptionKg);
            StatisticsRangeResultVisible = true;
        }
        catch (InvalidOperationException exception)
        {
            SetError(exception);
        }
        catch (Exception exception)
        {
            PelletMonitor.Presentation.App.LogUnexpectedException(exception);
            SetError(exception);
        }
    }

    partial void OnSelectedSeasonChanged(Season? value)
    {
        foreach (var item in SeasonNavigationItems)
        {
            item.IsSelected = item.Id == value?.Id;
        }

        SelectSeasonCommand.NotifyCanExecuteChanged();
        SelectedEntry = null;
        HasSelectedSeason = value is not null;
        SelectedSeasonActive = value?.IsActive ?? false;
        SelectedSeasonClosed = value is not null && !value.IsActive;
        ConfirmDelete = false;
        ConfirmDeleteRegular = false;
        UpdateSelectedSeasonDashboard(value, DateOnly.FromDateTime(DateTime.UtcNow));
        UpdateSelectedSeasonSummary(value);
        if (SelectedHistoryEntry is null)
        {
            RefreshHistoryEntries();
        }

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
            value.Entries.OrderBy(entry => entry.Date).Select(entry => SeasonEntryViewModel.From(value, entry)));
    }

    partial void OnCurrentScreenChanged(MainScreen value)
    {
        UpdateScreenVisibility();
    }

    partial void OnAddRefillFormVisibleChanged(bool value)
    {
        UpdateScreenVisibility();
    }

    partial void OnEditRefillFormVisibleChanged(bool value)
    {
        UpdateScreenVisibility();
    }

    partial void OnNewSeasonFormVisibleChanged(bool value)
    {
        UpdateScreenVisibility();
    }

    partial void OnHasSelectedSeasonChanged(bool value)
    {
        UpdateScreenVisibility();
    }

    partial void OnHopperManagementVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowDesktopNavigation));
        OnPropertyChanged(nameof(ShowAndroidNavigation));
    }

    partial void OnSelectedHistorySeasonChanged(HistorySeasonFilterViewModel? value)
    {
        SelectedEntry = null;
        SelectedHistoryEntry = null;
        RefreshHistoryEntries();
    }

    partial void OnSelectedHistoryEntryChanged(SeasonEntryViewModel? value)
    {
        if (value is null)
        {
            EditRefillFormVisible = false;
            RefreshHistoryEntries();
            return;
        }

        SelectedSeason = Seasons.Single(season => season.Id == value.SeasonId);
        SelectedEntry = SelectedEntries.Single(entry => entry.EntryId == value.EntryId);
        EditRefillFormVisible = true;
    }

    partial void OnSelectedEntryChanged(SeasonEntryViewModel? value)
    {
        SelectedEntryIsRegular = value?.IsRegular ?? false;
        SelectedEntryIsSeasonStart = value?.IsSeasonStart ?? false;
        SelectedEntryIsSeasonEnd = value?.IsSeasonEnd ?? false;
        CanConvertSeasonEndToRegular = false;
        ConfirmDeleteRegular = false;
        if (value is not { IsRegular: true })
        {
            EditRegularDate = string.Empty;
            EditRegularBagCount = string.Empty;
            EditRegularBagWeight = string.Empty;
            if (value is { IsSeasonStart: true })
            {
                EditSeasonStartDate = value.Date;
            }
            else if (value is { IsSeasonEnd: true })
            {
                EditSeasonEndDate = value.Date;
                EditSeasonEndBagCount = value.BagCount.ToString(CultureInfo.CurrentCulture);
                EditSeasonEndBagWeight = value.BagWeightKg.ToString(CultureInfo.CurrentCulture);
                UpdateCanConvertSeasonEndToRegular();
            }

            return;
        }

        EditRegularDate = value.Date;
        EditRegularBagCount = value.BagCount.ToString(CultureInfo.CurrentCulture);
        EditRegularBagWeight = value.BagWeightKg.ToString(CultureInfo.CurrentCulture);
    }

    partial void OnNewRegularBagCountChanged(string value)
    {
        UpdateNewRegularAmount();
    }

    partial void OnEditSeasonEndDateChanged(string value)
    {
        UpdateCanConvertSeasonEndToRegular();
    }

    private void UpdateCanConvertSeasonEndToRegular()
    {
        CanConvertSeasonEndToRegular = SelectedEntry is { IsSeasonEnd: true } selectedEntry &&
            TryParseDate(EditSeasonEndDate, out var endDate) &&
            !Seasons.SelectMany(season => season.Entries)
                .Any(entry => entry.Id != selectedEntry.EntryId && entry.Date > endDate);
    }

    partial void OnNewRegularBagWeightChanged(string value)
    {
        UpdateNewRegularAmount();
    }

    private void UpdateNewRegularAmount()
    {
        if (TryParsePositiveInteger(NewRegularBagCount, out var bagCount) &&
            TryParsePositiveInteger(NewRegularBagWeight, out var bagWeightKg))
        {
            NewRegularAmount = $"{NumericTextFormatter.Format(bagCount * bagWeightKg)} {UiText.Current.Kg}";
        }
        else
        {
            NewRegularAmount = $"- {UiText.Current.Kg}";
        }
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
            _hopperCapacityKg = 0;
            CanCreateSeason = false;
            Seasons.Clear();
            SeasonNavigationItems.Clear();
            HistoryEntries.Clear();
            HistorySeasonOptions.Clear();
            SelectedHistorySeason = null;
            SelectedHistoryEntry = null;
            SelectedSeason = null;
            NoSeasonsVisible = false;
            UpdateDashboard(Array.Empty<Season>(), DateOnly.FromDateTime(DateTime.UtcNow));
            SeasonStatistics.Clear();
            return;
        }

        _currentHopperId = hoppers[0].Id;
        var settings = await seasonManagementService.GetSettingsAsync();
        ApplySettings(settings);
        _hopperCapacityKg = settings.HopperCapacityKg;
        DefaultBagWeight = settings.DefaultBagWeightKg.ToString(CultureInfo.CurrentCulture);
        HopperCapacitySetting = settings.HopperCapacityKg.ToString(CultureInfo.CurrentCulture);
        NewRegularBagWeight = DefaultBagWeight;
        var seasons = await seasonManagementService.GetSeasonsAsync(_currentHopperId.Value);
        CanCreateSeason = !seasons.Any(season => season.IsActive);
        SelectedHistoryEntry = null;
        Seasons = new ObservableCollection<Season>(seasons);
        SeasonNavigationItems = new ObservableCollection<SeasonNavigationItemViewModel>(
            seasons.OrderByDescending(season => season.StartDate)
                .Select(season => new SeasonNavigationItemViewModel(season)));
        var selectedHistorySeasonId = SelectedHistorySeason?.SeasonId;
        HistorySeasonOptions = new ObservableCollection<HistorySeasonFilterViewModel>(
            new[]
            {
                new HistorySeasonFilterViewModel(null, UiText.Current.AllSeasons)
            }.Concat(seasons.Select(season =>
                new HistorySeasonFilterViewModel(season.Id, season.Name))));
        SelectedHistorySeason = HistorySeasonOptions.FirstOrDefault(
            option => option.SeasonId == selectedHistorySeasonId) ?? HistorySeasonOptions.First();
        RefreshHistoryEntries();
        NoSeasonsVisible = seasons.Count == 0;
        UpdateSeasonStatistics(seasons, DateOnly.FromDateTime(DateTime.UtcNow));
        SelectedSeason = seasons.FirstOrDefault(season => season.Id == currentSeasonId) ?? seasons.LastOrDefault();
        UpdateDashboard(seasons, DateOnly.FromDateTime(DateTime.UtcNow));
    }

    private void ApplySettings(Settings settings)
    {
        UiText.Current.ChangeLanguage(settings.Language);
        LanguageOptions = new ObservableCollection<SettingsOptionViewModel>
        {
            new("pl", UiText.Current.Polish),
            new("en", UiText.Current.English)
        };
        SelectedLanguage = LanguageOptions.Single(option => option.Value == settings.Language);
        ThemeOptions = new ObservableCollection<SettingsOptionViewModel>
        {
            new("Light", UiText.Current.LightTheme),
            new("Dark", UiText.Current.DarkTheme),
            new("System", UiText.Current.SystemTheme)
        };
        SelectedTheme = ThemeOptions.Single(option => option.Value == settings.Theme);

        if (Avalonia.Application.Current is { } application)
        {
            application.RequestedThemeVariant = settings.Theme switch
            {
                "Light" => ThemeVariant.Light,
                "Dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default
            };
        }
    }

    private void UpdateSeasonStatistics(IReadOnlyList<Season> seasons, DateOnly today)
    {
        var maximumSeasonConsumptionKg = seasons
            .Select(season => season.CalculateConsumption(today).TotalConsumptionKg)
            .DefaultIfEmpty(0)
            .Max();
        SeasonStatistics = new ObservableCollection<SeasonStatisticsViewModel>(
            seasons.Select(season => SeasonStatisticsViewModel.From(
                season,
                today,
                maximumSeasonConsumptionKg)));
    }

    private void UpdateSelectedSeasonSummary(Season? season)
    {
        if (season is null)
        {
            SelectedSeasonTotalConsumption = string.Empty;
            SelectedSeasonRefillCount = string.Empty;
            SelectedSeasonAverageDailyConsumption = string.Empty;
            SelectedSeasonAverageDailyConsumptionVisible = false;
            CanCloseSelectedSeason = false;
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var consumption = season.CalculateConsumption(today);
        SelectedSeasonTotalConsumption = NumericTextFormatter.Format(consumption.TotalConsumptionKg);
        SelectedSeasonRefillCount = season.Entries.Count(
            entry => entry.Type is RefillEntryType.Regular or RefillEntryType.SeasonEnd)
            .ToString(CultureInfo.CurrentCulture);
        SelectedSeasonAverageDailyConsumptionVisible = consumption.AverageDailyConsumptionKg is not null;
        SelectedSeasonAverageDailyConsumption = consumption.AverageDailyConsumptionKg is { } average
            ? NumericTextFormatter.Format(average)
            : UiText.Current.InsufficientData;
        CanCloseSelectedSeason = season.IsActive &&
            season.Entries.Any(entry => entry.Type == RefillEntryType.Regular);
    }

    private void UpdateScreenVisibility()
    {
        DashboardScreenVisible = CurrentScreen == MainScreen.Dashboard;
        SeasonsScreenVisible = CurrentScreen == MainScreen.Seasons;
        EntriesScreenVisible = CurrentScreen == MainScreen.Entries;
        StatisticsScreenVisible = CurrentScreen == MainScreen.Statistics;
        SettingsScreenVisible = CurrentScreen == MainScreen.Settings;
        SelectedSeasonDetailsVisible = HasSelectedSeason && SeasonsScreenVisible;
        EntryManagementVisible = HasSelectedSeason && EntriesScreenVisible;
        RefillPageBrowseVisible = EntriesScreenVisible &&
            !AddRefillFormVisible &&
            !EditRefillFormVisible &&
            !NewSeasonFormVisible;
        RefillSeasonOverviewVisible = HasSelectedSeason &&
            RefillPageBrowseVisible;
    }

    private void RefreshHistoryEntries()
    {
        var selectedSeasonId = SelectedSeason?.Id ?? SelectedHistorySeason?.SeasonId;
        HistoryEntries = new ObservableCollection<SeasonEntryViewModel>(
            Seasons
                .Where(season => selectedSeasonId is null || season.Id == selectedSeasonId)
                .SelectMany(season => season.Entries.Select(entry => SeasonEntryViewModel.From(season, entry)))
                .OrderByDescending(entry => entry.Date, StringComparer.Ordinal)
                .ThenBy(entry => entry.SeasonName, StringComparer.CurrentCulture));
    }

    private void UpdateDashboard(IReadOnlyList<Season> seasons, DateOnly today)
    {
        var activeSeason = seasons.SingleOrDefault(season => season.IsActive);
        ActiveSeasonDashboardVisible = activeSeason is not null;
        NoActiveSeasonVisible = activeSeason is null;
        UpdateSelectedSeasonDashboard(SelectedSeason ?? activeSeason, today);
    }

    private void UpdateSelectedSeasonDashboard(Season? season, DateOnly today)
    {
        if (season is null)
        {
            DashboardSeasonName = string.Empty;
            DashboardTotalConsumption = string.Empty;
            DashboardAverageDailyConsumption = string.Empty;
            DashboardAverageDailyConsumptionVisible = false;
            DashboardLastRefillDate = string.Empty;
            DashboardHopperStateValue = string.Empty;
            DashboardHopperStateProgress = 0;
            DashboardHopperStateVisible = false;
            DashboardHopperStateKgVisible = false;
            DashboardHopperStateProgressVisible = false;
            return;
        }

        DashboardSeasonName = season.Name;
        var consumption = season.CalculateConsumption(today);
        DashboardTotalConsumption = NumericTextFormatter.Format(consumption.TotalConsumptionKg);
        DashboardAverageDailyConsumptionVisible = consumption.AverageDailyConsumptionKg is not null;
        DashboardAverageDailyConsumption = consumption.AverageDailyConsumptionKg is { } average
            ? NumericTextFormatter.Format(average)
            : string.Empty;

        var lastRefill = season.Entries
            .Where(entry => entry.Type is RefillEntryType.Regular or RefillEntryType.SeasonEnd)
            .MaxBy(entry => entry.Date);
        DashboardLastRefillDate = lastRefill is null ? string.Empty : DateText(lastRefill.Date);
        UpdateDashboardHopperState(season, consumption, lastRefill, today);
    }

    private void UpdateDashboardHopperState(
        Season season,
        SeasonConsumption consumption,
        RefillEntry? lastRefill,
        DateOnly today)
    {
        DashboardHopperStateKgVisible = false;
        DashboardHopperStateProgressVisible = false;
        DashboardHopperStateProgress = 0;

        if (!season.IsActive)
        {
            DashboardHopperStateVisible = true;
            DashboardHopperStateValue = UiText.Current.NotApplicable;
            return;
        }

        DashboardHopperStateVisible = true;
        if (_hopperCapacityKg <= 0)
        {
            DashboardHopperStateValue = UiText.Current.InsufficientData;
            return;
        }

        decimal estimatedStockKg;
        if (lastRefill is not null && consumption.AverageDailyConsumptionKg is { } averageDailyConsumptionKg)
        {
            var daysSinceRefill = today.DayNumber - lastRefill.Date.DayNumber;
            estimatedStockKg = _hopperCapacityKg - averageDailyConsumptionKg * daysSinceRefill;
        }
        else if (lastRefill is null && today == season.StartDate)
        {
            var startEntry = season.Entries.Single(entry => entry.Type == RefillEntryType.SeasonStart);
            estimatedStockKg = startEntry.IsHopperFull
                ? _hopperCapacityKg
                : startEntry.InitialQuantityKg;
        }
        else
        {
            DashboardHopperStateValue = UiText.Current.InsufficientData;
            return;
        }

        estimatedStockKg = Math.Clamp(estimatedStockKg, 0m, _hopperCapacityKg);
        DashboardHopperStateValue = NumericTextFormatter.Format(estimatedStockKg);
        DashboardHopperStateKgVisible = true;
        DashboardHopperStateProgress = (double)(estimatedStockKg / _hopperCapacityKg * 100m);
        DashboardHopperStateProgressVisible = true;
    }

    private async Task RunOperationAsync(Func<Task> action, bool reloadAfterSuccess = true)
    {
        ErrorMessage = string.Empty;
        OperationMessage = string.Empty;
        try
        {
            await action();
            if (reloadAfterSuccess)
            {
                await ReloadAsync();
            }
        }
        catch (BackupFormatException exception)
        {
            ErrorMessage = $"{UiText.Current.Error}: {(exception.IsUnsupportedVersion
                ? UiText.Current.UnsupportedBackupVersion
                : UiText.Current.InvalidBackupFile)}";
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
        catch (Exception exception)
        {
            PelletMonitor.Presentation.App.LogUnexpectedException(exception);
            SetError(exception);
        }
    }

    private void SetError(Exception exception)
    {
        ErrorMessage = $"{UiText.Current.Error}: {exception.Message}";
        OperationMessage = string.Empty;
    }

    private IBackupService GetBackupService()
    {
        return backupService
            ?? throw new InvalidOperationException("The backup service has not been configured.");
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
