# Calculator

A passcode-protected scientific calculator written in C# on ASP.NET Core (.NET 10): a Blazor WebAssembly screen, a Web API for calculations and history, Razor Pages for unlocking, and SQLite for storage.

## Hosting
The application is hosted on Microsoft Azure App Service.

Live link: https://calculator-msindh-a2b4arb6dchnd8ge.westus3-01.azurewebsites.net

Passcode: **122026**

## Features
- Passcode protection, with a one-minute lock after three wrong attempts
- Basic and Scientific modes, following BODMAS
- History of the last 20 calculations
- Caching of repeated calculations

## Running the application

### 1. Install the .NET 10 SDK

| System | How |
|---|---|
| macOS | Download the SDK installer from https://dotnet.microsoft.com/download/dotnet/10.0 (Arm64 for Apple silicon, x64 for Intel) and run it. The setup script below also installs it if it is missing. |
| Windows | Run `winget install Microsoft.DotNet.SDK.10` in PowerShell, or use the x64 SDK installer from the same page. |

Open a new terminal window and check the version, which should start with `10.`:

```sh
dotnet --version
```

### 2. Start the app

#### macOS
From the project folder (the one containing `Calculator.slnx`):

```sh
bash setup-and-run.command
```

The script runs the tests and starts https://localhost:7043.

#### Windows
From the project folder, trust the local HTTPS certificate, run the tests and start the app:

```powershell
dotnet dev-certs https --trust
dotnet test Calculator.slnx
dotnet run --project src/Calculator.Web
```

Then open https://localhost:7043.

The database is created on first start. No other setup is needed.

### Passcode
The passcode is **122026**. It is ready as soon as the server starts; the app is configured with its salted hash (`Calculator:PasscodeHash` in `src/Calculator.Web/appsettings.json`).

## Architecture diagram
```mermaid
flowchart TB
    subgraph Browser
        Screens["Unlock page (Razor)"]
        subgraph Client["Calculator.Client (Blazor WebAssembly)"]
            Screen["CalculatorScreen"]
            Pad["ExpressionPad<br/>typing rules"]
            ApiClient["CalculatorApi"]
        end
    end
    subgraph Web["Calculator.Web (ASP.NET Core)"]
        Pages["Razor Pages"]
        Api["CalculationsController<br/>/api/calculations"]
        Identity["ASP.NET Core Identity<br/>cookie, hashing, lockout"]
        Cache["CachingExpressionEvaluator"]
        Repo["HistoryRepository (EF Core)"]
    end
    subgraph Core["Calculator.Core (no web or database code)"]
        Service["CalculatorService"]
        Evaluator["ExpressionEvaluator"]
        Factory["OperationFactory"]
        Operations["Operation strategies"]
    end
    DB[(SQLite)]

    Screen --> Pad
    Screen --> ApiClient
    Screens -->|HTTPS form posts| Pages
    ApiClient -->|HTTPS JSON| Api
    Pages --> Identity
    Api -->|authorised by| Identity
    Api --> Service
    Api --> Repo
    Service --> Cache
    Cache --> Evaluator
    Evaluator --> Factory
    Factory --> Operations
    Service --> Repo
    Identity --> DB
    Repo --> DB
```

## Sequence diagrams

### Unlocking
```mermaid
sequenceDiagram
    actor U as User
    participant L as Login page
    participant I as Identity
    participant D as SQLite
    U->>L: POST passcode and antiforgery token
    L->>I: PasswordSignInAsync
    I->>D: Read account
    D-->>I: Passcode hash and failed count
    alt Correct and not locked
        I->>D: Reset failed count
        I-->>L: Succeeded
        L-->>U: Authentication cookie, redirect to calculator
    else Wrong, attempts left
        I->>D: Add one failed attempt
        L-->>U: Wrong passcode, attempts left
    else Third wrong attempt or already locked
        I-->>L: Locked out
        L-->>U: Redirect, form disabled for 1 minute
    end
```

### Calculating
```mermaid
sequenceDiagram
    actor U as User
    participant B as CalculatorScreen (Blazor)
    participant H as CalculatorApi
    participant A as CalculationsController
    participant S as CalculatorService
    participant C as Caching evaluator
    participant E as ExpressionEvaluator
    participant R as HistoryRepository
    participant D as SQLite
    U->>B: Press =
    B->>H: CalculateAsync
    opt No antiforgery token yet
        H->>A: GET token
        A-->>H: Token
    end
    H->>A: POST expression, angle unit, token
    A->>S: CalculateAsync
    S->>C: Evaluate
    alt Seen before
        C-->>S: Cached result
    else New
        C->>E: Evaluate
        E-->>C: Result
        C-->>S: Result (now cached)
    end
    alt Valid calculation
        S->>R: AddAsync
        R->>D: Insert history row
        A-->>H: 200 result
        H-->>B: Result
        B-->>U: Show result
    else Invalid, such as division by zero
        E-->>A: Exception
        A-->>H: 400 with a message
        H-->>B: ApiException
        B-->>U: Show message, nothing saved
    end
```

## Class diagram
```mermaid
classDiagram
    class IOperation {
        <<interface>>
        +Symbol
        +Precedence
        +IsRightAssociative
        +Execute(left, right)
    }
    class IUnaryOperation {
        <<interface>>
        +Symbol
        +IsPostfix
        +Execute(value, unit)
    }
    IOperation <|.. Addition
    IOperation <|.. Subtraction
    IOperation <|.. Multiplication
    IOperation <|.. Division
    IOperation <|.. Power
    IUnaryOperation <|.. DoubleFunction
    IUnaryOperation <|.. SquareRoot
    IUnaryOperation <|.. Factorial
    IUnaryOperation <|.. Percent
    DoubleFunction <|-- Sine
    DoubleFunction <|-- Cosine
    DoubleFunction <|-- Tangent
    DoubleFunction <|-- ArcSine
    DoubleFunction <|-- ArcCosine
    DoubleFunction <|-- ArcTangent
    DoubleFunction <|-- NaturalLog
    DoubleFunction <|-- CommonLog

    class IOperationFactory {
        <<interface>>
        +All
        +Resolve(symbol)
        +Find(symbol)
        +FindUnary(symbol)
    }
    IOperationFactory <|.. OperationFactory
    OperationFactory o-- IOperation
    OperationFactory o-- IUnaryOperation

    class IExpressionEvaluator {
        <<interface>>
        +Evaluate(text, unit)
    }
    IExpressionEvaluator <|.. ExpressionEvaluator
    IExpressionEvaluator <|.. CachingExpressionEvaluator
    CachingExpressionEvaluator o-- IExpressionEvaluator : decorates
    ExpressionEvaluator --> IOperationFactory

    class IHistoryRepository {
        <<interface>>
        +AddAsync(calculation)
        +ListAsync(userId)
        +ClearAsync(userId)
    }
    IHistoryRepository <|.. HistoryRepository
    CalculatorService --> IExpressionEvaluator
    CalculatorService --> IHistoryRepository
    CalculationsController --> CalculatorService
    CalculationsController --> IHistoryRepository
    CalculatorScreen --> ExpressionPad
    CalculatorScreen --> CalculatorApi
    CalculatorApi ..> CalculationsController : HTTPS
```

## Data model
```mermaid
erDiagram
    AspNetUsers ||--o{ History : "has"
    AspNetUsers {
        string Id PK
        string UserName
        string PasswordHash
        int AccessFailedCount
        datetime LockoutEnd
    }
    History {
        long Id PK
        string UserId
        string Expression
        decimal Result
        datetime CreatedUtc
    }
```
Only the columns used here are shown. Identity's other tables are created but unused.

## API
All routes need the sign-in cookie. `POST` and `DELETE` also need the `RequestVerificationToken` header, using the value from `GET /api/calculations/token`.

| Request | Result |
|---|---|
| `GET /api/calculations/token` | `{"token"}`, the antiforgery token |
| `GET /api/calculations` | The last 20 calculations, newest first |
| `POST /api/calculations` with `{"expression":"2+3*4","angleUnit":"Degrees"}` | `{"expression","result","createdUtc","fromCache"}`, or 400 with the reason in `detail` |
| `DELETE /api/calculations` | Clears history (204) |

## Design

| SOLID principle | Where |
|---|---|
| Single responsibility | Parsing, arithmetic, caching, storage and HTTP are separate classes |
| Open/closed | A new operation, named by a word or a single symbol, is one class and one registration on the server, plus a key on the screen; the parser does not change |
| Liskov substitution | Every operation and both evaluators are interchangeable behind their interfaces |
| Interface segregation | Small interfaces for binary operations, unary operations, factory, evaluator and history |
| Dependency inversion | `CalculatorService` depends on interfaces and `TimeProvider`, not on EF Core |

| Pattern | Where |
|---|---|
| Strategy | `IOperation`, `IUnaryOperation` |
| Factory | `OperationFactory` |
| Decorator | `CachingExpressionEvaluator` |
| Repository | `IHistoryRepository` |
| Dependency injection | `CalculatorServices`, `Program.cs` |

## Project layout
| Path | Contents |
|---|---|
| `src/Calculator.Core` | Operations, factory, parser, calculator service, API messages |
| `src/Calculator.Client` | Blazor WebAssembly calculator screen |
| `src/Calculator.Web` | Razor Pages, API, persistence (`Data/`), caching and security headers (`Infrastructure/`) |
| `tests/Calculator.Tests` | Unit tests for Core |
| `tests/Calculator.Client.Tests` | Tests of the Blazor screen, with bUnit |
| `tests/Calculator.IntegrationTests` | Tests of the running web application |
| `tests/coverage-report.pdf` | Coverage report |

## Tests and coverage
NUnit 4, bUnit and Coverlet: 221 tests (114 Core, 69 Blazor client, 38 integration).

| Measure | Coverage |
|---|---|
| Lines | 100% (758/758) |
| Branches | 100% (327/327) |

Measured on macOS on 3 December 2026. It covers the C# code, including the server's `Program.cs`. Razor and Blazor markup, generated code and the client's four-line `Program.cs` (which only runs inside a browser) are excluded. CSS has no automated tests.

```sh
dotnet test Calculator.slnx --settings coverage.runsettings --collect:"XPlat Code Coverage" --results-directory TestResults
dotnet tool install --global dotnet-reportgenerator-globaltool
export PATH="$PATH:$HOME/.dotnet/tools"
reportgenerator '-reports:TestResults/**/coverage.cobertura.xml' '-targetdir:coverage' '-reporttypes:Html'
open coverage/index.html
```

A PDF copy of the latest report is in [tests/coverage-report.pdf](tests/coverage-report.pdf).

## Security
- The passcode is hashed with PBKDF2 (HMAC-SHA512, 100,000 iterations, random salt) by ASP.NET Core Identity.
- Cookies are HttpOnly, Secure and expire after an hour idle.
- Antiforgery tokens protect every change, return URLs must be local, and responses carry a Content Security Policy (it allows WebAssembly, and scripts from this site only).
