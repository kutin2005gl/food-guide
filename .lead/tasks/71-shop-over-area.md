# Task 71: Shop narration beats its area in the app (lead, Opus 5.5)

Problem: `/api/poi` returns food areas and shops with the same `Priority = 1`. The MAUI app (`MainPage.xaml.cs` `IsBetterPoiCandidate`) picks, among the POIs whose radius the visitor is inside, the highest Priority, then the nearest. Near an area centre (Vĩnh Khánh centre is ~35 m from Quán Ốc Thảo) the app could play the area instead of the shop.

Fix (server only, no app release needed): `PoiDto.Priority` = 1 for an area (has child shops), 2 for a shop or standalone POI. Test in `PoiHierarchyTests`. Inside a shop's radius the shop wins; outside every shop radius but inside the area radius the area still plays.

Verification: unit test + e2e; no emulator run (no app code changed, the app already ranks by Priority).
