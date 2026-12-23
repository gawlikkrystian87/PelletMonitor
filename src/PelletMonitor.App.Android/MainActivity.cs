using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;

namespace PelletMonitor.App.Android;

[Activity(
    Label = "PelletMonitor",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
}
