using System.Diagnostics;
using System.Text.Json;
using RouteMakerAppLaptop.Models;
using RouteMakerAppLaptop.Application;
using RouteMakerAppLaptop.Domain;
using RouteMakerAppLaptop.Infrastructure;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps; // Location
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System.Runtime.CompilerServices;
using static System.Net.Mime.MediaTypeNames;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using System.Text;
#if ANDROID
using AndroidX.Core.View;
#endif


namespace RouteMakerAppLaptop
{

    public partial class MainPage : ContentPage
    {
        // Replace with your Google API key
        private static readonly string apiKey = Environment.GetEnvironmentVariable("GOOGLE_MAPS_API_KEY") ?? string.Empty;
        private readonly RoutePlanningService _routePlanningService;
        private readonly IPlaceSearchService _placeSearchService;

        private readonly List<PinInfo> _pins = new();
        private string _transportMode;
        private const string OpenMapsHintShownKey = "open_maps_hint_shown";
        //private bool _motorway;
        //private bool _aRoad;
        //private bool _bRoad;
        private bool _suppressTextChanged;
        private bool _suppressMotorwayChanged;
        private bool _loopRoute = true;
        //private double? _targetElevationChange;   // always stored internally in meters
        private double? _targetDistance;          // always stored internally in meters
        private Polyline _routeLine;
        JObject data;
        private bool _routeGenerated = false;
        private bool ApiReady = false;
        private DateTime ApiLastProbeTime;
        private string _selectedDistanceUnit = "Meters";
        private bool _allowMotorways = false;
        private string _gpxDownloadUrl = null;


        public MainPage(RoutePlanningService routePlanningService, IPlaceSearchService placeSearchService)
        {
            _routePlanningService = routePlanningService ?? throw new ArgumentNullException(nameof(routePlanningService));
            _placeSearchService = placeSearchService ?? throw new ArgumentNullException(nameof(placeSearchService));
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            LoadOptionsFromPreferences();


            OpenInMapsButton.BackgroundColor = Color.FromArgb("#808080");
            _transportMode = "foot";

            ((Frame)RunButton.Parent).BackgroundColor = Color.FromArgb("#3965c1");

        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

#if ANDROID
            ApplyAndroidNavBarInset();
#endif

            _ = StartApiWarmup();

            await CenterMapOnUserLocationAsync();


        }

#if ANDROID
        private void ApplyAndroidNavBarInset()
        {
            var activity = Platform.CurrentActivity;
            var decorView = activity?.Window?.DecorView;
            if (decorView == null)
                return;

            var rootInsets = ViewCompat.GetRootWindowInsets(decorView);
            var navBarInsets = rootInsets?.GetInsets(WindowInsetsCompat.Type.NavigationBars());
            if (navBarInsets == null)
                return;

            double density = DeviceDisplay.MainDisplayInfo.Density;
            double navBarHeightDp = navBarInsets.Bottom / density;

            // Base bottom margin (62) plus whatever the OS reports for its
            // nav bar right now — 0-ish for gesture nav, taller for 3-button nav.
            BottomButtonsRow.Margin = new Thickness(2, 0, 0, 62 + navBarHeightDp);
        }
#endif

        private async Task StartApiWarmup()
        {
            Debug.WriteLine("Starting API warmup...");

            while (!ApiReady)
            {
                await ProbeApiOnStartup();

                if (!ApiReady)
                {
                    Debug.WriteLine("API not ready yet, retrying...");
                    await Task.Delay(3000); // retry every 3 seconds
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(62));

            Debug.WriteLine("API is ready.");

            MainThread.BeginInvokeOnMainThread(() =>
            {
                LoadingSpinner.IsRunning = false;
                ApiLoadingContainer.IsVisible = false;
            });
        }

        private async Task<bool> ProbeApiOnStartup()
        {
            try
            {
                using var client = new HttpClient();
                var routeKey = Environment.GetEnvironmentVariable("ROUTE_API_KEY");
                if (!string.IsNullOrWhiteSpace(routeKey)) client.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", routeKey);

                // Very lightweight call just to warm the container
                var url = "https://fast-api.proudsmoke-d18b362c.swedencentral.azurecontainerapps.io/probe";
                var response = await client.GetAsync(url);

                ApiReady = response.IsSuccessStatusCode;
                ApiLastProbeTime = DateTime.Now;

                Debug.WriteLine($"Probe result: {ApiReady}");

                return ApiReady;
            }
            catch
            {

                ApiReady = false;
                return false;
            }
        }

        private async Task CenterMapOnUserLocationAsync()
        {
            try
            {
                // Ask for permission first
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                {
                    status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                }

                if (status != PermissionStatus.Granted)
                {
                    Debug.WriteLine("Location permission not granted.");
                    return;
                }

                // Try to get last known location first
                var location = await Geolocation.Default.GetLastKnownLocationAsync();

                if (location == null)
                {
                    // If not available, get a fresh reading
                    location = await Geolocation.Default.GetLocationAsync(
                        new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10))
                    );
                }

                if (location != null)
                {
                    var mapSpan = MapSpan.FromCenterAndRadius(
                        new Location(location.Latitude, location.Longitude),
                        Distance.FromKilometers(5));

                    Map.MoveToRegion(mapSpan);

                }
                else
                {
                    Debug.WriteLine("Unable to get location.");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting location: {ex.Message}");
            }
        }

        private void HideSuggestions()
        {
            SuggestionsList.ItemsSource = null;
            SuggestionsList.SelectedItem = null;
            SuggestionsFrame.IsVisible = false;
            SuggestionsList.IsVisible = false;
        }

        private void OnSearchEntryUnfocused(object sender, FocusEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchEntry.Text))
            {
                ClearSearchButton.IsVisible = false;
                SuggestionsFrame.IsVisible = false;
            }

            HideSuggestions();
        }

        #region Search & Suggestions


        private void OnClearSearchClicked(object sender, EventArgs e)
        {
            SearchEntry.Text = string.Empty;

            SuggestionsList.ItemsSource = null;
            SuggestionsFrame.IsVisible = false;

            ClearSearchButton.IsVisible = false;
        }


        private async void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            ClearSearchButton.IsVisible = !string.IsNullOrWhiteSpace(e.NewTextValue);

            if (string.IsNullOrWhiteSpace(e.NewTextValue))
            {
                SuggestionsList.ItemsSource = null;
                SuggestionsFrame.IsVisible = false;
                return;
            }

            if (_suppressTextChanged)
                return;

            string text = e.NewTextValue?.Trim() ?? "";

            // ✅ If empty → hide everything immediately
            if (string.IsNullOrEmpty(text))
            {
                HideSuggestions();
                return;
            }

            try
            {
                var suggestions = await GetPlaceAutoCompleteAsync(text);

                if (suggestions == null || suggestions.Count == 0)
                {
                    HideSuggestions();
                    return;
                }

                SuggestionsList.ItemsSource = suggestions;
                SuggestionsFrame.IsVisible = true;
                SuggestionsList.IsVisible = true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                HideSuggestions();
            }
        }



        private async Task<List<string>> GetPlaceAutoCompleteAsync(string input)
        {
            return (await _placeSearchService.SuggestAsync(input)).ToList();
        }
        private async void OnSuggestionSelected(object sender, SelectedItemChangedEventArgs e)
        {
            if (e.SelectedItem == null)
                return;

            _suppressTextChanged = true;

            string selectedText = e.SelectedItem.ToString();

            // Hide suggestions
            SuggestionsList.SelectedItem = null;
            SuggestionsList.ItemsSource = null;
            SuggestionsFrame.IsVisible = false;

            // Clear search bar
            SearchEntry.Text = string.Empty;

            _suppressTextChanged = false;

            // ✅ Force keyboard to close (Android)
            SearchEntry.Unfocus();

            // Geocode + add pin
            var (lat, lng) = await GeocodeAsync(selectedText);
            AddPin(lat, lng, selectedText);
            ResetGenerateButton();

            Map.MoveToRegion(
                MapSpan.FromCenterAndRadius(
                    new Location(lat, lng),
                    Distance.FromKilometers(5)
                )
            );
        }




        private async Task<(double lat, double lng)> GeocodeAsync(string address)
        {
            var result = await _placeSearchService.GeocodeAsync(address);
            return (result.Latitude, result.Longitude);
        }
        #endregion

        private void OnLoopToggleChanged(object sender, CheckedChangedEventArgs e)
        {
            _loopRoute = e.Value;
        }


        string FormatTimeDetailed(double seconds)
        {
            double totalMinutes = seconds / 60.0;
            int mins = (int)Math.Round(totalMinutes);

            // Under 60 minutes → minutes only
            if (mins < 60)
                return $"{mins} min";

            // 60+ minutes → hours + minutes
            int hours = mins / 60;
            int remainingMins = mins % 60;

            if (remainingMins == 0)
                return $"{hours}h";

            return $"{hours}h {remainingMins}m";
        }




        #region Map Pins

        private void ResetGenerateButton()
        {
            GenerateButton.Text = "Generate";
            _routeGenerated = false;
            _gpxDownloadUrl = null;
            GpxDownloadButton.IsEnabled = false;
            GpxDownloadFrame.BackgroundColor = Color.FromArgb("#808080");
        }

        private void OnMapClicked(object sender, MapClickedEventArgs e)
        {
            AddPin(e.Location.Latitude, e.Location.Longitude, $"Waypoint {_pins.Count + 1}");
            ResetGenerateButton();
        }

        private void AddPin(double lat, double lng, string label)
        {
            var pin = new Pin { Label = label, Location = new Location(lat, lng), Type = PinType.Place };
            pin.MarkerClicked += OnPinClicked;
            Map.Pins.Add(pin);
            _pins.Add(new PinInfo(pin, lat, lng));
        }

        private void OnPinClicked(object sender, PinClickedEventArgs e)
        {
            e.HideInfoWindow = true;
            if (sender is not Pin pin) return;
            var info = _pins.FirstOrDefault(p => p.Pin == pin);
            if (info == null) return;
            info.ToggleHighlight();
        }

        private void OnBackButtonClicked(object sender, EventArgs e)
        {
            if (!_pins.Any())
                return;

            // ✅ 1. Remove highlighted pin first (if any)
            var highlighted = _pins.FirstOrDefault(p => p.IsHighlighted);

            if (highlighted != null)
            {
                Map.Pins.Remove(highlighted.Pin);
                _pins.Remove(highlighted);
                ResetGenerateButton();
                return;
            }

            // ✅ 2. Otherwise remove last waypoint (works for map + suggestions)
            var last = _pins.Last();
            Map.Pins.Remove(last.Pin);
            _pins.Remove(last);
            ResetGenerateButton();
        }


        private void OnResetLocationsClicked(object sender, EventArgs e)
        {
            OpenInMapsButton.IsEnabled = false;
            OpenInMapsButton.BackgroundColor = Color.FromArgb("#808080");
            GpxDownloadButton.IsEnabled = false;
            GpxDownloadFrame.BackgroundColor = Color.FromArgb("#808080");

            foreach (var p in _pins)
                Map.Pins.Remove(p.Pin);

            _pins.Clear();

            if (_routeLine != null)
                Map.MapElements.Remove(_routeLine);

            // ✅ Hide route info
            RouteInfoFrame.IsVisible = false;

            ResetGenerateButton();
        }

        #endregion

        #region Transport Mode

        private void OnTransportModeClicked(object sender, EventArgs e)
        {
            if (sender is not ImageButton btn) return;

            _transportMode = btn == RunButton ? "foot"
                            : btn == CycleButton ? "bike"
                            : "car";

            // Colors
            Color defaultColor = Color.FromArgb("#808080");
            Color selectedColor = Color.FromArgb("#3965c1");

            // Reset all
            ((Frame)RunButton.Parent).BackgroundColor = defaultColor;
            ((Frame)CycleButton.Parent).BackgroundColor = defaultColor;
            ((Frame)DriveButton.Parent).BackgroundColor = defaultColor;

            // Highlight selected
            ((Frame)btn.Parent).BackgroundColor = selectedColor;

            // Motorway checkbox: only enabled for car mode
            bool isCar = _transportMode == "car";
            MotorwayCheckBox.IsEnabled = isCar;
            if (!isCar)
            {
                _suppressMotorwayChanged = true;
                MotorwayCheckBox.IsChecked = false;
                _suppressMotorwayChanged = false;
                _allowMotorways = false;
            }
        }


        #endregion

        #region Options Panel

        private bool _isPanelVisible;

        private async void OnOptionsClicked(object sender, EventArgs e)
        {
            if (_isPanelVisible) return;
            _isPanelVisible = true;

            // Load existing values
            // TargetElevationEntry.Text = _targetElevationChange?.ToString() ?? "";
            TargetDistanceEntry.Text = _targetDistance?.ToString() ?? "";


            // Show overlay and panel with animation
            Overlay.IsVisible = true;
            SlidePanel.IsVisible = true;
            await Task.WhenAll(
                Overlay.FadeTo(1, 250, Easing.CubicOut),
                SlidePanel.FadeTo(1, 250, Easing.CubicOut),
                SlidePanel.ScaleTo(1, 250, Easing.CubicOut)
            );
        }


        private async void OnSaveOptionsClicked(object sender, EventArgs e)
        {
            //_motorway = MotorwayCheck.IsChecked;
            //_aRoad = ARoadCheck.IsChecked;
            //_bRoad = BRoadCheck.IsChecked;

            // ✅ Validate Elevation Input
            //if (!double.TryParse(TargetElevationEntry.Text, out double elevationValue))
            //{
            //    await DisplayAlert("Invalid Input", "Please enter a valid elevation number.", "OK");
            //    return;
            //}



            //_targetElevationChange = elevationValue;

            // ✅ Validate Distance Input
            if (!double.TryParse(TargetDistanceEntry.Text, out double distanceValue))
            {
                await DisplayAlert("Invalid Input", "Please enter a valid distance number.", "OK");
                return;
            }


            _targetDistance = distanceValue;

            // ✅ Save Values (Meters Only)
            //Microsoft.Maui.Storage.Preferences.Set("target_elev_change", (_targetElevationChange.ToString()));
            Microsoft.Maui.Storage.Preferences.Set("target_distance", (_targetDistance.ToString()));
            //Microsoft.Maui.Storage.Preferences.Set("route_motorway", _motorway);
            //Microsoft.Maui.Storage.Preferences.Set("route_a", _aRoad);
            //Microsoft.Maui.Storage.Preferences.Set("route_b", _bRoad);

            if (!_isPanelVisible) return;
            _isPanelVisible = false;

            // ✅ Animate Panel Close
            await Task.WhenAll(
                Overlay.FadeTo(0, 200, Easing.CubicIn),
                SlidePanel.FadeTo(0, 200, Easing.CubicIn),
                SlidePanel.ScaleTo(0.8, 200, Easing.CubicIn)
            );

            SlidePanel.IsVisible = false;
            Overlay.IsVisible = false;
        }


        private void LoadOptionsFromPreferences()
        {
            //var elev = Preferences.Get("target_elev_change", "");
            //if (double.TryParse(elev, out var e)) _targetElevationChange = e;

            var dist = Preferences.Get("target_distance", "");
            if (double.TryParse(dist, out var d)) _targetDistance = d;


            // Default is 5 km → convert to meters
            _targetDistance = 2;
            TargetDistanceEntry.Text = "2";
            DistanceUnitPicker.SelectedIndex = 1; // "Kilometers"


        }

        #endregion

        #region Create Route



        private List<Location> ExtractRoutePoints(JObject data)
        {
            var pointsReceived = new List<Location>();

            var routeArray = data["route"] as JArray;
            if (routeArray == null)
                return pointsReceived;

            foreach (var point in routeArray)
            {
                double longitude = point[0]!.Value<double>();
                double latitude = point[1]!.Value<double>();

                var location = new Location(latitude, longitude)
                {

                };

                pointsReceived.Add(location);
            }

            return pointsReceived;
        }

        private void OnLoopSwitchToggled(object sender, ToggledEventArgs e)
        {
            _loopRoute = e.Value;
        }

        private void OnMotorwayCheckBoxChanged(object sender, CheckedChangedEventArgs e)
        {
            if (_suppressMotorwayChanged) return;
            _allowMotorways = _transportMode == "car" && e.Value;
        }



        private async void OnGenerateClicked(object sender, EventArgs e)
        {
            if (_pins.Count == 0)
            {
                await DisplayAlert("No Waypoints", "Add at least one point before generating a route.", "OK");
                return;
            }

            try
            {
                var mode = _transportMode switch
                {
                    "foot" => TransportMode.Walking,
                    "bike" => TransportMode.Cycling,
                    "car" => TransportMode.Driving,
                    _ => throw new InvalidOperationException("Choose a transport mode.")
                };
                var unit = DistanceUnitPicker.SelectedItem?.ToString() switch
                {
                    "Kilometers" => DistanceUnit.Kilometers,
                    "Miles" => DistanceUnit.Miles,
                    "Feet" => DistanceUnit.Feet,
                    _ => DistanceUnit.Meters
                };
                var targetDistance = double.TryParse(TargetDistanceEntry.Text, out var distance)
                    ? unit.ToMeters(distance)
                    : (double?)null;
                var waypoints = _pins.Select(pin => new Waypoint(pin.Latitude, pin.Longitude, pin.Pin.Label)).ToArray();
                var request = new RouteRequest(waypoints, mode, _loopRoute, targetDistance, _allowMotorways);
                var plan = await _routePlanningService.GenerateAsync(request);

                _selectedDistanceUnit = unit.ToString();
                DistanceLabel.Text = $"Distance: {unit.FromMeters(plan.DistanceMeters):F2} {unit.Abbreviation()}";
                DurationLabel.Text = $"Duration: {FormatTimeDetailed(plan.DurationSeconds)}";
                ElevationGainLabel.Text = $"Elevation gain (m): {plan.ElevationGainMeters:F1}";
                ElevationLossLabel.Text = $"Elevation loss (m): {plan.ElevationLossMeters:F1}";
                RouteInfoFrame.IsVisible = true;
                OpenInMapsButton.IsEnabled = true;
                OpenInMapsButton.BackgroundColor = Color.FromArgb("#31aa51");

                _gpxDownloadUrl = string.IsNullOrWhiteSpace(plan.GpxPath)
                    ? null
                    : new Uri(new Uri(RouteApiSettings.DefaultBaseAddress), plan.GpxPath.TrimStart('/')).ToString();
                GpxDownloadButton.IsEnabled = _gpxDownloadUrl != null;
                GpxDownloadFrame.BackgroundColor = _gpxDownloadUrl != null
                    ? Color.FromArgb("#31aa51")
                    : Color.FromArgb("#808080");

                data = new JObject
                {
                    ["distance_m"] = plan.DistanceMeters,
                    ["duration_s"] = plan.DurationSeconds,
                    ["elevation_gain_m"] = plan.ElevationGainMeters,
                    ["elevation_loss_m"] = plan.ElevationLossMeters,
                    ["gpx_file_url"] = plan.GpxPath,
                    ["gmaps_url"] = plan.GoogleMapsUrl,
                    ["route"] = new JArray(plan.Geometry.Select(point =>
                        new JArray(point.Longitude, point.Latitude)))
                };

                DrawRouteOnMap(plan.Geometry.Select(point => new Location(point.Latitude, point.Longitude)).ToList());
                _routeGenerated = true;
                GenerateButton.Text = "Regenerate";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Route generation failed: {ex}");
                await DisplayAlert("Route Failed", "The route could not be generated. Check your connection and try again.", "OK");
            }
        }
        private async void OnGpxDownloadClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_gpxDownloadUrl))
            {
                await DisplayAlert("Not Available", "Please generate a route first.", "OK");
                return;
            }

            try
            {
                using var client = new HttpClient();
                var routeKey = Environment.GetEnvironmentVariable("ROUTE_API_KEY");
                if (!string.IsNullOrWhiteSpace(routeKey)) client.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", routeKey);

                var bytes = await client.GetByteArrayAsync(_gpxDownloadUrl);

                // Save to the user's Downloads folder (or app cache on Android)
                string fileName = _gpxDownloadUrl.Split('/').Last();

#if ANDROID
                var downloadsPath = Android.OS.Environment.GetExternalStoragePublicDirectory(
                    Android.OS.Environment.DirectoryDownloads).AbsolutePath;
                string filePath = System.IO.Path.Combine(downloadsPath, fileName);
                await System.IO.File.WriteAllBytesAsync(filePath, bytes);

                // Notify media scanner so it appears in Files app
                Android.Media.MediaScannerConnection.ScanFile(
                    Android.App.Application.Context,
                    new[] { filePath }, null, null);
#else
                string filePath = System.IO.Path.Combine(
                    System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
                    fileName);
                await System.IO.File.WriteAllBytesAsync(filePath, bytes);
#endif

                await DisplayAlert("Downloaded", $"GPX file saved to your Downloads folder:\n{fileName}", "OK");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("GPX download error: " + ex.Message);
                await DisplayAlert("Download Failed", "Could not download the GPX file. Please try again.", "OK");
            }
        }

        private async void OnOpenInMapsClicked(object sender, EventArgs e)
        {


            if (!_routeGenerated)
            {
                await DisplayAlert(
                    "Route Not Generated",
                    "You need to generate a route first.",
                    "OK"
                );
                return; // ❌ Stop Open Maps from running
            }

            bool hintShown = Preferences.Get(OpenMapsHintShownKey, false);

            if (!hintShown)
            {
                await DisplayAlert(
                    "Navigation Tip",
                    "If you want the route to enter guidance mode automatically, " +
                    "your starting pin must be set to your current location.",
                    "Got it"
                );

                Preferences.Set(OpenMapsHintShownKey, true);
            }

            string gmapsUrl = data["gmaps_url"]?.ToString();
            await Launcher.OpenAsync(gmapsUrl);
        }


        private async Task OpenRouteInGoogleMapsAsync()
        {
            if (_pins.Count == 0)
            {
                await DisplayAlert("No Route", "Please add at least one waypoint.", "OK");
                return;
            }

            if (string.IsNullOrEmpty(_transportMode))
            {
                await DisplayAlert("Transport Mode Required", "Please choose Run, Cycle, or Drive.", "OK");
                return;
            }

            var points = _pins
    .Select(p => new Location(p.Latitude, p.Longitude))
    .ToList();

            if (_loopRoute && points.Count > 1)
            {
                points.Add(new Location(points.First().Latitude, points.First().Longitude));
            }



            // ✅ Origin = My Location (Google Maps app understands this)
            string origin = "Current+Location";

            // ✅ Destination = last pin
            string destination = $"{points.Last().Latitude},{points.Last().Longitude}";

            // ✅ Waypoints (Google Maps App prefers `|`)
            string waypointParam = string.Join("|",
                points.Take(points.Count - 1).Select(p => $"{p.Latitude},{p.Longitude}")
            );

            // ✅ Transport mode for app scheme
            string travelMode = _transportMode switch
            {
                "foot" => "walking",
                "bike" => "bicycling",
                _ => "driving"
            };

            // ✅ Build Google Maps app URL (NOT the browser URL)
            string url = $"comgooglemaps://?saddr={origin}&daddr={destination}";

            if (!string.IsNullOrEmpty(waypointParam))
                url += $"&waypoints={waypointParam}";

            url += $"&directionsmode={travelMode}";

            Debug.WriteLine("Launching Google Maps App with:");
            Debug.WriteLine(url);

            try
            {
                await Launcher.OpenAsync(url);
            }
            catch
            {
                // ✅ Fallback: open browser version if Google Maps isn’t installed
                string browserUrl = "https://www.google.com/maps/dir/?api=1" +
                                    $"&origin={origin}" +
                                    $"&destination={destination}" +
                                    $"&travelmode={travelMode}";

                if (!string.IsNullOrEmpty(waypointParam))
                    browserUrl += $"&waypoints={waypointParam}";

                await Launcher.OpenAsync(browserUrl);
            }
        }

        private void DrawRouteOnMap(List<Location> routePoints)
        {
            // Remove previous route if exists
            if (_routeLine != null)
                Map.MapElements.Remove(_routeLine);

            _routeLine = new Polyline
            {
                StrokeColor = Colors.DeepSkyBlue,
                StrokeWidth = 8,
            };

            foreach (var p in routePoints)
                _routeLine.Geopath.Add(p);

            Map.MapElements.Add(_routeLine);



            // Center map on route
            if (routePoints.Count > 0)
            {
                var first = routePoints.First();
                Map.MoveToRegion(
                    MapSpan.FromCenterAndRadius(first, Distance.FromKilometers(3))
                );
            }
        }



        private async Task<string> GetEncodedPolylineAsync(List<Location> points)
        {
            try
            {
                // Build waypoints
                string waypoints = string.Join("|",
                    points.Skip(1).SkipLast(1)
                          .Select(p => $"{p.Latitude},{p.Longitude}")
                );

                string origin = $"{points.First().Latitude},{points.First().Longitude}";
                string destination = $"{points.Last().Latitude},{points.Last().Longitude}";

                string travelMode = _transportMode switch
                {
                    "foot" => "walking",
                    "bike" => "bicycling",
                    "car" => "driving",
                    _ => "driving"
                };

                string url =
                    $"https://maps.googleapis.com/maps/api/directions/json?" +
                    $"origin={origin}&destination={destination}" +
                    $"&mode={travelMode}&key={apiKey}";

                if (!string.IsNullOrEmpty(waypoints))
                    url += $"&waypoints={waypoints}";

                using var http = new HttpClient();
                var json = await http.GetStringAsync(url);

                using var doc = JsonDocument.Parse(json);

                var routes = doc.RootElement.GetProperty("routes");
                if (routes.GetArrayLength() == 0)
                    return null;

                return routes[0]
                    .GetProperty("overview_polyline")
                    .GetProperty("points")
                    .GetString();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Polyline error: " + ex.Message);
                return null;
            }
        }

        private List<Location> DecodePolyline(string encoded)
        {
            var poly = new List<Location>();
            int index = 0, len = encoded.Length;
            int lat = 0, lng = 0;

            while (index < len)
            {
                int b, shift = 0, result = 0;

                do
                {
                    b = encoded[index++] - 63;
                    result |= (b & 0x1f) << shift;
                    shift += 5;
                } while (b >= 0x20);

                int dlat = ((result & 1) != 0 ? ~(result >> 1) : (result >> 1));
                lat += dlat;

                shift = 0;
                result = 0;

                do
                {
                    b = encoded[index++] - 63;
                    result |= (b & 0x1f) << shift;
                    shift += 5;
                } while (b >= 0x20);

                int dlng = ((result & 1) != 0 ? ~(result >> 1) : (result >> 1));
                lng += dlng;

                poly.Add(new Location(lat / 1E5, lng / 1E5));
            }

            return poly;
        }


        #endregion
    }
}


