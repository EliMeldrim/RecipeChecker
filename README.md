# Recipe Checker

A multi-user, household-based pantry and recipe app with an AI kitchen assistant.
ASP.NET Core 8 MVC with a layered architecture (Domain / Infrastructure / Service / UI).

## What it does

- **Households with multiple accounts** — register, create a household, and share its
  8-character invite code. Everyone in the household shares one pantry and recipe box.
  Users can belong to several households and switch between them from the navbar.
- **Pantry inventory** — track ingredients with quantities and units. Adding an ingredient
  that already exists (same name + unit) merges quantities.
- **Recipes** — create recipes with ingredients, servings, and steps. Keep them private to
  your household or publish them for every user of the app.
- **Cook & deduct** — open a recipe, pick a batch size (½×, 1×, 2×, 3×), and the scaled
  ingredients are deducted from your pantry. Shortfalls are reported, never blocked.
- **AI kitchen assistant (OpenAI)** — chat about what to cook; the assistant knows your
  pantry and your visible recipes and suggests ones you can actually make, with one-click
  links to the recipe.
- **Photo import (OpenAI vision)** — upload a photo of your groceries; the AI identifies
  items and quantities, you review/edit the list, and they're added to your pantry.

## Solution layout

| Project | Purpose |
|---|---|
| `RecipeChecker.Domain` | Entities, DTOs, and service interfaces |
| `RecipeChecker.Infrastructure` | EF Core `AppDbContext` (Identity + app schema) |
| `RecipeChecker.Service` | Business logic: households, inventory math, recipes, OpenAI client |
| `RecipeChecker.UI` | ASP.NET Core MVC app with Identity default UI |
| `RecipeChecker.Tests` | MSTest suite (in-memory SQLite) |

## Running it

```bash
dotnet run --project RecipeChecker.UI
```

First run creates `recipechecker.db` (SQLite) and seeds a demo login:
**demo@recipechecker.local / Demo123!** with a stocked pantry and three public recipes.

### Enabling the AI features

Set an OpenAI API key (either works):

```bash
# environment variable
export OPENAI_API_KEY=sk-...

# or user secrets
dotnet user-secrets set "OpenAI:ApiKey" "sk-..." --project RecipeChecker.UI
```

Model defaults to `gpt-4o-mini` (configurable via `OpenAI:Model`).

### Switching to MySQL

In `appsettings.json` set `Database:Provider` to `MySql` and fill in
`ConnectionStrings:MySql`. The schema is created automatically on startup.

## Tests

```bash
dotnet test
```

Covers inventory merge/deduction math (including batch scaling and shortfall clamping),
recipe availability and visibility rules, and household create/join flows.
