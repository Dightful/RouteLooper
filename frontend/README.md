# RouteLooper Android app

RouteLooper helps people explore a route from a chosen location. Pick a travel mode and a target distance, then ask the routing service to find a route on the available roads or paths. A single starting point can be used to generate a loop, which is useful for a run, a ride or a dog walk when you want to try somewhere new.

The app displays the returned route on a map, summarises its distance, estimated duration and elevation, and offers Google Maps and GPX export options.

[Get RouteLooper on Google Play](https://play.google.com/store/apps/details?id=com.routelooper.app)

## Using the app

### Choose a starting point

1. Open the map. If you grant location permission, the app tries to centre the map near your current location.
2. Tap the map to add a waypoint. You can also search for a place and select a suggestion to add it as a pin when the place search service is configured.
3. Add more pins if you want to visit particular places in order. Tap a pin to mark it with a star, then use the back button to remove the highlighted pin. With no highlighted pin, the back button removes the most recent pin.

Centring the map does not add a starting pin. Tap your location or search for it if you want the route to start there.

### Set the route options

- Choose **Run**, **Cycle** or **Drive** with the buttons on the left. These select the foot, bike and car routing profiles respectively.
- Open the distance options using the distance button. Enter a target and choose kilometres, miles or metres, then select **Save**.
- Use **Loop** to request a return to the start when planning with multiple waypoints. A single waypoint uses the backend's round trip generation.
- In Drive mode, **Allow Motorways** can be enabled in the options panel. The app clears this setting when you switch to another mode.

The target is a guide. The available road and path network can make the returned distance differ from the number entered. With multiple waypoints, the required stops can already exceed the target.

### Generate and inspect a route

1. Select **Generate** after adding at least one waypoint.
2. The app draws the returned route in blue and shows distance, estimated duration, elevation gain and elevation loss.
3. Adjust the waypoints or options and select **Regenerate** to request another route.
4. Use **Clear Route** to remove the pins, route line and displayed summary.

Route generation needs a working API connection. If a request fails, the app shows an alert. Check the connection and service configuration before retrying.

## Take the route with you

### Open in Google Maps

After generating a route, select **Open in Maps**. The app opens the Google Maps directions URL returned by the backend. The backend includes the start, destination, intermediate points and travel mode in the link. For a single point loop, it samples points along the generated route to help guide the directions around the loop.

For navigation to begin from your position, set the starting pin to your current location and check the directions in Google Maps. Google Maps calculates its own directions between the supplied points. Its route can differ from the line shown in RouteLooper, and waypoint limits can affect the result.

### Download GPX

When the API returns a GPX file link, **GPX Download** becomes available. The Android app downloads the file and attempts to save it to the device's Downloads folder. You can use the GPX file in compatible mapping, fitness or navigation apps. Downloading can fail if the API is unavailable or Android prevents writing to that folder.

## How the frontend fits together

The Android app is built with .NET MAUI and C#. The routing API lives in [../backend](../backend/README.md) and uses FastAPI and GraphHopper. The app requests a route over HTTP and renders the result on the map.

```mermaid
flowchart LR
    User --> Page["MAUI map screen"]
    Page --> Planner["RoutePlanningService"]
    Planner --> Gateway["IRouteGateway"]
    Gateway -. implemented by .-> HTTP["HttpRouteGateway"]
    HTTP --> API["FastAPI /generate-route"]
    API --> GH["GraphHopper"]
    API -->|"Geometry, metrics and export links"| HTTP
    HTTP --> Page
```

| Area | Responsibility |
| --- | --- |
| `MainPage.xaml` and `MainPage.xaml.cs` | Map, search, pins, options, route summary and export actions. |
| `Domain/` | Waypoints, route requests and results, distance conversion and transport profiles. |
| `Application/` | The route-planning use case and interfaces for routing and place search. |
| `Infrastructure/` | HTTP requests and JSON mapping for the route API. |
| `Models/PinInfo.cs` | Map pin state and highlighting behaviour. |
| `RouteMakerAppLaptop.Tests/` | xUnit tests for domain rules, planning and HTTP response handling. |
| `RouteMakerAppLaptop.AndroidTests/` | Android Espresso test scaffold and its integration notes. |

### Design choices

**Keep route rules close to the data.** `Waypoint` checks that coordinates are finite and within latitude and longitude bounds. `RouteRequest` copies the supplied waypoints and limits motorway use to driving. This catches invalid input before it reaches the API and keeps the request independent of later changes to the UI list.

**Use one distance representation at the API boundary.** The domain converts user units to metres for requests and converts results back for display. This keeps unit arithmetic in one place and makes it straightforward to test.

**Give each transport mode a profile.** `RouteProfileStrategy` maps walking, cycling and driving to the API's foot, bike and car profiles. It also defines navigation mode names. The UI can select a mode while the domain owns the mapping.

**Keep map details near the screen.** `PinInfo` holds the MAUI pin and its highlight state. Route models use coordinates and labels, so the planning layer does not need to depend on MAUI map controls.

**Separate route planning from HTTP.** `RoutePlanningService` calls `IRouteGateway`. The HTTP implementation builds the request, adds the API key header when configured, and converts the response into a `RoutePlan`. Dependency injection in `MauiProgram.cs` connects these pieces. Tests can supply a fake gateway or HTTP handler without contacting the live service.

**Separate the mobile app from routing infrastructure.** FastAPI handles the route request and GraphHopper supplies routing over the mapped network. The backend produces GPX and Google Maps links. This lets the app focus on interaction and display while routing and map data can be maintained independently.

The map screen currently owns much of the interaction logic in its code-behind. As the screen grows, moving state and actions into a view model could make those interactions easier to test.

## Build and configuration

The project currently targets Android with `net9.0-android36.0`. To build it, install the .NET 9 SDK, .NET MAUI Android workload and Android SDK platform 36. Visual Studio with .NET MAUI support can deploy to an Android emulator or device.

From this folder, open `RouteMakerAppLaptop.sln` in Visual Studio, select an Android target and run the app once the configuration below is in place.

### API and map configuration

- The Android map manifest expects a Google Maps key supplied through the `GoogleMapsApiKey` build property.
- `RouteApiSettings` reads `ROUTE_API_BASE_URL` and `ROUTE_API_KEY` from the process environment. The route gateway sends the latter as `X-API-Key` when present.
- Place search is registered using `GOOGLE_MAPS_API_KEY`. The current checkout references `HttpPlaceSearchService` in `MauiProgram.cs` but does not include its implementation. Restore or implement that service before building the app.

Android apps do not automatically inherit environment variables from your development terminal. Supply configuration through an appropriate Android development configuration and confirm that the running app receives it. Keep credentials out of source control and restrict Google Maps keys to the intended application. A shared key included in a distributed mobile app can be extracted.

Some startup probes and GPX URL construction currently use the deployed API address directly. When using a local backend, those paths also need to be configured to point at it. An Android emulator can usually reach a host service through `10.0.2.2`, while a physical device needs a reachable host address.

See the [backend README](../backend/README.md) for FastAPI and GraphHopper setup. The backend requires an accepted API key and GraphHopper map data for route generation.

## Automated tests

From this folder, run the portable xUnit suite with

```powershell
dotnet test RouteMakerAppLaptop.Tests/RouteMakerAppLaptop.Tests.csproj
```

These tests cover coordinate validation, distance conversion, profile mapping, planning through a fake gateway and HTTP response handling. They do not require the production API. The [Android test scaffold](RouteMakerAppLaptop.AndroidTests/README.md) explains the additional device integration needed for Espresso tests.
