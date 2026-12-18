# Test strategy

Run portable tests with dotnet test RouteMakerAppLaptop.Tests/RouteMakerAppLaptop.Tests.csproj.

- Unit: domain invariants, value conversions, and transport polymorphism.
- Integration: application-to-gateway flow and HTTP response mapping through in-memory handlers.
- Acceptance: route request through the planning use case to a displayable and exportable route.
- System: HTTP failure contract at the route-service boundary.
- Android Espresso: source scaffold and integration limitation are documented in RouteMakerAppLaptop.AndroidTests/README.md.

The xUnit suite does not call the production API or need live credentials.
