# Epic 1: Bonitätsprofil & Financial Baseline

> **Purpose:** Die Grundlage jeder Berechnung. Das System muss die finanzielle Leistungsfähigkeit des Nutzers kennen, um realistische Hebel-Szenarien (Leverage) zu berechnen.

---

## US 1.1 — KI-Bonitäts-Import

| Field | Value |
|---|---|
| **ID** | `US-1.1` |
| **Titel** | KI-Bonitäts-Import |
| **Als** | Investor |
| **Möchte ich** | Kontoauszüge (.pdf) hochladen |
| **Damit** | das System meine Fixkosten kategorisiert, das Netto-Einkommen und offene Kredite (Zins, Tilgung, Laufzeit) via OCR/NLP extrahiert |
| **Epic** | 1 — Bonitätsprofil |
| **Priorität** | HIGH |

### Acceptance Criteria

```gherkin
GIVEN ein Nutzer lädt eine .pdf-Datei hoch
WHEN das System die OCR/NLP-Pipeline ausführt
THEN werden folgende Felder extrahiert und angezeigt:
  - Netto-Einkommen (monatlich)
  - Kategorisierte Fixkosten (Miete, Versicherungen, Abos, etc.)
  - Offene Kredite mit: Restschuld, Zinssatz, monatliche Rate, Restlaufzeit
AND der Nutzer kann alle extrahierten Werte manuell korrigieren

GIVEN die OCR-Erkennung ist unsicher (Confidence < 80%)
THEN wird der betroffene Wert gelb markiert ("Bitte prüfen")
```

### Data Contract (Output)

```json
{
  "netIncome": { "value": 5200.00, "currency": "EUR", "confidence": 0.95 },
  "fixedCosts": [
    { "category": "Miete", "amount": 1200.00, "confidence": 0.92 },
    { "category": "Versicherung", "amount": 180.00, "confidence": 0.88 }
  ],
  "existingLoans": [
    {
      "remainingBalance": 120000.00,
      "interestRate": 0.028,
      "monthlyPayment": 650.00,
      "remainingMonths": 216
    }
  ]
}
```

### Agent Implementation Notes

- **Input:** PDF file (max 10 MB)
- **Pipeline:** PDF → OCR (e.g. Tesseract / cloud OCR) → NLP entity extraction → structured JSON
- **Fallback:** If OCR fails entirely, prompt user for manual entry
- **Config dependency:** None (standalone)

---

## US 1.2 — Steuer- & Eigenkapital-Setup

| Field | Value |
|---|---|
| **ID** | `US-1.2` |
| **Titel** | Steuer- & Eigenkapital-Setup |
| **Als** | Nutzer |
| **Möchte ich** | mein verfügbares Eigenkapital, Steuerklasse und Bruttoeinkommen angeben |
| **Damit** | das System meinen persönlichen Grenzsteuersatz für AfA-Rückerstattungen berechnet |
| **Epic** | 1 — Bonitätsprofil |
| **Priorität** | CRITICAL |

### Acceptance Criteria

```gherkin
GIVEN der Nutzer gibt Bruttoeinkommen, Steuerklasse und EK ein
WHEN das System die Eingaben verarbeitet
THEN berechnet es den persönlichen Grenzsteuersatz nach aktuellem EStG-Tarif
AND zeigt den Grenzsteuersatz, den Durchschnittssteuersatz und das verfügbare EK an

GIVEN die Steuerklasse ändert sich
THEN werden alle abhängigen Berechnungen im System neu kalkuliert
```

### Data Contract (Input/Output)

```json
// Input
{
  "grossIncome": 120000.00,
  "taxClass": 1,
  "availableEquity": 80000.00,
  "churchTax": false,
  "federalState": "NRW"
}

// Output
{
  "marginalTaxRate": 0.42,
  "averageTaxRate": 0.338,
  "solidaritySurcharge": true,
  "effectiveMarginalRate": 0.4431
}
```

### Agent Implementation Notes

- **Config dependency:** `tax-config` — requires current EStG income tax brackets
- **Calculation:** Must implement the full German income tax formula (§ 32a EStG), not simplified brackets
- Solidarity surcharge: 5.5 % on income tax (Freigrenze beachten)
- Church tax: 8 % or 9 % depending on `federalState`

---

## US 1.3 — Dynamische Kaufkraft (Borrowing Power)

| Field | Value |
|---|---|
| **ID** | `US-1.3` |
| **Titel** | Dynamische Kaufkraft (Borrowing Power) |
| **Als** | Nutzer |
| **Möchte ich** | dass das System mein maximales Finanzierungsvolumen automatisch berechnet |
| **Damit** | der Funnel automatisch nach bezahlbaren Deals gefiltert wird |
| **Epic** | 1 — Bonitätsprofil |
| **Priorität** | HIGH |

### Acceptance Criteria

```gherkin
GIVEN das System kennt Nettoeinkommen und Fixkosten
WHEN die Borrowing-Power berechnet wird
THEN ergibt sich:
  - Max. Kreditrate = (Netto - Fixkosten) × Belastungsquote (default: 35%)
  - Max. Finanzierungsvolumen = Annuitäten-Barwert über Laufzeit (default: 30 Jahre)
AND der Nutzer kann Belastungsquote, Zinssatz und Laufzeit manuell anpassen

GIVEN der Nutzer ändert den Zinssatz im Slider
THEN aktualisiert sich das Finanzierungsvolumen in Echtzeit (<200ms)
```

### Formula

```
MaxRate = (NetIncome - FixedCosts - ExistingLoanPayments) × LoadRatio
MaxLoan = MaxRate × [(1 - (1 + r)^(-n)) / r]
  where r = monthly interest rate, n = loan term in months
MaxPurchasePrice = MaxLoan + AvailableEquity
```

### Agent Implementation Notes

- **Dependencies:** Output of US 1.1 (fixedCosts, existingLoans) + US 1.2 (equity)
- **UI:** Interactive slider for interest rate (1.0 % – 6.0 %, step 0.1 %) and load ratio (25 % – 45 %)
- **Global filter:** `MaxPurchasePrice` is passed to Epic 4 (Triage) as automatic filter criterion
