using Microsoft.Extensions.Logging;
using RouteMakerAppLaptop.Application;
using RouteMakerAppLaptop.Infrastructure;
using Microsoft.Maui.Controls.Compatibility;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;

namespace RouteMakerAppLaptop
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseMauiMaps() 
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Optional but recommended if you added CommunityToolkit.Maui
            // builder.UseMauiCommunityToolkit();

            var routeSettings = RouteApiSettings.FromEnvironment();
            builder.Services.AddSingleton(routeSettings);
            builder.Services.AddSingleton(new HttpClient());
            builder.Services.AddSingleton<IRouteGateway, HttpRouteGateway>();
            builder.Services.AddSingleton<RoutePlanningService>();
            builder.Services.AddSingleton<IPlaceSearchService>(_ =>
                new HttpPlaceSearchService(new HttpClient(),
                    Environment.GetEnvironmentVariable("GOOGLE_MAPS_API_KEY")));

            return builder.Build();
        }
    }
}
