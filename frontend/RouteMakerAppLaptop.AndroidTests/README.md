# Espresso Android UI test scaffold

The instrumentation source uses AndroidX Test and Espresso against the route screen. This MAUI application is built by MSBuild rather than as a Gradle application module, so this standalone Gradle project is a scaffold: CI must bind its instrumentation APK to the generated MAUI Android package and launch activity before connectedAndroidTest can exercise the real app.

For an executable cross-platform UI suite, Microsoft documents Appium for .NET MAUI. Espresso remains useful where the generated Android host package is integrated into the native test target. The xUnit suite is independent of this device-level setup.
