using Microsoft.Maui.Controls;
using System.Diagnostics;
using RouteMakerAppLaptop.Application;
namespace RouteMakerAppLaptop
{
    public partial class App : Microsoft.Maui.Controls.Application
    {
        public App(RoutePlanningService routePlanningService, IPlaceSearchService placeSearchService)
        {
            InitializeComponent();

            MainPage = new NavigationPage(new MainPage(routePlanningService, placeSearchService));
            _ = SendProbeAsync();
        }


        

        private async Task SendProbeAsync()
        {
            try
            {
                using var http = new HttpClient
                {
                    Timeout = TimeSpan.FromSeconds(5)
                };

                var response = await http.GetAsync(
                    "https://fast-api.proudsmoke-d18b362c.swedencentral.azurecontainerapps.io/probe"
                );

                Debug.WriteLine($"Probe status: {response.StatusCode}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Probe failed: " + ex.Message);
                // Intentionally swallowed – app should not fail on probe
            }
        }

}
}
