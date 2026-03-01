# KPI Formulas (Formal Definition)

> **Purpose:** Exakte mathematische Definitionen aller Kern-KPIs. Diese Formeln sind die Referenz für die Implementierung der Berechnungslogik.

---

## 1. Netto-Cashflow (Nach Steuern)

Die zentrale Metrik. Beschreibt den tatsächlichen monatlichen/jährlichen Geldfluss.

### Formel

$$
CF_{\text{nach Steuern}} = \text{Mieteinnahmen} - \text{Zinsen} - \text{Tilgung} - \text{Bewirtschaftungskosten} + \Delta\text{Steuerlast}
$$

### Komponentendefinition

| Komponente | Berechnung | Quelle |
|---|---|---|
| **Mieteinnahmen** | Kaltmiete × 12 (p.a.) | Objektdaten oder Schätzung (US 3.1) |
| **Zinsen** | Restschuld × Zinssatz | Finanzierungsparameter |
| **Tilgung** | Annuität - Zinsen | Finanzierungsparameter |
| **Bewirtschaftungskosten** | Hausgeld (nicht umlagefähig) + Instandhaltung + Verwaltung | Objektdaten oder Schätzung |
| **ΔSteuerlast** | Steuerersparnis durch AfA-Verlust = `Verlust × Grenzsteuersatz` | Tax Engine + Profil (US 1.2) |

### Detaillierte Steuerlast-Berechnung

```
// Zu versteuerndes Einkommen aus dem Objekt:
steuerlichesErgebnis = Mieteinnahmen
                     - Zinsen
                     - AfA
                     - Bewirtschaftungskosten (nicht umlagefähig)
                     - Verwaltungskosten

// Wenn steuerlichesErgebnis < 0 (= Verlust):
deltaSteuerlast = |steuerlichesErgebnis| × grenzsteuersatz
// → positive Zahl: Steuererstattung als positiver Cashflow

// Wenn steuerlichesErgebnis > 0 (= steuerlicher Gewinn):
deltaSteuerlast = -(steuerlichesErgebnis × grenzsteuersatz)
// → negative Zahl: Steuernachzahlung als negativer Cashflow
```

> [!IMPORTANT]
> Die Tilgung ist NICHT steuerlich absetzbar, fließt aber in den Cashflow ein. Die AfA ist steuerlich absetzbar, ist aber KEIN Cashflow (buchhalterischer Aufwand). Diese Asymmetrie ist der Kern der steuerlichen Hebelwirkung.

---

## 2. Return on Equity (ROE)

Zeigt den Hebeleffekt des eingesetzten Eigenkapitals im jeweiligen Jahr.

### Formel

$$
ROE_t = \frac{CF_{t, \text{nach Steuern}} + \text{Tilgung}_t}{EK_{\text{investiert}}}
$$

### Komponentendefinition

| Komponente | Beschreibung |
|---|---|  
| **CF nach Steuern** | Netto-Cashflow im Jahr t (siehe oben) |
| **Tilgung_t** | Tilgungsanteil im Jahr t (Vermögensaufbau, nicht Ausgabe) |
| **EK_investiert** | Eigenkapitaleinsatz = Kaufnebenkosten + (Kaufpreis - Darlehensbetrag) |

### Interpretations-Hinweis

- ROE enthält bewusst die Tilgung, da diese Vermögensaufbau darstellt
- Ein ROE von 8 % bedeutet: "Pro investiertem Euro EK fließen 8 Cent Wertschöpfung pro Jahr"
- Negativer ROE = das Objekt verbrennt Eigenkapital

---

## 3. Internal Rate of Return (IRR)

Der interne Zinsfuß über die gesamte Investitionslaufzeit. Muss numerisch gelöst werden.

### Formel

$$
0 = \sum_{t=0}^{T} \frac{CF_t}{(1+IRR)^t} - EK_0
$$

### Äquivalent als NPV-Funktion

```
NPV(IRR) = -EK_0 + Σ(t=1 bis T) [CF_t / (1 + IRR)^t] + Verkaufswert_T / (1 + IRR)^T

Gesucht: IRR sodass NPV(IRR) = 0
```

### Cashflow-Vektor

| t | Cashflow |
|---|---|
| 0 | `-EK_investiert` (negativer Anfangscashflow) |
| 1 | `CF_nach_Steuern_1 + Tilgung_1` |
| 2 | `CF_nach_Steuern_2 + Tilgung_2` |
| ... | ... |
| T | `CF_nach_Steuern_T + Tilgung_T + geschätzter_Verkaufserlös` |

### Numerische Lösung

```
// Newton-Raphson-Verfahren:
function irr(cashflows: number[], guess: number = 0.1): number {
  let rate = guess;
  const MAX_ITER = 1000;
  const PRECISION = 1e-7;

  for (let i = 0; i < MAX_ITER; i++) {
    let npv = 0;
    let dnpv = 0; // derivative

    for (let t = 0; t < cashflows.length; t++) {
      npv  += cashflows[t] / Math.pow(1 + rate, t);
      dnpv -= t * cashflows[t] / Math.pow(1 + rate, t + 1);
    }

    const newRate = rate - npv / dnpv;
    if (Math.abs(newRate - rate) < PRECISION) return newRate;
    rate = newRate;
  }

  return NaN; // did not converge
}
```

> [!WARNING]
> **Edge Cases:**
> - Wenn alle Cashflows negativ sind: IRR ist undefiniert (return NaN)
> - Wenn es mehrere Vorzeichenwechsel gibt: es können mehrere IRR-Lösungen existieren. In diesem Fall den erstgefundenen positiven Wert verwenden.
> - Sehr hohe oder sehr niedrige Startwerte können zu Nicht-Konvergenz führen. Fallback: Bisection-Methode.

---

## 4. Bruttomietrendite (Quick-Check)

Einfache, vor-finanzielle Kennzahl für die Triage.

### Formel

$$
\text{Bruttomietrendite} = \frac{\text{Jahreskaltmiete}}{\text{Kaufpreis}} \times 100\%
$$

### Anwendung

- Verwendet in Triage (US 4.1, US 4.2) als Schnellfilter
- Enthält KEINE Finanzierungs- oder Steuereffekte (by design)
- Typische Werte: 3 %–8 % (Deutschland)

---

## 5. Eigenkapitaleinsatz

### Formel

```
EK = Kaufnebenkosten + max(0, Kaufpreis - Darlehensbetrag)

Kaufnebenkosten = Kaufpreis × (Grunderwerbsteuer + Notar + Grundbuch + Makler)
```

### Kaufnebenkosten-Sätze (Default, aus Tax-Config)

| Position | Satz | Quelle |
|---|---|---|
| Grunderwerbsteuer | 3.5 % – 6.5 % (je Bundesland) | Tax-Config |
| Notar | 1.5 % | Marktstandard |
| Grundbuch | 0.5 % | Marktstandard |
| Makler | 0 % – 3.57 % | Objektdaten |

> [!NOTE]
> Die Grunderwerbsteuer variiert je Bundesland. Die Default-Sätze müssen in der Tax-Config nach Bundesland hinterlegt sein.
