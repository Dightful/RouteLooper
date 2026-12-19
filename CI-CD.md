# RouteLooper CI and release candidates

The [CI workflow](.github/workflows/ci.yml) runs on pull requests and pushes to main. It can also be started manually from the Actions tab.

- FastAPI contract tests use a fake route generator and require no GraphHopper server or API keys. CI also builds the backend Docker image.
- The portable xUnit suite runs on .NET 9 and uploads its test results.
- The Windows job installs the MAUI Android workload and Android SDK 36, builds a debug APK, and uploads it for seven days. The APK uses a placeholder Maps key and is for build inspection.

The [release candidate workflow](.github/workflows/release-candidate.yml) runs when a tag beginning with v is pushed. After the same CI checks pass, it exports the API image as a downloadable Actions artifact for 14 days. The image needs a reachable GraphHopper instance and APP_API_KEYS at runtime.

Push a version tag such as v1.2.0 to create a release candidate. Download the image from the workflow run and load it with docker load -i routelooper-api.tar. Deployment to Azure and publication to a container registry or Google Play require separate configuration.

Production Android signing and Maps credentials should be configured using protected secrets. The Espresso directory is a scaffold and is outside these checks until its Android instrumentation target is integrated.
