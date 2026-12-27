using Microsoft.EntityFrameworkCore;
using PelletMonitor.Application;
using PelletMonitor.Domain;
using PelletMonitor.Infrastructure;
using PelletMonitor.Presentation.ViewModels;

namespace PelletMonitor.Application.Tests;

public sealed class MainViewNavigationTests
{
    [Fact]
    public void SelectSeasonCommandChangesSelectedSeason()
    {
        var options = new DbContextOptionsBuilder<PelletMonitorDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        using var dbContext = new PelletMonitorDbContext(options);
        var viewModel = new MainViewModel(new SeasonManagementService(new UnitOfWork(dbContext)));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var endDate = today.AddDays(-1);
        var season = new PelletMonitor.Domain.Season(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Winter",
            today.AddDays(-2));
        season.AddEntry(RefillEntry.SeasonStart(Guid.NewGuid(), season.Id, season.StartDate));
        season.AddEntry(RefillEntry.SeasonEnd(Guid.NewGuid(), season.Id, endDate, 1, 15));
        viewModel.Seasons.Add(season);
        var navigationItem = new SeasonNavigationItemViewModel(season);
        viewModel.SeasonNavigationItems.Add(navigationItem);

        Assert.True(viewModel.SelectSeasonCommand.CanExecute(season));

        viewModel.SelectSeasonCommand.Execute(season);

        Assert.Same(season, viewModel.SelectedSeason);
        Assert.False(navigationItem.IsActive);
        Assert.True(navigationItem.IsSelected);
        Assert.False(viewModel.SelectSeasonCommand.CanExecute(season));
    }

    [Fact]
    public void NavigationSwitchesBetweenAllScreensAndShowsPlatformAppropriateNavigation()
    {
        var options = new DbContextOptionsBuilder<PelletMonitorDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        using var dbContext = new PelletMonitorDbContext(options);
        var viewModel = new MainViewModel(new SeasonManagementService(new UnitOfWork(dbContext)))
        {
            HasSelectedSeason = true,
            HopperManagementVisible = true
        };

        Assert.True(viewModel.DashboardScreenVisible);
        Assert.False(viewModel.SelectedSeasonDetailsVisible);
        Assert.Equal(viewModel.IsAndroid, viewModel.ShowAndroidNavigation);
        Assert.Equal(viewModel.IsDesktop, viewModel.ShowDesktopNavigation);

        AssertScreen(viewModel.NavigateToSeasonsCommand, viewModel, MainScreen.Seasons);
        Assert.True(viewModel.SelectedSeasonDetailsVisible);
        Assert.False(viewModel.EntryManagementVisible);

        AssertScreen(viewModel.NavigateToEntriesCommand, viewModel, MainScreen.Entries);
        Assert.False(viewModel.SelectedSeasonDetailsVisible);
        Assert.True(viewModel.EntryManagementVisible);

        AssertScreen(viewModel.NavigateToStatisticsCommand, viewModel, MainScreen.Statistics);
        AssertScreen(viewModel.NavigateToSettingsCommand, viewModel, MainScreen.Settings);
        AssertScreen(viewModel.NavigateToDashboardCommand, viewModel, MainScreen.Dashboard);
    }

    private static void AssertScreen(
        System.Windows.Input.ICommand command,
        MainViewModel viewModel,
        MainScreen expectedScreen)
    {
        command.Execute(null);

        Assert.Equal(expectedScreen, viewModel.CurrentScreen);
        Assert.Equal(expectedScreen == MainScreen.Dashboard, viewModel.DashboardScreenVisible);
        Assert.Equal(expectedScreen == MainScreen.Seasons, viewModel.SeasonsScreenVisible);
        Assert.Equal(expectedScreen == MainScreen.Entries, viewModel.EntriesScreenVisible);
        Assert.Equal(expectedScreen == MainScreen.Statistics, viewModel.StatisticsScreenVisible);
        Assert.Equal(expectedScreen == MainScreen.Settings, viewModel.SettingsScreenVisible);
    }
}
