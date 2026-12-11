# Home Kitchen Quality Implementation Plan

> **For agentic workers:** Work on isolated file scopes. Run red-green checks for changed behaviour and validate the integrated app against a local test database.

**Goal:** Improve maintainability, database upgrades and repeatable validation in HomeKitchenMAUI.

**Architecture:** Feature-first API and MAUI client, shared UI state transitions in a plain .NET project, SQLite upgrades through EF Core migrations.

**Tech Stack:** .NET 10, .NET MAUI, ASP.NET Core, EF Core SQLite, xUnit, Android SDK ADB.

**Spec:** [Home Kitchen engineering baseline](../specs/2026-12-10-kitchen-quality.md).

## Review focus

- Existing databases containing edited recipes, selected ingredients and completed purchases retain data.
- An obsolete or cancelled search cannot publish over a newer result.
- Android Back from a deep link returns to its source, and cooking stays within step bounds.
- Parallel menu changes cannot silently override the UI's last observed slot if conditional replacement is used.
- Semester demo data and responses work with the API stopped.
- The UI test exercises an isolated profile, rejects an unexpected screen and proves persistence.

## Tasks

- [x] EF Core schema and API feature slices in `src/HomeKitchen.Api`. Verify paths for new and existing SQLite files with integration tests.
- [x] MAUI host, feature views and state tests in `src/HomeKitchen.Maui`, `src/HomeKitchen.Presentation`, and `tests/HomeKitchen.Presentation.Tests`. Verify navigation, search and cooking transitions.
- [x] Offline demo data and client wiring behind `KitchenUseFakes`. Cover recipe editing, shopping, menu replacement, and saved recipes with automated tests.
- [x] Reusable Android smoke test in `scripts/Test-AndroidFlow.ps1`. Observe UI and verify corresponding backend state without using the default data file.
- [x] Run both test projects, package Android and execute the smoke test in API and demo configurations. Document operation and platform verification.

Verified 10 API tests and 12 presentation tests. Built both Android packages with zero warnings and ran both flows on an Android 16 emulator. The API run verified SQLite persistence after restarting the server. The demo run verified its flow without a listener on the API port. iOS remains unverified.
