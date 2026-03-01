# Epic 5: Deep-Dive & Visual Comparison (Die Analyse)

> **Purpose:** Die detaillierte Auswertung der Favoriten auf Einzel- und Portfolioebene.

---

## US 5.1 — Scatter-Plot (Watchlist)

| Field | Value |
|---|---|
| **ID** | `US-5.1` |
| **Titel** | Scatter-Plot (Watchlist Overview) |
| **Als** | Nutzer |
| **Möchte ich** | meine Favoriten als Punktediagramm sehen |
| **Damit** | ich den "Sweet Spot" (hohe Rendite bei geringem EK-Einsatz) sofort identifiziere |
| **Epic** | 5 — Deep-Dive |
| **Priorität** | HIGH |

### Acceptance Criteria

```gherkin
GIVEN die Watchlist enthält ≥ 2 Favoriten
WHEN die Scatter-Plot-Ansicht geöffnet wird
THEN wird ein Punktediagramm gerendert mit:
  - X-Achse: Eigenkapitaleinsatz (€)
  - Y-Achse: Nachsteuer-Rendite (ROE, %)
  - Jeder Punkt = 1 Objekt
  - Punkt-Farbe = Triage-Ampel (grün/gelb/rot)
  - Punkt-Größe = Kaufpreis (relativer Radius)

AND der Sweet Spot (oben links: niedriges EK + hohe Rendite) ist visuell hervorgehoben (z. B. schattierter Bereich)
AND Hover/Tap auf einen Punkt zeigt einen Tooltip mit:
  - Objektadresse (anonymisiert: PLZ + Stadtteil)
  - ROE, IRR, Cashflow
```

### Chart Configuration

| Axis | Field | Unit | Range |
|---|---|---|---|
| X | `equityRequired` | EUR | Auto-scale |
| Y | `roeYear1` | % | -10 % – 30 % |
| Color | `triageStatus` | Enum | green/yellow/red |
| Size | `purchasePrice` | EUR | Relative radius |

---

## US 5.2 — Side-by-Side Matrix

| Field | Value |
|---|---|
| **ID** | `US-5.2` |
| **Titel** | Side-by-Side-Vergleich (Max. 4 Objekte) |
| **Als** | Nutzer |
| **Möchte ich** | bis zu 4 Objekte nebeneinander vergleichen |
| **Damit** | ich fundiert zwischen meinen Top-Kandidaten entscheiden kann |
| **Epic** | 5 — Deep-Dive |
| **Priorität** | CRITICAL |

### Acceptance Criteria

```gherkin
GIVEN der Nutzer wählt 2–4 Objekte aus der Watchlist
WHEN die Side-by-Side-Ansicht geöffnet wird
THEN werden die Objekte als Spalten nebeneinander dargestellt mit folgenden Zeilen:
  - 📸 Objektbild
  - Kaufpreis / m²-Preis
  - Bruttomietrendite
  - Netto-Cashflow (Monat)
  - ROE (Jahr 1)
  - IRR (über 10 / 20 / 30 Jahre)
  - AfA-Methode & jährliche AfA
  - Steuerersparnis (Jahr 1)

GIVEN der Nutzer ändert einen globalen Parameter (z. B. Zins-Slider von 3.0% auf 3.5%)
THEN aktualisieren sich ALLE 4 Spalten synchron in Echtzeit (<200ms)

GIVEN die Ansicht ist auf einem mobilen Gerät
THEN werden die Spalten horizontal wischbar (Swipe-to-compare, Constraint #4)
AND die Zeilen-Bezeichnungen (linke Spalte) bleiben sticky/fixiert
```

### Global Parameter Sliders

| Parameter | Min | Max | Step | Default |
|---|---|---|---|---|
| Zinssatz | 1.0 % | 6.0 % | 0.1 % | 3.5 % |
| Tilgungssatz | 1.0 % | 4.0 % | 0.5 % | 2.0 % |
| Mietsteigerung p.a. | 0 % | 5 % | 0.5 % | 2.0 % |
| Wertsteigerung p.a. | 0 % | 5 % | 0.5 % | 1.5 % |
| Instandhaltung (% Gebäudewert) | 0.5 % | 2.0 % | 0.25 % | 1.0 % |

---

## US 5.3 — Liquiditäts-Impact-Graph

| Field | Value |
|---|---|
| **ID** | `US-5.3` |
| **Titel** | Liquiditäts-Impact-Graph (30-Jahres-Projektion) |
| **Als** | Nutzer |
| **Möchte ich** | ein Liniendiagramm über 30 Jahre sehen |
| **Damit** | ich den exakten Netto-Cashflow pro Jahr nachvollziehe, inklusive Steuererstattungs-Spitzen |
| **Epic** | 5 — Deep-Dive |
| **Priorität** | HIGH |

### Acceptance Criteria

```gherkin
GIVEN ein Objekt im Deep-Dive ist ausgewählt
WHEN der Liquiditäts-Graph gerendert wird
THEN zeigt er ein Liniendiagramm mit:
  - X-Achse: Jahre (0–30)
  - Y-Achse: Netto-Cashflow (€)
  - Linie 1 (durchgezogen): Cashflow NACH Steuern
  - Linie 2 (gestrichelt): Cashflow VOR Steuern
  - Fläche (grün): Steuererstattung (Differenz der Linien, wenn positiv)
  - Fläche (rot): Steuernachzahlung (wenn Cashflow positiv steuerpflichtig)

AND die Steuererstattungs-Spitzen in den ersten Jahren (degressive AfA)
    sind mit einem Annotation-Marker versehen ("AfA-Effekt: +2.400 €")

GIVEN der Nutzer hoverted über ein Jahr
THEN zeigt ein Tooltip die detaillierte Aufschlüsselung:
  - Mieteinnahmen
  - Zinskosten
  - Tilgung
  - Bewirtschaftungskosten
  - AfA-Abschreibung
  - Steuerersparnis/-last
  - = Netto-Cashflow
```

### Key Visual Events

| Jahr | Event | Visual |
|---|---|---|
| 1–5 | Hohe AfA-Erstattung (5% degressiv) | Breite grüne Fläche |
| ~7–10 | Wechsel zu linearer AfA | Knick in der Steuererstattungs-Kurve |
| 10 | Ende Zinsbindung (optional) | Vertikale gestrichelte Linie |
| 15–20 | Tilgung übersteigt Zinsen → steuerbare Gewinne | Fläche wechselt zu rot |
| 30 | Projektions-Ende | Endwert-Annotation |
