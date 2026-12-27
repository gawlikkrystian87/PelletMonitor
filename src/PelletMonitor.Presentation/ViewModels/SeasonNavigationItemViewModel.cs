using CommunityToolkit.Mvvm.ComponentModel;
using PelletMonitor.Domain;

namespace PelletMonitor.Presentation.ViewModels;

public sealed class SeasonNavigationItemViewModel(Season season) : ObservableObject
{
    private bool _isSelected;

    public Guid Id => season.Id;

    public string Name => season.Name;

    public bool IsActive => season.IsActive;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public Season Season => season;
}
