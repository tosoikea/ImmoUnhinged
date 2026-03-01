---
name: Project Architecture & Monorepo Structure
description: >
  Defines the monorepo layout, layer boundaries, dependency rules, and shared conventions
  for the ImmoUnhinged platform. This skill MUST be consulted before creating new packages,
  modules, or cross-layer dependencies.
---

# Project Architecture & Monorepo Structure

> **Mandate**: Before creating new packages, modules, or cross-layer dependencies,
> consult this skill to ensure the change fits the established architecture.

> **Related skills:**
> - For Flutter/Dart code quality → `flutter-dart-quality`
> - For C# backend standards → `csharp-backend`
> - For Supabase conventions → `supabase-infrastructure`
> - For design patterns → `design-patterns`

---

## 1 · Monorepo Layout

```
ImmoUnhinged/
├── frontend/                    # Flutter application (Dart)
│   ├── lib/
│   │   ├── app/                 # App entry, routing, DI setup
│   │   ├── features/            # Feature modules (screener, deep_dive, tax_engine, etc.)
│   │   │   ├── dashboard/
│   │   │   ├── deal_funnel/
│   │   │   ├── deep_dive/
│   │   │   ├── financial_profile/
│   │   │   ├── property_detail/
│   │   │   ├── screener/
│   │   │   └── tax_calculator/
│   │   ├── core/                # Shared widgets, theme, design tokens, utilities
│   │   │   ├── theme/
│   │   │   ├── widgets/
│   │   │   └── extensions/
│   │   ├── data/                # Repositories, API clients, DTOs
│   │   │   ├── repositories/
│   │   │   ├── models/
│   │   │   └── mappers/
│   │   ├── domain/              # Entities, value objects, repository interfaces
│   │   └── l10n/                # Localization (ARB files)
│   ├── test/
│   ├── pubspec.yaml
│   └── analysis_options.yaml
│
├── backend/                     # C# / ASP.NET Core API
│   ├── src/
│   │   ├── ImmoUnhinged.Api/           # Controllers, middleware, startup
│   │   ├── ImmoUnhinged.Domain/        # Entities, interfaces, value objects
│   │   ├── ImmoUnhinged.Application/   # Services, commands, queries
│   │   ├── ImmoUnhinged.Infrastructure/# Supabase repos, Gemini client, scraping
│   │   └── ImmoUnhinged.TaxEngine/     # Tax calculation, AfA strategies, projections
│   ├── tests/
│   │   ├── ImmoUnhinged.Domain.Tests/
│   │   ├── ImmoUnhinged.Application.Tests/
│   │   └── ImmoUnhinged.TaxEngine.Tests/
│   └── ImmoUnhinged.sln
│
├── supabase/                    # Supabase project configuration
│   ├── migrations/              # SQL migration files
│   ├── functions/               # Edge Functions (Deno/TypeScript)
│   │   ├── scrape-immoscout/
│   │   ├── scrape-kensington/
│   │   └── cron-daily-enrichment/
│   ├── seed.sql                 # Development seed data
│   └── config.toml              # Supabase local dev config
│
├── shared/                      # Shared contracts and configuration
│   ├── tax-config/              # Versioned tax config JSON files
│   │   ├── tax-config-2024-01.json
│   │   ├── tax-config-2025-01.json
│   │   └── tax-config-2026-01.json
│   └── api-contracts/           # OpenAPI specs or shared type definitions
│
├── docs/                        # Project documentation
│   ├── architecture/
│   ├── requirements/
│   └── design/
│
├── .agents/                     # Agentic AI skills and workflows
│   └── skills/
│
└── .env.example                 # Environment variable template
```

---

## 2 · Layer Boundaries

### 2.1 Dependency Direction

```mermaid
flowchart TD
    A[Frontend - Flutter] -->|REST API| B[Backend - C# API]
    B --> C[Domain Layer]
    B --> D[Infrastructure Layer]
    D --> E[Supabase PostgreSQL]
    D --> F[Gemini AI]
    D --> G[External Portals]
    A -->|SDK| H[Supabase Auth / Realtime / Storage]
```

### 2.2 Allowed Dependencies

| From | To | How |
|---|---|---|
| **Frontend** → Backend | REST API calls only | Via HTTP client (never direct DB) |
| **Frontend** → Supabase | Auth, Realtime, Storage only | Via Supabase Flutter SDK |
| **Backend API** → Domain | Direct reference | Project reference |
| **Backend API** → Application | Direct reference | Project reference |
| **Application** → Domain | Direct reference | Project reference |
| **Infrastructure** → Domain | Implements interfaces | Project reference |
| **Infrastructure** → Supabase | Database queries | Supabase client / raw SQL |
| **Infrastructure** → External APIs | HTTP calls | HttpClient |
| **Edge Functions** → Supabase DB | Direct SQL | Supabase client (service role) |
| **Edge Functions** → Backend API | HTTP trigger | Internal call |

### 2.3 Forbidden Dependencies

| ❌ From | ❌ To | Why |
|---|---|---|
| Frontend | Database directly | Business logic and RLS bypass |
| Domain | Infrastructure | Domain must stay pure |
| Domain | External APIs | Domain must be framework-agnostic |
| Backend controllers | Database directly | Must go through repositories |
| Edge Functions | C# Domain assemblies | Different runtimes |

---

## 3 · Feature Module Structure (Frontend)

Each feature follows a consistent internal structure:

```
features/screener/
├── bloc/
│   ├── screener_bloc.dart
│   ├── screener_event.dart
│   └── screener_state.dart
├── view/
│   ├── screener_page.dart          # Route entry point
│   └── screener_view.dart          # Main view widget
├── widgets/
│   ├── property_table.dart
│   ├── triage_badge.dart
│   └── heatmap_cell.dart
└── screener.dart                   # Barrel file (public exports only)
```

### 3.1 Rules

| Rule | Detail |
|---|---|
| **One BLoC per feature** | Each feature has exactly one Bloc/Cubit unless complexity demands splitting. |
| **Page = Route** | The `*_page.dart` file is the route entry point. It provides the BLoC and renders the view. |
| **View = Layout** | The `*_view.dart` file is the main layout widget. It reads BLoC state. |
| **Widgets = Reusable parts** | Extracted widgets with focused responsibilities. |
| **Barrel file** | Exports only the page and any types needed by other features. |

---

## 4 · Backend Project Structure (C#)

```
ImmoUnhinged.Domain/
├── Entities/           # Property, Deal, Valuation, etc.
├── ValueObjects/       # Money, PostalCode, etc.
├── Enums/              # DealStatus, PropertyType, AfaMethod
├── Interfaces/         # IPropertyRepository, IAfaStrategy, etc.
└── Events/             # Domain events

ImmoUnhinged.Application/
├── Services/           # ValuationService, TriageService, etc.
├── Commands/           # CreateValuationCommand, etc.
├── Queries/            # GetDealsByStatusQuery, etc.
└── DTOs/               # Request/Response DTOs

ImmoUnhinged.Infrastructure/
├── Repositories/       # SupabasePropertyRepository, etc.
├── Clients/            # GeminiClient, ScrapingClient
├── Mappers/            # Entity ↔ DTO mapping
└── Configuration/      # DI registration, options binding

ImmoUnhinged.TaxEngine/
├── Strategies/         # LinearAfaStrategy, DegressiveAfaStrategy
├── Calculators/        # ProjectionCalculator, MarginalTaxRateCalculator
├── Config/             # TaxConfig model, loader
└── Facades/            # TaxEngine (main entry point)
```

---

## 5 · Shared Contracts

### 5.1 Tax Config as Shared JSON

| Rule | Tax config JSON files live in `shared/tax-config/` and are loaded by the C# backend at startup. The frontend never reads tax config directly — it receives computed results from the backend. |
|---|---|

### 5.2 API Contracts

| Rule | The backend exposes a REST API. Contracts can be documented via OpenAPI (Swagger) in `shared/api-contracts/`. The Flutter frontend generates API client code from these specs when possible. |
|---|---|

---

## 6 · Environment Configuration

### 6.1 Environment Variables

| Rule | All secrets and environment-specific values are stored in `.env` files. Never committed to Git. |
|---|---|

```bash
# .env.example (committed)
SUPABASE_URL=https://your-project.supabase.co
SUPABASE_ANON_KEY=your-anon-key
SUPABASE_SERVICE_ROLE_KEY=your-service-role-key
GEMINI_API_KEY=your-gemini-key
PROXY_SERVICE_URL=https://your-proxy.example.com
```

### 6.2 Environments

| Environment | Purpose | Supabase |
|---|---|---|
| `local` | Development with Supabase CLI | Local Supabase instance |
| `staging` | Preview/test | Supabase branch or separate project |
| `production` | Live app | Production Supabase project |

---

## 7 · Git Workflow

### 7.1 Branch Strategy

| Branch | Purpose |
|---|---|
| `main` | Production-ready code |
| `develop` | Integration branch |
| `feature/{epic}-{short-desc}` | Feature branches (e.g., `feature/e2-deal-sourcing`) |
| `fix/{short-desc}` | Bug fixes |

### 7.2 Commit Convention

| Rule | Use [Gitmoji](https://gitmoji.dev/) + concise description. |
|---|---|

```
✨ Add property screener table with heatmap cells
🐛 Fix degressive AfA eligibility date check
♻️ Extract TaxEngine into separate project
📝 Document EAV query patterns
```

### 7.3 PR Requirements

| Rule | Every PR must: pass CI (build + test), have a description, reference the Epic/US. |
|---|---|

---

## 8 · Pre-Flight Checklist

**Before creating new packages, modules, or cross-layer dependencies:**

- [ ] New code placed in correct layer (§2)
- [ ] Dependencies flow inward only (§2.1)
- [ ] No forbidden dependencies introduced (§2.3)
- [ ] Feature module follows standard structure (§3)
- [ ] Backend project follows Clean Architecture (§4)
- [ ] Environment variables documented in `.env.example` (§6.1)
- [ ] Branch follows naming convention (§7.1)

---

## 9 · Enforcement Rules

1. **Layer Discipline** — Never introduce a dependency that violates §2.2/§2.3. If a feature seems to require it, refactor using Dependency Inversion (introduce an interface in Domain, implement in Infrastructure).

2. **Feature Isolation** — Features should not import from each other's internal widgets. Shared widgets go in `core/widgets/`.

3. **Shared Config Stays Shared** — Tax config and API contracts live in `shared/`, not duplicated per layer.

4. **Environment Parity** — Code must work identically across local/staging/production. Use environment variables for all environment-specific values.
