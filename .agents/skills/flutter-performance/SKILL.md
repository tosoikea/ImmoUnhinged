---
name: Flutter & Dart Performance Optimization
description: >
  Comprehensive catalog of frontier performance techniques for Flutter / Dart 3.x.
  Covers UI-thread minimization, isolate offloading, rendering pipeline tricks,
  image & asset optimisation, BLoC-specific patterns, and profiling workflows.
  This skill MUST be consulted before any performance-related change and during
  every full codebase review.
---

# Flutter & Dart Performance Optimization

> **Mandate**: Before optimizing any `.dart` file — or during a full codebase
> performance review — consult this skill and verify every applicable rule.

> **Related skills:**
> - Widget architecture & `const` rules → `flutter-dart-quality`
> - Design patterns (Strategy, Visitor, Repository) → `design-patterns`
> - Monorepo layout & layer boundaries → `project-architecture`

---

## 1 · Widget-Tree & Rebuild Minimization

### 1.1 Use `BlocSelector` Instead of Full `BlocBuilder`

| Rule | When a widget depends on **one or two fields** of a Bloc state, use `BlocSelector` instead of `BlocBuilder`. |
|---|---|
| **Why** | `BlocBuilder` rebuilds on **every** state emission. `BlocSelector` rebuilds only when the selected slice changes — dramatically reducing rebuild count. |
| **When** | Any widget that reads only a subset of a Bloc state (name, count, flag, single list). |

```dart
// ❌ BAD — rebuilds on every DealState emission
BlocBuilder<DealBloc, DealState>(
  builder: (context, state) => Text(state.deal.title),
)

// ✅ GOOD — rebuilds only when title changes
BlocSelector<DealBloc, DealState, String>(
  selector: (state) => state.deal.title,
  builder: (context, title) => Text(title),
)
```

### 1.2 `buildWhen` / `listenWhen` Guards

| Rule | When `BlocBuilder` is unavoidable (multiple fields needed), add a `buildWhen` predicate to skip unnecessary rebuilds. |
|---|---|
| **Why** | Prevents rebuilds when irrelevant state fields change. |

```dart
BlocBuilder<PropertyBloc, PropertyState>(
  buildWhen: (prev, curr) => prev.property != curr.property,
  builder: (context, state) => PropertyCard(property: state.property),
)
```

### 1.3 Granular `MediaQuery` Accessors

| Rule | NEVER use `MediaQuery.of(context)` — use scoped accessors instead. |
|---|---|
| **Why** | `MediaQuery.of(context)` subscribes to **all** `MediaQueryData` changes (keyboard, insets, orientation, size). Scoped accessors subscribe only to the dimension you need. |

```dart
// ❌ BAD — rebuilds on EVERY MediaQuery change
final width = MediaQuery.of(context).size.width;
final padding = MediaQuery.of(context).padding.bottom;

// ✅ GOOD — rebuilds only when size / padding changes
final width = MediaQuery.sizeOf(context).width;
final padding = MediaQuery.paddingOf(context).bottom;
```

| Accessor | Subscribes to |
|---|---|
| `MediaQuery.sizeOf(context)` | Size only |
| `MediaQuery.paddingOf(context)` | Safe-area padding only |
| `MediaQuery.viewInsetsOf(context)` | Keyboard insets only |
| `MediaQuery.orientationOf(context)` | Orientation only |
| `MediaQuery.platformBrightnessOf(context)` | Brightness only |
| `MediaQuery.textScaleFactorOf(context)` | Text scale only |

### 1.4 Push State Down, Lift Data Up

| Rule | `setState` calls must be confined to the **smallest possible widget**. Push mutable local state (hover, pressed, expanded) into a dedicated private `StatefulWidget`. |
|---|---|
| **Why** | A `setState` on a large parent rebuilds the entire subtree. Isolation ensures only the interactive element rebuilds. |

### 1.5 `const` Widget Subtrees

| Rule | Mark every eligible widget instantiation `const`. This includes `SizedBox`, `Padding`, `Icon`, `Divider`, spacing widgets, and any custom widget with a const constructor. |
|---|---|
| **Why** | `const` widgets are compile-time constants — Flutter skips diffing them entirely. They are never rebuilt, never recreated. |

### 1.6 Avoid Rebuilding Entire Lists

| Rule | For heterogeneous layouts with a scrollable list, prefer `CustomScrollView` + `SliverList.builder` + `SliverToBoxAdapter` over nesting `ListView.builder` inside `Column` + `SingleChildScrollView`. |
|---|---|
| **Why** | Wrapping `ListView.builder` inside `SingleChildScrollView` with `shrinkWrap: true` forces the list to compute all children eagerly, defeating lazy loading. Slivers compose natively. |

```dart
// ❌ BAD — shrinkWrap defeats lazy loading
SingleChildScrollView(
  child: Column(children: [
    DashboardHeader(),
    ListView.builder(shrinkWrap: true, physics: NeverScrollableScrollPhysics(), ...),
  ]),
)

// ✅ GOOD — fully lazy with slivers
CustomScrollView(slivers: [
  SliverToBoxAdapter(child: DashboardHeader()),
  SliverList.builder(delegate: SliverChildBuilderDelegate(...)),
])
```

---

## 2 · Rendering Pipeline Optimization

### 2.1 `RepaintBoundary` for Expensive Subtrees

| Rule | Wrap complex, static, or independently-animating subtrees in `RepaintBoundary`. |
|---|---|
| **Why** | Without `RepaintBoundary`, a repaint anywhere in the subtree forces all siblings to repaint too. A boundary gives the child its own render layer. |
| **When** | Custom paint, animating elements adjacent to static content, chart animations next to KPI cards. |
| **Caution** | Each `RepaintBoundary` allocates a separate GPU layer — don't spam them. Profile first. |

### 2.2 Prefer `Opacity` Alternatives

| Rule | Never animate opacity using the `Opacity` widget — use `FadeTransition` or `AnimatedOpacity` instead. For static partial transparency, use `Color(...).withValues(alpha: ...)` directly in the paint. |
|---|---|
| **Why** | `Opacity` forces the child into an offscreen buffer (saveLayer), which is expensive. `FadeTransition` and `AnimatedOpacity` use the render tree's built-in opacity, avoiding saveLayer. |

### 2.3 Clip Only When Necessary

| Rule | Avoid `ClipRRect`, `ClipPath`, `ClipOval` unless visually required. If you only need rounded corners on a solid color, use `BoxDecoration.borderRadius`. |
|---|---|
| **Why** | Clipping triggers a saveLayer call — the single most expensive compositing operation in Flutter. |

### 2.4 Minimize `saveLayer` Triggers

| Rule | Be aware that these widgets implicitly trigger `saveLayer`: `Opacity`, `ShaderMask`, `ColorFilter`, `Clip*`, `BackdropFilter`. Audit any use. |
|---|---|

### 2.5 Cache Custom Painters

| Rule | In `CustomPainter`, override `shouldRepaint` and return `false` when inputs haven't changed. Cache expensive `Paint`, `Path`, and `TextPainter` objects as fields. |
|---|---|
| **Why** | `shouldRepaint` returning `true` unconditionally causes per-frame repaints. |

---

## 3 · Isolate & Compute Offloading

### 3.1 Offload Heavy Work to Isolates

| Rule | Any CPU-bound operation > ~4ms MUST be offloaded from the UI thread. |
|---|---|
| **Why** | Flutter targets 16ms frames (60fps) or 8ms (120fps). Any synchronous work > 4ms risks frame drops. |
| **Threshold** | JSON parsing (>50KB), image transcoding, cryptographic hashing, complex sorting, large property list transformations, 30-year projection calculations. |

```dart
// ✅ GOOD — offload JSON decoding
final parsed = await Isolate.run(() => jsonDecode(largeJsonString));

// ✅ GOOD — offload model mapping
final properties = await Isolate.run(
  () => rawList.map((e) => Property.fromJson(e)).toList(),
);
```

### 3.2 Use `Isolate.run` for Short-Lived Work

| Rule | Prefer `Isolate.run` (Dart 2.19+) over `compute` for one-shot tasks. Use long-lived isolates (`Isolate.spawn` + `SendPort`) only for continuous processing (e.g., realtime data streams, persistent workers). |
|---|---|

### 3.3 Keep Message Passing Lightweight

| Rule | Data sent to/from isolates is copied (unless it's an immutable `TransferableTypedData` or an `Uint8List` which can be zero-copy transferred). Minimize the size of messages. |
|---|---|
| **Tip** | Parse JSON in the isolate and return only the domain model, not the raw map. |

---

## 4 · Image & Asset Performance

### 4.1 Specify `cacheWidth` / `cacheHeight` on `Image`

| Rule | When displaying images smaller than their source resolution, ALWAYS specify `cacheWidth` or `cacheHeight`. |
|---|---|
| **Why** | Without these, Flutter decodes the full-resolution image into GPU memory. A 4000×3000 image displayed at 200×150 wastes ~45MB of GPU memory. |

```dart
Image.asset(
  'assets/icons/logo.png',
  width: 40,
  height: 40,
  cacheWidth: 80, // 2x for retina displays
  cacheHeight: 80,
)
```

### 4.2 Precache Above-the-Fold Images

| Rule | Use `precacheImage` in `didChangeDependencies` or `initState` (via `addPostFrameCallback`) for images that must appear instantly on screen. |
|---|---|
| **Why** | Default image loading is async — the first frame will show nothing while the image decodes. Precaching eliminates the flash. |

```dart
@override
void didChangeDependencies() {
  super.didChangeDependencies();
  precacheImage(const AssetImage('assets/icons/hero.png'), context);
}
```

### 4.3 Use `CachedNetworkImage` for Remote Images

| Rule | All network images (property photos, exposé thumbnails) MUST use `cached_network_image` (or equivalent) with proper placeholder, error, and `memCacheWidth`/`memCacheHeight` parameters. |
|---|---|
| **Why** | Prevents re-downloading, provides placeholder shimmer, and constrains decoded memory. |

### 4.4 Prefer SVG / Vector Over Raster

| Rule | Use SVG (via `flutter_svg`) for icons and illustrations that scale. Only use raster (PNG/WebP) for photographs or complex textures (property images, exposé photos). |
|---|---|
| **Why** | SVG is resolution-independent and typically smaller. Raster images at multiple DPRs multiply asset size. |

---

## 5 · Startup Optimization

### 5.1 Defer Non-Critical Initialization

| Rule | Only `await` what is mandatory for the first frame. Use `unawaited()` or fire-and-forget for non-critical setup (analytics, caching, background sync). |
|---|---|

```dart
// ✅ main.dart — only await critical init
Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await dotenv.load(...); // Critical — config
  await Supabase.initialize(...); // Critical — auth & data
  unawaited(AnalyticsService.instance.initialize()); // Non-critical
  runApp(const ImmoUnhingedApp());
}
```

### 5.2 Lazy BLoC Creation

| Rule | Only set `lazy: false` on BLoCs that MUST be active before any widget reads them. All others should be `lazy: true` (the default). |
|---|---|
| **Why** | `lazy: false` creates the BLoC immediately at app start, even if the user never visits that screen. This increases startup time and memory. |

### 5.3 Deferred Imports for Feature Modules

| Rule | For features behind navigation (tax calculator, deep-dive analysis), consider Dart deferred imports (`deferred as`). |
|---|---|
| **Why** | Reduces initial code payload — especially important on web where download size matters. |

---

## 6 · Scrolling & List Performance

### 6.1 Use `ListView.builder` / `GridView.builder` — Always

| Rule | Never use `ListView(children: [...])` for dynamic or potentially long lists (property lists, deal funnels). Always use `.builder` or `.separated`. |
|---|---|
| **Why** | The `children` constructor eagerly builds **all** items — O(n) memory and O(n) build time. `.builder` creates only visible items — O(1) per frame. |

### 6.2 Provide Stable Keys

| Rule | When list items have a stable identity (ID, slug), pass `ValueKey(item.id)` as the widget's key. |
|---|---|
| **Why** | Stable keys let the framework correctly diff reordered or inserted items without rebuilding the entire list. |

### 6.3 Use `AutomaticKeepAliveClientMixin` Sparingly

| Rule | Only use `AutomaticKeepAliveClientMixin` for expensive-to-rebuild items (e.g., containing maps, chart widgets). Never use it for simple text/card items. |
|---|---|
| **Why** | Keeping items alive prevents disposal — increasing memory usage. Reserve for items where rebuild cost > memory cost. |

### 6.4 `addAutomaticKeepAlives: false` for Simple Lists

| Rule | For `ListView.builder` with simple, cheap-to-build items, pass `addAutomaticKeepAlives: false` and `addRepaintBoundaries: false` if you've profiled and confirmed they add no benefit. |
|---|---|

---

## 7 · Animation Performance

### 7.1 Use Implicit Animations for Simple Transitions

| Rule | Prefer `AnimatedContainer`, `AnimatedOpacity`, `AnimatedPadding`, `AnimatedAlign` for property-driven transitions. |
|---|---|
| **Why** | Implicit animations auto-manage their vsync and disposal. Zero boilerplate, zero lifecycle bugs. |

### 7.2 Use `AnimatedBuilder` Over `setState` in Explicit Animations

| Rule | When using `AnimationController`, always use `AnimatedBuilder` (or `ListenableBuilder`) instead of calling `setState` on the parent. |
|---|---|
| **Why** | `setState` rebuilds the entire widget. `AnimatedBuilder` rebuilds only its builder closure. |

### 7.3 Dispose `AnimationController` in `dispose()`

| Rule | Every `AnimationController` MUST be disposed. Use `SingleTickerProviderStateMixin` for one controller, `TickerProviderStateMixin` for multiple. |
|---|---|

### 7.4 Avoid Animating Layout Properties

| Rule | Prefer animating `Transform`, `Opacity`, `DecoratedBox` over animating `width`, `height`, `padding`. |
|---|---|
| **Why** | Layout-triggering properties force a full relayout pass of the subtree. Transform/Opacity operate at the paint layer — no relayout needed. |

---

## 8 · Memory Management

### 8.1 Dispose All Controllers & Subscriptions

| Rule | `TextEditingController`, `ScrollController`, `FocusNode`, `StreamSubscription`, `AnimationController` — all MUST be disposed in `dispose()`. |
|---|---|

### 8.2 Cancel Timers & Debounce

| Rule | `Timer`, `Timer.periodic`, and debounce futures MUST be cancelled in `dispose()`. |
|---|---|

### 8.3 Avoid Closures Capturing Widget References

| Rule | Long-lived closures (stream listeners, Supabase Realtime subscriptions, periodic timers) must not capture `this` or `context` of a widget that may be disposed. Use `mounted` checks. |
|---|---|

```dart
_subscription = stream.listen((data) {
  if (!mounted) return; // Guard against disposed widget
  setState(() => _value = data);
});
```

### 8.4 Use `WeakReference` for Caches

| Rule | If implementing in-memory caches (e.g., property attribute caches), consider `WeakReference<T>` or `Expando` so cached objects can be garbage collected under memory pressure. |
|---|---|

---

## 9 · Network & Data Layer

### 9.1 Parse JSON in Isolates

| Rule | JSON responses >50KB should be parsed in an isolate. |
|---|---|

### 9.2 Paginate API Responses

| Rule | Never load unbounded lists. Always use cursor-based or offset-based pagination. |
|---|---|

### 9.3 Debounce Search / Input

| Rule | Text input that triggers API calls (property search, filter inputs) MUST be debounced (300–500ms). |
|---|---|

### 9.4 Cache Aggressively

| Rule | Responses that don't change frequently (tax config, property attributes, valuation results) should be cached in-memory with a TTL. Use the repository layer for cache logic — never cache in widgets or BLoCs. |
|---|---|

---

## 10 · Build Configuration

### 10.1 Profile on Real Devices

| Rule | **Never** profile in debug mode or on emulators. Always use `flutter run --profile` on a physical device. |
|---|---|

### 10.2 Enable Impeller

| Rule | Impeller is the default on iOS and Android API 29+. Verify it is enabled — never disable it unless debugging a specific Impeller issue. |
|---|---|

### 10.3 Tree-Shake & Split

| Rule | Ensure `flutter build` uses `--tree-shake-icons` (default in release). Remove unused packages from `pubspec.yaml`. |
|---|---|

### 10.4 Compress Assets

| Rule | Raster images should be WebP. Run `flutter build` with `--split-per-abi` on Android. |
|---|---|

---

## 11 · Pre-Flight Performance Checklist

**Before creating or modifying any `.dart` file, verify:**

- [ ] `BlocSelector` used where only 1–2 state fields are needed (§1.1)
- [ ] `buildWhen` guards on any remaining `BlocBuilder` (§1.2)
- [ ] `MediaQuery.sizeOf` / `.paddingOf` used instead of `.of(context)` (§1.3)
- [ ] `setState` isolated to smallest possible widget (§1.4)
- [ ] All eligible `const` applied to widget instantiations (§1.5)
- [ ] No `shrinkWrap: true` + `NeverScrollableScrollPhysics` pattern — use Slivers (§1.6)
- [ ] `RepaintBoundary` on independently-animating subtrees (§2.1)
- [ ] No raw `Opacity` widget for animations — use `FadeTransition` (§2.2)
- [ ] Clips justified (not cosmetic-only workaround) (§2.3)
- [ ] Images have `cacheWidth`/`cacheHeight` when displayed smaller than source (§4.1)
- [ ] Network images use `CachedNetworkImage` or equivalent (§4.3)
- [ ] Heavy computation offloaded to `Isolate.run` (§3.1)
- [ ] Only critical init is `await`ed in `main()` (§5.1)
- [ ] Lazy BLoC creation — `lazy: false` only when strictly necessary (§5.2)
- [ ] Lists use `.builder` / `.separated` (§6.1)
- [ ] All controllers and subscriptions disposed (§8.1)
- [ ] Search/input debounced (§9.3)
- [ ] Profiling done on real device in `--profile` mode (§10.1)

---

## 12 · Enforcement Rules

1. **Checklist Before Code** — Before any performance-related change, run through the Pre-Flight Performance Checklist (§11).

2. **Flag Existing Violations** — When modifying a file and you notice performance violations, flag them and propose fixes.

3. **Profile Before Adding `RepaintBoundary`** — Don't spam boundaries. Add them only when profiling confirms repaint waste.

4. **Measure Before Claiming "Faster"** — Every optimization claim must be backed by before/after profiling data or frame-time analysis.

5. **Reference This Skill in PRs** — When making a performance change, reference the specific rule (e.g., "Applied §1.1 — BlocSelector for deal title").
