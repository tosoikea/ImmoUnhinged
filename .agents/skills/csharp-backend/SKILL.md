---
name: C# Backend Quality Standards
description: >
  Mandatory pre-flight checklist and best practices for writing C# / ASP.NET Core backend code.
  This skill MUST be consulted before creating or modifying any .cs file. The agent must verify
  every rule applies. Violations are defects.
---

# C# Backend Quality Standards

> **Mandate**: Before creating or modifying ANY `.cs` file, you MUST consult this skill
> and verify compliance with every applicable rule below.

> **Related skills:**
> - For design patterns (Strategy, Repository, Facade) → `design-patterns`
> - For Supabase conventions (RLS, migrations) → `supabase-infrastructure`
> - For monorepo layout and layer rules → `project-architecture`

---

## 1 · Naming Conventions

### 1.1 Standard .NET Naming

| Element | Convention | Example |
|---|---|---|
| Namespaces | `PascalCase`, matching folder structure | `ImmoUnhinged.Domain.Entities` |
| Classes / Records / Structs | `PascalCase` | `PropertyRepository`, `ValuationService` |
| Interfaces | `I` + `PascalCase` | `IPropertyRepository`, `IAfaStrategy` |
| Methods | `PascalCase` | `ComputeProjection`, `GetDealsByUser` |
| Properties | `PascalCase` | `PurchasePrice`, `GrossYield` |
| Private fields | `_camelCase` | `_propertyRepository`, `_taxConfig` |
| Local variables / parameters | `camelCase` | `propertyId`, `dealStatus` |
| Constants | `PascalCase` (NOT `SCREAMING_CAPS`) | `MaxProjectionYears`, `DefaultInterestRate` |
| Async methods | `*Async` suffix | `GetPropertyAsync`, `ComputeProjectionAsync` |
| Boolean properties | Affirmative prefix | `IsEligible`, `HasEstimates`, `CanPurchase` |

### 1.2 File Organization

| Rule | One public type per file. File name matches type name. |
|---|---|
| **Exception** | Tightly-coupled records (e.g., event/result pairs) may share a file. |

---

## 2 · Dependency Injection

### 2.1 Constructor Injection Only

| Rule | All dependencies MUST be injected via constructor. No service locator, no static access. |
|---|---|
| **Why** | Makes dependencies explicit, testable, and discoverable. |

```csharp
// ✅ GOOD — explicit constructor injection
public class ValuationService
{
    private readonly IPropertyRepository _propertyRepository;
    private readonly IAfaStrategy _afaStrategy;
    private readonly IOptions<TaxConfig> _taxConfig;

    public ValuationService(
        IPropertyRepository propertyRepository,
        IAfaStrategy afaStrategy,
        IOptions<TaxConfig> taxConfig)
    {
        _propertyRepository = propertyRepository;
        _afaStrategy = afaStrategy;
        _taxConfig = taxConfig;
    }
}
```

### 2.2 Registration Conventions

| Lifetime | When |
|---|---|
| `AddScoped<T>` | Per-request services (repositories, business services) |
| `AddSingleton<T>` | Stateless, thread-safe services (config, caching) |
| `AddTransient<T>` | Lightweight, no-state services |

### 2.3 Options Pattern for Configuration

| Rule | All configuration (tax config, scraping settings, feature flags) MUST use `IOptions<T>` / `IOptionsSnapshot<T>`. No manual `Configuration["key"]` access. |
|---|---|

```csharp
// ✅ GOOD — strongly typed config
services.Configure<TaxConfig>(configuration.GetSection("TaxConfig"));

// ❌ BAD — magic string access
var rate = configuration["TaxConfig:Depreciation:Linear:Rate"];
```

---

## 3 · Controller Design

### 3.1 Thin Controllers

| Rule | Controllers handle HTTP concerns ONLY: request validation, response mapping, status codes. All business logic lives in services. |
|---|---|
| **Why** | Controllers cannot be unit-tested without the HTTP pipeline. Services can. |

```csharp
// ✅ GOOD — thin controller delegates to service
[HttpPost("valuations")]
public async Task<IActionResult> CreateValuation(CreateValuationRequest request)
{
    var result = await _valuationService.CreateAsync(request.ToCommand());
    return result.Match<IActionResult>(
        success: v => CreatedAtAction(nameof(GetValuation), new { id = v.Id }, v),
        failure: e => Problem(detail: e.Message, statusCode: 422));
}
```

### 3.2 ProblemDetails for Errors

| Rule | All error responses MUST use RFC 7807 `ProblemDetails` format. No custom error shapes. |
|---|---|

### 3.3 Versioned API Routes

| Rule | API routes follow `/api/v1/[resource]` pattern. Nested resources are acceptable (e.g., `/api/v1/properties/{id}/attributes`). |
|---|---|

---

## 4 · Financial Precision

### 4.1 Use `decimal` for Money — Never `double`

| Rule | ALL monetary values, tax rates, percentages, and financial computations MUST use `decimal`. |
|---|---|
| **Why** | `double` suffers from IEEE 754 floating-point errors. `0.1 + 0.2 != 0.3` in `double`. Tax calculations demand exact precision. |
| **Column Type** | PostgreSQL `numeric` / `decimal` — never `float` or `double precision` for money. |

```csharp
// ✅ GOOD
decimal purchasePrice = 385_000m;
decimal interestRate = 0.035m;
decimal annualDepreciation = purchasePrice * 0.80m * 0.05m;

// ❌ BAD
double purchasePrice = 385000.0;
```

### 4.2 No Magic Numbers in Tax Code

| Rule | ALL tax rates, thresholds, brackets, and dates MUST come from the versioned Tax Config. Zero hard-coded financial constants in business logic. |
|---|---|
| **Reference** | See `docs/architecture/tax-config-schema.md` for the canonical config structure. |
| **Audit** | Every `Valuation` and `Projection` stores the `configVersion` used at computation time. |

### 4.3 Deterministic Computations

| Rule | Given identical inputs + identical config version, a calculation MUST produce identical outputs. No randomness, no floating-point-dependent rounding. |
|---|---|

---

## 5 · Error Handling

### 5.1 Result Pattern for Expected Failures

| Rule | Business operations return `Result<T>` (or `OneOf<Success, Error>`) for expected failures. Reserve exceptions for truly exceptional cases (programmer errors). |
|---|---|

```csharp
// ✅ GOOD — Result pattern
public async Task<Result<Valuation>> CreateAsync(CreateValuationCommand command)
{
    var property = await _propertyRepo.GetByIdAsync(command.PropertyId);
    if (property is null)
        return Result.Failure<Valuation>("Property not found");

    var valuation = _calculator.Compute(property, command.Parameters);
    return Result.Success(valuation);
}
```

### 5.2 No Swallowed Exceptions

| Rule | Never use empty `catch` blocks. Log the exception, then rethrow or return a Result failure. |
|---|---|

### 5.3 Global Exception Handling

| Rule | Unhandled exceptions are caught by middleware and returned as `ProblemDetails` with a 500 status. Stack traces are NEVER exposed to clients. |
|---|---|

---

## 6 · Async / Await

### 6.1 Async All the Way

| Rule | If a method calls an async API, it MUST be `async` and return `Task<T>`. No `.Result` or `.Wait()` blocking. |
|---|---|
| **Exception** | `Main` or startup bootstrapping where async is unavoidable. |

### 6.2 `ConfigureAwait(false)` in Libraries

| Rule | In library/service code (not controllers), use `ConfigureAwait(false)` to avoid deadlocks. |
|---|---|

### 6.3 Cancellation Token Propagation

| Rule | All async methods accepting external calls SHOULD accept and propagate `CancellationToken`. |
|---|---|

---

## 7 · Data Access

### 7.1 Repository Pattern

| Rule | All database access goes through repository interfaces. No raw SQL in services or controllers. |
|---|---|
| **Why** | Enables testing with in-memory fakes. Decouples domain from Supabase specifics. |

### 7.2 DTO Mapping

| Rule | Database rows are mapped to domain entities via explicit mapper classes. No `dynamic` or `Dictionary<string, object>` leaking into domain. |
|---|---|

### 7.3 Parameterized Queries Only

| Rule | ALL queries MUST be parameterized. No string concatenation for SQL. |
|---|---|

---

## 8 · Testing

### 8.1 Unit Tests for Services

| Rule | Every service method MUST have unit tests covering: happy path, edge cases, error states. |
|---|---|
| **Framework** | xUnit + NSubstitute (or Moq). |

### 8.2 Tax Calculation Tests

| Rule | Tax calculations (AfA, marginal rate, projection) MUST have boundary-condition tests: |
|---|---|
| | Degressive eligibility cutoff dates (2023-09-30 = NO, 2023-10-01 = YES, 2029-09-30 = YES, 2029-10-01 = NO) |
| | Zero income, max bracket, joint assessment vs. single |
| | Switch year from degressive to linear |

### 8.3 Integration Tests

| Rule | Repository implementations should have integration tests against a real (test) Supabase instance or containerized PostgreSQL. |
|---|---|

---

## 9 · Documentation

### 9.1 XML Doc Comments on Public APIs

| Rule | Every public class, method, and property MUST have `///` XML doc comments. |
|---|---|

### 9.2 No Commented-Out Code

| Rule | Dead code must be deleted. Version control exists for history. |
|---|---|

---

## 10 · Pre-Flight Checklist

**Before creating or saving any `.cs` file, verify ALL of the following:**

- [ ] One public type per file, name matches (§1.2)
- [ ] All dependencies injected via constructor (§2.1)
- [ ] Configuration uses `IOptions<T>` (§2.3)
- [ ] Controllers are thin — logic in services (§3.1)
- [ ] All money uses `decimal`, never `double` (§4.1)
- [ ] No hard-coded tax constants — all from config (§4.2)
- [ ] Expected failures use Result pattern (§5.1)
- [ ] Async all the way — no `.Result` or `.Wait()` (§6.1)
- [ ] `CancellationToken` propagated (§6.3)
- [ ] Queries parameterized (§7.3)
- [ ] XML doc comments on public APIs (§9.1)
- [ ] No commented-out code (§9.2)

---

## 11 · Enforcement Rules

1. **Checklist Before Code** — Before writing any `.cs` file, run through the Pre-Flight Checklist (§10).

2. **Flag Existing Violations** — When modifying a file and you notice violations, flag them and propose fixes.

3. **No Exceptions Without Justification** — If you deviate from a rule, include a one-line comment justifying why.

4. **Verify After Changes** — After any change, ensure `dotnet build` succeeds with zero warnings. Run `dotnet test` to confirm no regressions.
