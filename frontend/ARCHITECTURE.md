# Architecture overview

The app is organized around ports and adapters:

- Domain owns immutable route input/output models, coordinate invariants, distance conversion, and transport profiles.
- Application coordinates the route-generation use case through IRouteGateway.
- Infrastructure adapts HTTP and JSON into typed domain results.
- MAUI presentation owns controls and map rendering, and receives the use cases via constructor injection.

The abstractions serve concrete boundaries: interfaces isolate network/device capabilities; RouteProfileStrategy uses an abstract base because each transport profile shares a contract and has distinct behavior. RouteRequest and Waypoint encapsulate validated state. Walking, cycling, and driving strategies provide polymorphic API/navigation mappings.


