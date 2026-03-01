# Tax Configuration Schema

> **Purpose:** Die zentrale, versionierte Konfigurationsdatei für alle steuerlichen Parameter. Entspricht Constraint C-1: Keine Magic Numbers im Code.

---

## Schema Design Principles

1. **Single Source of Truth:** Alle Steuersätze, Freigrenzen und Staffeln werden ausschließlich hier definiert.
2. **Versioniert:** Jede Config-Version hat `validFrom` / `validUntil`. Bei Gesetzesänderungen wird eine neue Version angelegt.
3. **Immutable:** Bestehende Versionen werden NIE editiert. Nur neue Versionen hinzugefügt.
4. **Referenzierbar:** Jede Berechnung speichert die `configVersion`, die zum Zeitpunkt der Berechnung gültig war.

---

## Config Structure

```json
{
  "configVersion": "2024-01",
  "validFrom": "2024-01-01",
  "validUntil": "2024-12-31",

  "incomeTax": {
    "brackets": [
      { "from": 0,      "to": 11784,  "rate": 0.0,    "type": "exempt" },
      { "from": 11785,  "to": 17005,  "rate": null,    "type": "progressive", "formula": "zone2" },
      { "from": 17006,  "to": 66760,  "rate": null,    "type": "progressive", "formula": "zone3" },
      { "from": 66761,  "to": 277825, "rate": 0.42,    "type": "flat" },
      { "from": 277826, "to": null,   "rate": 0.45,    "type": "flat" }
    ],
    "solidaritySurchargeRate": 0.055,
    "solidaritySurchargeExemption": 18130,
    "churchTaxRates": {
      "BW": 0.08, "BY": 0.08, "BE": 0.09, "BB": 0.09,
      "HB": 0.09, "HH": 0.09, "HE": 0.09, "MV": 0.09,
      "NI": 0.09, "NW": 0.09, "RP": 0.09, "SL": 0.09,
      "SN": 0.09, "ST": 0.09, "SH": 0.09, "TH": 0.09
    }
  },

  "realEstateTax": {
    "depreciation": {
      "linear": [
        { "constructionBefore": "1925-01-01", "rate": 0.025, "label": "2.5% (vor 1925)" },
        { "constructionBefore": "2023-01-01", "rate": 0.02,  "label": "2.0% (1925–2022)" },
        { "constructionFrom": "2023-01-01",   "rate": 0.03,  "label": "3.0% (ab 2023)" }
      ],
      "degressive": {
        "rate": 0.05,
        "eligibleFrom": "2023-10-01",
        "eligibleUntil": "2029-09-30",
        "label": "5% degressiv (§ 7 Abs. 5a EStG)"
      },
      "sonderAfA_7b": {
        "rate": 0.05,
        "maxYears": 4,
        "maxBuildingCostPerSqm": 5200,
        "label": "§ 7b Sonder-AfA"
      }
    },
    "buildingShareDefaults": {
      "ETW": 0.80,
      "EFH": 0.70,
      "MFH": 0.70
    },
    "transferTaxByState": {
      "BW": 0.050, "BY": 0.035, "BE": 0.060, "BB": 0.065,
      "HB": 0.050, "HH": 0.055, "HE": 0.060, "MV": 0.060,
      "NI": 0.050, "NW": 0.065, "RP": 0.050, "SL": 0.065,
      "SN": 0.055, "ST": 0.050, "SH": 0.065, "TH": 0.050
    },
    "notaryCostRate": 0.015,
    "landRegistryCostRate": 0.005,
    "paragraph35c": {
      "maxDeduction": 40000,
      "rateOfCosts": 0.20,
      "schedule": [
        { "year": 1, "rate": 0.07 },
        { "year": 2, "rate": 0.07 },
        { "year": 3, "rate": 0.06 }
      ],
      "note": "Steuerermäßigung (direkt von Steuerschuld), NICHT Absetzung"
    }
  },

  "defaults": {
    "loanTermYears": 30,
    "interestRate": 0.035,
    "repaymentRate": 0.02,
    "rentIncreaseRate": 0.02,
    "valueAppreciationRate": 0.015,
    "maintenanceRate": 0.01,
    "loadRatio": 0.35,
    "maintenanceFeePerSqm": 3.50,
    "maintenanceFeeSplitRatio": 0.70
  }
}
```

---

## Access Pattern

```typescript
// Example: Getting the correct depreciation rate
function getDepreciationRate(
  config: TaxConfig,
  constructionYear: number,
  purchaseDate: Date
): { method: string; rate: number } {

  // Check degressive eligibility first (Constraint C-3)
  const deg = config.realEstateTax.depreciation.degressive;
  if (
    constructionYear >= 2023 &&
    purchaseDate >= new Date(deg.eligibleFrom) &&
    purchaseDate <= new Date(deg.eligibleUntil)
  ) {
    return { method: "DEGRESSIVE_5", rate: deg.rate };
  }

  // Fallback to linear
  const linear = config.realEstateTax.depreciation.linear;
  for (const bracket of linear) {
    if (bracket.constructionBefore && constructionYear < parseInt(bracket.constructionBefore)) {
      return { method: `LINEAR_${bracket.rate * 100}`, rate: bracket.rate };
    }
    if (bracket.constructionFrom && constructionYear >= parseInt(bracket.constructionFrom)) {
      return { method: `LINEAR_${bracket.rate * 100}`, rate: bracket.rate };
    }
  }

  throw new Error(`No depreciation rule found for constructionYear=${constructionYear}`);
}
```

---

## Versioning Strategy

```mermaid
flowchart LR
    A["tax-config-2024-01.json"] --> B["tax-config-2025-01.json"]
    B --> C["tax-config-2026-01.json"]
    
    B -.->|"Grundfreibetrag\nerhöht"| D["Diff: brackets[0].to\n11604 → 11784"]
    C -.->|"GrESt NRW\ngesenkt"| E["Diff: transferTax.NW\n0.065 → 0.06"]
```

| Version | Valid From | Key Changes |
|---|---|---|
| `2024-01` | 01.01.2024 | Grundfreibetrag 11.604 €, neue Progressionszonen |
| `2025-01` | 01.01.2025 | Grundfreibetrag 11.784 €, SolZ-Freigrenze angepasst |
