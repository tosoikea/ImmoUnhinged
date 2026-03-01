---
name: Localization & Gender-Neutral Language
description: >
  Pre-flight checklist for localization (l10n) and gender-neutral German text.
  This skill MUST be consulted before creating or modifying any widget that displays
  user-facing text. Violations are defects.
---

# Localization & Gender-Neutral Language

> **Mandate**: Before creating or modifying ANY widget that displays user-facing text,
> you MUST consult this skill and verify compliance with every rule below.

> **Related skills:**
> - For brand colors, typography, and visual tokens → see `docs/design/design-system.md`.
> - For widget code quality → `flutter-dart-quality`

---

## 1 · Localization (l10n)

### 1.1 No Hardcoded User-Facing Strings

| Rule | Every piece of text the user sees MUST come from `AppLocalizations`. |
|---|---|
| **Scope** | Labels, titles, hints, placeholders, button text, error messages, tooltips, snackbar messages, chart titles, badge text. |
| **Exception** | Technical identifiers (route names, enum values, log messages), API/backend content (already localized server-side), placeholder data that will be replaced, currency symbols and number formatting (handled by `intl`). |

### 1.2 Workflow for Adding Strings

1. **Identify** all user-facing strings the widget will display.
2. **Search** `lib/l10n/app_de.arb` for existing keys to reuse.
3. **Add missing keys** to BOTH `lib/l10n/app_de.arb` (German, template) and `lib/l10n/app_en.arb` (English) BEFORE writing the widget.
4. **Run** `flutter gen-l10n` to regenerate localization classes.
5. **Use** `AppLocalizations.of(context)!` in the widget's `build()` method.

### 1.3 Usage Pattern

```dart
import 'package:flutter_gen/gen_l10n/app_localizations.dart';

@override
Widget build(BuildContext context) {
  final l10n = AppLocalizations.of(context)!;
  return Text(l10n.myKey);
}
```

### 1.4 Parameterized Strings

Use ARB placeholders for dynamic values:

```json
// app_de.arb
"purchasePriceLabel": "Kaufpreis: {price} €",
"@purchasePriceLabel": {
  "placeholders": {
    "price": { "type": "String" }
  }
}
```

```dart
Text(l10n.purchasePriceLabel(formattedPrice))
```

---

## 2 · Gender-Neutral German (Geschlechtsneutralität)

### 2.1 Rule

All German text MUST be gender-neutral. ImmoUnhinged targets **private investors and couples** and uses informal "Du" address for an accessible, professional tone.

### 2.2 Scan for Gendered Nouns

Before writing any German string, scan for words ending in `-er`, `-or`, `-mann`, `-frau`, `-in`, `-eur`, `-ent`.

### 2.3 Transformation Table

| ❌ Gendered Form | ✅ Neutral Alternative | Strategy |
|---|---|---|
| Investor | Investition / Kapitalanlage | Abstract noun |
| Makler | Maklerbüro / Vermittlung | Institution / activity |
| Eigentümer | Eigentum | Abstract noun |
| Vermieter | Vermietung | Activity noun |
| Käufer | Kaufinteresse / Kaufseite | Abstract noun |
| Mieter | Mietpartei / Mietverhältnis | Neutral compound |
| Verwalter | Verwaltung | Activity noun |
| Berater | Beratung | Activity noun |
| Gutachter | Gutachten / Sachverständigung | Abstract noun |
| Bauherr | Bauvorhaben / Bauseite | Abstract noun |
| Nutzer | Nutzende / Person | Participle / neutral noun |
| Teilnehmer | Teilnehmende | Participle |
| Experte | Fachkraft / Expertise | Role / abstract |
| Entwickler | Entwicklung / Entwicklungsteam | Abstract / collective |

### 2.4 Strategies

1. **Abstract nouns**: Person → concept (Vermieter → Vermietung)
2. **Field/trade names**: Practitioner → field (Makler → Vermittlung)
3. **Participle forms**: Present participle plural (Nutzer → Nutzende)
4. **Collective nouns**: Team/group terms (Gutachter → Sachverständigung)
5. **Anglicisms**: English loanwords where natural (in real estate context: Deal, Screening, Triage)

### 2.5 Adjective Agreement After Transformation

When a masculine noun becomes feminine or neuter, update possessive and adjective endings:

| Masculine | Feminine | Neuter |
|---|---|---|
| **Dein** neuer Makler | **Deine** neue Vermittlung | **Dein** neues Maklerbüro |
| **Ein** erfahrener Investor | **Eine** bewährte Kapitalanlage | **Ein** intelligentes Investment |

---

## 3 · Real Estate Domain Terminology

> [!NOTE]
> Common German real estate terms that are inherently neutral or well-established:

| Term | Gender | Notes |
|---|---|---|
| Immobilie (f) | Female | Always neutral, no issue |
| Objekt (n) | Neuter | Neutral, commonly used |
| Wohnung (f) | Female | Neutral |
| Grundstück (n) | Neuter | Neutral |
| Kapitalanlage (f) | Female | Neutral |
| Rendite (f) | Female | Neutral |
| Eigenkapital (n) | Neuter | Neutral |
| Darlehen (n) | Neuter | Neutral |
| Bewertung (f) | Female | Neutral — preferred over "Gutachter-Bewertung" |
| Finanzierung (f) | Female | Neutral |
| Steuerersparnis (f) | Female | Neutral |

---

## 4 · Pre-Flight Checklist

Before creating any widget with user-facing text:

- [ ] Identified all user-facing strings
- [ ] Checked existing l10n keys for reuse
- [ ] Added new keys to `app_de.arb` (gender-neutral German)
- [ ] Added new keys to `app_en.arb`
- [ ] Ran `flutter gen-l10n`
- [ ] No hardcoded German or English strings in Dart code
- [ ] All gendered nouns replaced with neutral alternatives
- [ ] Real estate domain terms reviewed against §3 table

---

## 5 · Enforcement Rules

1. **Check Before Code** — Before writing any widget with text, run through the checklist (§4).
2. **Flag Existing Violations** — When modifying a file with hardcoded strings or gendered nouns, flag them and propose fixes.
3. **German is Primary** — `app_de.arb` is the template language. Always add German first, then English.
4. **Domain Consistency** — Use the real estate terminology from §3 consistently. Don't alternate between synonyms for the same concept.
