# C# from A to Z — the essentials, in depth

A learning guide for someone new to C#. It goes deep on the things you'll use every
day and calls out the pitfalls. Examples lean on the `PolicyQuoting.Api` project in
this repo where useful.

C# is a **statically typed, compiled, object-oriented** language that runs on **.NET**.
Statically typed = the compiler knows and checks every type before the program runs.
Compiled = your `.cs` files become an assembly (`.dll`) of intermediate language (IL),
which the .NET runtime (the CLR — Common Language Runtime) JIT-compiles to machine
code as it runs. That runtime also gives you **garbage collection** (automatic memory
management — you rarely free memory by hand).

---

## 1. Types: value vs reference (the concept everything else rests on)

Every type in C# is either a **value type** or a **reference type**. This single
distinction explains most "why did my variable not change?" confusion.

- **Value types** hold their data directly. Assigning copies the data. Includes all
  the numeric types (`int`, `long`, `double`, `decimal`), `bool`, `char`, `enum`,
  `DateTime`, `DateOnly`, and any `struct`.
- **Reference types** hold a *reference* (a pointer) to data on the heap. Assigning
  copies the reference — both variables point at the same object. Includes `class`,
  `string` (special — see below), arrays, `record` (class form), and most things you
  define.

```csharp
int a = 5;
int b = a;      // b is a copy
b = 10;         // a is still 5

var list1 = new List<int> { 1, 2 };
var list2 = list1;   // both point at the SAME list
list2.Add(3);        // list1 now also has {1, 2, 3}
```

**`string` is a reference type but behaves like a value** because it's *immutable*:
every operation that "changes" a string returns a new one. `"POL-" + id` doesn't
modify `"POL-"`; it allocates a new string. For heavy concatenation in loops, use
`StringBuilder` to avoid allocating a new string each iteration.

### Nullability

Reference types can be `null` (absence of a value). Since C# 8, projects can enable
**nullable reference types** (in our `.csproj`: `<Nullable>enable</Nullable>`). Then
the compiler tracks which references are allowed to be null:

```csharp
string name = null;    // warning: assigning null to non-nullable
string? maybe = null;  // fine: the ? means "this can be null"
```

You'll see `= null!;` in our entities (e.g. `public Customer Customer { get; set; } = null!;`).
The `!` is the **null-forgiving operator**: "compiler, trust me, this won't actually
be null at runtime." We use it for EF Core navigation properties that the framework
fills in.

Value types are non-nullable by default; add `?` to opt in: `int? age = null;`
(this is `Nullable<int>` under the hood).

Useful null operators:
```csharp
string display = maybe ?? "unknown";        // ?? : use right side if left is null
int? len = maybe?.Length;                    // ?. : call only if not null, else null
maybe ??= "default";                         // ??= : assign only if currently null
```

---

## 2. Variables, `var`, and constants

```csharp
int count = 3;              // explicit type
var name = "Ada";           // compiler infers 'string' — still statically typed!
const decimal Rate = 0.02m; // compile-time constant, must be known at compile time
readonly DateTime _created; // set once, in constructor or declaration
```

`var` is **not** dynamic typing — it's inference. `var x = "hi"` is exactly `string x`.
Use it when the type is obvious from the right-hand side.

Literal suffixes matter for numbers: `0.02m` is `decimal`, `0.02` is `double`,
`0.02f` is `float`, `5L` is `long`, `5u` is `uint`.

**`decimal` vs `double`:** use `decimal` for money (base-10, exact for currency,
which is why our `PremiumAmount` and `Value` are `decimal`). Use `double` for
scientific/measurement math where tiny rounding is acceptable. Never store money in
`double` — `0.1 + 0.2 != 0.3` in binary floating point.

---

## 3. Control flow

Standard stuff, plus a couple of modern conveniences:

```csharp
if (age < 18) { ... } else if (age < 25) { ... } else { ... }

for (int i = 0; i < 10; i++) { ... }
foreach (var policy in policies) { ... }   // iterate any IEnumerable
while (condition) { ... }
do { ... } while (condition);
```

**Switch statement** and the more powerful **switch expression** (returns a value):

```csharp
// switch expression — used in our PremiumCalculator
decimal multiplier = age switch
{
    < 18 => throw new ArgumentOutOfRangeException(nameof(age)),
    < 25 => 1.75m,
    < 30 => 1.25m,
    < 65 => 1.0m,
    _    => 1.15m        // _ is the default / "anything else"
};
```

Those `< 25` are **relational patterns**; you can also match types, tuples, and
properties (**pattern matching**), which is one of C#'s most useful modern features:

```csharp
object obj = ...;
if (obj is string s && s.Length > 0) { /* s is a usable string here */ }

string Describe(object o) => o switch
{
    int n when n < 0 => "negative int",
    int n            => "non-negative int",
    string           => "a string",
    null             => "null",
    _                => "something else"
};
```

---

## 4. Classes, structs, records

A **class** is a reference-type blueprint with data (fields/properties) and behavior
(methods).

```csharp
public class Customer
{
    // Auto-property: compiler generates the backing field
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;

    // Field (usually private, prefixed with _)
    private readonly ILogger _logger;

    // Constructor: runs when you 'new' the object
    public Customer(ILogger logger) => _logger = logger;

    // Method
    public string FullName() => $"{FirstName} {LastName}";
}
```

**Properties** are the C# idiom for exposed data — they look like fields but are
really a `get`/`set` method pair, so you can add logic or validation later without
breaking callers:

```csharp
public decimal Premium
{
    get => _premium;
    set => _premium = value < 0 ? throw new ArgumentException() : value;
}

public string Status { get; private set; }   // read anywhere, set only inside the class
public string Code { get; init; }            // set only during object construction
```

**`struct`** is a value type — use for small, immutable data bundles (a point, a
money amount). Copies on assignment. Don't reach for it early; classes are the
default.

**`record`** (C# 9+) is a reference type optimized for immutable data, with
value-based equality and concise syntax:

```csharp
public record Money(decimal Amount, string Currency);

var a = new Money(100, "USD");
var b = new Money(100, "USD");
bool equal = a == b;              // true! records compare by value, not reference
var c = a with { Amount = 200 };  // non-destructive copy with one change
```

Records are great for DTOs and domain values. (We used plain classes for our DTOs to
keep things familiar, but records are idiomatic for exactly that job.)

---

## 5. Object-oriented pillars

**Encapsulation** — hide internals behind a public surface. Access modifiers:
`public` (everyone), `private` (this type only, default for class members),
`protected` (this type + subclasses), `internal` (this assembly), and combinations.

**Inheritance** — a class can extend one base class:

```csharp
public class Animal { public virtual string Speak() => "..."; }
public class Dog : Animal { public override string Speak() => "Woof"; }
```

`virtual` marks a method as overridable; `override` replaces it; `abstract` means "no
body, subclasses must implement"; `sealed` blocks further overriding/inheritance.

**Polymorphism** — treat a `Dog` as an `Animal` and get the `Dog` behavior:

```csharp
Animal a = new Dog();
a.Speak();   // "Woof" — resolved at runtime
```

**Abstraction via interfaces** — this is the big one in .NET. An **interface** is a
pure contract: method/property signatures, no implementation (mostly). Classes
promise to fulfill it.

```csharp
public interface IPremiumCalculator
{
    decimal Calculate(DateOnly dob, int vehicleYear, decimal value);
}

public class PremiumCalculator : IPremiumCalculator { /* implements it */ }
```

Why bother? **Decoupling.** Code depends on `IPremiumCalculator` (the *what*), not
`PremiumCalculator` (the *how*). You can swap implementations, and — crucially —
inject a fake one in tests. This is the backbone of dependency injection (see the
ASP.NET guide). Prefer interfaces over inheritance for flexibility; a class can
implement many interfaces but inherit only one base class.

---

## 6. Generics

Generics let you write type-safe code that works over *any* type, without casting or
duplicating. `<T>` is a type parameter filled in at the call site.

```csharp
List<int> numbers;        // a list specialized to int
Dictionary<string, Customer> byName;   // key type, value type
Task<Quote> quote;        // an async operation that yields a Quote

public T FirstOrDefault<T>(IEnumerable<T> items) { ... }   // generic method
```

You'll consume generics constantly (`List<T>`, `Dictionary<K,V>`, `Task<T>`,
`IEnumerable<T>`) long before you need to write your own. Constraints restrict what
`T` can be: `where T : class`, `where T : IComparable<T>`, `where T : new()`.

---

## 7. Collections & LINQ (learn LINQ well — it's everywhere)

Core collection types:
- `T[]` — fixed-size array
- `List<T>` — resizable list (the workhorse)
- `Dictionary<TKey, TValue>` — hash map, fast key lookup
- `HashSet<T>` — unique elements
- `IEnumerable<T>` — the base abstraction: "something you can iterate"

**LINQ** (Language Integrated Query) is a fluent, declarative API for querying any
`IEnumerable<T>`. You describe *what* you want, not *how* to loop:

```csharp
var activePolicyNumbers = policies
    .Where(p => p.Status == PolicyStatus.Active)   // filter
    .OrderByDescending(p => p.EffectiveDate)        // sort
    .Select(p => p.PolicyNumber)                    // project/transform
    .ToList();                                      // materialize to a List

decimal total = quotes.Sum(q => q.PremiumAmount);
bool any = quotes.Any(q => q.Status == QuoteStatus.Accepted);
var first = quotes.FirstOrDefault(q => q.Id == 5);  // null if none
var grouped = policies.GroupBy(p => p.Status);
```

The `p => p.Status == ...` bits are **lambda expressions** — inline anonymous
functions. `p` is the parameter, the body after `=>` is what it returns.

**Deferred execution:** LINQ queries don't run until you enumerate them (`ToList()`,
`foreach`, `Count()`, etc.). This matters enormously with EF Core, where the same
LINQ is *translated into SQL* and run in the database — `.Where(...)` becomes a SQL
`WHERE`, so filtering happens server-side, not by pulling every row into memory. (See
`QuoteService.GetQuoteAsync` — the `.FirstOrDefaultAsync(q => q.Id == id)` becomes a
parameterized SQL query.)

---

## 8. Delegates, `Func`/`Action`, and events

A **delegate** is a type-safe reference to a method — a variable that holds a function.
Most of the time you'll use the built-in ones:

- `Func<TArgs..., TResult>` — a function that returns a value: `Func<int, int, int> add = (a, b) => a + b;`
- `Action<TArgs...>` — a function that returns nothing: `Action<string> log = msg => Console.WriteLine(msg);`
- `Predicate<T>` — returns bool.

LINQ is built entirely on these. **Events** are a delegate-based publish/subscribe
mechanism (`event`, `+=`, `-=`) — you'll meet them in UI and messaging code more than
in web APIs.

---

## 9. Asynchronous programming: `async`/`await` (essential for web/IO)

I/O — database calls, HTTP requests, file reads — is slow relative to the CPU. Blocking
a thread while waiting wastes it. `async`/`await` lets a thread *go do other work*
while awaiting I/O, then resume. This is why web servers can handle thousands of
concurrent requests with a handful of threads.

```csharp
public async Task<Quote> GetQuoteAsync(int id)
{
    // await releases the thread until the DB responds, then continues here
    var quote = await _db.Quotes.FirstOrDefaultAsync(q => q.Id == id);
    return quote ?? throw new NotFoundException(...);
}
```

Rules of thumb:
- A method that awaits must be marked `async` and return `Task` (no result),
  `Task<T>` (a result), or `ValueTask<T>`. Never `async void` except for event
  handlers.
- Convention: suffix async methods with `Async`.
- **Await all the way up.** Don't call `.Result` or `.Wait()` on a Task to get its
  value synchronously — that can deadlock and defeats the point. Let `async` propagate
  from the controller down.
- `Task` is *not* a thread. `await` doesn't create parallelism by itself — it's about
  not blocking while waiting. For actual parallel CPU work, that's `Task.Run` /
  `Parallel` / `Task.WhenAll`.

```csharp
// Run independent async operations concurrently:
var (a, b) = (FetchAAsync(), FetchBAsync());
await Task.WhenAll(a, b);
```

---

## 10. Error handling

Exceptions are C#'s error channel. Throw to signal a problem, catch to handle it.

```csharp
try
{
    var policy = await _policyService.AcceptQuoteAsync(id);
}
catch (NotFoundException ex)      // most specific first
{
    // handle
}
catch (Exception ex)              // catch-all last
{
    _logger.LogError(ex, "unexpected");
    throw;                        // 'throw;' rethrows preserving the stack trace
}
finally
{
    // always runs — cleanup
}
```

Define custom exceptions by subclassing `Exception` (we made `NotFoundException` and
`ConflictException`) so different failures can be handled differently. In our API, a
single middleware catches these and maps them to HTTP status codes — controllers stay
clean. **Don't** use exceptions for ordinary control flow; they're for exceptional
conditions.

`IDisposable` + `using` handles deterministic cleanup of unmanaged resources
(connections, files):

```csharp
using var connection = new SqliteConnection(cs);   // disposed at end of scope
// or the block form:
using (var stream = File.OpenRead(path)) { ... }   // disposed at end of block
```

---

## 11. Namespaces, files, and project organization

**Namespaces** group related types and prevent name clashes:
`PolicyQuoting.Api.Services`. `using PolicyQuoting.Api.Services;` at the top of a file
brings those names into scope.

Modern conveniences you'll see in our code:
- **File-scoped namespaces:** `namespace PolicyQuoting.Api.Models;` (one line, applies
  to the whole file) instead of wrapping everything in braces.
- **Implicit usings** (`<ImplicitUsings>enable</ImplicitUsings>`): common namespaces
  like `System`, `System.Linq`, `System.Collections.Generic` are auto-imported.
- **Top-level statements:** `Program.cs` has no `class Program { static void Main }`
  boilerplate — you write executable code directly.

---

## 12. A few more essentials worth knowing

- **String interpolation:** `$"Quote {id} costs {premium:C}"` — `{premium:C}` formats
  as currency. Cleaner than concatenation.
- **Tuples:** lightweight multi-value returns: `(int count, decimal total) = Summarize();`
- **Object/collection initializers:** `new Customer { FirstName = "Ada" }` and
  `new List<int> { 1, 2, 3 }`.
- **Extension methods:** add methods to existing types without modifying them (this is
  how LINQ "adds" `.Where()` to every `IEnumerable`). `static` method with a `this`
  parameter.
- **`static`:** belongs to the type, not an instance. `static` classes (like our
  `PremiumCalculator`'s helper methods) can't be instantiated and hold no per-object
  state.
- **Enums:** named integer constants (`QuoteStatus.Quoted`). Stored as `int` by
  default; readable in code, compact in the DB.

---

## How to keep learning

1. Read C# code in this repo — every concept above appears somewhere in
   `PolicyQuoting.Api`.
2. The official docs are excellent and versioned: <https://learn.microsoft.com/dotnet/csharp/>.
3. Practice: rewrite a small feature (e.g. add a `Driver` entity), and lean on the
   compiler — its errors are a teacher.

The 20% that gives 80% of the value: **types (value vs reference + nullability),
interfaces + DI, LINQ, and async/await.** Get comfortable with those four and the rest
falls into place.
