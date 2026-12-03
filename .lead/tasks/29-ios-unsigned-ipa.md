# 29: CI xuất IPA iOS KHÔNG KÝ cho app MAUI (Codex)

- **Worker:** Codex `gpt-6.2-sol`, effort **high** (lý do: csproj đa nền tảng + CI macOS không chạy thử được ở máy local, dễ sai).
- **Goal:** GitHub Actions build app MAUI `mobile-app/FoodGuideApp` cho iOS (thiết bị thật, `ios-arm64`) ra file `.ipa` **không ký**, upload thành artifact. Owner tự ký bằng eSign/Sideloadly (owner chốt 2026-12-03). Không cần Apple Developer, không secrets.
- **Context:** `mobile-app/FoodGuideApp/FoodGuideApp.csproj` (TargetFrameworks hiện: android + windows; `ApiBaseUrl` theo platform), `Platforms/iOS/*` (có sẵn, chưa dùng), `.github/workflows/ci.yml` (ubuntu, KHÔNG build MAUI), `MainPage.xaml.cs` (WebView Leaflet, GPS, TTS), `.lead/reports/24-a1-maui-redesign.md`.
- **Yêu cầu:**
  1. Thêm `net9.0-ios` vào TargetFrameworks **chỉ khi build trên macOS** (vd. điều kiện `$([MSBuild]::IsOSPlatform('OSX'))`) hoặc qua property opt-in, để build Android/Windows trên máy Windows của owner KHÔNG đổi và không cần workload iOS.
  2. `ApiBaseUrl` cho iOS: có giá trị mặc định hợp lý và truyền được qua `-p:ApiBaseUrl=...` (workflow nhận input `api_base_url` khi chạy tay).
  3. `Platforms/iOS/Info.plist`: quyền vị trí (`NSLocationWhenInUseUsageDescription`, tiếng Việt), ATS cho phép HTTP tới API dev (`NSAllowsArbitraryLoads` hoặc `NSAllowsLocalNetworking` + ghi chú), deep link scheme giống Android nếu app có (xem AndroidManifest / MauiProgram), `UIBackgroundModes` chỉ thêm nếu code thật sự cần.
  4. Rà code dùng API riêng Android (`#if ANDROID`, `Platforms/Android`) có làm build iOS lỗi không; chỉ thêm `#if`/stub tối thiểu, KHÔNG đổi hành vi Android.
  5. Workflow mới `.github/workflows/ios-ipa.yml`: `runs-on: macos-latest` (hoặc phiên bản có Xcode hợp với .NET 9 MAUI), trigger `workflow_dispatch` (input `api_base_url`) + `push` tag `v*`; KHÔNG chạy mỗi PR (tiết kiệm phút macOS). Bước: setup .NET 9, `dotnet workload install maui-ios` (hoặc `ios`), `dotnet publish -f net9.0-ios -c Release -r ios-arm64 -p:BuildIpa=true -p:EnableCodeSigning=false` (hoặc tương đương đúng cho .NET 9 để ra IPA không ký; nếu MSBuild không ra .ipa khi không ký thì đóng gói `Payload/<App>.app` thành `.ipa` bằng `zip`), upload artifact `FoodGuideApp-unsigned-ipa`.
  6. README mục ngắn "iOS (IPA không ký)": cách chạy workflow, tải artifact, ký bằng eSign/Sideloadly, giới hạn (cần API truy cập được từ điện thoại, app Apple ID free hết hạn 7 ngày).
- **Scope (chỉ được sửa/tạo):** `mobile-app/FoodGuideApp/FoodGuideApp.csproj`, `mobile-app/FoodGuideApp/Platforms/iOS/**`, `#if` tối thiểu trong `mobile-app/FoodGuideApp/**/*.cs` nếu bắt buộc, `.github/workflows/ios-ipa.yml`, `README.md` (chỉ mục iOS).
- **Out of scope:** `ci.yml`, WebAPI, WebAdmin, đổi UI/hành vi app, signing/secrets.
- **Acceptance (chạy được trên Windows):** `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android` 0 error, warning không tăng so với baseline 25; `dotnet build ... -f net9.0-windows10.0.19041.0` 0 error; YAML workflow hợp lệ. Build iOS thật lead sẽ chạy trên GitHub Actions sau khi push; ghi rõ những gì chưa kiểm được.
- **Không chạy emulator** (Codex khác đang dùng). Không commit được trong sandbox: để lead commit.
- **Report:** files changed, lệnh + kết quả, lệnh publish iOS dự kiến, rủi ro còn lại.
