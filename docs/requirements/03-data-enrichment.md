# Epic 3: Data Structuring & Auto-Enrichment (Zero-Data-Entry)

> **Purpose:** Rohe Exposé-Daten sind lückenhaft. Das System bereitet die Daten so auf, dass die Steuer-Engine fehlerfrei arbeiten kann.

---

## US 3.1 — Systemschätzungen

| Field | Value |
|---|---|
| **ID** | `US-3.1` |
| **Titel** | Systemschätzungen |
| **Als** | Nutzer |
| **Möchte ich** | dass fehlende Werte durch Benchmark-Datenbanken geschätzt werden |
| **Damit** | die Steuer-Engine auch mit unvollständigen Daten arbeiten kann |
| **Epic** | 3 — Data Enrichment |
| **Priorität** | HIGH |

### Acceptance Criteria

```gherkin
GIVEN ein importiertes Objekt hat fehlende Felder (z. B. Miete, Hausgeld)
WHEN das System die Lücken erkennt
THEN wird jeder fehlende Wert durch eine Systemschätzung befüllt:
  - Marktübliche Miete: basierend auf PLZ + Wohnfläche + Baujahr
  - Hausgeld-Aufteilung: 70% umlagefähig / 30% nicht umlagefähig (default)

AND jeder geschätzte Wert ist visuell mit einem gelben Warn-Icon (⚠️) markiert
AND ein Tooltip zeigt "Systemannahme — bitte prüfen"

GIVEN der Nutzer überschreibt einen geschätzten Wert
THEN wird das Warn-Icon entfernt und der Wert als "verifiziert" markiert
```

### Estimation Sources

| Feld | Schätz-Methode | Default/Fallback |
|---|---|---|
| Kaltmiete | PLZ-basierter Mietspiegel (API oder statische Tabelle) | Median der PLZ-Region |
| Hausgeld | Erfahrungswert pro m² | 3,50 €/m² (gesamt) |
| Hausgeld-Split | Faustregel | 70 % umlagefähig / 30 % nicht |
| Instandhaltungsrücklage | Peterssche Formel oder Pauschal | 1 % des Gebäudewerts p.a. |

### Visual Contract

```
┌──────────────────────────────────┐
│ Kaltmiete:   850,00 €  ⚠️       │ ← gelb hinterlegt
│ Hausgeld:    280,00 €  ✓        │ ← weiß, verifiziert
│ Bodenwert:   — (nicht gesch.)   │
└──────────────────────────────────┘
```

---

## US 3.2 — Gebäudeanteil-Splitting

| Field | Value |
|---|---|
| **ID** | `US-3.2` |
| **Titel** | Gebäudeanteil-Splitting |
| **Als** | System |
| **Erzwinge ich** | eine korrekte Aufteilung in Boden- und Gebäudeanteil |
| **Damit** | die AfA auf den korrekten Gebäudeanteil berechnet wird |
| **Epic** | 3 — Data Enrichment |
| **Priorität** | CRITICAL |

### Acceptance Criteria

```gherkin
GIVEN ein Objekt hat keinen expliziten Bodenwert
WHEN das System den Gebäudeanteil berechnet
THEN wird folgende Default-Aufteilung angewendet:
  - Wohnung (ETW): 80% Gebäude / 20% Boden
  - Haus (EFH/MFH): 70% Gebäude / 30% Boden

AND der Gebäudeanteil wird als Systemannahme (⚠️) markiert
AND der Nutzer kann den Prozentsatz manuell anpassen (Slider: 50%–95%)

GIVEN der Nutzer gibt einen konkreten Bodenwert ein (z. B. aus Gutachten)
THEN berechnet das System den Gebäudeanteil als:
  Gebäudeanteil = Kaufpreis - Bodenwert
AND der Gebäudeanteil wird als "verifiziert" (✓) markiert
```

### Defaults

| Objekttyp | Gebäudeanteil | Bodenanteil | Quelle |
|---|---|---|---|
| `ETW` (Eigentumswohnung) | 80 % | 20 % | Marktstandard / Praxis |
| `EFH` (Einfamilienhaus) | 70 % | 30 % | Marktstandard / Praxis |
| `MFH` (Mehrfamilienhaus) | 70 % | 30 % | Marktstandard / Praxis |

> [!IMPORTANT]
> Der Gebäudeanteil ist die Bemessungsgrundlage für JEDE AfA-Berechnung. Ein Fehler hier propagiert sich durch alle Cashflow-Prognosen.

---

## US 3.3 — GIGO-Prevention (Baujahr)

| Field | Value |
|---|---|
| **ID** | `US-3.3` |
| **Titel** | GIGO-Prevention (Pflichtfeld Baujahr) |
| **Als** | System |
| **Erzwinge ich** | die Eingabe des Baujahrs vor jeder AfA-Berechnung |
| **Damit** | die korrekte AfA-Methode (3 % linear vs. 5 % degressiv) angewendet wird |
| **Epic** | 3 — Data Enrichment |
| **Priorität** | CRITICAL |

### Acceptance Criteria

```gherkin
GIVEN ein Objekt hat kein Baujahr gesetzt
WHEN der Nutzer eine AfA-Berechnung oder Deep-Dive startet
THEN blockiert das System die Berechnung
AND zeigt ein Mandatory-Field-Popup:
  "Das Baujahr wird benötigt, um die korrekte AfA-Methode zu bestimmen.
   Bitte geben Sie das Baujahr ein."
AND der Fokus springt auf das Baujahr-Eingabefeld

GIVEN das Baujahr liegt ≥ 2023 UND Kaufdatum zwischen 01.10.2023 und 30.09.2029
THEN wird automatisch die Option "5% degressive AfA" als Default vorgeschlagen
AND alternative "3% linear" bleibt auswählbar

GIVEN das Baujahr liegt < 2023
THEN wird ausschließlich lineare AfA angeboten:
  - Baujahr < 1925: 2,5 % p.a. (§ 7 Abs. 4 Nr. 1 EStG)
  - Baujahr 1925–2022: 2 % p.a. (§ 7 Abs. 4 Nr. 2 EStG alt)
  - Baujahr ≥ 2023: 3 % p.a. (§ 7 Abs. 4 Nr. 2 EStG neu)
```

### AfA Decision Matrix

| Baujahr | Kaufdatum | AfA-Methode | Satz |
|---|---|---|---|
| < 1925 | beliebig | Linear | 2,5 % p.a. |
| 1925 – 2022 | beliebig | Linear | 2,0 % p.a. |
| ≥ 2023 | < 01.10.2023 | Linear | 3,0 % p.a. |
| ≥ 2023 | 01.10.2023 – 30.09.2029 | **Degressiv** (default) ODER Linear | **5,0 %** / 3,0 % |
| ≥ 2023 | > 30.09.2029 | Linear | 3,0 % p.a. |

> [!CAUTION]
> Die Stichtagslogik (01.10.2023 – 30.09.2029) ist gesetzlich zwingend. Ein Fehler hier führt zu falschen Steuerberechnungen und potentieller Haftung. Siehe Constraint #3.
