# CrossApp

Навчальний проєкт із кросплатформного програмування на .NET 10. Предметна область — клієнти, замовлення та їхні товарні позиції.

## Структура

- `src/Core` — доменні сутності, сховища, імпорт, події та LINQ-звіти.
- `src/Cli` — консольний застосунок.
- `src/Api` — ASP.NET Core Minimal API з OpenAPI та Scalar.
- `tests/Core.Tests` — тести основної логіки.
- `tests/Api.Tests` — інтеграційні тести API.
- `data` — приклади вхідних даних.

## Збірка та тести

Потрібен .NET SDK 10. Команди виконуються з кореня репозиторію:

```bash
dotnet build
dotnet test
```

## Консольні звіти

```bash
dotnet run --project src/Cli -- report-top
```

| Команда | Призначення |
|---|---|
| `report-top` | Топ-5 замовлень і клієнтів за сумою |
| `report-low` | Замовлення дешевші за 1000 грн |
| `report-expensive` | Замовлення дорожчі за 3000 грн |
| `report-groups` | Кількість і сума замовлень за статусами |
| `report-sum` | Кількість, загальна сума, середня сума та максимум |
| `report-customers` | Клієнти та підсумки їхніх замовлень через GroupJoin |
| `report-groups-query` | Підсумки за статусами через запитний синтаксис LINQ |
| `report-benchmark` | Порівняння часу звіту з проміжним ToList і без нього |

Звіти за замовчуванням використовують тестові дані в пам’яті. Додаткові параметри: `--file` — файлове сховище, `--cached` — кешування.

```bash
dotnet run --project src/Cli -- --file report-groups
dotnet run --project src/Cli -- --cached report-top
```

Звіти враховують усі статуси замовлень, тому їхні суми не означають оплачену виручку. Результати табличних звітів передаються через record-DTO; грошові значення мають тип decimal.

### Відкладене виконання

Перед кожною командою звіту запускається демонстрація: `DeferredFilter` описує відбір, `Count()` виконує його й рахує результат, а `ToList()` зберігає відібрані елементи в окремий список.

На стандартних тестових даних кількість дешевих замовлень змінюється з 5 на 6 після додавання замовлення на 200 грн. Після очищення початкового списку у знімку залишається 6 елементів. Демонстрація не змінює сховище; знімок зберігає склад списку, а не глибокі копії замовлень.

## Імпорт та експорт JSON

```bash
dotnet run --project src/Cli -- export
dotnet run --project src/Cli -- import
dotnet run --project src/Cli -- data/orders.json
dotnet run --project src/Cli -- --stream
dotnet run --project src/Cli -- --timeout
dotnet run --project src/Cli -- --linked-timeout
```

- `export` — запис замовлень у налаштоване JSON-сховище; якщо воно порожнє, додаються тестові замовлення.
- `import` — читання налаштованого JSON-сховища та показ кількості записів.
- Шлях до JSON — асинхронний імпорт замовлень із вказаного файлу.
- `--stream` — потоковий імпорт через IAsyncEnumerable.
- `--timeout`, `--linked-timeout` — демонстрації скасування за таймером; фактичне скасування залежить від тривалості імпорту.

Без команди запускається асинхронний імпорт із налаштованого файлу. Підтримуються скасування через Ctrl+C та показ прогресу. Файл має відповідати формату замовлень; приклади товарів для старих імпортерів не є взаємозамінними з ним.

## Конфігурація

CLI читає налаштування в такому порядку: `appsettings.json` → `appsettings.{Environment}.json` → User Secrets → змінні середовища `CROSSAPP_` → аргументи командного рядка. Пізніші джерела перевизначають попередні.

| Параметр | Призначення |
|---|---|
| `CROSSAPP_ENVIRONMENT` | Вибір профілю, за замовчуванням Development |
| `Storage:DataPath` | Каталог даних, за замовчуванням data |
| `Storage:FileName` | Файл сховища, за замовчуванням orders.json |
| `Orders:Currency` | Валюта, за замовчуванням UAH |
| `Integration:ApiKey` | Ключ інтеграції; його значення не виводиться в консоль |

Для вкладених ключів у змінних середовища використовується подвійне підкреслення, наприклад `CROSSAPP_Storage__DataPath`. Окрема змінна `CROSSAPP_DATA_PATH` має пріоритет над налаштованим каталогом. Відносний шлях обчислюється від каталогу застосунку.

Приклад для PowerShell:

```powershell
$env:CROSSAPP_DATA_PATH = "C:\temp\crossapp-data"
dotnet run --project src/Cli -- export
```

Збереження ключа поза репозиторієм:

```bash
dotnet user-secrets set "Integration:ApiKey" "<secret-value>" --project src/Cli
```

## HTTP API

```bash
dotnet run --project src/Api --urls http://localhost:5080
```

У режимі Development доступні [Scalar UI](http://localhost:5080/scalar/v1) та [OpenAPI JSON](http://localhost:5080/openapi/v1.json).

| Метод | Маршрут | Дія |
|---|---|---|
| GET | `/health` | Перевірка роботи API |
| GET | `/api/orders` | Список замовлень |
| GET | `/api/orders/{id}` | Замовлення за Id |
| GET | `/api/orders/{id}/total` | Сума замовлення |
| POST | `/api/orders` | Створення замовлення |
| PUT | `/api/orders/{id}` | Оновлення замовлення |
| DELETE | `/api/orders/{id}` | Видалення замовлення |
| POST | `/api/orders/{id}/confirm` | Підтвердження замовлення |

Список підтримує `page`, `pageSize` (1–100) і `search`. Без параметрів пагінації повертається повний список. API використовує SQLite через EfOrderStore. Тестові замовлення додаються під час запуску, якщо таблиця порожня. CLI окремо підтримує сховища в пам’яті та JSON.

Некоректні запити повертають 400, відсутні замовлення — 404, порушення доменних правил — 409. Валідація реалізована через FluentValidation, помилки повертаються у форматі ProblemDetails.


## База даних SQLite та Entity Framework Core (Лабораторна робота 11)

Проєкт переведено на постійне сховище на базі **SQLite** та **Entity Framework Core**.
- `src/Infrastructure` — окремий проєкт для роботи з базою даних (`AppDbContext`, persistence-моделі `OrderRow` та `OrderLineRow`, реалізація `EfOrderStore`, файли міграцій).
- `Core` не містить жодної залежності від EF Core.
- Зв'язок 1:N між `OrderRow` та `OrderLineRow` налаштовано з каскадним видаленням (`DeleteBehavior.Cascade`).

### Конфігурація підключення
Рядок підключення налаштовано в `src/Api/appsettings.json` у секції `ConnectionStrings`:
```json
{
  "ConnectionStrings": {
    "AppDb": "Data Source=data/app.db"
  }
}
```
Відносний шлях автоматично перетворюється в абсолютний відносно `ContentRootPath` застосунку.

### Команди міграцій

Усі команди виконуються за допомогою локального інструменту `dotnet ef`:

Після клонування спочатку відновіть інструмент:
```bash
dotnet tool restore
```
`InitialCreate` вже є у проєкті. Для готового проєкту виконуйте `database update`; команду `migrations add` використовуйте лише для створення нової міграції після зміни моделі.

1. **Створення нової міграції:**
```bash
dotnet ef migrations add DescribeYourChange --project src/Infrastructure --startup-project src/Api
```

2. **Застосування міграцій до бази даних:**
```bash
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

3. **Перегляд списку міграцій:**
```bash
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
```

4. **Генерація SQL-скрипта міграцій:**
```bash
dotnet ef migrations script --project src/Infrastructure --startup-project src/Api
```

### Як скинути базу даних

Для повного скидання бази даних:
1. Зупиніть застосунок API (якщо він працює).
2. Видаліть файл бази даних `app.db` (а також супутні `app.db-shm`, `app.db-wal`):
```powershell
Remove-Item -Path "src/Api/data/app.db*" -Force -ErrorAction SilentlyContinue
```
3. Застосуйте міграції для повторного створення структури:
```bash
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```
*(У режимі `Development` міграції також автоматично застосовуються під час старту застосунку через `Database.Migrate()`)*.
У Production застосовуйте міграції командою до запуску API. Якщо міграції не застосовано, API зупиниться з поясненням і командою, замість помилки `no such table`. Команди міграцій та API повинні використовувати однакове значення `ConnectionStrings:AppDb`. Стандартний файл — `src/Api/data/app.db` при запуску з кореня репозиторію.

### Перевірка збереження після перезапуску

1. Запустіть API: `dotnet run --project src/Api --launch-profile http`.
2. У Scalar (`http://localhost:5080/scalar/v1`) виконайте POST `/api/orders` із тілом:

```json
{
  "customerId": "CUST-PERSIST",
  "status": "Draft",
  "lines": [
    { "productId": "P-TEST", "name": "Клавіатура", "price": 500, "quantity": 2 }
  ]
}
```

3. Збережіть `id` із відповіді 201 Created.
4. Зупиніть API через Ctrl+C та запустіть тією самою командою. Не видаляйте файл БД і не змінюйте рядок підключення.
5. Виконайте GET `/api/orders/{id}` зі збереженим Id: очікуються 200 OK, той самий Id і дата створення, сума 1000 грн та одна товарна позиція.

Автоматична перевірка запускає два окремі вебхости з одним тимчасовим файлом SQLite, перевіряє збереження та каскадне видалення:

```bash
dotnet test tests/Api.Tests/Api.Tests.csproj --filter FullyQualifiedName~SqlitePersistenceTests
```

Інтеграційні тести використовують окремі тимчасові SQLite-файли та не змінюють робочу базу API.

### Схема і міграції

`Orders`: Id (TEXT, первинний ключ), CustomerId (TEXT), Status (TEXT), CreatedAt (TEXT).
`OrderLines`: Id (INTEGER, первинний ключ), OrderId (TEXT, зовнішній ключ на Orders.Id), ProductId (TEXT), Name (TEXT), Price (TEXT для decimal), Quantity (INTEGER).
Одне замовлення має багато позицій; видалення замовлення каскадно видаляє його позиції. Сума обчислюється з ціни та кількості, окремо не зберігається.

Міграції містять версії схеми та методи Up/Down, а __EFMigrationsHistory фіксує застосовані версії. Це дозволяє відтворювати й послідовно змінювати структуру. EnsureCreated не веде історію міграцій, тому тут не використовується. Файли Migrations зберігаються в Git, а *.db, *.db-shm і *.db-wal ігноруються.

Перед здачею додайте нові файли Infrastructure, локальний маніфест .config/dotnet-tools.json і тести до Git та створіть коміт lab11.
