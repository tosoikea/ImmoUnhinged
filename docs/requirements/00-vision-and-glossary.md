# Vision, Systemzweck & Glossar

## Vision Statement

Eine selbsterklärende, agenten-basierte Web-Anwendung zur automatisierten Beschaffung (Sourcing), Qualifizierung (Triage), zum tiefgreifenden finanzmathematischen Vergleich und zur aktiven Verwaltung von Immobilien. Der Fokus liegt auf der maximalen Ausnutzung aktueller deutscher Steuergesetze (z. B. 5 % degressive AfA, § 35c Sanierung) für private Investoren und Ehepaare.

---

## Target Persona

| Attribute | Value |
|---|---|
| **Rolle** | Privatinvestor / Ehepaar (DE) |
| **Ziel** | Steueroptimierte Immobilien-Kapitalanlage, von Sourcing bis aktivem Management |
| **Pain Point** | Manuelle Deal-Suche, fehlendes Steuer-Know-how, keine strukturierte Bewertung |
| **Tech-Affinity** | Hoch — erwartet Automation & Dashboards |

---

## Glossar

> [!NOTE]
> Dieses Glossar ist die kanonische Referenz für domänenspezifische Begriffe. Jedes Epic und jede User Story referenziert diese Begriffe konsistent.

| Begriff | Definition |
|---|---|
| **AfA** | Absetzung für Abnutzung — steuerliche Abschreibung auf den Gebäudeanteil einer Immobilie. |
| **Degressive AfA (5 %)** | Seit 01.10.2023 gültige Option: 5 % p.a. vom Restbuchwert (§ 7 Abs. 5a EStG). Greift nur für Bau-/Kauf nach 01.10.2023, Frist endet 30.09.2029. |
| **Lineare AfA (3 %)** | Standardabschreibung für Gebäude mit Fertigstellung ab 01.01.2023: 3 % p.a. vom Gebäudewert (§ 7 Abs. 4 EStG). |
| **Grenzsteuersatz** | Der Steuersatz, der auf den "letzten Euro" des zu versteuernden Einkommens angewendet wird. Entscheidend für die Berechnung der Steuerersparnis durch AfA-Verluste. |

| **Borrowing Power** | Maximales Finanzierungsvolumen basierend auf Einkommen, Fixkosten und Bankkonditionen. |
| **Triage** | Schnelle Vorbewertung eines Objekts anhand von Mindestkriterien (Pass/Fail-Logik). |
| **Funnel** | Der Pipeline-Fluss eines Deals: Sourcing → Triage → Watchlist → Deep-Dive → Entscheidung. |
| **ROE** | Return on Equity — Eigenkapitalrendite unter Berücksichtigung des Leverage-Effekts. |
| **IRR** | Internal Rate of Return — Interner Zinsfuß zur Bewertung der Gesamtattraktivität einer Investition über die Laufzeit. |
| **Netto-Cashflow** | Tatsächlicher Geldfluss nach Abzug aller Kosten und Steuern (inkl. Steuererstattung durch Verluste). |
| **§ 35c EStG** | Steuerermäßigung für energetische Sanierung bei selbstgenutztem Wohneigentum (20 % der Kosten, max. 40.000 €, verteilt über 3 Jahre). |
| **EAV-Pattern** | Entity-Attribute-Value — flexibles Datenmodell, bei dem jede Objekteigenschaft als eigene Zeile gespeichert wird (mit value/isEstimate/reasoning). |
| **PropertyAttribute** | Einzelne Eigenschaft eines Immobilienobjekts im EAV-Modell (z. B. Kaufpreis, Wohnfläche, Baujahr). |
| **§ 7b EStG** | Sonder-AfA für Mietwohnungsneubau (bis zu 5 % p.a. zusätzlich in den ersten 4 Jahren). |
| **Gebäudeanteil** | Anteil des Kaufpreises, der auf das Gebäude (nicht den Boden) entfällt. Nur dieser ist AfA-fähig. |
| **GIGO** | "Garbage In, Garbage Out" — Prinzip, dass fehlerhafte Eingaben fehlerhafte Ergebnisse erzeugen. |
| **Hausgeld** | Monatliche Vorschüsse an die WEG-Verwaltung (Betriebskosten + Instandhaltungsrücklage + nicht umlagefähige Kosten). |
| **Deduplikation** | Erkennung bereits bekannter Objekte im Funnel mittels Portal-ID oder Hash (PLZ + Wohnfläche + Preis). |

---

## Deal Lifecycle (Funnel)

```mermaid
flowchart LR
    A["Sourcing\n(Autopilot)"] --> B["Data\nEnrichment"]
    B --> C["Triage\n(Quick-Check)"]
    C -->|Pass| D["Watchlist\n(Favorites)"]
    C -->|Fail| E["Discard"]
    D --> F["Deep-Dive\n(Analyse)"]
    F --> G["Decision\n(Buy / Pass)"]
    G -->|Buy| H["Owned\n(Active Management)"]
```

---

## Epic Map

| Epic | Name | Scope |
|---|---|---|
| **1** | Bonitätsprofil & Financial Baseline | User-Setup: Einkommen, Steuerdaten, EK, Kreditlast |
| **2** | Agentic Deal Sourcing | Autopilot-Scraping, Scheduler, Deduplikation, Notifications |
| **3** | Data Structuring & Auto-Enrichment | Schätzung fehlender Felder, Splitting, GIGO-Prevention |
| **4** | Triage & Screener | Quick-Check, Heatmapping, Steuer-Flags, Shortlisting |
| **5** | Deep-Dive & Visual Comparison | Scatter-Plot, Side-by-Side, Cashflow-Projektion |
| **6** | Tax Engine | AfA-Optimierung, § 35c Sanierung |
