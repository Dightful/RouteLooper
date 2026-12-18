using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
namespace RouteMakerAppLaptop
{
    [Activity(
        Theme = "@style/Maui.SplashTheme",
        MainLauncher = true,
        ConfigurationChanges = ConfigChanges.ScreenSize
                            | ConfigChanges.Orientation
                            | ConfigChanges.UiMode
                            | ConfigChanges.ScreenLayout
                            | ConfigChanges.SmallestScreenSize
                            | ConfigChanges.Density
    )]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // Change the Android status bar colour
            if (OperatingSystem.IsAndroidVersionAtLeast(21)) // Lollipop
            {
                Window.SetStatusBarColor(Android.Graphics.Color.ParseColor("#E4F5E8"));
            }

            // Set dark icons for visibility (LightStatusBar means dark text/icons)
            if (OperatingSystem.IsAndroidVersionAtLeast(23)) // M
            {
                Window.DecorView.SystemUiFlags = SystemUiFlags.LightStatusBar;
            }

            // OPTIONAL: Change bottom navigation bar too
            // Window.SetNavigationBarColor(Android.Graphics.Color.ParseColor("#E4F5E8"));
        }
    }
}