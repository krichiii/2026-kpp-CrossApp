# CrossApp
Наскрізний проєкт з крос-платформного програмування.

**Предметна область**: Склад

**Сутності**: Product (товар), StockBatch (партія), Warehouse (склад), Movement (переміщення). 

**Призначення**: облік залишків товарів по партіях

**Сервіс**: CatalogService.cs

**Інтерфейс**: ICatalogStore.cs 

**Реалізації**:
- FileCatalogStore.cs
- InMemoryCatalogStore.cs
- EfCatalogStore.cs (EF Core / SQLite)

## Архітектура

- Core           -> нічого з наших проєктів не використовує
- Api            -> Core, Infrastructure, Contracts
- Cli            -> Core
- Contracts      -> нічого з наших проєктів не використовує
- Infrastructure -> Core
- Web            -> Api, Contracts
- Core.Tests     -> Core
- Api.Tests      -> Api, Contracts

## Конфігурація та параметри (Lab 09)

Конфігурація будується як послідовність джерел (ConfigurationBuilder):
1. `appsettings.json` — базові налаштування;
2. `appsettings.{Environment}.json` — налаштування середовища (за замовчуванням `Development`);
3. `UserSecrets` (локальні секрети розробника поза git-репозиторієм);
4. Змінні середовища з префіксом `CROSSAPP_` (перекривають значення з файлів);
5. Спеціальна змінна середовища `CROSSAPP_DATA_PATH` (перекриває `Storage:DataPath`);
6. Аргументи командного рядка (`AddCommandLine(args)`).

### Профілі середовища
- **Development** (`appsettings.Development.json`): рівень логування `Debug`, детальне виведення.
- **Production** (`appsettings.json`): рівень логування `Information`.
Перемикання профілю здійснюється через змінну оточення `CROSSAPP_ENVIRONMENT` (наприклад, `CROSSAPP_ENVIRONMENT=Production`).

### Таблиця ключів конфігурації

| Ключ конфігурації | JSON-файл | Змінна середовища | Опис | Значення за замовчуванням |
| :--- | :--- | :--- | :--- | :--- |
| `EnvironmentName` | `appsettings.json` | `CROSSAPP_EnvironmentName` / `CROSSAPP_ENVIRONMENT` | Назва середовища | `Development` |
| `Logging:MinimumLevel` | `appsettings.json` / `appsettings.Development.json` | `CROSSAPP_Logging__MinimumLevel` | Мінімальний рівень логування | `Information` (Prod) / `Debug` (Dev) |
| `Storage:DataPath` | `appsettings.json` | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` | Каталог для збереження файлу даних | `data` |
| `Storage:FileName` | `appsettings.json` | `CROSSAPP_Storage__FileName` | Назва файлу даних | `items.json` |
| `ConnectionStrings:AppDb` | `appsettings.json` | `ConnectionStrings__AppDb` | Рядок підключення до бази даних SQLite | `Data Source=data/app.db` |
| `Integration:ApiKey` | `secrets.json` (User Secrets) | `CROSSAPP_Integration__ApiKey` | Секретний ключ інтеграції (не зберігається в git) | `local-dev-key` |

### Робота з User Secrets

Ініціалізація та налаштування секрету для локальної розробки:
```bash
# Ініціалізація сховища секретів (додає UserSecretsId у Cli.csproj)
dotnet user-secrets init --project src/Cli

# Встановлення ключа
dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli

# Перегляд наявних секретів
dotnet user-secrets list --project src/Cli
```

### Приклади перевизначення параметрів

#### PowerShell (Windows):
```powershell
# Зміна каталогу даних через спеціальну змінну:
$env:CROSSAPP_DATA_PATH = "C:\Users\User\data"
dotnet run --project src/Cli -- export

# Зміна назви файлу даних через префіксну змінну (подвійне підкреслення замість ':'):
$env:CROSSAPP_Storage__FileName = "custom-items.json"
dotnet run --project src/Cli

# Зміна середовища:
$env:CROSSAPP_ENVIRONMENT = "Production"
dotnet run --project src/Cli

# Задання API-ключа через змінну середовища (наприклад, для CI):
$env:CROSSAPP_Integration__ApiKey = "prod-super-secret-key"
dotnet run --project src/Cli

# Очищення змінних:
Remove-Item Env:\CROSSAPP_DATA_PATH
Remove-Item Env:\CROSSAPP_Storage__FileName
Remove-Item Env:\CROSSAPP_ENVIRONMENT
Remove-Item Env:\CROSSAPP_Integration__ApiKey
```

#### Bash (Linux / macOS):
```bash
# Зміна каталогу даних через спеціальну змінну:
CROSSAPP_DATA_PATH=/tmp/data dotnet run --project src/Cli -- export

# Зміна назви файлу даних:
CROSSAPP_Storage__FileName=custom-items.json dotnet run --project src/Cli

# Перевизначення середовища:
CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli

# Задання API-ключа через змінну оточення:
CROSSAPP_Integration__ApiKey=ci-api-key dotnet run --project src/Cli
```

#### Аргументи командного рядка:
```
dotnet run --project src/Cli -- --Storage:DataPath=custom_data --Storage:FileName=items_cli.json
```

## Таблиця розмірів публікацій (+ Додаткові завдання 1,2 [lab02] )

| RID | Режим | Додаткові режими Publish | Розмір publish | К-сть файлів | Потрібен runtime |
| :--- | :--- | :--- | :--- | :--- | :--- |
| linux-x64 | self-contained | - | 77 MiB | 191 | ні |
| linux-x64 | fw-dependent | - | 124 KiB | 7 | так(.NET 9.0) |
| win-x64 | self-contained | - | 75 MiB | 191 | ні |
| win-x64 | fw-dependent | - | 204 KiB | 7 | так(.NET 9.0) |
| linux-x64 | self-contained | SingleFile | 68 MiB | 3 | ні |
| linux-x64 | fw-dependent | SingleFile | 112 KiB | 3 | так(.NET 9.0) |
| win-x64 | self-contained | SingleFile | 68 MiB | 3 | ні |
| win-x64 | fw-dependent | SingleFile | 200 KiB | 3 | так(.NET 9.0) |
| linux-x64 | self-contained | Trimmed | 23 MiB | 32 | ні |
| win-x64 | self-contained | Trimmed | 20 MiB | 31 | ні |

 ## Структура проекту
```
.
└── CrossApp/
    ├── src/
    │   ├── Api/
    │   │   ├── Endpoints/
    │   │   │   └── ProductEndpoints.cs
    |   |   ├── Filters/
    |   |   |   └── ValidationFilter.cs
    |   |   ├── Handlers/
    |   |   |   └── DomainExceptionHandler.cs
    │   │   ├── Properties/
    │   │   │   └── launchSettings.json
    |   |   ├── Validation/
    |   |   |   └── SaveProductRequestValidator.cs
    │   │   ├── Api.csproj
    │   │   ├── Api.http
    │   │   ├── appsettings.json
    │   │   ├── appsettings.Development.json
    │   │   └── Program.cs
    │   ├── Cli/
    │   │   ├── appsettings.json
    │   │   ├── appsettings.Development.json
    │   │   ├── Cli.csproj
    │   │   └── Program.cs
    |   ├── Contracts/
    |   |   ├── Contracts.csproj
    |   |   ├── PagedResult.cs
    |   |   ├── ProductResponse.cs
    |   |   ├── SaveProductRequest.cs
    |   |   └── ValidationProblemResponse.cs
    │   ├── Core/
    |   |   ├── Abstractions/
    |   |   |   ├── ICatalogImporter.cs
    |   |   |   ├── ICatalogStore.cs
    |   |   |   └── INotificationSink.cs
    |   |   ├── Configuration/
    |   |   |   └── AppOptions.cs 
    │   |   ├── Domain/
    │   |   │   └── Product.cs
    │   |   ├── Dto/
    |   |   |   └── ProductDto.cs
    |   |   ├── Events/
    |   |   |   ├── CatalogChangedEventArgs.cs
    |   |   |   └── CatalogChangeKind.cs
    |   |   ├── Notifications/
    |   |   |   ├── CompositeNotificationSink.cs
    |   |   |   ├── ConsoleSink.cs
    |   |   |   └── FileSink.cs
    |   |   ├── Reports/
    |   |   |   ├── EnumerableExtensions.cs
    |   |   |   ├── ReportService.cs
    |   |   |   └── StockLine.cs
    |   |   ├── Services/
    |   |   |   └── CatalogService.cs
    │   |   ├── Storage/
    |   |   |   ├── CachingCatalogStore.cs
    |   |   |   ├── FileCatalogStore.cs
    |   |   |   ├── InMemoryCatalogStore.cs
    │   |   │   └── JsonCatalogImporter.cs
    │   |   ├── Core.csproj
    │   |   └── DomainException.cs
    │   ├── Infrastructure/
    │   │   ├── Migrations/
    │   │   │   └── .gitkeep
    │   │   ├── Persistence/
    │   │   │   ├── AppDbContext.cs
    │   │   │   ├── BatchRow.cs
    │   │   │   └── ProductRow.cs
    │   │   ├── EfCatalogStore.cs
    │   │   └── Infrastructure.csproj
    │   └── Web/
    │       ├── Components/
    │       │   ├── Layout/
    |       |   |   ├── MainLayout.razor
    |       |   |   ├── MainLayout.razor.css
    |       |   |   ├── NavMenu.razor
    |       |   |   └── NavMenu.razor.css
    │       │   ├── Pages/
    |       |   |   ├── Counter.razor
    |       |   |   ├── Error.razor
    |       |   |   ├── Home.razor
    │       │   |   ├── ProductEdit.razor
    │       │   |   ├── Products.razor
    |       |   |   └── Weather.razor
    |       |   ├── _Imports.razor
    |       |   ├── App.razor
    |       |   └── Routes.razor
    │       ├── Contracts/
    │       │   ├── ApiResult.cs
    │       │   └── ProductModel.cs
    |       ├── Properties/
    |       |   └── launchSettings.json
    │       ├── Services/
    │       │   └── ProductsApiClient.cs
    |       ├── wwwroot/
    |       |   └── ...
    |       ├── appsettings.Development.json
    │       ├── appsettings.json
    │       ├── Program.cs
    │       └── Web.csproj
    ├── tests/
    |   ├── Api.Tests/
    |   |   ├── Api.Tests.csproj
    |   |   ├── ApiVersioningTests.cs
    |   |   ├── ErrorContractTests.cs
    |   |   └── ProductApiTests.cs
    |   └── Core.Tests/
    |       ├── ArchitectureTests.cs
    |       ├── CatalogServiceTests.cs
    |       ├── Core.Tests.csproj
    |       ├── DataTests.cs
    |       ├── ImportTests.cs
    |       └── ReportServiceTests.cs
    ├── .editorconfig
    ├── .gitattributes
    ├── .gitignore
    ├── CrossApp.sln
    ├── Directory.Build.props
    └── README.md
```

 ## Запуск
 ```bash
 dotnet build
 dotnet run --project src/Cli -- export
 ```
 ### або
 ```bash
 dotnet publish src/Cli -c Release -r <platform> --self-contained true

 # Для Windows:
 .\src\Cli\bin\Release\net10.0\win-x64\publish\Cli.exe

 # Для Linux/MacOs:
 ./src/Cli/bin/Release/net10.0/linux-x64/publish/Cli
 ```
 ## Тестування
 ```bash
 dotnet test

 # Перевірка скасувань:
 - var dataPath = Path.Combine(Directory.GetCurrentDirectory(), "data", "non-existant.json");
 - var dataPath = Path.Combine(Directory.GetCurrentDirectory(), "data", "catalog-error.json");
 - using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(5));
 ```
 ## Запуск API

 ```bash
 # Запуск через профіль http (порт 5115):
 dotnet run --project src/Api --launch-profile http

 # Або з явним прапорцем --urls:
 dotnet run --project src/Api --urls "http://localhost:5080"
 ```

 ## Запуск Web разом із API (два процеси)

 Для роботи веб-інтерфейсу Blazor (`src/Web`) потрібно запустити обидва проєкти у двох окремих терміналах:

 ```bash
 # Термінал 1 — API (порт 5080):
 dotnet run --project src/Api --urls "http://localhost:5080"

 # Термінал 2 — Web (порт 5090):
 dotnet run --project src/Web --urls "http://localhost:5090"
 ```

 Після запуску відкрийте у браузері: `http://localhost:5090/products`

 ### Порти та ключі конфігурації Web / API

 | Сервіс | Порт | Ключ конфігурації | Файл | Значення за замовчуванням |
 | :--- | :--- | :--- | :--- | :--- |
 | `Api` | `5080` (`launchSettings`: `5115` / `7124`) | `Cors:WebOrigin` | `src/Api/appsettings.json` | `http://localhost:5090` |
 | `Web` | `5090` (`launchSettings`: `5165` / `7049`) | `Api:BaseUrl` | `src/Web/appsettings.json` | `http://localhost:5080` |

 - **`Api:BaseUrl`** (`src/Web/appsettings.json`) — базова адреса REST API для типізованого клієнта `ProductsApiClient`, зареєстрованого через `AddHttpClient<ProductsApiClient>()` у `src/Web/Program.cs`. Жодної адреси API в `.razor`-файлах немає.
 - **`Cors:WebOrigin`** (`src/Api/appsettings.json`) — дозволений origin для CORS-політики у `src/Api/Program.cs` (`AddCors` + `UseCors` перед маршрутами). Політика потрібна для браузерних клієнтів (зокрема Blazor WASM), де запити йдуть із браузера і підпадають під Same-Origin Policy; для режиму `InteractiveServer` виклики виконуються server-to-server через серверний `HttpClient`, тому CORS на них не впливає.

 ## Рядок підключення (`ConnectionStrings:AppDb`)

 Конфігурація підключення зберігається за ключем `ConnectionStrings:AppDb` у файлі [appsettings.json]:
 ```json
 {
   "ConnectionStrings": {
     "AppDb": "Data Source=data/app.db"
   }
 }
 ```

 ## Команди міграцій (`dotnet-ef`)
    
    dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api // Створення нової міграції

    dotnet ef database update --project src/Infrastructure --startup-project src/Api // Застосування міграцій до бази даних

    dotnet ef migrations list --project src/Infrastructure --startup-project src/Api // Перегляд списку міграцій

    dotnet ef migrations remove --project src/Infrastructure --startup-project src/Api // Видалення останньої міграції (тільки якщо вона ще не була застосована до бази даних) 

 ## Як скинути базу даних (Reset / Drop DB)

 ```bash
 dotnet ef database drop --project src/Infrastructure --startup-project src/Api --force 
 ```
 або

- **PowerShell (Windows)**:
   ```powershell
   Remove-Item src/Api/data/app.db*
   ```
 - **Bash (Linux / macOS)**:
   ```bash
   rm -f src/Api/data/app.db*
   ```

 ## Середовище
 .NET SDK 9.0, EndeavourOS Titan Nova x64 (Unix 7.2.3.1)

 ## Перелік реалізованих тестувань інваріантів
 - видача більша за залишок (InvalidOperationException)
 - порожній SKU (ArgumentException)
 - від'ємний залишок (ArgumentOutOfRangeException)
 - порожня назва (ArgumentException)
 - неприпустимий перехід стану замовлення OrderStatus (InvalidOperationException) (дод завдання №3)
 - перевищення кількості товару в замовленні (InvalidOperationException) (дод завдання №2)
 - недопустима кількість товару в замовленні (ArgumentOutOfRangeException) (дод завдання №2)
 - спроба додати товар до підтвержденого замовлення (InvalidOperationException) (дод завдання №3)
## Контракт API: JSON та помилки (Lab 13)

- **Імена JSON** — camelCase, задано явно: `ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase)`.
- **Усі помилки** — `application/problem+json` (RFC 9457) через `AddProblemDetails()` + `UseExceptionHandler()` + `UseStatusCodePages()`:

| Ситуація | Статус | Тіло |
|---|---|---|
| Невалідний запит (FluentValidation / інваріант `Product.Create`) | 400 | `ValidationProblem` з `errors: { поле: [повідомлення] }` |
| Немає сутності | 404 | `title: "Item not found"`, `detail: "Id {id}"` |
| `DomainException` (напр. дубль SKU) | 409 | `title: "Conflict"`, `detail`: текст правила |
| Непередбачений виняток | 500 | загальний `title`, **без stack trace** поза Development |

- Доменні винятки обробляє один `DomainExceptionHandler` (`IExceptionHandler`), тож вони не стають 500.
- Web (`ProductsApiClient`) бере повідомлення лише з полів ProblemDetails (`detail` / `title` / `errors`), а не з тексту винятку.
- Перевірка: `tests/Api.Tests/ErrorContractTests.cs`.

## Версіонування API (Lab 13)

Версія контракту — частина шляху: усі маршрути товарів живуть під `/api/v1/...`.

| Метод | Маршрут |
|---|---|
| `GET` | `/api/v1/products?page=&pageSize=&search=&sortBy=&sortDir=` |
| `GET` | `/api/v1/products/{id}` |
| `POST` | `/api/v1/products` |
| `PUT` | `/api/v1/products/{id}` |
| `DELETE` | `/api/v1/products/{id}` |

- Префікс задається групою в `src/Api/Program.cs` (`app.MapGroup("/api/v1").MapProducts()`), а `ProductEndpoints` не знає про версію. `Location` у відповіді `201` будується від фактичного шляху запиту, тож лишається в тій самій версії.
- Маршруту без версії (`/api/products`) немає — він повертає `404`. Клієнт завжди явно обирає версію.
- Службові маршрути (`/health`, `/openapi/v1.json`, `/scalar/v1`) не версіонуються.
- Перевірка: `tests/Api.Tests/ApiVersioningTests.cs`.

### Що буде з v1 після змін контракту

**Зміни, що не ламають контракт, лишаються у v1** без нової версії:
- нове необов'язкове поле у відповіді (клієнти ігнорують невідомі поля);
- новий необов'язковий query-параметр зі значенням за замовчуванням, що зберігає стару поведінку;
- новий ендпоінт.

**Зміни, що ламають контракт, ідуть лише у v2.** Це перейменування або видалення поля, зміна його типу, нове обов'язкове поле в запиті, зміна статус-кодів чи формату помилок, зміна семантики параметрів. Для них:

1. Додається нова група `/api/v2` з власними DTO (наприклад, `ProductResponseV2` у `Contracts`). Доменна логіка й сховище спільні, відрізняється лише мапінг на контракт.
2. **v1 продовжує працювати без змін** — його контракт заморожено: лише виправлення помилок і безпеки, жодних нових полів чи змін поведінки. Тести `Api.Tests` для v1 лишаються й гарантують, що старі клієнти не зламаються.
3. v1 позначається застарілою: відповіді отримують заголовки `Deprecation` (RFC 9745) і `Sunset` (RFC 8594) з датою відключення, а також `Link` на опис міграції; в OpenAPI ендпоінти v1 позначаються `deprecated`.
4. Власний клієнт (`src/Web`, `ProductsApiClient`) переходить на v2 першим.
5. Після дати `Sunset` (не раніше ніж через 6 місяців після виходу v2) маршрути v1 видаляються, і запит до них отримує `410 Gone` у форматі ProblemDetails з посиланням на v2.
