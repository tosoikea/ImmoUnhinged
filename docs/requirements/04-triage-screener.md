# Epic 4: Triage & Screener (Der Filter)

> **Purpose:** Die schnelle, massentaugliche Vorbewertung aller importierten Objekte anhand der User-Baseline.

---

## US 4.1 — Automatischer Quick-Check

| Field | Value |
|---|---|
| **ID** | `US-4.1` |
| **Titel** | Automatischer Quick-Check |
| **Als** | Investor |
| **Möchte ich** | sofort nach dem Import sehen, ob ein Objekt meine Mindestkriterien erfüllt |
| **Damit** | ich mich nur auf relevante Objekte konzentriere |
| **Epic** | 4 — Triage |
| **Priorität** | HIGH |

### Acceptance Criteria

```gherkin
GIVEN ein neues Objekt wird in den Funnel importiert
WHEN die Triage-Engine es gegen die globalen Mindestkriterien prüft
THEN erhält das Objekt einen Status:
  - ✅ PASS — alle Kriterien erfüllt
  - ⚠️ MARGINAL — knapp verfehlt (innerhalb 10%-Toleranz)
  - ❌ FAIL — Mindestkriterium deutlich verfehlt

GIVEN der Nutzer hat keine Mindestkriterien definiert
THEN verwendet das System Defaults:
  - Cashflow nach Steuern > 0 €
  - Kaufpreis ≤ MaxPurchasePrice (aus US 1.3)
```

### Configurable Filter Criteria

| Kriterium | Typ | Default | Editierbar |
|---|---|---|---|
| Min. Cashflow nach Steuern | EUR/Monat | > 0 € | ✓ |
| Max. Kaufpreis | EUR | = Borrowing Power | ✓ |
| Min. Bruttomietrendite | % | ≥ 4 % | ✓ |
| Max. Renovierungsbedarf | Enum | Keine Einschränkung | ✓ |
| Region (PLZ-Whitelist) | List | Leer (alle) | ✓ |

---

## US 4.2 — Heatmapping

| Field | Value |
|---|---|
| **ID** | `US-4.2` |
| **Titel** | Heatmapping in der Screener-Tabelle |
| **Als** | Nutzer |
| **Möchte ich** | ein Ampelsystem für alle KPIs in der Screener-Tabelle sehen |
| **Damit** | hochrentable Objekte sofort visuell ersichtlich sind |
| **Epic** | 4 — Triage |
| **Priorität** | MEDIUM |

### Acceptance Criteria

```gherkin
GIVEN die Screener-Tabelle zeigt alle Funnel-Objekte
WHEN ein KPI-Wert in einer Zelle angezeigt wird
THEN wird die Zelle farblich markiert:
  - 🟢 Grün: Überdurchschnittlich gut (> 75. Perzentil der Watchlist)
  - 🟡 Gelb: Durchschnitt (25.–75. Perzentil)
  - 🔴 Rot: Unterdurchschnittlich (< 25. Perzentil)

GIVEN negativer Cashflow nach Steuern
THEN ist die Zelle IMMER rot, unabhängig vom Perzentil
```

### Heatmapped Columns

| Spalte | Grün wenn | Rot wenn |
|---|---|---|
| Bruttomietrendite | > 6 % | < 3 % |
| Netto-Cashflow/Monat | > 200 € | < 0 € |
| ROE (Jahr 1) | > 8 % | < 0 % |
| Kaufpreis/m² | < regionaler Median | > 130 % des Medians |

### Mobile Constraint (Constraint #4)

- Tabelle muss horizontal scrollbar sein
- Leitspalte ("Objekt-ID" oder "Bild") bleibt `position: sticky; left: 0`
- Touch-Scrolling muss flüssig sein (kein CSS-Jank)

---

## US 4.3 — Steuer-Auto-Flagging

| Field | Value |
|---|---|
| **ID** | `US-4.3` |
| **Titel** | Steuer-Auto-Flagging mit Badges |
| **Als** | Investor |
| **Möchte ich** | Objekte mit besonderen Steuervorteilen sofort erkennen |
| **Damit** | ich steueroptimale Deals priorisieren kann |
| **Epic** | 4 — Triage |
| **Priorität** | HIGH |

### Acceptance Criteria

```gherkin
GIVEN ein Objekt hat Baujahr ≥ 2023 UND Kaufdatum im Zeitraum 01.10.2023–30.09.2029
THEN erhält es das Badge "5% degressive AfA" (blau)

GIVEN ein Objekt erfüllt die Voraussetzungen für § 7b EStG (Mietwohnungsneubau)
THEN erhält es das Badge "§ 7b Sonder-AfA" (gold)

GIVEN ein Objekt ist als Eigennutzung markiert UND Sanierungskosten sind hinterlegt
THEN erhält es das Badge "§ 35c Sanierung" (grün)

GIVEN ein Objekt hat den "Preis-Update"-Tag (aus US 2.3)
THEN wird ein zusätzliches Badge "Preis ↓ 5%" oder "Preis ↑ 3%" angezeigt
```

### Badge Catalog

| Badge | Farbe | Bedingung |
|---|---|---|
| `5% degressive AfA` | Blau | Baujahr ≥ 2023 + Stichtag |
| `§ 7b Sonder-AfA` | Gold | Mietwohnungsneubau |
| `§ 35c Sanierung` | Grün | Eigennutzung + Sanierungskosten |
| `Preis ↓ X%` | Grün | Preisreduktion erkannt |
| `Preis ↑ X%` | Rot | Preiserhöhung erkannt |

---

## US 4.4 — Tinder-Shortlisting

| Field | Value |
|---|---|
| **ID** | `US-4.4` |
| **Titel** | Tinder-Shortlisting (Swipe UX) |
| **Als** | Nutzer |
| **Möchte ich** | Objekte schnell als "Favorit" oder "Verwerfen" einstufen |
| **Damit** | ich meine Watchlist effizient aufbauen kann |
| **Epic** | 4 — Triage |
| **Priorität** | MEDIUM |

### Acceptance Criteria

```gherkin
GIVEN ein Objekt wird in der Screener-Ansicht angezeigt
WHEN der Nutzer nach rechts wischt oder ❤️ klickt
THEN wird das Objekt auf die "Favoriten"-Watchlist verschoben

WHEN der Nutzer nach links wischt oder 🗑️ klickt
THEN wird das Objekt als "Verworfen" markiert
AND es verschwindet aus dem Screener (bleibt aber in der DB mit Status "discarded")

GIVEN der Nutzer öffnet die "Verworfen"-Ansicht
THEN kann er Objekte wiederherstellen (undo)
```

### UI Modes

| Gerät | Interaktion |
|---|---|
| **Mobile** | Swipe Links/Rechts (Touch-Gestures) |
| **Desktop** | Buttons ❤️ / 🗑️ + Keyboard Shortcuts (→ / ←) |
