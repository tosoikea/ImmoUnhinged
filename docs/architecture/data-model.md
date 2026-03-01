# Canonical Data Model

> **Purpose:** Definiert die Kern-Entitäten und ihre Beziehungen. Dient als Referenz für Datenbankschema, API-Contracts und Frontend-State. Das Modell folgt einem **Funnel-orientierten Design** mit einer flexiblen EAV-Eigenschaftsstruktur.

---

## Design Principles

1. **Funnel-First:** Jede Immobilie durchläuft den Lifecycle: Sourced → Valued → Deal → Enriched → Owned
2. **Flexible Properties (EAV):** Objekteigenschaften werden als Schlüssel-Wert-Paare gespeichert mit `value`, `isEstimate`, `reasoning` — so können neue Felder ohne Schema-Migration hinzugefügt werden
3. **Separation of Concerns:** `Property` (das physische Objekt), `Deal` (der Funnel-Status), `Valuation` (die finanzielle Bewertung) und `OwnedProperty` (aktives Management) sind eigenständige Entitäten

---

## Entity Relationship Diagram

```mermaid
erDiagram
    USER ||--o{ CHANNEL : "configures"
    USER ||--|| FINANCIAL_PROFILE : "has"
    CHANNEL ||--o{ SCRAPING_JOB : "triggers"
    SCRAPING_JOB ||--o{ PROPERTY : "discovers"
    PROPERTY ||--o{ PROPERTY_ATTRIBUTE : "has"
    PROPERTY ||--o{ PRICE_HISTORY : "tracks"
    PROPERTY ||--o{ VALUATION : "is valued by"
    PROPERTY ||--|| DEAL : "enters funnel as"
    DEAL ||--o{ DEAL_EVENT : "tracks interactions"
    USER ||--o{ DEAL : "owns (in funnel)"
    DEAL ||--o| OWNED_PROPERTY : "converts to"
    VALUATION ||--o{ PROJECTION : "generates"
```

---

## Core Entities

### User

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `email` | String | ✓ | Login identifier |
| `displayName` | String | | Name (z. B. für Ehepaare: "Max & Anna") |
| `createdAt` | DateTime | ✓ | Registration timestamp |

### FinancialProfile

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `userId` | FK → User | ✓ | Owner |
| `grossIncome` | Decimal | ✓ | Bruttoeinkommen (EUR/Jahr) — gemeinsam veranlagt, falls verheiratet |
| `netIncome` | Decimal | | Nettoeinkommen (EUR/Monat) — from OCR or manual |
| `taxClass` | Enum(1–6) | ✓ | Steuerklasse |
| `jointAssessment` | Boolean | ✓ | Zusammenveranlagung (Ehepaare) |
| `churchTax` | Boolean | ✓ | Kirchensteuer ja/nein |
| `federalState` | Enum | ✓ | Bundesland (für GrESt) |
| `availableEquity` | Decimal | ✓ | Eigenkapital (EUR) |
| `marginalTaxRate` | Decimal | computed | Grenzsteuersatz |
| `borrowingPower` | Decimal | computed | Max. Finanzierungsvolumen |

### Channel

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `userId` | FK → User | ✓ | Owner |
| `portalName` | Enum | ✓ | z.B. IMMOSCOUT, KENSINGTON |
| `searchUrl` | String | ✓ | Portal-Such-URL |
| `schedule` | Enum(MANUAL, DAILY, WEEKLY) | ✓ | Abruf-Frequenz |
| `isActive` | Boolean | ✓ | Aktiv/Pausiert |
| `lastRunAt` | DateTime | | Letzter erfolgreicher Abruf |

---

## The Flexible Property Model

> [!IMPORTANT]
> Das Property-Modell folgt einem **EAV-Pattern (Entity-Attribute-Value)**: Statt starrer Spalten wird jede Eigenschaft als eigene Zeile in `PropertyAttribute` gespeichert. Dies ermöglicht es, neue Felder ohne Datenbank-Migration hinzuzufügen und pro Eigenschaft Metadaten (Schätzung? Begründung?) zu erfassen.

### Property

Die Kerntabelle für das physische Immobilienobjekt. Enthält nur die minimalen, **immer vorhandenen** Identifizierungsfelder.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `userId` | FK → User | ✓ | Besitzer im System |
| `portalId` | String | | Externe Portal-ID (für Deduplikation) |
| `dedupHash` | String(64) | ✓ | SHA256(plz\|wohnflaeche\|kaufpreis) |
| `source` | Enum | ✓ | IMMOSCOUT, KENSINGTON, MANUAL, etc. |
| `propertyType` | Enum | ✓ | ETW, EFH, MFH, GRUNDSTUECK |
| `postalCode` | String(5) | ✓ | PLZ |
| `createdAt` | DateTime | ✓ | Zeitpunkt des Imports |
| `lastSeenAt` | DateTime | ✓ | Letztes Scraping-Sighting |

### PropertyAttribute

Jede Eigenschaft eines Objekts wird als eigene Zeile gespeichert. Dieses EAV-Pattern ermöglicht:
- Nachträgliches Anreichern ohne Schema-Änderung
- Tracking ob ein Wert geschätzt oder verifiziert ist
- Begründung für Schätzungen (z. B. "Mietspiegel PLZ 50667")

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `propertyId` | FK → Property | ✓ | Zugehöriges Objekt |
| `key` | String | ✓ | Attribut-Name (siehe Attribute Catalog) |
| `value` | String | ✓ | Wert als String (wird je nach `dataType` geparst) |
| `dataType` | Enum | ✓ | STRING, DECIMAL, INTEGER, BOOLEAN, DATE, ENUM |
| `isEstimate` | Boolean | ✓ | `true` = Systemschätzung (⚠️), `false` = verifiziert (✓) |
| `reasoning` | String | | Begründung für den Wert (z. B. "Mietspiegel 2024, PLZ 50667") |
| `source` | Enum | ✓ | SCRAPED, ESTIMATED, USER_INPUT, ENRICHED |
| `updatedAt` | DateTime | ✓ | Letzte Aktualisierung |

### Attribute Catalog (Well-Known Keys)

> [!NOTE]
> Der `key` in `PropertyAttribute` ist ein freier String, aber die folgenden Keys sind standardisiert und werden von der Engine erwartet. Neue Keys können jederzeit hinzugefügt werden.

| Key | DataType | Unit | Description | GIGO? |
|---|---|---|---|---|
| `title` | STRING | — | Exposé-Titel | |
| `purchasePrice` | DECIMAL | EUR | Kaufpreis | |
| `livingArea` | DECIMAL | m² | Wohnfläche | |
| `plotArea` | DECIMAL | m² | Grundstücksfläche | |
| `rooms` | DECIMAL | — | Zimmeranzahl | |
| `constructionYear` | INTEGER | — | Baujahr | **MANDATORY for AfA** |
| `city` | STRING | — | Stadt | |
| `district` | STRING | — | Stadtteil | |
| `coldRent` | DECIMAL | EUR/Monat | Kaltmiete | |
| `maintenanceFee` | DECIMAL | EUR/Monat | Hausgeld gesamt | |
| `maintenanceFeeSplit` | DECIMAL | % | Umlagefähiger Anteil | |
| `landValue` | DECIMAL | EUR | Bodenwert | |
| `buildingShare` | DECIMAL | % | Gebäudeanteil (default: 80/70) | |
| `purchaseDate` | DATE | — | Kaufdatum (Stichtag-Logik) | |
| `usageType` | ENUM | — | RENTAL / OWNER_OCCUPIED | |
| `renovationCosts` | DECIMAL | EUR | Sanierungskosten (§ 35c) | |
| `imageUrls` | STRING | — | Kommaseparierte Bild-URLs | |
| `description` | STRING | — | Freitext-Beschreibung | |
| `energyClass` | STRING | — | Energieeffizienzklasse | |
| `heatingType` | STRING | — | Heizungsart | |
| `parkingSpaces` | INTEGER | — | Anzahl Stellplätze | |
| `floor` | INTEGER | — | Stockwerk (bei ETW) | |
| `balcony` | BOOLEAN | — | Balkon vorhanden | |
| `elevator` | BOOLEAN | — | Aufzug vorhanden | |

---

## Valuation & Deal Funnel

### Valuation

Eine finanzielle Bewertung eines Objekts. Mehrere Valuations pro Property möglich (z. B. mit unterschiedlichen Zins-Annahmen).

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `propertyId` | FK → Property | ✓ | Bewertetes Objekt |
| `configVersion` | String | ✓ | Verwendete Tax-Config-Version |
| `label` | String | | Optionales Label (z. B. "Konservativ", "Optimistisch") |
| `createdAt` | DateTime | ✓ | Bewertungszeitpunkt |
| **Finanzierungsparameter** | | | |
| `loanAmount` | Decimal | ✓ | Darlehensbetrag |
| `interestRate` | Decimal | ✓ | Zinssatz |
| `repaymentRate` | Decimal | ✓ | Tilgungssatz |
| `loanTermYears` | Integer | ✓ | Laufzeit |
| `equityInvested` | Decimal | computed | EK-Einsatz |
| **Schätz-Parameter** | | | |
| `rentIncreaseRate` | Decimal | ✓ | Jährliche Mietsteigerung |
| `valueAppreciationRate` | Decimal | ✓ | Jährliche Wertsteigerung |
| `maintenanceRate` | Decimal | ✓ | Instandhaltungsrücklage (% Gebäudewert) |
| **AfA** | | | |
| `afaMethod` | Enum | ✓ | LINEAR_2, LINEAR_2_5, LINEAR_3, DEGRESSIVE_5 |
| `afaSwitchYear` | Integer | | Wechseljahr degressiv → linear (computed oder override) |
| **Ergebnisse** | | | |
| `grossYield` | Decimal | computed | Bruttomietrendite |
| `netCashflowYear1` | Decimal | computed | Netto-Cashflow Jahr 1 |
| `roeYear1` | Decimal | computed | ROE Jahr 1 |
| `irr10` | Decimal | computed | IRR über 10 Jahre |
| `irr20` | Decimal | computed | IRR über 20 Jahre |
| `irr30` | Decimal | computed | IRR über 30 Jahre |

### Projection

Jahresweise Detailprojektion einer Valuation.

| Field | Type | Description |
|---|---|---|
| `id` | UUID | Primary key |
| `valuationId` | FK → Valuation | Zugehörige Bewertung |
| `year` | Integer | Projektionsjahr (1–30) |
| `rentalIncome` | Decimal | Mieteinnahmen |
| `interestPayment` | Decimal | Zinskosten |
| `principalPayment` | Decimal | Tilgung |
| `operatingCosts` | Decimal | Bewirtschaftungskosten |
| `depreciation` | Decimal | AfA-Betrag |
| `taxableResult` | Decimal | Steuerliches Ergebnis |
| `taxImpact` | Decimal | ΔSteuerlast |
| `netCashflow` | Decimal | Netto-Cashflow |
| `roe` | Decimal | ROE in diesem Jahr |
| `cumulativeCashflow` | Decimal | Kumulierter Cashflow |
| `remainingLoanBalance` | Decimal | Restschuld |
| `bookValue` | Decimal | Restbuchwert (AfA) |

### Deal

Der Funnel-Status eines Objekts. Jedes Property erzeugt genau einen Deal beim Eintritt in den Funnel.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `propertyId` | FK → Property | ✓ | Das bewertete Objekt |
| `userId` | FK → User | ✓ | Besitzer im Funnel |
| `status` | Enum | ✓ | Funnel-Status (siehe Lifecycle) |
| `rating` | Enum | | UNRATED, DISMISSED, INTERESTING, HOT, TOP_PICK |
| `triageResult` | Enum | | PASS, MARGINAL, FAIL |
| `activeValuationId` | FK → Valuation | | Aktuell aktive Bewertung |
| `notes` | Text | | Freitext-Notizen des Nutzers |
| `createdAt` | DateTime | ✓ | Eintritt in den Funnel |
| `updatedAt` | DateTime | ✓ | Letzte Statusänderung |

### DealEvent

Audit-Log für alle Interaktionen mit einem Deal.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `dealId` | FK → Deal | ✓ | Zugehöriger Deal |
| `eventType` | Enum | ✓ | STATUS_CHANGED, RATING_CHANGED, NOTE_ADDED, VALUATION_CREATED, ENRICHED, PURCHASED |
| `oldValue` | String | | Vorheriger Wert |
| `newValue` | String | | Neuer Wert |
| `timestamp` | DateTime | ✓ | Zeitpunkt des Events |

### OwnedProperty

Wenn ein Deal abgeschlossen wird (Kauf), wird das Objekt in aktives Management überführt.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | UUID | ✓ | Primary key |
| `propertyId` | FK → Property | ✓ | Das physische Objekt |
| `dealId` | FK → Deal | ✓ | Der abgeschlossene Deal |
| `userId` | FK → User | ✓ | Eigentümer |
| `purchaseDate` | Date | ✓ | Kaufdatum |
| `actualPurchasePrice` | Decimal | ✓ | Tatsächlicher Kaufpreis |
| `actualLoanAmount` | Decimal | | Tatsächlicher Darlehensbetrag |
| `actualInterestRate` | Decimal | | Tatsächlicher Zinssatz |
| `status` | Enum | ✓ | ACTIVE, SOLD |
| `createdAt` | DateTime | ✓ | Überführungszeitpunkt |

### PriceHistory

| Field | Type | Description |
|---|---|---|
| `id` | UUID | Primary key |
| `propertyId` | FK → Property | Objekt-Referenz |
| `price` | Decimal | Preis zum Zeitpunkt |
| `recordedAt` | DateTime | Zeitpunkt der Erfassung |
| `changePercent` | Decimal | Prozentuale Änderung zum Vorgänger |

---

## Deal Lifecycle (Funnel)

```mermaid
stateDiagram-v2
    [*] --> SOURCED: Property importiert
    SOURCED --> VALUED: Erste Valuation erstellt
    VALUED --> TRIAGED: Quick-Check ausgeführt

    TRIAGED --> DISMISSED: Rating = DISMISSED
    TRIAGED --> INTERESTING: Rating = INTERESTING / HOT
    DISMISSED --> TRIAGED: Undo / Restore

    INTERESTING --> DEEP_DIVE: Nutzer startet Deep-Dive
    DEEP_DIVE --> INTERESTING: Zurück zur Liste

    INTERESTING --> OFFER: Nutzer macht Angebot
    DEEP_DIVE --> OFFER: Nutzer macht Angebot

    OFFER --> PURCHASED: Kauf abgeschlossen → OwnedProperty angelegt
    OFFER --> INTERESTING: Angebot abgelehnt
```

### Rating Enum

| Rating | Bedeutung | Aktion |
|---|---|---|
| `UNRATED` | Noch nicht bewertet | Default nach Import |
| `DISMISSED` | Uninteressant, sofort verworfen | Swipe links / 🗑️ |
| `INTERESTING` | Merkenswert, weitere Analyse nötig | Swipe rechts / ❤️ |
| `HOT` | Sehr attraktiv, priorisieren | Manuelles Upgrade |
| `TOP_PICK` | Bestes Objekt im Funnel | Manuelles Upgrade |

---

## EAV Query Patterns

> [!TIP]
> Obwohl das EAV-Pattern flexibel ist, erfordern häufige Abfragen Pivot-Queries. Für Performance-kritische Views sollte ein **materialisierter View** erstellt werden.

### Example: Alle Properties mit Kaufpreis > 300.000 €

```sql
SELECT p.*
FROM property p
JOIN property_attribute pa ON pa.property_id = p.id
WHERE pa.key = 'purchasePrice'
  AND pa.data_type = 'DECIMAL'
  AND CAST(pa.value AS DECIMAL) > 300000;
```

### Example: Property als flache Zeile (Pivot)

```sql
SELECT
  p.id,
  p.postal_code,
  MAX(CASE WHEN pa.key = 'purchasePrice' THEN pa.value END) AS purchase_price,
  MAX(CASE WHEN pa.key = 'livingArea' THEN pa.value END) AS living_area,
  MAX(CASE WHEN pa.key = 'coldRent' THEN pa.value END) AS cold_rent,
  MAX(CASE WHEN pa.key = 'constructionYear' THEN pa.value END) AS construction_year,
  MAX(CASE WHEN pa.key = 'purchasePrice' THEN pa.is_estimate END) AS price_is_estimate
FROM property p
LEFT JOIN property_attribute pa ON pa.property_id = p.id
GROUP BY p.id, p.postal_code;
```
