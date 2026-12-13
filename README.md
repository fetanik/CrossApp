# CrossApp

Наскрізний проєкт з крос-платформного програмування.

Предметна область: **Бібліотека**.

Сутності: `Book`, `BookCopy`, `Reader`, `Loan`.

Призначення: облік видач примірників книг читачам і їх повернень.

## Архітектура

`Core` не залежить від інших проєктів, EF Core і ASP.NET.

- **Core** — домен, бізнес-правила, `DomainException` та інтерфейси сховищ (`ILibraryStore`).
- **Infrastructure** — EF Core, SQLite, `AppDbContext`, міграції та `EfLibraryStore`. Залежить від Core.
- **Api** — Minimal API: DTO, мапінг, валідація, помилки та реєстрація в DI. Залежить від Core і Infrastructure.
- **Cli** — консольний клієнт. Залежить від Core і не використовує Infrastructure.
- **Web** — Blazor-клієнт. Викликає Api через HTTP (`BooksApiClient`), без посилання на Infrastructure і без доступу до SQLite.
- **Core.Tests** — тести домену і сервісів, залежать лише від Core. **Api.Tests** залежить від Api, **Cli.Tests** — від Cli.

```text
Web --HTTP--> Api --> Infrastructure --> Core
Cli ---------------------> Core
Core.Tests -------------> Core
Cli.Tests --------------> Cli
Api.Tests --------------> Api
```

## Основні команди

Збірка:

```powershell
dotnet build
```

Запуск:

```powershell
dotnet run --project src/Cli
```

Self-contained publish:

```powershell
dotnet publish src/Cli -c Release -f net10.0 -r win-x64 --self-contained true
```

Framework-dependent publish:

```powershell
dotnet publish src/Cli -c Release -f net10.0 -r win-x64 --self-contained false
```

## Порівняння публікацій

| RID | Режим | Розмір | Потрібен runtime |
|---|---|---:|---|
| win-x64 | self-contained | 76,68 МБ | Ні |
| win-x64 | framework-dependent | 0,19 МБ | Так (.NET 10) |

Self-contained містить .NET Runtime, тому займає більше місця. Framework-dependent потребує встановленого .NET Runtime.

## Лабораторна робота 4 — доменна модель

Реалізовано доменні сутності `BookCopy`, `Loan`, `Reader` та бізнес-правила.

Основні інваріанти:

- обов'язкові `Id`, `ISBN`, назва книги та `ReaderId`;
- рік видання має бути більшим за 0;
- не можна повторно видати вже виданий примірник;
- не можна повернути невиданий примірник;
- дата повернення не може бути раніше дати видачі;
- один читач може мати не більше 5 відкритих видач;
- дозволені переходи станів `Open → Closed` та `Open → Cancelled`.

Основні операції:

- `BookCopy.Create()`, `Issue()`, `Return()`;
- `Loan.Open()`, `Close()`, `Cancel()`;
- мапінг між сутністю та DTO.

Для помилок використовуються `ArgumentException`, `ArgumentOutOfRangeException` та `InvalidOperationException`.

Починаючи з лабораторної №8, порушення бізнес-правил (повторна видача, повернення невиданого примірника, заборонений перехід стану видачі, ліміт відкритих видач, дубль ідентифікатора) повідомляються через `DomainException`. Некоректні аргументи й надалі дають `ArgumentException`. Пошкоджений JSON сховища та синтаксична помилка JSON залишаються технічними винятками.

## Лабораторна робота 5 — сервісний шар і сховища

Реалізовано:

- `ILibraryStore` — контракт сховища;
- `InMemoryLibraryStore` — сховище в пам'яті;
- `FileLibraryStore` — JSON-сховище;
- `LendingService` — сервіс прикладних операцій;
- ручне Dependency Injection через конструктор.

Схема залежностей:

```text
Cli → LendingService → ILibraryStore
                      ↓
       InMemoryLibraryStore | FileLibraryStore
```

Основні операції:

- додавання книги;
- видача;
- повернення;
- список книг;
- пошук за ID.

### Запуск у пам'яті

```powershell
dotnet run --project src/Cli
```

Після завершення програми дані не зберігаються.

### Запуск із файловим сховищем

```powershell
dotnet run --project src/Cli -- --file
```

Дані зберігаються у JSON і відновлюються при наступному запуску.

## Додаткові завдання Lab05

### 1. CachingLibraryStore

Реалізовано декоратор `CachingLibraryStore`, який приймає інший `ILibraryStore` і додає кешування.

```powershell
dotnet run --project src/Cli -- --cache
```

або:

```powershell
dotnet run --project src/Cli -- --file --cache
```

### 2. Пошук через Func<BookCopy, bool>

До сховища додано:

```csharp
IReadOnlyList<BookCopy> FindCopies(
    Func<BookCopy, bool> predicate);
```

Приклад:

```csharp
copy => copy.Year < 1900
```

### 3. StoreFactory

Логіку створення сховищ винесено з `Program.cs` у:

```csharp
StoreFactory.Create(args)
```

Фабрика аналізує аргументи `--file` і `--cache` та створює потрібну конфігурацію.

## Варіанти запуску

```powershell
dotnet run --project src/Cli
dotnet run --project src/Cli -- --cache
dotnet run --project src/Cli -- --file
dotnet run --project src/Cli -- --file --cache
```

DI-контейнер `Microsoft.Extensions.DependencyInjection` не використовується.


## Лабораторна робота №6

Тема: Доменні події, делегати Action/Func, лямбди.

Реалізовано:
- Доменні події BookAdded, CopyIssued, CopyReturned.
- EventHandler<LibraryChangedEventArgs>.
- Два підписники: логер та лічильник подій.
- Лямбда-вираз із замиканням.
- Підписку та відписку через += і -=.
- Запис повідомлень у logs/app.log.
- Оброблення винятків без генерації подій.
- Пошук через Func<BookCopy, bool>.

### Додаткові завдання

1. Реалізовано INotificationSink з ConsoleSink і FileSink.
   Використано Dependency Injection через конструктор.

2. Реалізовано Action<string> для повідомлень
   про пропущені рядки під час CSV-імпорту.

3. Розглянуто особливості та небезпеки async void
   в асинхронних обробниках подій.

### Демонстрація

Основна частина:

dotnet run --project src/Cli --framework net10.0

INotificationSink:

dotnet run --project src/Cli --framework net10.0 -- --sink-demo

Action<string>:

dotnet run --project src/Cli --framework net10.0 -- --import-demo

## Лабораторна робота №7

Тема: звіти через LINQ to Objects — фільтри, проєкції, групування, топ-N і агрегати.

Обчислення зібрані в `ReportService`. Методи приймають `IEnumerable<T>` і повертають невеликі record-DTO, а не доменні сутності. Консоль лише викликає сервіс і друкує таблицю.

У моделі немає `DueDate`. Для прострочених видач прийнято правило звіту: книгу треба повернути протягом 14 днів від `IssuedOn`. Зберігання `Loan` через це не змінювалось. У топ читачів входять відкриті й уже повернені видачі. Скасовані видачі не рахуються. Однаковий рахунок упорядковується за `ReaderId`.

### Звіти

1. `TopReaders` — топ-5 читачів за кількістю видач: `Where`, `GroupBy`, `Select`, а далі метод `TopBy` (`OrderByDescending`, `ThenBy`, `Take`).
2. `OverdueLoans` — ще не повернені видачі, у яких дата перевірки пізніша за `IssuedOn` плюс 14 днів: `Where`, `OrderBy`, `Select`. Дата перевірки передається в метод.
3. `ByYear` — кількість примірників у кожному році видання: `GroupBy`, `Select`, `Count`, `OrderBy`.
4. `CopyTotals` — усього примірників, кількість різних ISBN, середня кількість примірників на видання (`double`) і максимум примірників одного ISBN. Порожня колекція дає нулі.

### Команди

```powershell
dotnet run --project src/Cli -- report-top
dotnet run --project src/Cli -- report-overdue
dotnet run --project src/Cli -- report-groups
dotnet run --project src/Cli -- report-sum
dotnet run --project src/Cli -- report-deferred
```

Прапорці `--file` і `--cache` працюють як раніше. Назвою звіту вважається лише одна з команд вище, тож шлях до файлу не потрапляє у звіт.

### Відкладене виконання

Запит `Where` не проходить список у момент створення: він лише запам'ятовує умову і джерело. `Count()` виконує запит зараз, тому після додавання у той самий список елемента, який підходить під умову, другий `Count()` бачить уже більшу кількість. `ToList()` одразу копіює знайдені елементи в окремий список. Подальше очищення початкового списку змінює результат нового виконання запиту, але не змінює вже зроблену копію.

## Додаткові завдання лабораторної №7

### 1. GroupJoin двох колекцій

`CopyLoans` з'єднує примірники з видачами: `BookCopy.Id` дорівнює `Loan.BookCopyId`. Скасовані видачі не рахуються. Примірник без жодної видачі теж є в таблиці, але з нулями.

Оператори: `GroupJoin`, `Where`, `Count`, `OrderBy`.

```powershell
dotnet run --project src/Cli --framework net10.0 -- report-join
```

Очікується таблиця з ідентифікатором примірника, ISBN, загальною кількістю видач і кількістю відкритих видач.

### 2. Метод розширення TopBy

`TopBy<T>` приймає колекцію, показник типу `int`, кількість `n` і другий ключ сортування. Елементи йдуть за спаданням показника, а за рівного значення — за другим ключем. Порожня колекція або `n <= 0` дають порожній список.

Метод використано у `TopReaders` і в новому `TopBorrowedCopies`. Порядок `report-top` лишився тим самим: спочатку більша кількість видач, потім `ReaderId`.

Оператори всередині `TopBy`: `OrderByDescending`, `ThenBy`, `Take`.

```powershell
dotnet run --project src/Cli --framework net10.0 -- report-top
dotnet run --project src/Cli --framework net10.0 -- report-top-copies
```

`report-top-copies` показує п'ять примірників із найбільшою кількістю фактичних видач. Однаковий рахунок розходиться за ідентифікатором примірника.

### 3. Query syntax

`ByYear` залишився у method syntax. `ByYearQuerySyntax` робить те саме через `from`, `group by`, `into`, `orderby` і `select`. Порівняння йде за значеннями `YearGroupSummary`, а не за посиланням на список.

```powershell
dotnet run --project src/Cli --framework net10.0 -- report-query
```

Команда друкує групи за роком і повідомляє, чи збігаються обидві реалізації.

Method syntax — це ланцюжок викликів методів: `GroupBy`, `Select`, `OrderBy`. Query syntax — запис, схожий на SQL: джерело, групування і проєкція читаються зверху вниз. Для групування за роком query syntax наочніше показує, що саме є групою і що з неї вибирається. Method syntax зручніший, коли потрібні `StringComparer`, `Take` або власний метод на кшталт `TopBy`, бо ці параметри прямо стоять у виклику.

### 4. Stopwatch на 100 000 записах

`LinqBenchmark` створює 100 000 детермінованих записів `ReadingSample` у пам'яті і не записує їх у сховище бібліотеки. Після одного прогріву кожного варіанта п'ять разів вимірюється лише виконання запиту.

Варіант A спочатку матеріалізує `Where(...).ToList()`, а вже потім сортує і проєктує. Варіант B виконує `Where`, `OrderByDescending`, `Select` і один `ToList()` без проміжного списку. Умова, сортування і проєкція однакові. Час генерації даних у вимір не входить.

```powershell
dotnet run --project src/Cli --framework net10.0 -- report-benchmark
```

Команда показує кількість вхідних записів, кількість результатів, час кожного із п'яти запусків, медіану обох варіантів і чи збіглися результати. Який варіант швидший, видно з цих вимірів; між запусками числа можуть трохи відрізнятися.

Під час перевірки на цій машині обидва варіанти повернули однакові 40 000 рядків зі 100 000. П'ять часів варіанта A: 7, 9, 15, 13 і 15 мс, медіана 13 мс. Варіант B: 16, 15, 16, 13 і 13 мс, медіана 15 мс. За медіаною цього запуску швидший варіант A, хоча окремі виміри перетинаються, тому різниця невелика.

## Лабораторна робота №8

Тема: `async`/`await`, скасування, `DomainException` і unit-тести Core.

Реалізовано:

- xUnit-проєкт `tests/Core.Tests`. Він посилається лише на `Core`.
- `DomainException` для порушення бізнес-правил. Після такої помилки сховище не змінюється і подія `Changed` не піднімається.
- Строгий асинхронний імпорт каталогу `JsonCatalogImporter.LoadAsync`: `FileStream` з `useAsync: true`, `JsonDocument.ParseAsync`, перевірка `CancellationToken` у циклі. Старий `BookJsonImporter` як і раніше пропускає некоректні рядки й лишається для попередніх сценаріїв.
- `LendingService.ImportAsync`: імпортер передається параметром, уже наявні `Id` пропускаються, для кожного нового примірника піднімається `Changed`. Повторний імпорт не створює дублікатів.
- CLI: `Ctrl+C`, `--timeout-ms` через зв'язані токени, окремі повідомлення для скасування, доменної помилки, відсутнього файлу і технічної помилки JSON.
- Усі попередні команди лабораторних №6 і №7 збережені.

### Запуск

Збірка і тести з кореня `CrossApp`:

```powershell
dotnet build
dotnet test
dotnet test --collect:"XPlat Code Coverage"
```

Звичайний сценарій лабораторних №5–7, як і раніше:

```powershell
dotnet run --project src/Cli --framework net10.0
dotnet run --project src/Cli --framework net10.0 -- report-top
```

### Асинхронний імпорт

Команду потрібно запускати з кореня репозиторія, щоб відносний шлях `data\...` знайшовся.

```powershell
dotnet run --project src/Cli --framework net10.0 -- --import data/demo-import.json
```

Очікується прогрес від 0% до 100%, рядки `Changed: BookAdded` для `IMP-01`…`IMP-04`, потім:

```text
Імпортовано записів: 4
```

Одразу після цього команда повторює імпорт того самого файлу. Другий результат:

```text
Імпортовано записів: 0
```

Прапорці `--file` і `--cache` можна додати як раніше. Тоді нові примірники потрапляють у вибране сховище.

### Скасування

Таймаут і `Ctrl+C` з'єднані через `CancellationTokenSource.CreateLinkedTokenSource`. Щоб скасування встигло спрацювати до кінця читання короткого файлу, перед імпортом є керована пауза `--delay-ms`. Це не заміна файлового вводу-виводу: сам каталог далі читається асинхронно.

Таймаут:

```powershell
dotnet run --project src/Cli --framework net10.0 -- --import data/demo-import.json --timeout-ms 200 --delay-ms 5000
```

Очікується:

```text
Імпорт скасовано.
Причина: таймаут.
```

`Ctrl+C` під час очікування:

```powershell
dotnet run --project src/Cli --framework net10.0 -- --import data/demo-import.json --delay-ms 30000
```

Після `Ctrl+C`:

```text
Імпорт скасовано.
Причина: Ctrl+C.
```

Процес не показує необроблений стектрейс.

### Некоректні доменні дані

`data/demo-invalid.json` є синтаксично правильним JSON. Другий запис має порожній ISBN.

```powershell
dotnet run --project src/Cli --framework net10.0 -- --import data/demo-invalid.json
```

Очікується:

```text
Дані відхилено: Запис 2: ...
```

Жоден запис із цього файлу не додається: `LoadAsync` перевіряє весь каталог до запису в сховище. Відсутній файл:

```powershell
dotnet run --project src/Cli --framework net10.0 -- --import data/no-such-file.json
```

```text
Файл не знайдено: ...
```

### Подія Changed

Під час `--import` кожне успішне додавання друкує `Changed: BookAdded`. Повторний імпорт і відхилений каталог нових подій не створюють. Сценарій видачі й повернення лабораторної №6 лишився на запуску без аргументів імпорту: повторна видача дає `DomainException`, а лічильник подій не зростає.

### Додаткові завдання

1. Потоковий імпорт: `JsonCatalogImporter.ReadAsync` повертає `IAsyncEnumerable<BookCopy>`, читає масив через `DeserializeAsyncEnumerable` і перевіряє токен з `[EnumeratorCancellation]`. Загальна кількість записів під час читання невідома, тому CLI показує лічильник `Оброблено записів: N`, а не вигаданий відсоток. Відсоток 0–100 лишається в `ImportAsync`, де список уже прочитаний.

```powershell
dotnet run --project src/Cli --framework net10.0 -- --import-stream data/demo-import.json
```

2. Зв'язані токени: `LinkedCancellation.Link` викликає `CreateLinkedTokenSource(userToken, timeoutToken)`. Окремий тест скасовує лише токен таймауту і перевіряє, що користувацький токен лишається активним.
3. Прогрес: `ImportAsync` приймає `IProgress<int>` і повідомляє відсоток від 0 до 100. Для потоку прогрес — це кількість уже прочитаних записів.
4. Покриття: пакет `coverlet.collector`. Після прогону Coverlet намагається повернути оригінальний `Core.dll` поверх інструментованої копії. На Windows це не вдається, доки тестовий хост тримає файл відображеним у пам'ять (`user-mapped section open`), і файл `coverage.cobertura.xml` не з'являється. `tests/Core.Tests/coverlet.runsettings` вимикає це відновлення (`DisableManagedInstrumentationRestore`) і лишає у звіті лише збірку `Core`. Тестовий проєкт підхоплює цей файл сам. Збірки колектора копіюються в каталог тестів: інакше SDK 10 підставляє лише теку пакета `coverlet.collector`, і xUnit не стартує.

```powershell
dotnet test --collect:"XPlat Code Coverage"
```

Звіт лежить у `tests/Core.Tests/TestResults/<guid>/coverage.cobertura.xml`. Прогін лабораторної №8: рядки **26,23%** (403 із 1536, `line-rate="0.2623"`), гілки **23,82%** (76 із 319, `branch-rate="0.2382"`). Фільтр звіту — `[Core]*`, тому `Cli` у нього не входить. Не покриті були сховища файлів і кешу, старі імпортери CSV/JSON, які пропускають помилкові рядки, `SampleData` і частина звітів.

Потоковий імпорт може встигнути додати вже прочитані коректні записи до помилкового. Строгий `--import` так не робить: помилка будь-якого запису відхиляє файл цілком.

## Lab 09 — Paths, Configuration, JSON, Secrets

Мета: один і той самий файл каталогу бібліотеки на Windows і Linux, шари конфігурації, атомарний JSON/CSV і user-secrets без секретів у репозиторії.

Проєкт лишається мультитаргетним `net8.0` і `net10.0`. Пакети `Microsoft.Extensions.Configuration*` взяті з лінії 8.0: вона збирається для обох TFM. У `Cli.csproj` це `Configuration` 8.0.0, `Binder` 8.0.2, `CommandLine` 8.0.0, `EnvironmentVariables` 8.0.0, `Json` 8.0.1 і `UserSecrets` 8.0.1.

Нові компоненти:

- `Core/Configuration/AppOptions` — `StorageOptions`, `LoggingOptions`, `LibraryOptions`, binding через `config.Get<AppOptions>()`.
- `StorageOptions.ResolveFullPath` — відносний `DataPath` від `AppContext.BaseDirectory`, абсолютний лишається абсолютним, каталог створюється.
- `AppOptionsValidator` — порожній шлях, порожнє ім'я файлу, розширення `.json` або `.csv`.
- `FileLibraryStore` — як і раніше `ILibraryStore`; запис іде в тимчасовий `*.tmp` і замінюється через `File.Move(..., overwrite: true)`.
- `ILibraryStateFormat` — `JsonLibraryStateFormat` і `CsvLibraryStateFormat`. У файл потрапляють DTO `BookCopyStateDto` і `LoanStateDto`, не внутрішні поля об'єктів. Під час читання викликаються `BookCopy.Create` і `Loan.Open`.
- `CliConfiguration` — читання файлів лишається в Cli.
- Команди `export` і `import`. Старий `--import` лабораторної №8 не змінювався: це інший сценарій, асинхронний масив книг.

`JsonCatalogImporter`, `CancellationToken`, `DomainException`, події `Changed`, LINQ-звіти і `Ctrl+C` лишилися.

### Конфігурація

`appsettings.json`:

| Ключ | Базове значення |
|---|---|
| `EnvironmentName` | `Development` |
| `Storage:DataPath` | `data` |
| `Storage:FileName` | `library.json` |
| `Storage:Format` | `json` |
| `Logging:MinimumLevel` | `Information` |
| `Library:LoanDays` | `14` |

`EnvironmentName` вибирає `appsettings.{Environment}.json`. Його можна перевизначити змінною `CROSSAPP_EnvironmentName` ще до вибору цього файлу.

Development і Production відрізняються лише рівнем логування:

| Файл | `Logging:MinimumLevel` |
|---|---|
| `appsettings.json` | `Information` |
| `appsettings.Development.json` | `Debug` |
| `appsettings.Production.json` | `Warning` |

`Library:LoanDays` за замовчуванням 14, як і правило прострочення з лабораторної №7. Якщо значення інше, `report-overdue` рахує строк уже з конфігурації. У JSON немає паролів, токенів і ApiKey.

### Пріоритет джерел

Пізніше джерело перекриває ранішє:

1. `appsettings.json`
2. `appsettings.{EnvironmentName}.json`
3. user-secrets
4. legacy-змінна `CROSSAPP_DATA_PATH` (лише `Storage:DataPath`)
5. змінні `CROSSAPP_` (`CROSSAPP_Storage__DataPath`, `CROSSAPP_Integration__ApiKey`, …)
6. `--data-path` або `--data-path=...`

Тому `CROSSAPP_DATA_PATH` перекриває шлях із JSON і user-secrets, `CROSSAPP_Storage__DataPath` перекриває legacy-змінну, а `--data-path` перекриває обидві. Позиційні `export` / `import` і прапорці `--file`, `--cache`, `--import` у конфігураційний парсер не передаються.

Відносний `DataPath` розв'язується від `AppContext.BaseDirectory`, не від поточного каталогу. Для `dotnet run --framework net10.0` це `src/Cli/bin/Debug/net10.0`. Запуск із кореня solution і з `src/Cli` пише в один файл:

`src/Cli/bin/Debug/net10.0/data/library.json`

Каталог `bin` у `.gitignore`. Фікстури `data/demo-import.json`, `data/demo-invalid.json` і `data/sample.csv` як і раніше в репозиторії. Шлях, який користувач передає в `--import`, не переписується.

Через два цільових фреймворки в командах нижче є `--framework net10.0`. Без нього `dotnet run` зупиниться і попросить вибрати TFM.

### Команди

Збірка і тести з кореня `CrossApp`:

```powershell
dotnet restore
dotnet build
dotnet test
```

Звичайний запуск, як раніше, але спершу друкує середовище, повний шлях, формат, рівень логування, строк видачі і стан ApiKey (не сам ключ):

```powershell
dotnet run --project src/Cli --framework net10.0
```

Експорт поточного сховища (без `--file` це демонстраційна колекція в пам'яті) і повторне читання:

```powershell
dotnet run --project src/Cli --framework net10.0 -- export
dotnet run --project src/Cli --framework net10.0 -- import
```

Той самий шлях із каталогу `src/Cli`:

```powershell
Set-Location src/Cli
dotnet run --framework net10.0 -- export
Set-Location ..\..
```

`--file` і `--cache` працюють як у лабораторній №5, але файл береться з конфігурації:

```powershell
dotnet run --project src/Cli --framework net10.0 -- --file export
```

Асинхронний імпорт лабораторної №8:

```powershell
dotnet run --project src/Cli --framework net10.0 -- --import data/demo-import.json
```

Цю команду, як і раніше, запускайте з кореня репозиторія: відносний шлях файлу імпорту залежить від поточного каталогу.

### PowerShell

```powershell
$demo = Join-Path $env:TEMP ("crossapp-demo-" + [guid]::NewGuid().ToString("N"))

$env:CROSSAPP_DATA_PATH = $demo
dotnet run --project src/Cli --framework net10.0 -- export
Remove-Item Env:CROSSAPP_DATA_PATH

$env:CROSSAPP_Storage__DataPath = $demo
dotnet run --project src/Cli --framework net10.0 -- import
Remove-Item Env:CROSSAPP_Storage__DataPath

dotnet run --project src/Cli --framework net10.0 -- export --data-path=$demo

$env:CROSSAPP_Storage__Format = "csv"
$env:CROSSAPP_Storage__FileName = "library.csv"
dotnet run --project src/Cli --framework net10.0 -- export --data-path=$demo
dotnet run --project src/Cli --framework net10.0 -- import --data-path=$demo
Remove-Item Env:CROSSAPP_Storage__Format
Remove-Item Env:CROSSAPP_Storage__FileName

$env:CROSSAPP_Storage__FileName = "library.txt"
dotnet run --project src/Cli --framework net10.0 -- export
Write-Host "exit code:" $LASTEXITCODE
Remove-Item Env:CROSSAPP_Storage__FileName
```

`library.txt` при форматі `json` завершує процес кодом 2 і друкує текст про розширення `.json`, без стектрейсу.

Пошкоджений JSON:

```powershell
$bad = Join-Path $env:TEMP ("crossapp-bad-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $bad | Out-Null
Set-Content -Path (Join-Path $bad "library.json") -Value "{" -Encoding utf8
dotnet run --project src/Cli --framework net10.0 -- import --data-path=$bad
```

Очікується рядок `Помилка читання JSON: ...` і код 1.

### bash

```bash
demo="$(mktemp -d)"
CROSSAPP_DATA_PATH="$demo" dotnet run --project src/Cli --framework net10.0 -- export
CROSSAPP_Storage__DataPath="$demo" dotnet run --project src/Cli --framework net10.0 -- import
dotnet run --project src/Cli --framework net10.0 -- export --data-path="$demo"
CROSSAPP_Storage__Format=csv CROSSAPP_Storage__FileName=library.csv \
  dotnet run --project src/Cli --framework net10.0 -- export --data-path="$demo"
```

### User secrets

Секрет `Integration:ApiKey` читається як `config["Integration:ApiKey"]`. У консолі лише `ApiKey: не заданий` або `ApiKey: присутній, довжина N`.

```powershell
dotnet user-secrets init --project src/Cli
dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli
```

`local-dev-key` — навчальне значення, не бойовий ключ. Файл секретів лежить у профілі користувача, не в Git. Перевизначення:

```powershell
$env:CROSSAPP_Integration__ApiKey = "override-key"
dotnet run --project src/Cli --framework net10.0 -- report-empty
Remove-Item Env:CROSSAPP_Integration__ApiKey
```

Довжина в рядку `ApiKey` зміниться. Сам ключ не друкується.

### JSON, CSV і атомарний запис

JSON: `WriteIndented`, camelCase, `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` (кирилиця лишається текстом). Старий файл із PascalCase теж читається.

CSV має спільний заголовок `kind,id,isbn,title,year,author,isIssued,bookCopyId,readerId,issuedOn,returnedOn,status`. Коми, лапки і переноси рядків екрануються за RFC 4180. Окремі `BookCopy` не згортаються в лічильник `copies`: інакше загубилися б ідентифікатори, стан видачі і `Loan`.

`Storage:Format` керує і файловим сховищем `--file`, і командами `export` / `import`. Розширення має збігатися з форматом. Асинхронний `--import` як і раніше читає JSON-масив книг і не перемикається на CSV.

Запис:

1. створити каталог;
2. серіалізувати DTO;
3. записати `ім'я-файлу.tmp` у той самий каталог;
4. `File.Move` із заміною;
5. якщо заміна не вдалася — прибрати тимчасовий файл.

Порожня колекція записується як порожні списки `copies` і `loans` (або лише заголовок CSV).

## Лабораторна робота №10

Тема: Minimal API — CRUD над Core, валідація, OpenAPI і Scalar.

Мета: віддати бібліотечні примірники через HTTP, не виносячи доменні правила з `Core` і не чіпаючи Cli.

### Що додано

Проєкт `src/Api` — ASP.NET Core Minimal API, `net10.0`. Контролерів немає. Маршрути зібрані в `BookEndpoints` через `MapGroup("/api/books")`.

```text
src/Api/
├── Program.cs
├── Api.http
├── Contracts/
├── Endpoints/BookEndpoints.cs
├── Services/BookCatalog.cs
├── Validation/
├── Errors/
├── OpenApi/BookOpenApiTransformer.cs
└── requests/
tests/Api.Tests/
```

Залежності:

```text
Api → Core
Cli → Core
Core.Tests → Core, Cli
Api.Tests → Api
```

`Core` як і раніше не знає про HTTP. Файлові сховища лабораторної №9 лишилися в Cli. API для демонстрації тримає окреме порожнє `InMemoryLibraryStore` як Singleton. Усі операції каталогу проходять через `BookCatalog`, який бере `lock` на час читання або зміни, тож паралельні HTTP-запити не ламають словник. `LendingService` отримується з DI, не зі статичного поля.

### Контракт

Один HTTP-ресурс — один `BookCopy`, а не книга з лічильником примірників. Окремої доменної сутності «книга з copies» немає, тому поле `copies` у відповіді — це кількість уже збережених примірників із тим самим ISBN. У запиті `copies` або відсутнє, або дорівнює 1: один виклик створює або змінює один фізичний примірник. `isIssued` є лише у відповіді. PUT змінює ISBN, назву, автора і рік, зберігає `id` і не скидає видачу читачеві.

`BookDto`: `id`, `isbn`, `title`, `author`, `year`, `copies`, `isIssued`.

`SaveBookRequest`: `id` (необов'язковий), `isbn`, `title`, `author`, `year`, `copies`.

JSON у camelCase.

Обмеження лише на межі API, Core їх не дублює:

| Поле | Правило |
|---|---|
| `id` | якщо є: без пробілів, до 64 символів |
| `isbn` | обов'язковий, до 32 символів |
| `title` | обов'язкова, до 300 символів |
| `author` | обов'язковий в API, до 200 символів. У Core автор досі може бути порожнім |
| `year` | від 1 до 9999. У Core як і раніше достатньо `year > 0` |
| `copies` | `null` або `1` |

### Маршрути

| Метод і шлях | Успіх | Інші коди |
|---|---|---|
| `GET /health` | 200 `{ "status": "ok" }` | |
| `GET /api/books` | 200, масив | |
| `GET /api/books?author=` | 200, масив | |
| `GET /api/books?page=&pageSize=&search=` | 200, `{ "items", "total" }` | 400, якщо `page < 1` або `pageSize` поза 1…100 |
| `GET /api/books/{id}` | 200 | 404 |
| `POST /api/books` | 201 і заголовок `Location` | 400, 409 |
| `PUT /api/books/{id}` | 200 | 400, 404 |
| `DELETE /api/books/{id}` | 204 | 404, 409 |

`author` шукає підрядок в імені автора. `search` шукає підрядок у назві, авторі та ISBN. Сортування стабільне: назва, потім `id`, обидва порівняння порядкові. `total` рахується після фільтра і до `Skip`/`Take`. Типові значення пагінації: `page=1`, `pageSize=20`, максимум `100`. Пагінована форма вмикається, якщо передано `page`, `pageSize` або `search`. Сам `author` лишає відповідь масивом.

### Валідація, помилки, OpenAPI

`SaveBookRequestValidator` — FluentValidation 11. Фільтр `SaveBookValidationFilter` стоїть на POST і PUT через `AddEndpointFilter`. Помилки — `ValidationProblemDetails` з полем `errors` і HTTP 400. Порожнє тіло, зіпсований JSON і хибний тип поля перехоплює `SafeExceptionHandler` і теж повертає 400 без stack trace, шляхів і назв класів винятків. Неочікувана помилка — 500 із загальним `ProblemDetails`; подробиці лише в журналі.

`DomainException` обробляє `DomainExceptionHandler` і повертає 409. Відтворювані випадки: повторний POST із тим самим `id` (примірник уже є) і DELETE примірника, який зараз виданий читачеві. Друге правило стоїть у `LendingService.RemoveBook`, щоб не лишити відкриту видачу без примірника.

OpenAPI і Scalar увімкнені лише в Development:

```text
http://localhost:5080/openapi/v1.json
http://localhost:5080/scalar/v1
```

Описи `author`, `page`, `pageSize` і `search` додає `BookOpenApiTransformer` (`AddOpenApiOperationTransformer`). Swagger UI немає.

### Команди

Збірка і тести з кореня `CrossApp`:

```powershell
dotnet restore
dotnet build
dotnet test
dotnet test tests/Core.Tests
dotnet test tests/Api.Tests
```

Запуск API. Порт зафіксовано в `src/Api/Properties/launchSettings.json`.

```powershell
dotnet run --project src/Api --urls http://localhost:5080
```

Cli, як і раніше:

```powershell
dotnet run --project src/Cli --framework net10.0 -- report-empty
```

Приклади `curl.exe` нижче розраховані на вже запущений API. Тіла лежать у `src/Api/requests`, щоб не екранувати лапки в PowerShell.

```powershell
curl.exe -s http://localhost:5080/health
curl.exe -s http://localhost:5080/api/books
curl.exe -s -D - -o create-body.json -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data-binary "@src/Api/requests/create-book.json"
curl.exe -s http://localhost:5080/api/books/demo-copy
curl.exe -s -X PUT http://localhost:5080/api/books/demo-copy -H "Content-Type: application/json" --data-binary "@src/Api/requests/update-book.json"
curl.exe -s -o NUL -w "%{http_code}" -X PUT http://localhost:5080/api/books/demo-copy -H "Content-Type: application/json" --data-binary "@src/Api/requests/empty-title.json"
curl.exe -s -o NUL -w "%{http_code}" -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data-binary "@src/Api/requests/invalid-book.json"
curl.exe -s -o NUL -w "%{http_code}" -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data-binary "@src/Api/requests/wrong-year-type.json"
curl.exe -s -o NUL -w "%{http_code}" -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data " "
chcp 65001 | Out-Null
curl.exe -s -G "http://localhost:5080/api/books" --data-urlencode "author=Шевченко"
curl.exe -s -G "http://localhost:5080/api/books" --data-urlencode "page=1" --data-urlencode "pageSize=20"
curl.exe -s -G "http://localhost:5080/api/books" --data-urlencode "search=Кобзар"
curl.exe -s -o NUL -w "%{http_code}" -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data-binary "@src/Api/requests/create-book.json"
curl.exe -s -o NUL -w "%{http_code}" -X DELETE http://localhost:5080/api/books/demo-copy
curl.exe -s -o NUL -w "%{http_code}" http://localhost:5080/api/books/demo-copy
```

Очікувані коди за порядком запитів, де команда друкує лише код: 400, 400, 400, 400, 409, 204, 404. Перші чотири команди друкують тіло: health `ok`, список, створена книга з `Location`, потім оновлена книга.

Повторний POST того самого `create-book.json` дає 409, бо `id` вже зайнятий. Видалення виданого примірника теж дає 409; через сам HTTP видати книгу не можна, це перевіряє інтеграційний тест, який кладе виданий `BookCopy` у тестове сховище.

## Лабораторна робота №11

Тема: EF Core і SQLite. Міграції, зв'язок 1:N, заміна файлового сховища в API.

У домені як і раніше немає окремої сутності «книга»: картка і примірник живуть у `BookCopy`. Розділення на дві таблиці зроблене лише в `Infrastructure`. HTTP-контракт лабораторної №10 не змінювався. Cli і далі працює через `InMemoryLibraryStore` і `FileLibraryStore`.

```text
Api → Infrastructure → Core
Api → Core
```

`Core` не посилається на Infrastructure і не має пакетів Entity Framework Core.

### Таблиці

| Таблиця | Зміст |
|---|---|
| `Books` | картка книги: `Id`, унікальний `Isbn`, `Title`, `Author`, `Year` |
| `Copies` | фізичний примірник: `Id` (інвентарний номер), `BookId`, `IsIssued` |
| `Loans` | видача читачеві, бо `ILibraryStore` зберігає і видачі. Без каскаду на примірники |

Один рядок `Books` може мати багато рядків `Copies`. Однаковий ISBN для другого примірника не є помилкою: новий примірник отримує той самий `BookId`. Помилка 409 лишається для повторного `id` примірника. `DELETE /api/books/{id}` видаляє один примірник. Якщо це був останній, порожня картка книги теж прибирається. Каскад `ON DELETE CASCADE` спрацьовує, коли видаляють саму книгу, і не чіпає сусідні примірники під час звичайного DELETE.

Рядок підключення — `ConnectionStrings:AppDb` у `src/Api/appsettings.json`:

```json
"ConnectionStrings": {
  "AppDb": "Data Source=data/app.db"
}
```

Відносний шлях збирається від `ContentRootPath` через `Path.Combine` і `Path.GetFullPath`. Каталог створюється, якщо його немає. `appsettings.Development.json`, `appsettings.Production.json` і змінна `ConnectionStrings__AppDb` перекривають базове значення, як і решта конфігурації хоста.

Файл демонстраційної бази, коли API запускають з кореня репозиторія:

```text
C:\dev\CrossApp\src\Api\data\app.db
```

`Database.Migrate()` викликається лише в Development. У Production міграцію застосовують командою `dotnet ef database update`. `EnsureCreated` не використовується.

`AppDbContext`, `LendingService`, `BookCatalog` і `EfLibraryStore` зареєстровані як Scoped. Singleton не тримає `DbContext`.

### dotnet-ef

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
```

`AppDbContextFactory` читає той самий `src/Api/appsettings.json` і той самий каталог `src/Api`, тому команда міграції і запуск API відкривають один файл. Фабрика потрібна, бо інакше `dotnet ef` піднімає Kestrel і зупиняється на `app.Run()`.

### Запуск і Scalar

```powershell
dotnet run --project src/Api --launch-profile http
```

```text
http://localhost:5080/scalar/v1
http://localhost:5080/openapi/v1.json
```

Приклади для вже запущеного API. Перший блок перевіряє збереження після перезапуску: зупиніть процес після PUT, запустіть API знову і виконайте GET.

```powershell
curl.exe -s http://localhost:5080/health
curl.exe -s -D - -o create-body.json -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data-binary "@src/Api/requests/create-book.json"
curl.exe -s http://localhost:5080/api/books/demo-copy
curl.exe -s -X PUT http://localhost:5080/api/books/demo-copy -H "Content-Type: application/json" --data-binary "@src/Api/requests/update-book.json"
curl.exe -s http://localhost:5080/api/books/demo-copy
curl.exe -s -o NUL -w "%{http_code}" -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data-binary "@src/Api/requests/invalid-book.json"
curl.exe -s -D - -o NUL -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data-binary "@src/Api/requests/create-book.json"
curl.exe -s -D - -o copy2.json -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data-binary "@src/Api/requests/create-second-copy.json"
curl.exe -s http://localhost:5080/api/books/demo-copy-2
curl.exe -s -o NUL -w "%{http_code}" -X DELETE http://localhost:5080/api/books/demo-copy
curl.exe -s -o NUL -w "%{http_code}" http://localhost:5080/api/books/demo-copy
curl.exe -s http://localhost:5080/api/books/demo-copy-2
```

Другий POST `create-book.json` дає 409. `create-second-copy.json` має той самий ISBN і інший `id`: у `Books` лишається один рядок, у `Copies` — два. Видалення `demo-copy` не видаляє `demo-copy-2`. Якщо перед другим примірником вже був PUT, відповідь і наступний GET показують назву зі спільної картки `Books`, а не окремий текст із другого JSON.

### Скидання демонстраційної бази

Зупиніть API. Видаліть лише файл SQLite, не каталог `data` в корені репозиторія (там лежать JSON-фікстури):

```powershell
Remove-Item src\Api\data\app.db, src\Api\data\app.db-shm, src\Api\data\app.db-wal -ErrorAction SilentlyContinue
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

Файли `*.db`, `*.db-shm`, `*.db-wal` є в `.gitignore`. Каталог `src/Infrastructure/Migrations` у Git потрапляє.


## Лабораторна робота №12 — Blazor-клієнт до власного API

Реалізовано вебінтерфейс бібліотеки на основі Blazor Web App у режимі Interactive Server (.NET 10).

### Функціональність

- Перегляд каталогу книг.
- Створення та редагування книг.
- Пошук за автором.
- Відображення кількості примірників.
- Локальна валідація через Data Annotations.
- Відображення серверних помилок 400, 404 та 409.
- Обробка недоступності API.
- Збереження даних у SQLite після перезапуску.

### Клієнт Web

Web взаємодіє з Api через типізований HttpClient (BooksApiClient). Проєкт Web не залежить від Infrastructure та не має прямого доступу до бази даних.

У режимі Interactive Server C#-код виконується на сервері Web, а оновлення інтерфейсу передаються браузеру через SignalR.

CORS налаштовано для підтримки міжджерельних браузерних запитів. Для server-to-server запитів у режимі Interactive Server CORS не потрібен.

### Запуск

Термінал 1 — API:

```powershell
dotnet run --project src/Api --urls http://localhost:5080
```

Термінал 2 — Web:

```powershell
dotnet run --project src/Web --urls http://localhost:5090
```

Адреси:

- Web: http://localhost:5090
- Каталог: http://localhost:5090/books
- API: http://localhost:5080/api/books
- Scalar: http://localhost:5080/scalar/v1

### Конфігурація

| Файл | Ключ | Значення |
|---|---|---|
| src/Web/appsettings.json | Api:BaseUrl | http://localhost:5080 |
| src/Api/appsettings.json | Cors:WebOrigin | http://localhost:5090 |

### Маршрути

| Сторінка | Маршрут UI | Виклик API | HTTP-статус |
|---|---|---|---|
| Каталог | /books | GET /api/v1/books | 200 |
| Пошук | /books | GET /api/v1/books?author=... | 200 |
| Створення | /books/new | POST /api/v1/books | 201 |
| Редагування | /books/{id} | GET /api/v1/books/{id} | 200 |
| Збереження змін | /books/{id} | PUT /api/v1/books/{id} | 200 |
| Некоректні дані | Форма книги | POST або PUT | 400 |
| Неіснуюча книга | /books/{id} | GET /api/v1/books/{id} | 404 |

### Скріншот каталогу

![Каталог книг](docs/lab12-catalog.png)

### Перевірка

```powershell
dotnet build
dotnet test
```

## Лабораторна робота №13

Тема: шари, контракти API, `.editorconfig`.

Помилки ендпоінтів повертаються як `ProblemDetails` з `Content-Type: application/problem+json`. Успішні відповіді — camelCase (`application/json`). Валідація дає 400 через `ValidationProblem` і словник `errors`. Відсутній примірник дає 404 через `Results.Problem`. `DomainException` із видом `InvalidRequest` дає 400, конфлікт стану або дубль ідентифікатора — 409. У Production тіло помилки не містить stack trace.

### Версіонування

Поточний контракт — `/api/v1/books`. Web викликає саме його. Маршрути `/api/books` лишаються і виконують ті самі дії: це сумісний псевдонім v1, а не окрема поведінка.

Політика v1: поля `BookDto` і `SaveBookRequest`, коди 400, 404 і 409 та форма `ProblemDetails` не змінюються несумісно. Нове необов'язкове поле відповіді допустиме. Перейменування, зміна типу або видалення поля потребує `/api/v2/...`; v1 при цьому залишається.