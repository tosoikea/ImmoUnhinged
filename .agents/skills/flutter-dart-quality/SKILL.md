---
name: Flutter & Dart Quality Standards
description: >
  Mandatory pre-flight checklist and best practices for writing Flutter widgets and Dart code.
  This skill MUST be consulted before creating or modifying any .dart file. The agent must verify
  every rule applies. Violations are defects.
---

# Flutter & Dart Quality Standards

> **Mandate**: Before creating or modifying ANY `.dart` file, you MUST consult this skill
> and verify compliance with every applicable rule below.

> **Related skills:**
> - For localization and gender-neutral language rules → see the `localization-and-language` skill.
> - For brand colors, typography, and component tokens → see `docs/design/design-system.md`.
> - For performance optimization → see the `flutter-performance` skill.
> - For design patterns and architecture → see the `design-patterns` skill.

---

## 1 · Widget Architecture (Performance-Critical)

### 1.1 Never Return Widgets from Functions

| Rule | `Widget _buildSomething()` methods are **banned**. |
|---|---|
| **Why** | Functions returning widgets bypass the framework's element diffing. Flutter cannot skip rebuilding a function — it always re-executes the body. A proper widget class has an `Element` that is diffed and can be skipped when inputs haven't changed. |
| **Fix** | Extract every `_buildX()` into a `final class _X extends StatelessWidget` (or `StatefulWidget` if it owns state). Pass data via constructor parameters. |
| **Exception** | Visitor patterns where `_build` methods are tightly coupled to mutation callbacks that reconstruct domain objects — these are acceptable when the widgets are not reused elsewhere. |

```dart
// ❌ BAD — function returns widget
Widget _buildHeader() {
  return Text(title, style: Theme.of(context).textTheme.headlineLarge);
}

// ✅ GOOD — standalone widget class
final class _Header extends StatelessWidget {
  const _Header({required this.title});
  final String title;

  @override
  Widget build(BuildContext context) {
    return Text(title, style: Theme.of(context).textTheme.headlineLarge);
  }
}
```

### 1.2 One Public Class Per File

| Rule | Each `.dart` file contains **at most one public class**. |
|---|---|
| **Why** | Enforces SRP, makes imports predictable, simplifies navigation and testing. |
| **Exception** | Tightly-coupled private (`_`-prefixed) widget classes may live in the same file as their parent. Small grouped enums and typedefs related to the public class are acceptable. |

### 1.3 Small, Single-Purpose Widgets

| Rule | Each widget does **one thing**. If a widget's `build` method exceeds ~80 lines, decompose it. |
|---|---|
| **Why** | Flutter's rebuild performance depends on granular widgets. Smaller widgets rebuild independently, reducing frame drops. |
| **Heuristic** | If you can name a visual section (header, card, footer, input area), it should be its own widget. |

### 1.4 `const` Constructors Everywhere

| Rule | Every widget constructor that can be `const` MUST be `const`. |
|---|---|
| **Why** | `const` widgets are canonicalized — Flutter reuses the same instance instead of creating a new one. This eliminates unnecessary rebuilds entirely. |

```dart
// ✅ Always add const when possible
const _Header({required this.title});

// ✅ Mark instantiation sites const too
const SizedBox(height: 16),
```

### 1.5 Use `final class` for Widgets

| Rule | All widget and state classes MUST use `final class`. |
|---|---|
| **Why** | Widgets should not be extended in Flutter (composition > inheritance). `final` prevents accidental subclassing, enables compiler optimizations, and signals intent. |

```dart
final class PropertyCard extends StatelessWidget { ... }
final class _PropertyCardState extends State<PropertyCard> { ... }
```

### 1.6 Prefer `StatelessWidget`

| Rule | Default to `StatelessWidget`. Only use `StatefulWidget` when the widget owns mutable state (animation controllers, text controllers, local toggles). |
|---|---|
| **Why** | Stateless widgets are simpler, more predictable, and cheaper to rebuild. State management belongs in Bloc/Cubit — not in widgets. |

---

## 2 · State Management

### 2.1 Bloc / Cubit for Business Logic

| Rule | All business logic lives in Blocs or Cubits. Widgets are **purely declarative** — they read state via `BlocBuilder` and dispatch events. |
|---|---|
| **Why** | Separates concerns, enables testability, prevents widget-level side effects. |

### 2.2 No Business Logic in Widgets

| Rule | Widgets must NOT contain: API calls, data transformations, complex conditionals on domain state, or persistence logic. |
|---|---|
| **Why** | Business logic in widgets cannot be unit-tested without the Flutter framework. |

### 2.3 TextEditingController Lifecycle

| Rule | `TextEditingController` instances are created in `initState` (or lazily) and MUST be disposed in `dispose()`. |
|---|---|
| **Why** | Controllers hold native resources. Failing to dispose causes memory leaks. |
| **Ownership** | The widget that creates the controller owns its lifecycle. Controllers may be passed to children as read-only references. |

---

## 3 · Performance

### 3.1 Minimize Rebuilds

| Rule | Use `const` widgets, `BlocSelector` (instead of full `BlocBuilder` when only one field matters), and `Equatable` states to prevent unnecessary rebuilds. |

### 3.2 Avoid `setState` Rebuild Radius

| Rule | If `setState` is needed, isolate it to the smallest possible widget. Push mutable state down into a dedicated `StatefulWidget` rather than calling `setState` on a large parent. |

### 3.3 Use `AnimatedContainer` / `AnimatedOpacity` Over Manual Animation

| Rule | For simple visual transitions (color, size, opacity), use implicit animations. Only create `AnimationController` when you need custom curves, chaining, or listener-driven logic. |
|---|---|
| **Why** | Implicit animations are simpler, auto-dispose-safe, and less error-prone. |

### 3.4 Lazy Loading in Lists

| Rule | Long lists MUST use `ListView.builder` or `ListView.separated` (not `ListView(children: [...])`) to enable lazy child creation. |
|---|---|
| **Why** | Eagerly building all children of a long list causes jank and high memory usage. |

### 3.5 `RepaintBoundary` for Expensive Subtrees

| Rule | Wrap expensive or frequently-animating subtrees in `RepaintBoundary` when they cause sibling repaints. |
|---|---|
| **Why** | Isolates repaint regions. Profile first — only add when you've identified repaint issues. |

---

## 4 · Dart Language Best Practices

### 4.1 Immutability by Default

| Rule | All model classes, events, and states MUST be immutable. Use `final` fields and `const` constructors. |
|---|---|
| **Why** | Immutability prevents accidental mutation bugs, enables `Equatable` comparisons, and makes code easier to reason about. |

### 4.2 `final` and `const` Variables

| Rule | Prefer `final` for all local variables. Use `const` for compile-time constants. Never use `var` when the type is not reassigned. |

### 4.3 Exhaustive Pattern Matching

| Rule | Use `switch` expressions with exhaustive patterns (sealed classes) instead of `if/else` chains on type checks. |
|---|---|
| **Why** | The compiler enforces completeness — you cannot forget a case. |

```dart
// ✅ Exhaustive switch expression
return switch (state) {
  DealLoading() => const LoadingIndicator(),
  DealError(:final message) => ErrorState(message: message),
  DealLoaded(:final deals) => DealFunnelView(deals: deals),
};
```

### 4.4 Effective Dart Naming

| Rule | Follow [Effective Dart](https://dart.dev/effective-dart) naming conventions strictly. |
|---|---|
| Classes, enums, typedefs | `UpperCamelCase` |
| Variables, parameters, functions | `lowerCamelCase` |
| Constants | `lowerCamelCase` (NOT `SCREAMING_CAPS`) |
| Private members | `_prefixed` |
| Libraries, packages, files | `snake_case` |
| Boolean variables/getters | Affirmative — `isVisible`, `hasData`, `canSubmit` (not `notHidden`) |

### 4.5 Null Safety

| Rule | Leverage null safety fully. Never use `!` (bang operator) without a preceding null check or guaranteed-non-null context. Prefer `??`, `?.`, and null-aware patterns. |

### 4.6 `Equatable` for Value Equality

| Rule | All Bloc states, events, and domain value objects MUST extend `Equatable` (or use `@immutable` + manual `==` / `hashCode`). |
|---|---|
| **Why** | Bloc relies on equality to determine whether to emit a new state. Without proper equality, rebuilds are missed or duplicated. |

### 4.7 Extension Methods for Utility

| Rule | Use extension methods to add domain-specific utility to existing types rather than creating utility classes with static methods. |

```dart
// ✅ Extension
extension CurrencyFormatting on double {
  String toEur() => '${toStringAsFixed(2)} €';
}

extension DateTimeFormatting on DateTime {
  String toGermanDate() => '${day.toString().padLeft(2, '0')}.${month.toString().padLeft(2, '0')}.$year';
}

// ❌ Static utility
class FormatUtils {
  static String formatEur(double amount) => ...;
}
```

### 4.8 Records and Destructuring

| Rule | Use Dart records for lightweight grouped return values. Destructure in `switch`, `if-case`, and assignments. |

---

## 5 · Documentation

### 5.1 Human-Valuable Documentation

| Rule | Documentation MUST be written for **human developers**, not AI. |
|---|---|
| **Banned** | `/// Replaces X`, `/// Migrated from Y`, `/// Old: Z`, `/// Breaking change: ...` — these are intermediate artifacts, not documentation. |
| **Required** | Purpose, behavior, and a code example showing usage. |

```dart
/// KPI metric card — used in dashboard to display financial summaries.
///
/// ```dart
/// const KpiCard(
///   label: 'Bruttomietrendite',
///   value: '5.2 %',
///   dotColor: Colors.green,
/// )
/// ```
final class KpiCard extends StatelessWidget { ... }
```

### 5.2 Doc Comments on Every Public API

| Rule | Every public class, method, field, and top-level function MUST have a `///` doc comment. Private members need docs only when their purpose is non-obvious. |

### 5.3 No Commented-Out Code

| Rule | Dead code must be deleted, not commented out. Version control exists for history. |

### 5.4 Section Separators

| Rule | Use section comment blocks to visually group related code within a file. |

```dart
// ──────────────────────────────────────────────────────────────
// Loading & Error states
// ──────────────────────────────────────────────────────────────
```

---

## 6 · Error Handling

### 6.1 No Swallowed Exceptions

| Rule | Never use empty `catch` blocks. At minimum, log the error. Prefer specific exception types. |

### 6.2 Result Types Over Exceptions for Expected Failures

| Rule | Use sealed result types (e.g., `Result<T>`, or `Either`) for expected failures (network errors, validation). Reserve thrown exceptions for truly exceptional (programmer error) cases. |

### 6.3 Graceful Degradation in UI

| Rule | Every async data-loading widget MUST handle: **loading**, **error**, and **empty** states. Never show a blank screen. |

---

## 7 · File & Import Organization

### 7.1 Import Order

| Rule | Imports follow this order, separated by blank lines: |
|---|---|
| 1 | `dart:` SDK imports |
| 2 | `package:` third-party and project package imports |
| 3 | Relative imports (`../`, `./`) |

### 7.2 Relative Imports Within a Package

| Rule | Within the same package, use relative imports. Between packages, use `package:` imports. |

### 7.3 No Barrel Exports of Internal Types

| Rule | Only export types that are part of the package's public API. Internal implementation details should not be re-exported. |

---

## 8 · Testing Expectations

### 8.1 Widget Tests for Complex Widgets

| Rule | Any widget with conditional rendering, user interaction, or animation should have corresponding widget tests. |

### 8.2 Unit Tests for Blocs

| Rule | Every Bloc/Cubit must have unit tests covering: initial state, each event, edge cases, and error states. Use `blocTest` from `bloc_test`. |

### 8.3 Golden Tests for Visual Regression

| Rule | Key screens/components should have golden tests to catch unintended visual regressions. |

---

## 9 · Pre-Flight Checklist

**Before creating or saving any `.dart` file, verify ALL of the following:**

- [ ] No `Widget _buildX()` methods — all UI pieces are widget classes (§1.1)
- [ ] At most one public class per file (§1.2)
- [ ] Build methods are under ~80 lines (§1.3)
- [ ] All eligible constructors are `const` (§1.4)
- [ ] All widget/state classes are `final class` (§1.5)
- [ ] `StatelessWidget` used unless mutable state is genuinely needed (§1.6)
- [ ] No business logic in widgets (§2.2)
- [ ] Lists use `.builder` / `.separated` for lazy loading (§3.4)
- [ ] All models/events/states are immutable with `Equatable` (§4.1, §4.6)
- [ ] Exhaustive pattern matching used where applicable (§4.3)
- [ ] No bang operator (`!`) without guaranteed non-null context (§4.5)
- [ ] Human-valuable docs on public APIs with examples (§5.1, §5.2)
- [ ] No commented-out code (§5.3)
- [ ] Loading, error, and empty states handled (§6.3)
- [ ] Imports ordered correctly (§7.1)
- [ ] Controllers and resources disposed properly (§2.3)

---

## 10 · Enforcement Rules

1. **Checklist Before Code** — Before writing any new `.dart` file or modifying an existing one, mentally run through the Pre-Flight Checklist (§9). If a violation is found, fix it before proceeding.

2. **Flag Existing Violations** — When modifying a file and you notice violations of these rules in existing code, flag them to the user and propose fixes. Do not silently propagate known violations.

3. **No Exceptions Without Justification** — Every rule in this skill has an exception clause where noted. If you deviate, include a one-line comment justifying why (e.g., `// Visitor pattern — _build methods tightly coupled to block mutation callbacks`).

4. **Read Current State First** — Before refactoring, ALWAYS re-read the current file content. Domain models evolve — never work from stale cached knowledge.

5. **Verify After Changes** — After any file modification, run `dart analyze` on the affected files. Zero errors, zero warnings.
