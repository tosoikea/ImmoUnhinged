# ImmoUnhinged — Design System

> **Purpose:** Single source of truth for visual design, component patterns, and interaction guidelines — derived from the existing brand screenshots.

---

## Brand Identity

### Logo

- **Icon:** Warm orange rounded-square (border-radius ~20%) with a white lightning bolt (⚡)
- **Wordmark:** "immo**UN**hinged" — "immo" lowercase, "UN" bold uppercase, "hinged" lowercase
- **Tagline:** "STEUERN FRESSEN? NEIN DANKE. 🔥" — uppercase, green (#00B67A), playful tone
- **Logo clearance:** Minimum 16px on all sides

```
┌──────────┐
│  ⚡      │  immoUNhinged
│  (orange)│  STEUERN FRESSEN? NEIN DANKE. 🔥
└──────────┘
```

---

## Color Palette

### Primary

| Token | Hex | HSL | Usage |
|---|---|---|---|
| `--color-primary` | `#F57C3A` | `21° 91% 59%` | Buttons, active states, logo, primary accents |
| `--color-primary-light` | `#F9A870` | `25° 92% 71%` | Hover states, soft backgrounds |
| `--color-primary-lighter` | `#FEF0E6` | `25° 93% 95%` | Tinted card backgrounds, subtle highlights |
| `--color-primary-dark` | `#D4621E` | `21° 76% 47%` | Active/pressed states |

### Semantic

| Token | Hex | Usage |
|---|---|---|
| `--color-positive` | `#00C97B` | Positive values, profit, green badges, chart bars |
| `--color-positive-light` | `#E6FBF2` | Positive tinted backgrounds |
| `--color-negative` | `#F57C3A` (primary) | Negative cashflow bars (dual role) |
| `--color-negative-strong` | `#E5484D` | Loss indicators, red dots, urgent warnings |
| `--color-info` | `#3B82F6` | Info badges, blue dots (DSR, Kreditrate) |
| `--color-warning` | `#F5A623` | Estimate warning icons (⚠️), yellow dots |

### Neutrals

| Token | Hex | Usage |
|---|---|---|
| `--color-text-primary` | `#1A2332` | Headings, large metrics, primary text |
| `--color-text-secondary` | `#64748B` | Subtitles, labels, helper text |
| `--color-text-muted` | `#94A3B8` | Disabled text, watermarks |
| `--color-bg-page` | `#FAFBFC` | Page background |
| `--color-bg-card` | `#FFFFFF` | Card surfaces |
| `--color-bg-nav` | `#FFFFFF` | Navigation background |
| `--color-border` | `#E2E8F0` | Subtle dividers, card borders (rarely used) |

### Decorative Gradients (Subtle)

```css
/* Soft background gradient — visible at page edges in screenshots */
--gradient-page: linear-gradient(135deg, #FEF0E6 0%, #FAFBFC 30%, #FAFBFC 70%, #F0F4FF 100%);

/* Card watermark icons — the faint background decorations in KPI cards */
--color-watermark: rgba(26, 35, 50, 0.04);
```

---

## Typography

### Font Stack

```css
--font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif;
--font-mono: 'JetBrains Mono', 'Fira Code', monospace;
```

### Scale

| Token | Size | Weight | Usage |
|---|---|---|---|
| `--text-kpi` | 36px / 2.25rem | 700 (Bold) | KPI card primary metrics ("31.4 %", "3.288 €") |
| `--text-h1` | 28px / 1.75rem | 700 | Page titles |
| `--text-h2` | 22px / 1.375rem | 600 | Section headers, chart titles |
| `--text-h3` | 18px / 1.125rem | 600 | Card headers |
| `--text-body` | 15px / 0.9375rem | 400 | Body text |
| `--text-label` | 12px / 0.75rem | 600 | Uppercase card labels ("KREDIT-RATING") |
| `--text-caption` | 13px / 0.8125rem | 400 | Subtitles, helper text ("↑ DSR Score") |

### Formatting Rules

- **KPI Labels:** Always `UPPERCASE`, `letter-spacing: 0.08em`, `--color-text-secondary`
- **KPI Values:** `--text-kpi`, `--color-text-primary`, tabular-nums for number alignment
- **Subtitles:** Preceded by a colored status dot (`●`), `--text-caption`

---

## Spacing & Layout

### Spacing Scale

```css
--space-xs:   4px;
--space-sm:   8px;
--space-md:   16px;
--space-lg:   24px;
--space-xl:   32px;
--space-2xl:  48px;
--space-3xl:  64px;
```

### Layout Grid

| Breakpoint | Columns | Gutter | Container Max |
|---|---|---|---|
| Mobile (<768px) | 1 | 16px | 100% |
| Tablet (768–1024px) | 2 | 20px | 100% |
| Desktop (>1024px) | 4 (KPI), 12 (content) | 24px | 1280px |

### Page Structure

```
┌─────────────────────────────────────────────────┐
│  Nav Bar (fixed top, 64px height)               │
├─────────────────────────────────────────────────┤
│                                                 │
│  ┌─────┐ ┌─────┐ ┌─────┐ ┌─────┐              │
│  │ KPI │ │ KPI │ │ KPI │ │ KPI │   ← 4 cards  │
│  └─────┘ └─────┘ └─────┘ └─────┘              │
│                                                 │
│  ┌─────────────────────────────────────────┐   │
│  │  Chart / Content Area                    │   │
│  │                                          │   │
│  └─────────────────────────────────────────┘   │
│                                                 │
├─────────────────────────────────────────────────┤
│  Tab Navigation (fixed bottom on mobile)        │
└─────────────────────────────────────────────────┘
```

---

## Border Radius

| Token | Value | Usage |
|---|---|---|
| `--radius-sm` | 8px | Badges, small buttons |
| `--radius-md` | 12px | Input fields, small cards |
| `--radius-lg` | 16px | KPI cards, chart containers |
| `--radius-xl` | 20px | Logo icon, modal dialogs |
| `--radius-pill` | 9999px | Pill buttons, tab navigation |

---

## Shadows (Soft Neumorphism)

The design uses a **soft neumorphic** style — not full neumorphism, but very gentle elevation shadows that give depth without heavy borders.

```css
/* Default card shadow — primary surface elevation */
--shadow-card: 0 2px 8px rgba(26, 35, 50, 0.06),
               0 1px 3px rgba(26, 35, 50, 0.04);

/* Elevated card — hover or active state */
--shadow-card-hover: 0 4px 16px rgba(26, 35, 50, 0.10),
                     0 2px 6px rgba(26, 35, 50, 0.06);

/* Navigation bar shadow */
--shadow-nav: 0 1px 4px rgba(26, 35, 50, 0.06);

/* Tab navigation (bottom) */
--shadow-tab: 0 -2px 8px rgba(26, 35, 50, 0.06);
```

---

## Components

### KPI Card

Derived from the dashboard screenshots. Four cards in a row, each showing a financial metric.

```
┌──────────────────────────────┐
│  KREDIT-RATING        🏛️    │ ← faint watermark icon (top-right)
│                              │
│  31.4 %                      │ ← --text-kpi, bold
│  ● DSR Score                 │ ← colored dot + caption
└──────────────────────────────┘
```

**Specs:**
- Background: `--color-bg-card` (white)
- Border: none (shadow only)
- Shadow: `--shadow-card`
- Padding: `--space-lg` (24px)
- Border-radius: `--radius-lg` (16px)
- Watermark icon: Top-right, `--color-watermark`, size ~48px, `opacity: 0.04`
- Status dot: 8px circle, color varies by context (green/blue/red/orange)

**Status Dot Colors:**
| Context | Color | Example |
|---|---|---|
| Positive / Good | `--color-positive` (#00C97B) | "Ready to Reinvest" |
| Neutral / Info | `--color-info` (#3B82F6) | "DSR Target < 40%", "Mtl. Kreditrate" |
| Warning / Negative | `--color-negative-strong` (#E5484D) | "EK-Rendite p.a." when negative |
| Highlight | `--color-primary` (#F57C3A) | "Nach allen Kosten" |

### Bar Chart ("Die Gelddruckerei")

10-year cashflow visualization.

**Specs:**
- Container: `--radius-lg`, `--shadow-card`, white background
- Positive bars: `--color-positive` (#00C97B)
- Negative bars: `--color-primary` (#F57C3A)
- Bar styling: Rounded caps (`border-radius: 6px 6px 0 0` / `0 0 6px 6px`)
- Grid lines: `--color-border`, 1px, dashed or solid
- Axis labels: `--text-caption`, `--color-text-secondary`
- Chart title: `--text-h2`, preceded by an orange emoji/icon
- Y-axis: "0k" center line, "3k" / "6k" / "9k" positive, "-3k" negative

### Tab Navigation (Bottom)

Pill-shaped navigation bar fixed at bottom on mobile, integrated in layout on desktop.

```
┌──────────────────────────────────────────────────┐
│  [🟠 Dashboard]   ⇄ Matrix   👤 Bonität   ⚙️ Kalkulator  │
└──────────────────────────────────────────────────┘
```

**Specs:**
- Container: `--radius-pill`, `--shadow-tab`, white background
- Active tab: `--color-primary` filled, white text, `--radius-pill`
- Inactive tab: `--color-text-secondary`, transparent background
- Tab icon + text: Stacked vertically on mobile, inline on desktop
- Padding: `--space-md` around each tab
- Transition: `background-color 200ms ease, color 200ms ease`

### Property Card (Funnel)

Used in screener table and deal funnel views.

```
┌──────────────────────────────┐
│ 📸 Image thumbnail            │ ← 16:9 ratio, rounded top
├──────────────────────────────┤
│ 50667 Köln · Altstadt         │ ← PLZ + district
│ 385.000 €          ETW       │ ← price + type badge
│ ─────────────────────────── │
│ Rendite: 5.2 %  ✓           │ ← verified value
│ Miete:   1.650 € ⚠️         │ ← estimated value (yellow)
│ ─────────────────────────── │
│ 🔵 5% degressive AfA         │ ← tax badge
│ 🟢 Preis ↓ 3%                │ ← price-change badge
└──────────────────────────────┘
```

**Specs:**
- Background: `--color-bg-card`
- Shadow: `--shadow-card`, `--shadow-card-hover` on hover
- Border-radius: `--radius-lg`
- Estimate indicator: `⚠️` icon + `--color-warning` tinted row background
- Verified indicator: `✓` icon + normal background

### Badge

Small pill-shaped labels for tax flags, price changes, property type.

| Type | Colors | Example |
|---|---|---|
| Tax (blue) | bg: `#EBF5FF`, text: `#2563EB` | "5% degressive AfA" |
| Tax (gold) | bg: `#FEF3C7`, text: `#B45309` | "§ 7b Sonder-AfA" |
| Price down (green) | bg: `--color-positive-light`, text: `--color-positive` | "Preis ↓ 5%" |
| Price up (red) | bg: `#FEE2E2`, text: `#DC2626` | "Preis ↑ 3%" |
| Property type | bg: `--color-primary-lighter`, text: `--color-primary-dark` | "ETW", "MFH" |
| Estimate | bg: `#FEF9E7`, text: `#92400E` | "Systemannahme" |

**Specs:** `--radius-sm`, font-size `--text-label`, padding: `4px 10px`

### Estimate Indicator

Per the requirements (US 3.1), estimated values must be visually distinct.

| State | Icon | Background | Border |
|---|---|---|---|
| Verified (✓) | Green checkmark | none | none |
| Estimated (⚠️) | Yellow triangle | `#FEF9E7` (faint yellow) | `1px solid #FDE68A` |
| Missing (!) | Red exclamation | `#FEE2E2` (faint red) | `1px solid #FCA5A5` |

### Slider Control

Used for global parameter adjustment (Zinssatz, Tilgung, etc.) in Side-by-Side view.

**Specs:**
- Track: 4px height, `--color-border`, `--radius-pill`
- Fill: `--color-primary`
- Thumb: 20px circle, white, `--shadow-card`, `2px solid --color-primary`
- Value display: Live tooltip above thumb showing current value
- Range labels: Min/Max below track, `--text-caption`

---

## Triage Heatmap Colors

Used in the screener table cells (US 4.2).

| Level | Background | Text | When |
|---|---|---|---|
| 🟢 Excellent | `#DCFCE7` | `#166534` | > 75th percentile |
| 🟡 Average | `#FEF9C3` | `#854D0E` | 25th–75th percentile |
| 🔴 Poor | `#FEE2E2` | `#991B1B` | < 25th percentile |

---

## Motion & Animation

| Property | Duration | Easing | Usage |
|---|---|---|---|
| Color transitions | 200ms | `ease` | Hover, focus, active states |
| Card elevation | 300ms | `ease-out` | Hover shadow lift |
| Slide/swipe | 400ms | `cubic-bezier(0.4, 0, 0.2, 1)` | Tinder-style card swipe, tab switching |
| Chart entry | 600ms | `ease-out` | Bar chart stagger animation |
| Number counting | 800ms | `ease-out` | KPI metric count-up on load |

---

## Iconography

- **Style:** Outline (stroke-based), 1.5px stroke weight, rounded line caps
- **Size:** 20px default, 24px in nav, 48px for card watermarks
- **Source:** Lucide Icons (open-source, matches the clean aesthetic)
- **Watermark icons in KPI cards:** Same icon set but at 48px and `opacity: 0.04`

**Key icons from screenshots:**

| Context | Icon | Description |
|---|---|---|
| Kredit-Rating | `shield-check` | DSR shield |
| Monatlicher Überschuss | `sun` | Brightness/surplus |
| Bank-Annuität | `landmark` | Bank/institution |
| Portfolio Wachstum | `zap` | Lightning bolt (energy/growth) |
| Dashboard tab | `bar-chart-3` | Chart icon |
| Matrix tab | `arrow-left-right` | Comparison arrows |
| Bonität tab | `user-cog` | User settings |
| Kalkulator tab | `calculator` | Calculator |

---

## Dark Mode Mapping (Future)

| Light Token | Dark Equivalent |
|---|---|
| `--color-bg-page` (#FAFBFC) | `#0F1419` |
| `--color-bg-card` (#FFFFFF) | `#1A2332` |
| `--color-text-primary` (#1A2332) | `#F1F5F9` |
| `--color-text-secondary` (#64748B) | `#94A3B8` |
| `--color-primary` (#F57C3A) | `#F9A870` (lighter for contrast) |
| `--shadow-card` | `0 2px 8px rgba(0,0,0,0.3)` |

---

## UI Mockups

### Dashboard

![Dashboard overview with KPI cards and cashflow chart](C:\Users\SoenneckenTorben\.gemini\antigravity\brain\e7fc00e1-9728-43d7-a989-fdcb5cc3a60e\dashboard_overview_1772384471367.png)

### Deal Funnel

![Deal funnel Kanban view with property cards and badges](C:\Users\SoenneckenTorben\.gemini\antigravity\brain\e7fc00e1-9728-43d7-a989-fdcb5cc3a60e\deal_funnel_screen_1772384487433.png)

### Property Detail

![Property detail view with verified/estimated indicators and cashflow projection](C:\Users\SoenneckenTorben\.gemini\antigravity\brain\e7fc00e1-9728-43d7-a989-fdcb5cc3a60e\property_detail_screen_1772384505336.png)
