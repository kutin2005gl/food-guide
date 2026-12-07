## Report: 29-ios-unsigned-ipa

- **Summary:** Added a GitHub Actions workflow that publishes an unsigned `ios-arm64` IPA on manual dispatch or pushes of `v*` tags, then uploads `FoodGuideApp-unsigned-ipa`. The workflow pins .NET SDK 9.0.319 and pairs workload set 9.0.308.1 with Xcode 26.0.1. [Workload release notes](https://github.com/dotnet/macios/releases/tag/dotnet-9.0.1xx-xcode26.0-9777) · [Runner image](https://github.com/actions/runner-images/blob/main/images/macos/macos-15-arm64-Readme.md#xcode)
- **Files changed:** [ios-ipa.yml](/D:/DoAnTMAT/feature_update/wt-codex-ios-ipa/.github/workflows/ios-ipa.yml), [FoodGuideApp.csproj](/D:/DoAnTMAT/feature_update/wt-codex-ios-ipa/mobile-app/FoodGuideApp/FoodGuideApp.csproj), [Info.plist](/D:/DoAnTMAT/feature_update/wt-codex-ios-ipa/mobile-app/FoodGuideApp/Platforms/iOS/Info.plist), [AppDelegate.cs](/D:/DoAnTMAT/feature_update/wt-codex-ios-ipa/mobile-app/FoodGuideApp/Platforms/iOS/AppDelegate.cs), and the iOS section of [README.md](/D:/DoAnTMAT/feature_update/wt-codex-ios-ipa/README.md:193). iOS targets 15.0 and later, allows HTTP for the dev API, and forwards `foodguide://poi/{id}` to the existing app handler.
- **Commands run + result:**
  - `actionlint .github/workflows/ios-ipa.yml`, `bash -n` for the three workflow scripts, plist checks, and `git diff --check` passed.
  - `dotnet msbuild` confirmed that Windows exposes only Android and Windows targets. The iOS default `http://localhost:5000`, CLI override, and workflow environment override all resolved to the app’s assembly metadata.
  - Both requested `dotnet build` commands stopped during restore on sandbox access to the Windows SDK or NuGet configuration. The Android retry also reported missing `wasm-tools-net9`, so the 25-warning baseline remains unverified. `dotnet test FoodGuide.Tests.slnx` stopped during NuGet restore.
- **Planned iOS publish command** from the repository root on macOS:

  ```bash
  dotnet publish mobile-app/FoodGuideApp/FoodGuideApp.csproj \
    -f net9.0-ios -c Release -r ios-arm64 \
    -p:TargetFrameworks=net9.0-ios -p:BuildIpa=true \
    -p:EnableCodeSigning=false -p:CodesignRequireProvisioningProfile=false \
    "-p:IpaPackagePath=${RUNNER_TEMP:-$PWD}/FoodGuideApp-unsigned.ipa"
  ```

- **Open issues for lead:** The changes are ready for the lead to commit per the brief. The first macOS run still needs to verify publish and artifact upload, followed by installation and deep-link testing on an iPhone. Use a phone-reachable `api_base_url` for that run. A tag build uses `localhost`, which resolves to the iPhone itself.