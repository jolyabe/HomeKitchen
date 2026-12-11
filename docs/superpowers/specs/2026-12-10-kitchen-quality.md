# Home Kitchen engineering baseline

The local application needs a comparable level of engineering care to MessengerMAUI while retaining a distinct structure suited to a single-user kitchen app. Organize MAUI and API code by feature. Keep the existing 12 Figma screens, HTTP routes, database path, bundled assets and simulator setup. Changes to layout are limited to fixes needed for the existing interactions.

## Approaches

- Organizing by technical layer would look familiar to the MessengerMAUI codebase and would spread individual flows across a larger set of projects.
- Organizing by feature gives a developer one main place to find a view and related state, or an endpoint and its operations. Share platform-neutral UI state only where it is used and tested.

Use the second approach. The MAUI host owns navigation, screen lifetime and shared presentation. Feature classes own controls and workflows. A small .NET library owns state transitions that can be tested away from the emulator. One ASP.NET Core process hosts feature groups and SQLite persistence.

Initialize new SQLite files with real EF Core migrations. Adopt the legacy schema created by the original app without deleting or resetting it. Verify migration from a populated legacy file and fail safely if its schema is incompatible.

Build an offline demo for the semester project using the same views and a separate in-memory implementation of the client data interface. It starts with the same sample recipes and supports changes for the duration of a session. The Android demo has its own package ID.

Verify rules with .NET tests, API behaviour with real SQLite, and the interactive Android path with a repeatable emulator smoke test. Run the normal package against a disposable database and the demo package with the API stopped. A launch on iOS still requires a macOS runner.
