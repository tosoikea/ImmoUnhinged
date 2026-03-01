# Epic 2: Agentic Deal Sourcing (Der Autopilot)

> **Purpose:** Das System arbeitet autonom als digitaler Makler und füllt den Funnel kontinuierlich mit neuen Objekten.

---

## US 2.1 — Channel Setup

| Field | Value |
|---|---|
| **ID** | `US-2.1` |
| **Titel** | Channel Setup |
| **Als** | Nutzer |
| **Möchte ich** | URLs von Zielportalen hinterlegen (z. B. Kensington, ImmoScout) |
| **Damit** | das System die Quelle erkennt und einen dedizierten Scraping-Agenten einrichtet |
| **Epic** | 2 — Deal Sourcing |
| **Priorität** | CRITICAL |

### Acceptance Criteria

```gherkin
GIVEN der Nutzer gibt eine URL ein (z. B. https://www.immobilienscout24.de/Suche/...)
WHEN das System die URL analysiert
THEN erkennt es das Portal automatisch (via URL-Pattern-Matching)
AND erstellt einen Channel mit:
  - Portal-Name
  - Such-URL
  - Status: "Aktiv" / "Pausiert"
  - Letzter Abruf: Timestamp

GIVEN die URL keinem bekannten Portal entspricht
THEN zeigt das System eine Warnung "Unbekanntes Portal — bitte manuell konfigurieren"
```

### Supported Portals (Initial)

| Portal | URL Pattern | API verfügbar? |
|---|---|---|
| ImmoScout24 | `immobilienscout24.de` | Ja (OpenImmo REST) |
| Kensington | `kfrankfurt.de` / `kensington.de` | Nein → Headless Scraping |
| Immowelt | `immowelt.de` | Teilweise |
| eBay Kleinanzeigen | `kleinanzeigen.de` | Nein → Headless Scraping |

### Agent Implementation Notes

- **API-first:** Wenn offizielle API vorhanden (z. B. OpenImmo), immer bevorzugen (Constraint #2)
- **Fallback:** Headless Browser (Puppeteer/Playwright) + rotierende Proxies
- **Portal-Adapter Pattern:** Jedes Portal bekommt einen eigenen Adapter (Strategy Pattern), der ein normalisiertes `RawDeal`-Objekt zurückgibt

---

## US 2.2 — Scheduler & Autopilot

| Field | Value |
|---|---|
| **ID** | `US-2.2` |
| **Titel** | Scheduler & Autopilot |
| **Als** | Nutzer |
| **Möchte ich** | die Abruf-Frequenz konfigurieren (Manuell, Täglich, Wöchentlich) |
| **Damit** | das System die Jobs im Hintergrund ausführt |
| **Epic** | 2 — Deal Sourcing |
| **Priorität** | HIGH |

### Acceptance Criteria

```gherkin
GIVEN der Nutzer setzt einen Channel auf "Täglich"
WHEN der Scheduler den nächsten Job-Slot erreicht
THEN wird der Scraping-Agent für diesen Channel ausgelöst
AND das Ergebnis wird im Channel-Dashboard als Log-Eintrag angezeigt:
  - Timestamp
  - Anzahl gefundene Objekte
  - Anzahl neue Objekte (nach Deduplikation)
  - Fehler (falls aufgetreten)

GIVEN der Scraping-Agent scheitert (z. B. Anti-Bot, Timeout)
THEN wird der Fehler geloggt und der nächste Retry nach 1h geplant (max. 3 Retries)
```

### Schedule Options

| Mode | Verhalten |
|---|---|
| `MANUAL` | Nur auf expliziten Button-Klick |
| `DAILY` | Einmal täglich um configurable Uhrzeit (default: 06:00 UTC) |
| `WEEKLY` | Einmal pro Woche am konfigurierbaren Wochentag |

---

## US 2.3 — State-Management & Deduplikation

| Field | Value |
|---|---|
| **ID** | `US-2.3` |
| **Titel** | State-Management & Deduplikation |
| **Als** | Systemarchitekt |
| **Fordere ich** | dass neue Scrapings mit der Datenbank abgeglichen werden |
| **Damit** | nur neue Objekte angelegt werden; bei Preisänderungen ein Tag gesetzt wird |
| **Epic** | 2 — Deal Sourcing |
| **Priorität** | CRITICAL |

### Acceptance Criteria

```gherkin
GIVEN ein Scraping-Durchlauf liefert N Objekte
WHEN das System sie gegen die DB abgleicht
THEN wird für jedes Objekt entschieden:
  - Match via portal_id → bekannt
  - Match via hash(plz + wohnflaeche + preis) → bekannt
  - Kein Match → NEUES Objekt, wird angelegt

GIVEN ein bekanntes Objekt hat einen neuen Preis
THEN wird ein "Preis-Update"-Tag gesetzt mit:
  - Alter Preis
  - Neuer Preis
  - Prozentuale Änderung
  - Timestamp der Änderung

GIVEN ein bekanntes Objekt ist unverändert
THEN wird nur der `lastSeen`-Timestamp aktualisiert
```

### Dedup Hash Algorithm

```
hash = SHA256(normalize(plz) + "|" + normalize(wohnflaeche_m2) + "|" + normalize(kaufpreis))
```

- `normalize(plz)`: Trim, zero-pad to 5 digits
- `normalize(wohnflaeche_m2)`: Round to integer
- `normalize(kaufpreis)`: Round to nearest 1000

---

## US 2.4 — Agentic Notification

| Field | Value |
|---|---|
| **ID** | `US-2.4` |
| **Titel** | Agentic Notification |
| **Als** | Nutzer |
| **Möchte ich** | nach einem automatischen Durchlauf eine aggregierte Zusammenfassung erhalten |
| **Damit** | ich nur bei relevanten Änderungen aktiv werden muss |
| **Epic** | 2 — Deal Sourcing |
| **Priorität** | MEDIUM |

### Acceptance Criteria

```gherkin
GIVEN ein automatischer Scraping-Durchlauf wurde abgeschlossen
WHEN mindestens 1 neues oder geändertes Objekt existiert
THEN erhält der Nutzer eine Notification mit:
  - "5 neue Deals gefunden"
  - "1 erfüllt deine Kriterien" (Triage-Pass)
  - "2 Preisänderungen"

GIVEN es gibt keine Änderungen
THEN wird KEINE Notification gesendet (kein Spam)
```

### Notification Channels

| Channel | Phase |
|---|---|
| In-App Push | MVP |
| E-Mail (Digest) | Post-MVP |
| Webhook (Custom) | Future |
