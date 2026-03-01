# System Context (C4 Level 1)

> **Purpose:** Vogelperspektive auf das ImmoUnhinged-System und seine Interaktionen mit externen Akteuren und Systemen.

---

## System Context Diagram

```mermaid
C4Context
    title ImmoUnhinged — System Context

    Person(investor, "Investor", "Privatinvestor / Ehepaar (DE)")

    System(immo, "ImmoUnhinged", "Agentic Real Estate Investment Platform")

    System_Ext(immoscout, "ImmoScout24", "Immobilienportal (API / Scraping)")
    System_Ext(kensington, "Kensington", "Immobilienportal (Scraping)")
    System_Ext(immowelt, "Immowelt", "Immobilienportal (API / Scraping)")
    System_Ext(kleinanzeigen, "eBay Kleinanzeigen", "Marktplatz (Scraping)")
    System_Ext(gemini, "Google Gemini", "AI/NLP — Enrichment, OCR, Agent Logic")
    System_Ext(proxy, "Proxy Service", "Rotierende Residential Proxies")

    Rel(investor, immo, "Nutzt", "HTTPS / Mobile App")
    Rel(immo, immoscout, "Scraped / API", "HTTPS")
    Rel(immo, kensington, "Scraped", "HTTPS via Proxy")
    Rel(immo, immowelt, "Scraped / API", "HTTPS")
    Rel(immo, kleinanzeigen, "Scraped", "HTTPS via Proxy")
    Rel(immo, gemini, "AI Calls", "HTTPS / REST")
    Rel(immo, proxy, "Routet Requests", "HTTPS")
```

---

## Container Diagram (C4 Level 2)

```mermaid
C4Container
    title ImmoUnhinged — Container Overview

    Person(investor, "Investor")

    Container_Boundary(supabase, "Supabase Platform") {
        ContainerDb(db, "Database", "Supabase PostgreSQL", "Properties, Deals, Valuations, Projections, Config")
        Container(auth, "Auth", "Supabase Auth", "JWT, RLS, Social Logins")
        Container(storage, "Storage", "Supabase Storage", "PDFs, Exposés, Images")
        Container(realtime, "Realtime", "Supabase Realtime", "WebSocket Subscriptions für Live-Updates")
        Container(edgefn, "Edge Functions", "Supabase Edge Functions (Deno)", "Scraping-Trigger, Webhooks, Scheduled Jobs")
        Container(api, "Backend API", "C# / ASP.NET Core (via Supabase Edge or Container)", "REST API, Business Logic, Tax Engine")
    }

    Container_Boundary(client, "Client") {
        Container(flutter, "Mobile / Web App", "Flutter (Dart)", "Cross-Platform UI: Screener, Charts, Tax Engine, Projections")
    }

    Container_Boundary(ext, "External AI") {
        Container(gemini, "Gemini AI", "Google Gemini API", "NLP, OCR, Data Enrichment, Agent Logic")
    }

    Rel(investor, flutter, "HTTPS / Native")
    Rel(flutter, auth, "Auth Flows", "HTTPS")
    Rel(flutter, db, "Supabase Client SDK", "HTTPS / WebSocket")
    Rel(flutter, realtime, "Live Updates", "WebSocket")
    Rel(flutter, storage, "Upload / Download", "HTTPS")
    Rel(flutter, api, "REST", "HTTPS")
    Rel(api, db, "SQL / Supabase Client", "Internal")
    Rel(api, gemini, "AI Calls", "HTTPS")
    Rel(edgefn, db, "Writes Raw Deals", "Internal")
    Rel(edgefn, api, "Triggers Processing", "Internal")
```

---

## Data Flow Overview

```mermaid
flowchart TD
    subgraph Sourcing
        A["Portal\n(ImmoScout, etc.)"] -->|Scraping/API| B["Raw Data"]
        B -->|Normalize| C["Property +\nPropertyAttributes"]
        C -->|Dedup Check| D{Known?}
        D -->|No| E["INSERT new Property"]
        D -->|Yes, Price Changed| F["UPDATE + PriceHistory"]
        D -->|Yes, Unchanged| G["Update lastSeen"]
    end

    subgraph Enrichment
        E --> H["Gemini AI\n(Estimate missing attrs,\nOCR, NLP)"]
        H --> I["Enriched Property\n(attrs with isEstimate)"]
    end

    subgraph Triage
        I --> V["Create Valuation"]
        V --> J["Quick-Check\n(vs. User Baseline)"]
        J --> K{Result}
        K -->|PASS| L["Screener\n(Heatmap, Badges)"]
        K -->|FAIL| M["Auto-Dismiss"]
    end

    subgraph Analysis
        L -->|User: ❤️| N["Interesting Deals"]
        N --> O["Scatter-Plot"]
        N --> P["Side-by-Side"]
        N --> Q["30-Year\nProjection"]
    end

    subgraph Ownership
        N -->|Buy| X["OwnedProperty\n(Active Management)"]
    end

    subgraph Tax Engine
        R["User Profile\n(EK, Steuer, Baseline)"] --> J
        R --> Q
        S["Tax Config\n(Zentral, Versioniert)"] --> Q
        S --> T["AfA-Optimierer"]
        T --> Q
    end
```

---

## Technology Decisions

> [!NOTE]
> Stack is locked to **Flutter + C# + Supabase + Gemini**. All infrastructure runs on Supabase to minimise ops overhead.

| Concern | Decision | Rationale |
|---|---|---|
| **Frontend** | Flutter (Dart) | Single codebase for iOS, Android & Web; rich widget ecosystem for charts & data tables |
| **Charts** | `fl_chart` / `syncfusion_flutter_charts` | Native Flutter charting — scatter plots, line charts, annotations |
| **Backend** | C# / ASP.NET Core | Strong typing, tax formula precision, mature ecosystem |
| **Database** | Supabase PostgreSQL | Relational model, Row-Level Security, Realtime subscriptions |
| **Auth** | Supabase Auth | JWT, RLS integration, social logins, magic links |
| **Storage** | Supabase Storage | PDFs, Exposés, property images; signed URLs |
| **Realtime** | Supabase Realtime | WebSocket-based live updates for Screener & deal alerts |
| **Scheduled Jobs** | Supabase Edge Functions + `pg_cron` | Scraping triggers, periodic enrichment, retry logic |
| **Scraping** | Edge Functions (Deno) + Proxy Service | Lightweight HTTP scraping via Edge Functions, headless fallback via proxy |
| **AI / NLP / OCR** | Google Gemini API | Document parsing (PDFs, Exposés), data enrichment, agent-style reasoning |
| **Hosting** | Supabase (all-in-one) | DB, Auth, Storage, Edge Functions, Realtime — single platform, low-ops |
| **Tax Config** | JSON files in repo, loaded at startup | Version-controlled, auditable |

---

## Epic → Component Mapping

| Epic | Primary Components |
|---|---|
| **1** Bonitätsprofil | Flutter (Forms), C# Backend (Tax Calc), Gemini (OCR) |
| **2** Deal Sourcing | Edge Functions (Scraping), `pg_cron` (Scheduling), C# Backend (Dedup) |
| **3** Data Enrichment | C# Backend (Estimation Logic), Gemini (NLP), Tax Config |
| **4** Triage & Screener | Flutter (Table, Badges, Realtime), C# Backend (Quick-Check) |
| **5** Deep-Dive | Flutter (Charts, Sliders), C# Backend (Projections) |
| **6** Tax Engine | C# Backend (AfA Optimizer, § 35c), Tax Config |
