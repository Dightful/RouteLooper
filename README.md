# RouteLooper

[![RouteLooper CI](https://github.com/Dightful/RouteLooper/actions/workflows/ci.yml/badge.svg)](https://github.com/Dightful/RouteLooper/actions/workflows/ci.yml)

RouteLooper is a published route-planning application made up of an Android app, in C#, and a route-generation API, in python. The app lets users choose a starting point, transport mode, and target distance, then displays a generated route and provides route export and navigation links.
The app creates circular routes from a single waypoint, following roads and paths without repeating sections and matching your selected distance. It’s great for dog walkers, cyclists, and anyone looking for fresh scenery on their routes!

Link to Google Play Store: https://play.google.com/store/apps/details?id=com.routelooper.app&pcampaignid=web_share

Note: Due to API keys being redacted this appplication will not run if compiled. 

## Repository layout

- `frontend/` — .NET MAUI Android app, its domain and application layers, and automated tests.
- `backend/` — FastAPI route-generation service and GraphHopper configuration.
- `README.md` — Overview of the system and how the two components fit together.

## How the app and API connect

The Android app sends route requests to the FastAPI service:

1. The user selects route options in the app.
2. The app sends a `POST /generate-route` request with the waypoints, travel profile, target distance, loop setting, and motorway preference.
3. The API validates the request and asks GraphHopper for road or path routing.
4. The API returns route coordinates, distance, duration, elevation data, a GPX file URL, and a Google Maps link.
5. The app displays the route and makes the returned links available to the user.

The API expects an `X-API-Key` header. The app and API must be configured to use the same API service and authentication setup.

```mermaid
flowchart LR
    User --> App["Android app (.NET MAUI)"]
    App -->|"POST /generate-route"| API["FastAPI backend"]
    API -->|"routing request"| GH["GraphHopper"]
    API -->|"route, elevation, GPX, Maps link"| App

```

## CI and release candidates

The [CI and release guide](CI-CD.md) explains the GitHub Actions checks and versioned release candidates.
