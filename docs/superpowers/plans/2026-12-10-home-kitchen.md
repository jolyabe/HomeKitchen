# Home Kitchen Implementation Plan

> **For agentic workers:** Implement and verify the backend, mobile UI, and end-to-end flows in order.

**Goal:** Build the approved 12-screen Home Kitchen concept as a working local application.

**Architecture:** MAUI native controls call an ASP.NET Core HTTP API. The API owns recipes, pantry, menu, shopping and the recipe book in SQLite.

**Tech Stack:** .NET 10, .NET MAUI, ASP.NET Core Minimal APIs, EF Core SQLite.

**Spec:** Approved 12-screen brief and the Home Kitchen Figma prototype (AFP6Vv3DMykecqYtZl8pIV).

## Global Constraints

- Separate local project for Android and iOS, with a single local profile.
- Figma navigation, content hierarchy, colours, photography and panels are the visual reference.
- Match pantry ingredients by identity and presence. Quantities describe recipes and purchases.

## Tasks

- [x] Pin the API behaviours with HTTP tests for matching, menu, shopping and saved recipes.
- [x] Implement the SQLite API and seed ingredients, recipes and the first collection.
- [x] Implement the five mobile tabs, seven detail screens and interactive bottom sheets.
- [x] Build Android and test the main workflow against the local API, including persistence after restart.
