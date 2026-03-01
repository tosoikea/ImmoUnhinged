# Epic 6: Tax Engine (Steuerliche Optimierung)

> **Purpose:** Steuerliche Optimierungslogik für private Immobilieninvestoren — AfA-Strategie und Sanierungsermäßigungen.

---

## US 6.1 — AfA-Optimierer

| Field | Value |
|---|---|
| **ID** | `US-6.1` |
| **Titel** | AfA-Optimierer (Degressiv → Linear Wechsel) |
| **Als** | System |
| **Berechne ich** | den optimalen Wechselzeitpunkt von degressiver zu linearer AfA |
| **Damit** | die Cashflow-Prognose steuerlich maximal optimiert ist |
| **Epic** | 6 — Tax Engine |
| **Priorität** | CRITICAL |

### Acceptance Criteria

```gherkin
GIVEN ein Objekt nutzt die 5% degressive AfA
WHEN die 30-Jahres-Projektion berechnet wird
THEN findet das System automatisch das Jahr T, in dem:
  LinearAfA_annual > DegressivAfA_annual(T)
  (d.h. 3% × Gebäudewert > 5% × Restbuchwert(T))

AND ab Jahr T wird automatisch zur linearen AfA gewechselt
AND der Wechsel wird im Liquiditäts-Graph als Annotation markiert
AND die Gesamtlaufzeit bis Voll-Abschreibung wird angezeigt

GIVEN der Nutzer möchte den Wechselzeitpunkt manuell setzen
THEN kann er das über ein Override-Dropdown ("Wechsel in Jahr: __")
```

### Algorithm

```
for each year t from 1 to 50:
  degressive(t) = 0.05 × restbuchwert(t-1)     // 5% vom Restbuchwert
  linear(t)     = 0.03 × gebaeudewert_initial   // 3% vom Anfangswert

  if linear(t) >= degressive(t):
    switchYear = t
    break

// After switch: apply linear for remaining years
// Total depreciation capped at 100% of gebaeudewert_initial
```

### Example (Gebäudewert 200.000 €)

| Jahr | Restbuchwert | Degressiv (5%) | Linear (3%) | Besser |
|---|---|---|---|---|
| 1 | 200.000 | 10.000 | 6.000 | Degressiv |
| 5 | 162.380 | 8.119 | 6.000 | Degressiv |
| 10 | 125.779 | 6.289 | 6.000 | Degressiv |
| **11** | **119.490** | **5.975** | **6.000** | **→ Linear** |
| 12+ | – | – | 6.000 | Linear |

---

## US 6.2 — § 35c EStG (Energetische Sanierung)

| Field | Value |
|---|---|
| **ID** | `US-6.2` |
| **Titel** | § 35c EStG — Steuerermäßigung für Sanierung |
| **Als** | Investor mit Eigennutzung |
| **Möchte ich** | Sanierungskosten eingeben |
| **Damit** | das System die gestaffelte Steuerermäßigung korrekt berechnet |
| **Epic** | 6 — Tax Engine |
| **Priorität** | MEDIUM |

### Acceptance Criteria

```gherkin
GIVEN ein Objekt ist als "Eigennutzung" markiert
AND der Nutzer gibt Sanierungskosten ein
WHEN das System die Steuerermäßigung berechnet
THEN wird § 35c EStG angewendet:
  - 20% der Kosten, max. 40.000 €
  - Staffelung über 3 Jahre:
    - Jahr 1: 7% der Kosten
    - Jahr 2: 7% der Kosten
    - Jahr 3: 6% der Kosten
  - Abzug DIREKT von der Steuerschuld (nicht vom Einkommen!)

GIVEN die Kosten übersteigen 200.000 € (→ 20% = 40.000 €)
THEN wird der Abzug auf 40.000 € gedeckelt
AND eine Info-Box zeigt "Maximum erreicht: 40.000 € Steuerabzug"

GIVEN das Objekt ist als "Vermietung" markiert
THEN ist § 35c NICHT verfügbar
AND ein Tooltip erklärt: "Nur für selbstgenutztes Wohneigentum (§ 35c EStG)"
```

### Berechnung

```
sanierungskosten = min(eingabe, 200_000)  // implizites Cap via 20%-Regel
steuerabzug_total = sanierungskosten × 0.20
steuerabzug_total = min(steuerabzug_total, 40_000)

jahr_1 = sanierungskosten × 0.07
jahr_2 = sanierungskosten × 0.07
jahr_3 = sanierungskosten × 0.06
```

> [!IMPORTANT]
> § 35c ist eine Steuer**ermäßigung** (direkte Reduktion der Steuerschuld), NICHT eine Steuer**absetzung** (Reduktion des zu versteuernden Einkommens). Die Implementierung muss dies korrekt abbilden.
