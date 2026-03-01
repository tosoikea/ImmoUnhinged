---
name: Software Design Patterns
description: >
  Comprehensive catalog of recognized design patterns (GoF, SOLID, architectural) plus
  project-specific conventions. This skill MUST be consulted before writing any non-trivial
  code. The agent must identify whether the problem maps to a pattern and, if so, follow
  the established convention. If no pattern applies, briefly justify why.
---

# Software Design Patterns

> **Mandate**: Before writing or refactoring any non-trivial logic, consult this skill.
> Identify whether the problem maps to a pattern listed here. If it does, follow the
> documented convention. If no pattern applies, justify briefly.

> **Related skills:**
> - For Flutter/Dart code quality rules → `flutter-dart-quality`
> - For layer placement and package boundaries → `project-architecture`
> - For Supabase conventions (RLS, Edge Functions) → `supabase-infrastructure`
> - For C# backend patterns → `csharp-backend`

---

## 1 · Core Principles (Always Apply)

| Principle | One-liner | When violated |
|---|---|---|
| **Single Responsibility (SRP)** | A class has one reason to change. | Class does formatting AND persistence. |
| **Open/Closed (OCP)** | Open for extension, closed for modification. | Adding a new type requires editing a switch/if chain. |
| **Liskov Substitution (LSP)** | Subtypes must be substitutable for their base types. | Override throws `UnsupportedError`. |
| **Interface Segregation (ISP)** | No client should depend on methods it doesn't use. | Fat interface forces empty implementations. |
| **Dependency Inversion (DIP)** | Depend on abstractions, not concretions. | High-level module imports a concrete database driver. |
| **DRY** | Don't Repeat Yourself. | Same transformation logic in 3 places. |
| **KISS** | Keep It Simple, Stupid. | Over-engineered solution for a trivial problem. |
| **YAGNI** | You Aren't Gonna Need It. | Building extensibility nobody asked for. |
| **Law of Demeter (LoD)** | Only talk to immediate friends. | `a.getB().getC().doThing()` chains. |
| **Composition > Inheritance** | Prefer composing behaviors over deep class hierarchies. | 5-level inheritance tree to share one method. |

---

## 2 · Creational Patterns

### 2.1 Factory Method

| Aspect | Detail |
|---|---|
| **Intent** | Define an interface for creating objects, letting subclasses decide which class to instantiate. |
| **When** | Object creation varies by config, environment, or runtime type. |
| **Key Participants** | Creator (abstract), ConcreteCreator, Product (abstract), ConcreteProduct. |
| **Watch For** | Don't use a factory when a simple constructor suffices (KISS). |

### 2.2 Abstract Factory

| Aspect | Detail |
|---|---|
| **Intent** | Provide an interface for creating families of related objects. |
| **When** | Systems must work with multiple families of products (e.g. platform-specific UI). |
| **Key Participants** | AbstractFactory, ConcreteFactory, AbstractProduct families. |
| **Watch For** | Over-abstraction — only use when you genuinely have product families. |

### 2.3 Builder

| Aspect | Detail |
|---|---|
| **Intent** | Separate construction of complex objects from their representation. |
| **When** | Constructors have 5+ parameters, optional fields, or multi-step assembly. |
| **Key Participants** | Builder, ConcreteBuilder, Director, Product. |
| **Dart Idiom** | Prefer named parameters + `copyWith` for simple cases; use Builder for multi-step. |

### 2.4 Singleton

| Aspect | Detail |
|---|---|
| **Intent** | Ensure a class has exactly one instance, providing a global access point. |
| **When** | Shared state, config, or resource managers. |
| **Key Participants** | Singleton class with private constructor and static accessor. |
| **Dart Idiom** | Prefer DI container scoping (`.lazySingleton()`) over hand-rolled singletons. |
| **.NET Idiom** | Use `services.AddSingleton<T>()` — never static classes for mutable state. |

### 2.5 Prototype

| Aspect | Detail |
|---|---|
| **Intent** | Create new objects by copying an existing prototype. |
| **When** | Cloning is cheaper or more convenient than constructing. |
| **Dart Idiom** | Use `copyWith(...)` on immutable value objects. |

---

## 3 · Structural Patterns

### 3.1 Adapter

| Aspect | Detail |
|---|---|
| **Intent** | Convert one interface into another that clients expect. |
| **When** | Integrating a third-party API or external data format. |
| **Key Participants** | Target, Adapter, Adaptee. |

### 3.2 Bridge

| Aspect | Detail |
|---|---|
| **Intent** | Decouple abstraction from implementation to vary them independently. |
| **When** | Two orthogonal dimensions of variability (e.g. AfA method × property type). |
| **Key Participants** | Abstraction, RefinedAbstraction, Implementor, ConcreteImplementor. |

### 3.3 Composite

| Aspect | Detail |
|---|---|
| **Intent** | Compose objects into tree structures to represent part-whole hierarchies. |
| **When** | You need to treat individual objects and compositions uniformly. |
| **Key Participants** | Component (interface), Leaf, Composite. |
| **Use With** | Visitor (for operations across the tree). |

### 3.4 Decorator

| Aspect | Detail |
|---|---|
| **Intent** | Attach additional responsibilities to an object dynamically. |
| **When** | Extending behavior without subclassing (logging, caching, auth wrapping). |
| **Key Participants** | Component, ConcreteComponent, Decorator, ConcreteDecorator. |

### 3.5 Facade

| Aspect | Detail |
|---|---|
| **Intent** | Provide a simplified interface to a complex subsystem. |
| **When** | Clients need a single entry point to a multi-service subsystem. |
| **Key Participants** | Facade, Subsystem classes. |

### 3.6 Flyweight

| Aspect | Detail |
|---|---|
| **Intent** | Use sharing to support large numbers of fine-grained objects efficiently. |
| **When** | Many similar objects with shared intrinsic state. |
| **Key Participants** | Flyweight (intrinsic state), FlyweightFactory, Client (extrinsic state). |

### 3.7 Proxy

| Aspect | Detail |
|---|---|
| **Intent** | Provide a surrogate or placeholder for another object to control access. |
| **When** | Lazy loading, access control, logging, caching. |
| **Key Participants** | Subject, RealSubject, Proxy. |

---

## 4 · Behavioral Patterns

### 4.1 Visitor

| Aspect | Detail |
|---|---|
| **Intent** | Represent an operation to be performed on elements of a structure, letting you define new operations without changing element classes. |
| **When** | A closed set of types needs multiple independent operations. |
| **Key Participants** | Visitor (interface with `visit` per type), ConcreteVisitor, Element (with `accept`). |
| **Dart Idiom** | `sealed class` + exhaustive `switch` expression, or explicit `accept<TResult>(Visitor)`. |
| **Strength** | New operations = new visitor. Compiler enforces exhaustiveness. |
| **Weakness** | New element types require editing all visitors. |

### 4.2 Strategy

| Aspect | Detail |
|---|---|
| **Intent** | Define a family of algorithms, encapsulate each one, and make them interchangeable. |
| **When** | Multiple algorithms exist for the same task; selection happens at runtime or via DI. |
| **Key Participants** | Strategy (interface), ConcreteStrategy, Context. |
| **.NET Idiom** | Register implementations in DI; swap via configuration. |

### 4.3 Observer / Pub-Sub

| Aspect | Detail |
|---|---|
| **Intent** | Define a one-to-many dependency so that when one object changes, all dependents are notified. |
| **When** | Decoupled event-driven communication. |
| **Key Participants** | Subject, Observer, ConcreteSubject, ConcreteObserver. |
| **Dart Idiom** | `Stream`, `StreamController`, `BlocBuilder`, `BlocSelector`. |

### 4.4 State

| Aspect | Detail |
|---|---|
| **Intent** | Allow an object to alter its behavior when its internal state changes. |
| **When** | Object behavior changes dramatically based on state. |
| **Key Participants** | Context, State (interface), ConcreteState. |
| **Dart Idiom** | BLoC states (`sealed class` with `Loading`, `Loaded`, `Error` subtypes). |

### 4.5 Command

| Aspect | Detail |
|---|---|
| **Intent** | Encapsulate a request as an object, allowing parameterization, queuing, and undo. |
| **When** | Undo/redo, request queuing, macro recording. |
| **Key Participants** | Command, ConcreteCommand, Invoker, Receiver. |

### 4.6 Template Method

| Aspect | Detail |
|---|---|
| **Intent** | Define the skeleton of an algorithm, deferring some steps to subclasses. |
| **When** | Sibling classes share a flow differing by 1–2 steps. |
| **Key Participants** | AbstractClass (template), ConcreteClass. |

### 4.7 Chain of Responsibility

| Aspect | Detail |
|---|---|
| **Intent** | Decouple senders and receivers by giving multiple objects a chance to handle a request. |
| **When** | A request may be handled by one of several handlers, determined at runtime. |
| **Key Participants** | Handler (interface), ConcreteHandler, Client. |

### 4.8 Mediator

| Aspect | Detail |
|---|---|
| **Intent** | Define an object that encapsulates how objects interact, promoting loose coupling. |
| **When** | Many-to-many object interactions create spaghetti dependencies. |
| **Key Participants** | Mediator, ConcreteMediator, Colleague. |

### 4.9 Memento

| Aspect | Detail |
|---|---|
| **Intent** | Capture and externalize an object's internal state so it can be restored later. |
| **When** | Undo, snapshotting, or state history. |
| **Key Participants** | Originator, Memento, Caretaker. |

### 4.10 Iterator

| Aspect | Detail |
|---|---|
| **Intent** | Access elements of a collection sequentially without exposing its underlying representation. |
| **When** | Custom traversal over complex data structures. |
| **Dart Idiom** | `Iterable<T>`, `Iterator<T>`, `for-in` loops. |

### 4.11 Interpreter

| Aspect | Detail |
|---|---|
| **Intent** | Define a grammar for a language and an interpreter that uses the grammar to interpret sentences. |
| **When** | Building DSLs, expression evaluators, rule engines (e.g., triage rule definitions). |
| **Key Participants** | AbstractExpression, TerminalExpression, NonterminalExpression, Context. |

---

## 5 · Architectural Patterns

### 5.1 Repository

| Aspect | Detail |
|---|---|
| **Intent** | Mediate between domain and data mapping layers using a collection-like interface. |
| **When** | Abstracting data access from domain logic. |
| **Key Participants** | Repository (interface), ConcreteRepository, Entity. |

### 5.2 BLoC (Business Logic Component)

| Aspect | Detail |
|---|---|
| **Intent** | Separate UI from business logic using streams of events and states. |
| **When** | Flutter state management. |
| **Key Participants** | Bloc/Cubit, Event, State, BlocBuilder/BlocSelector. |
| **Rule** | Always use BLoC/Cubit. Never `ChangeNotifier`, `Provider`, or `setState` for app state. |

### 5.3 Clean Architecture / Dependency Inversion Layers

| Aspect | Detail |
|---|---|
| **Intent** | Organize code into layers where dependencies point inward. |
| **When** | Multi-package or multi-module apps. |
| **Layers** | Domain (entities, contracts) → Infrastructure (abstractions) → App/Presentation. |

---

## 6 · Decision Matrix — Symptom → Pattern

| Symptom / Code Smell | Primary Pattern(s) | Alternatives |
|---|---|---|
| `switch`/`if` on type discriminator to select behavior | **Visitor**, **Strategy**, **State** | Polymorphism via Factory |
| Constructor with 5+ parameters | **Builder** | Named parameters / parameter object |
| Identical code in sibling classes differing by 1–2 steps | **Template Method** | Strategy (if steps are orthogonal) |
| Adding a feature requires editing many existing classes | **Visitor**, **Decorator** | Observer, Extension methods |
| Class explosion from combining two dimensions | **Bridge** | Strategy + Composition |
| Wrapping a third-party API everywhere | **Adapter** | Facade (if simplifying) |
| Need to undo / replay actions | **Command**, **Memento** | Event Sourcing |
| Multiple objects react to a state change | **Observer** (BLoC / Stream) | Mediator, Event Bus |
| Complex multi-step orchestration across services | **Facade**, **Mediator** | Chain of Responsibility |
| Object behavior changes dramatically based on state | **State** | Strategy (if stateless) |
| Thousands of similar lightweight objects | **Flyweight** | Object pool |
| Part-whole hierarchies (trees) | **Composite** | Visitor (for operations on tree) |
| Object creation varies by environment / config | **Factory Method** | DI container |
| Database / API calls inside domain logic | **Repository** | Adapter, Dependency Inversion |

---

## 7 · Anti-Pattern Warnings

| Anti-Pattern | Description | Corrective Pattern(s) |
|---|---|---|
| **God Object** | One class that knows and does everything. | SRP → Extract classes; Facade for simplified API. |
| **Spaghetti Code** | Tangled control flow with no clear structure. | Template Method, State, Strategy to impose structure. |
| **Golden Hammer** | Using a favorite pattern for everything. | Match pattern to symptom via the Decision Matrix (§6). |
| **Lava Flow** | Dead code / experimental code left in production. | YAGNI; clean up unused implementations. |
| **Blob / Feature Envy** | Method uses data from another class more than its own. | Move method to the class that owns the data (SRP). |
| **Premature Optimization** | Optimizing before profiling. | KISS; measure first. |
| **Copy-Paste Programming** | Duplicated code blocks. | DRY → Template Method, Strategy, or extract utility. |
| **Circular Dependencies** | Modules depend on each other. | Dependency Inversion; Mediator; Event-driven decoupling. |

---

## 8 · How ImmoUnhinged Uses These Patterns

This section documents project-specific conventions. When the codebase uses a pattern,
follow the same structure — don't introduce alternative approaches for the same problem.

### 8.1 Strategy — Tax & Enrichment Algorithms

The primary extensibility pattern in ImmoUnhinged. Used when multiple algorithms exist for the same concern.

| Strategy Interface | Implementations | Purpose |
|---|---|---|
| `IAfaStrategy` | `LinearAfaStrategy`, `DegressiveAfaStrategy` | Computes annual depreciation based on method selection (§ 7 Abs. 4 vs. § 7 Abs. 5a EStG) |
| `ITriageStrategy` | `RuleBasedTriageStrategy` | Quick-check scoring against user baseline (pass/marginal/fail) |
| `IEnrichmentStrategy` | `GeminiEnrichmentStrategy`, `ManualEnrichmentStrategy` | Fills missing property attributes via AI or user input |
| `IScrapingAdapter` | `ImmoScoutAdapter`, `KensingtonAdapter`, `ImmoweltAdapter` | Portal-specific scraping logic |
| `IProjectionStrategy` | `StandardProjectionStrategy` | 30-year cashflow projection with configurable parameters |

**Convention**: New algorithms get a new implementation — never add `if/else` branches to an existing implementation.

### 8.2 Repository — Data Access

| Repository | Storage | Layer |
|---|---|---|
| `IPropertyRepository` | Supabase `property` + `property_attribute` | Domain → Infrastructure |
| `IDealRepository` | Supabase `deal` + `deal_event` | Domain → Infrastructure |
| `IValuationRepository` | Supabase `valuation` + `projection` | Domain → Infrastructure |
| `IFinancialProfileRepository` | Supabase `financial_profile` | Domain → Infrastructure |
| `IChannelRepository` | Supabase `channel` + `scraping_job` | Domain → Infrastructure |
| `ITaxConfigRepository` | JSON files (version-controlled) | Domain → Infrastructure |

**Convention**: Domain layer defines the interface. Infrastructure provides the Supabase implementation. The frontend accesses the backend via REST (never directly queries Supabase from the Flutter client for business logic).

### 8.3 Visitor — EAV Property Model

Used to transform the flexible EAV property attributes into typed domain models.

| Visitor | Visited Types | Purpose |
|---|---|---|
| `PropertyAttributeVisitor` | `PropertyAttribute` EAV records → typed `PropertyDetails` | Converts key-value rows into a strongly-typed domain model |
| `ProjectionYearVisitor` | `Projection` year records → chart data | Transforms yearly projection data into chart-ready format |
| `TriageResultVisitor` | Triage outcome types → UI representation | Maps pass/marginal/fail to badge colors and labels |

**Convention**: When adding a new property attribute key, add the corresponding visit case to all visitors — the sealed class + exhaustive switch enforces this at compile time.

### 8.4 Facade — Tax Engine

`TaxEngine` is the primary facade in the backend, orchestrating:
- AfA calculation (via `IAfaStrategy`)
- Marginal tax rate computation (from `FinancialProfile`)
- § 35c Sanierung deduction
- 30-year projection generation

Clients call `TaxEngine.ComputeProjection(property, profile, config)` — never the individual subsystems directly.

### 8.5 Observer — BLoC + Supabase Realtime

- **BLoC**: `BlocBuilder`/`BlocSelector` for UI state (not raw `StreamBuilder`)
- **Supabase Realtime**: Live deal updates via channel subscriptions (e.g., `deals:{userId}` for deal status changes, price drops)

### 8.6 Adapter — Portal Scraping

Each portal (ImmoScout24, Kensington, Immowelt, eBay Kleinanzeigen) has a dedicated adapter implementing `IScrapingAdapter`. Adapters normalize portal-specific HTML/JSON into the canonical `RawPropertyData` format.

**Convention**: Adapters live in infrastructure, never in domain. New portal = new adapter class, never modify an existing one.

### 8.7 Template Method — Valuation Pipeline

The valuation pipeline follows a fixed skeleton: Parse inputs → Compute purchase costs → Select AfA → Run projection → Compute IRR. The varying steps (AfA selection, parameter estimation) are overridden by subclasses or injected strategies.

### 8.8 Builder — Valuation Configuration

`ValuationBuilder` assembles complex `Valuation` objects step-by-step, handling the many optional overrides (rent increase rate, value appreciation, maintenance rate, AfA method). Uses fluent API with method chaining.

---

## 9 · Enforcement Rules

1. **Pattern Check Before Code** — Before writing any new class or significant logic, scan the Decision Matrix (§6). If a symptom matches, apply the corresponding pattern following conventions in §8.

2. **Follow Existing Conventions** — When the codebase already uses a pattern (§8), follow the same structure. Don't introduce alternative approaches for the same problem.

3. **Justify Skipping** — If no pattern applies, include a one-line justification (e.g., "Simple data class with no behavior — no pattern needed.").

4. **Refactoring Trigger** — When modifying existing code and you notice a symptom from §6 or an anti-pattern from §7, flag it and propose a refactoring.

5. **Prefer Idiomatic Implementations** — Use Dart `Stream` for Observer, BLoC for State, `sealed class` + exhaustive `switch` for Visitor, `copyWith` for Prototype. On .NET, use DI container for Singleton scope, `IOptions<T>` for configuration.

6. **Composition Over Inheritance** — Default to composition. Use inheritance only for genuine *is-a* relationships.

7. **Document the Pattern** — When applying a pattern, add a brief doc comment: `/// Strategy: encapsulates AfA calculation algorithms for interchangeable use.`

8. **Test Through Abstractions** — Patterns that introduce abstractions must be tested through the abstraction, not the concrete implementation.
