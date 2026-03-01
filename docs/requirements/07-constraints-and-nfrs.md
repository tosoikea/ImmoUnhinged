# Constraints & Non-Functional Requirements

> **Purpose:** Rahmenbedingungen, die für ALLE Epics gelten und die architektonische und technische Umsetzung einschränken.

---

## C-1: Rechtliche Präzision (Steuerpräzision)

| Field | Value |
|---|---|
| **ID** | `C-1` |
| **Kategorie** | Legal / Correctness |
| **Priorität** | CRITICAL |

### Requirement

Alle steuerlichen Berechnungen **müssen** dem aktuellen Stand des EStG entsprechen. Jeder hart codierte Steuersatz, jede Freigrenze und jeder Freibetrag ist ein potenzieller Compliance-Fehler.

### Implementation Rules

1. **Zentralisierung:** ALLE Steuersätze, Freigrenzen und Staffelgrenzen werden in einer zentralen Konfigurationsdatei verwaltet → siehe [tax-config-schema.md](file:///c:/src/ImmoUnhinged/docs/architecture/tax-config-schema.md)
2. **Keine Magic Numbers:** Kein Steuer-Literal (z. B. `0.42`, `40000`, `0.03`) darf direkt im Berechnungscode stehen. Immer aus Config referenzieren.
3. **Versionierung:** Die Config enthält ein `validFrom` / `validUntil` Datum. Bei Gesetzesänderungen wird eine neue Version angelegt, nicht die bestehende überschrieben.
4. **Audit Trail:** Jede Berechnung speichert die Config-Version, die zum Berechnungszeitpunkt gültig war.

### Betroffene User Stories

`US-1.2`, `US-3.3`, `US-4.3`, `US-6.1`, `US-6.2`

---

## C-2: Anti-Bot-Resilienz (Scraping)

| Field | Value |
|---|---|
| **ID** | `C-2` |
| **Kategorie** | Technical / Infrastructure |
| **Priorität** | HIGH |

### Requirement

Das Sourcing muss robuste Anti-Bot-Maßnahmen umgehen, ohne gegen Nutzungsbedingungen zu verstoßen (soweit möglich). Offizielle APIs sind immer zu bevorzugen.

### Implementation Rules

1. **API-First:** Wenn ein Portal eine offizielle API anbietet (z. B. OpenImmo für ImmoScout24), MUSS diese verwendet werden.
2. **Headless Browser:** Für Portale ohne API: Puppeteer/Playwright mit randomisierten User-Agent-Strings.
3. **Rotierende Proxies:** IP-Rotation über einen Proxy-Pool (z. B. Residential Proxies).
4. **Rate Limiting:** Max. 1 Request / 3 Sekunden pro Portal (konfigurierbar).
5. **Retry-Strategie:** Exponential Backoff bei 429/503 Responses (siehe US-2.2).
6. **CAPTCHA-Handling:** Bei CAPTCHA-Erkennung → Job pausieren, Nutzer benachrichtigen.

### Betroffene User Stories

`US-2.1`, `US-2.2`

---

## C-3: Stichtags-Logik (Degressive AfA)

| Field | Value |
|---|---|
| **ID** | `C-3` |
| **Kategorie** | Business Logic / Legal |
| **Priorität** | CRITICAL |

### Requirement

Die **5 % degressive AfA** darf ausschließlich dann angewendet werden, wenn das Bau- **oder** Kaufdatum im Zeitraum **01.10.2023 bis 30.09.2029** liegt. Diese Stichtags-Logik ist gesetzlich zwingend.

### Implementation Rules

```typescript
function isDegressiveAfaEligible(
  constructionDate: Date,
  purchaseDate: Date
): boolean {
  const START = new Date("2023-10-01");
  const END   = new Date("2029-09-30");

  return (
    (constructionDate >= START && constructionDate <= END) ||
    (purchaseDate >= START && purchaseDate <= END)
  );
}
```

- Start/End-Datum MÜSSEN aus der zentralen Tax-Config stammen (nicht hardcoded)
- Wenn weder Bau- noch Kaufdatum bekannt: degressive AfA ist NICHT verfügbar
- Unit-Tests MÜSSEN Grenzfälle abdecken: `2023-09-30` (= NEIN), `2023-10-01` (= JA), `2029-09-30` (= JA), `2029-10-01` (= NEIN)

### Betroffene User Stories

`US-3.3`, `US-4.3`, `US-6.1`

---

## C-4: Mobile First / Usability

| Field | Value |
|---|---|
| **ID** | `C-4` |
| **Kategorie** | UX / Responsiveness |
| **Priorität** | HIGH |

### Requirement

Die Anwendung muss auf mobilen Endgeräten vollständig nutzbar sein. Spezifische Interaktionsmuster werden vorgeschrieben.

### Implementation Rules

| Feature | Desktop | Mobile |
|---|---|---|
| Side-by-Side-Vergleich (US 5.2) | Spalten nebeneinander | Horizontal wischbar (Swipe-to-compare) |
| Screener-Tabelle (US 4.2) | Normale Tabelle | Horizontal scrollbar, Leitspalte `sticky` |
| Tinder-Shortlisting (US 4.4) | Buttons + Keyboard | Touch-Swipe-Gestures |
| Scatter-Plot (US 5.1) | Hover-Tooltips | Touch-Tap-Tooltips |

### Technical Constraints

- **Breakpoints:** 
  - Mobile: < 768px
  - Tablet: 768px – 1024px
  - Desktop: > 1024px
- **Sticky Column:** `position: sticky; left: 0; z-index: 10;` mit Schatten-Separator
- **Touch Performance:** 60fps Scroll/Swipe, kein Layout-Jank
- **Viewport:** `<meta name="viewport" content="width=device-width, initial-scale=1">`

---

## NFR-1: Performance

| Metric | Target |
|---|---|
| Slider-Aktualisierung (US 5.2) | < 200ms |
| Triage Quick-Check (US 4.1) | < 500ms für 100 Objekte |
| Scatter-Plot-Rendering | < 1s für 50 Datenpunkte |
| Initial Page Load (LCP) | < 2.5s |
| 30-Jahres-Projektion | < 1s |

## NFR-2: Data Integrity

- Alle Berechnungen MÜSSEN reproduzierbar sein (deterministisch bei gleichen Inputs)
- Gleitkomma-Handling: Alle Geldbeträge in Cent (Integer) oder Decimal-Typ speichern
- Currency: EUR only (kein Multi-Currency-Support in v1)

## NFR-3: Accessibility

- WCAG 2.1 AA Compliance
- Farben: Ampelsystem darf nicht NUR auf Farbe basieren (zusätzliche Icons / Patterns)
- Keyboard-Navigation: Alle interaktiven Elemente per Tab erreichbar
- Screen-Reader: ARIA-Labels für Charts und dynamische Inhalte
