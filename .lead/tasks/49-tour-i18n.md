# Task 49 — Tour name/description translated + "1 TOURS" fix

## Goal
1. App: tour count badge must be grammatical in every language ("1 TOUR", "2 TOURS"; French "1 CIRCUIT"/"2 CIRCUITS"). See `mobile-app/FoodGuideApp/TourPage.xaml.cs` ShowTours; check other count labels in the app with the same bug (e.g. stops "1 ĐIỂM DỪNG" EN "1 STOPS") and fix them too.
2. Tour name + description show in the visitor's language (vi, en, zh, ko, ja, fr = SupportedLanguages), like POI narration already does.

## Context (read first)
- `WebAPI/Models/Entities/Tour.cs`, `TourPoi`, `Translation.cs` (POI translations), `WebAPI/Services/TranslateService.cs` and how POI translations are auto-generated + "keep saved translation if translate fails" rule (task 39), tour controller(s) + `WebAPI/Models/TourResponseDto.cs`, `Shared/`.
- WebAdmin `WebAdmin/Components/Pages/TourManagement.razor` (+ Translations.razor for the POI pattern).
- App: tour list/detail pages, tour cache (task 41 offline cache: cached tours must keep working; cache per language or refresh on language change).

## Scope
- New entity `TourTranslation` (TourId, Language, Name, Description; unique TourId+Language) + EF migration. Vietnamese stays in `Tour.Name/Description` (source). Do NOT drop/alter existing columns.
- API: tour endpoints accept `lang` (same way POI endpoints do) and return translated Name/Description, fallback to Vietnamese. On create/update of a tour, auto-translate to all supported languages via TranslateService (same rule as POI: on failure keep the existing saved translation, never overwrite with empty). Add an admin endpoint or reuse save flow to re-translate existing tours; existing tours with no translations must get them (e.g. lazily on first request for a language, or on startup backfill — pick the simplest robust one, explain).
- WebAdmin TourManagement: show/edit translations per language (minimal UI, follow existing Translations page pattern, Vietnamese UI text).
- App: send current language; refresh tours when language changes.
- xUnit tests: translation returned per lang, fallback to vi, failure keeps old translation, migration applies on existing DB.

## Out of scope
Staff/user pages, Users.razor, NavMenu, Home.razor (another task edits them in parallel). No real Azure/translate calls in tests (use fakes). Do not touch API 5200, dashboard 5210, ngrok, real DB. Do not commit.

## Acceptance
- `dotnet build` WebAPI + WebAdmin 0 errors, `dotnet test FoodGuide.Tests.slnx --no-restore` all pass (NuGet is pre-restored; if restore fails, report).
- Android build is done by the lead (you cannot), just keep code compiling-clean.
- Report: summary, files, commands + results, open issues.
