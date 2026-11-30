# Контекст проєкту — LW4 «Трирівнева архітектура RESTful API» → LW5 «Автоматизоване тестування ПЗ»

> Робочий файл пам'яті агента. Оновлено: 2026-11-28 (додано LW5).
> Якщо щось змінилося — правимо цей файл, а не тримаємо в голові.
>
> **Поточна тека:** `D:\lab_code\lab_code\MIA_5LR` (копія LW4 + тестові проєкти LW5).
> Деталі LW5 — у розділі 9 і в `README_LW5.md`.

---

## 0. Загальні дані

| Параметр | Значення |
|---|---|
| Студент | Ковальчук Роман |
| Варіант | **14 — Бронювання коворкінгу (Coworking Booking)** |
| Дисципліна | MiA, лабораторна LW4 |
| Робоча тека | `D:\lab_code\lab_code\MIA_4LR` |
| База (LW3) | `MIA_API_3LR_next_try` — ASP.NET Core Web API, `net10.0`, JSON-файли |
| Методичка | `LW4 Трирівнева архітектура RESTful API _ MiA Docs.docx` |
| Мета LW4 | Перетворити LW3-API на трирівневу архітектуру: **Client → Controller → Service → Repository → MongoDB**, + DI, DTO/AutoMapper, JWT + Refresh Token + RBAC, 3 бізнес-задачі варіанта у Service Layer |

---

## 1. Вимоги LW4 (чекліст)

### Завдання 1 — Проєктування трирівневої архітектури
- [ ] Розподіл класів LW3 на шари: Controllers / Services / Repositories.
- [ ] Контролер залежить від `IService`, сервіс — від `IRepository`. Ніяких `new` для реалізацій.
- [ ] UML **Component Diagram**: Client, Controllers, інтерфейси сервісів, Services, інтерфейси репозиторіїв, Repositories, MongoDB Driver, MongoDB + provided/required interfaces.
- [ ] UML **Sequence Diagram** для однієї бізнес-задачі: Client → Controller (DTO) → Service → Repository(ies) → MongoDB → HTTP-відповідь.
- [ ] Опис відповідальності шарів у звіті.

### Завдання 2 — MongoDB + Repository Layer
- [ ] MongoDB локально або Atlas; перевірка через Compass.
- [ ] Пакет `MongoDB.Driver`; рядок підключення та назва БД у `appsettings.json`; клас `MongoDbSettings` (не хардкодити в репозиторіях).
- [ ] Моделі-документи з `[BsonId]` + `[BsonRepresentation(BsonType.ObjectId)]`, сталі імена колекцій.
- [ ] `Repositories/`: інтерфейс на кожну сутність або спільний `IRepository<T>`; async CRUD: GetAll, GetById, Create, Update, Delete.
- [ ] Реалізація через `IMongoCollection<T>`: `Find`, `InsertOneAsync`, `ReplaceOneAsync`, `DeleteOneAsync`, `async/await`.
- [ ] **Видалити** збереження в JSON-файлах / пам'яті.
- [ ] Перевірити CRUD у Swagger UI + скриншот колекцій у Compass (для звіту).

### Завдання 3 — Service Layer (3 бізнес-задачі варіанта)
- [ ] `Services/`: `I<X>Service` + `<X>Service`, репозиторії через конструктор.
- [ ] Окремий async-метод на кожну з 3 задач, назва описує дію (`CreateBookingAsync`, `ConfirmBookingAsync`, `CancelBookingAsync`).
- [ ] Повна реалізація правил: завантажити сутності → перевірити статуси/час/ліміти → розрахунки → змінити статуси → зберегти.
- [ ] Єдиний підхід до помилок: бізнес-винятки **або** `Result<T>`; повідомлення пояснює порушене правило.
- [ ] Окремий endpoint на кожну задачу; контролер лише приймає DTO → викликає сервіс → мапитиме результат у HTTP:
  - `200 OK` / `201 Created` — успіх;
  - `400 Bad Request` — некоректні вхідні дані;
  - `404 Not Found` — сутності немає;
  - `409 Conflict` — суперечить стану/бізнес-правилу.
- [ ] У Swagger перевірити ≥1 успішний і ≥1 помилковий сценарій на кожну задачу.

### Завдання 4 — DI, DTO, AutoMapper
- [ ] Реєстрація в `Program.cs`: `IMongoClient` — **Singleton**, репозиторії та сервіси — **Scoped**.
- [ ] Тільки Constructor Injection; без `new` у контролерах/сервісах.
- [ ] DTO: `Create...Dto`, `Update...Dto`, `...ResponseDto`, окремі request/response DTO для бізнес-операцій.
- [ ] Пакет `AutoMapper`, клас-`Profile`, мапінг DTO ↔ моделі; назовні не віддавати MongoDB-моделі.
- [ ] `IMapper` через конструктор, замість ручного копіювання полів — `_mapper.Map<T>(source)`.

### Завдання 5 — JWT, Refresh Token, RBAC
- [ ] Модель `User` + репозиторій у MongoDB; пароль — тільки хеш (BCrypt/ASP.NET Identity hasher/PBKDF2).
- [ ] `appsettings.json`: секрет, issuer, audience, час життя access token.
- [ ] `JwtBearer` у `Program.cs`: підпис, issuer, audience, lifetime.
- [ ] `ITokenService` / `TokenService`: claims `NameIdentifier`, `Email`, `Role`.
- [ ] `AuthController`:
  - `POST /api/auth/register` — створення користувача з хешем пароля;
  - `POST /api/auth/login` — перевірка + пара access/refresh;
  - `POST /api/auth/refresh` — перевірка refresh, ротація пари.
- [ ] Refresh token + термін зберігати в документі користувача; при оновленні перевіряти власника, термін, придатність; після успіху — замінювати.
- [ ] `app.UseAuthentication()` **перед** `app.UseAuthorization()`.
- [ ] Swagger UI з `Authorization: Bearer <token>`.
- [ ] `[Authorize]` на приватних endpoint-ах; ролі `User`, `Admin`; адмінські операції — `[Authorize(Roles = "Admin")]`.
- [ ] Перевірити: 401 без/прострочений токен, 403 для User на адмін-операції, успіх для Admin, refresh видає нову пару.

---

## 2. Варіант 14 — предметна область

**Платформа бронювання робочих зон і переговорних кімнат у мережі коворкінгів.**

Сутності: `Resident` (клієнт), `Workspace` (зона/кімната), `Booking` (бронювання).

### Задача A. Створення заявки на бронювання
1. `Workspace.IsActive == true`.
2. `StartTime` у майбутньому; тривалість ≥ 1 год і кратна 30 хв.
3. `NumberOfGuests <= Workspace.MaxCapacity`.
4. Інтервал не перетинається з іншими активними/підтвердженими бронями цього приміщення.
5. Створюється `Pending` з блокуванням слота на **15 хв** на оплату.

### Задача B. Підтвердження та розрахунок вартості
1. Бронювання в `Pending`, 15-хвилинне вікно не минуло.
2. База: `години * HourlyRate`.
3. Знижка **20%**, якщо повний день (≥ 8 год) **або** `Resident.IsPremium`.
4. Переговорна кімната + гостей > 6 → +**200 грн** за прибирання.
5. Статус → `Confirmed`, інтервал закріплено; фінальна сума фіксується.

### Задача C. Скасування та компенсація
1. Скасувати можна лише `Confirmed`.
2. До початку > 24 год → повернення **100%**.
3. До початку < 24 год → штраф **50%**, повертається залишок.
4. Статус → `Cancelled`, слот звільняється.

### Розбіжності, які треба вирішити
- «Переговорна кімната» — у LW3 немає ознаки типу зони. Треба додати `Workspace.Type`/`IsMeetingRoom` або окреме поле, інакше правило про 200 грн неможливо відрізнити від звичайного стола.
- У LW3 знижка 20% застосовується множенням `basePrice *= 0.8m` — це коректно.
- У LW3 15-хв вікно перевіряється в `confirm`, а прострочені `Pending` ігноруються при перевірці перетину — логіку переносимо в сервіс і робимо явною.
- Треба вирішити: чи `Pending` бронювання блокує слот рівно 15 хв, чи до підтвердження/скасування (у методичці — 15 хв).

---

## 3. Поточний стан коду (LW3)

Проєкт: `MIA_API_3LR_next_try/` (`net10.0`, `ImplicitUsings`, `Nullable`).

| Файл | Що робить | Проблема для LW4 |
|---|---|---|
| `Program.cs` | Controllers, FluentValidation, Swagger | Немає DI-реєстрацій, Mongo, AutoMapper, JWT |
| `Controllers/BookingsController.cs` | Уся бізнес-логіка в контролері, `JsonStore<Booking>` | Порушує трирівневу архітектуру |
| `Controllers/ResidentsController.cs` | CRUD через `JsonStore` | Немає сервісу/репозиторію |
| `Controllers/WorkspacesController.cs` | CRUD через `JsonStore` | Немає сервісу/репозиторію |
| `Controllers/WeatherForecastController.cs` | Шаблонний | Прибрати або залишити поза увагою |
| `Data/JsonStore.cs` | Читання/запис `*.json` | **Видалити** за вимогою |
| `Models/*` | `Resident`, `Workspace`, `Booking`, `BookingStatus`, `IEntity` (int Id) | Перевести на ObjectId + BSON-атрибути |
| `Validators/*` | FluentValidation для Booking/Resident | Можна зберегти для DTO-валідації |
| `bookings.json`, `residents.json`, `workspaces.json` | Дані LW3 | Видалити/мігрувати в Mongo |
| `appsettings.json` | Лише Logging | Додати `MongoDb`, `Jwt` секції |

**Висновок:** наявний код — це «контролер + JSON», тобто LW3. Для LW4 його треба суттєво переписати, а не доповнити.

---

## 4. Цільова структура (пропозиція)

```
MIA_API_3LR_next_try/            (або новий MIA_API_4LR — вирішити)
├─ Controllers/
│  ├─ AuthController.cs
│  ├─ ResidentsController.cs
│  ├─ WorkspacesController.cs
│  └─ BookingsController.cs
├─ Services/
│  ├─ Interfaces/ IResidentService, IWorkspaceService, IBookingService, ITokenService
│  └─ ResidentService.cs, WorkspaceService.cs, BookingService.cs, TokenService.cs
├─ Repositories/
│  ├─ Interfaces/ IRepository<T>, IResidentRepository, IWorkspaceRepository, IBookingRepository, IUserRepository
│  └─ MongoRepository<T>.cs, ...
├─ Models/                     (MongoDB-документи, BSON)
│  ├─ Resident.cs, Workspace.cs, Booking.cs, User.cs, RefreshToken.cs
│  └─ Enums/ BookingStatus.cs, UserRole.cs, WorkspaceType.cs
├─ DTOs/
│  ├─ Residents/ Workspaces/ Bookings/ Auth/
├─ Mapping/ MappingProfile.cs
├─ Settings/ MongoDbSettings.cs, JwtSettings.cs
├─ Common/ Result.cs, AppException.cs (або BusinessException)
└─ Program.cs
```

---

## 5. План роботи (етапи)

1. **Рішення та підготовка**: Mongo (local/Atlas), назва проєкту, чи потрібен звіт/UML.
2. **Mongo + Settings**: `MongoDbSettings`, `appsettings`, реєстрація `IMongoClient`, `MongoDbContext` (колекції).
3. **Моделі-документи**: ObjectId, BSON, `User`, enum-и, `Workspace.Type`.
4. **Репозиторії**: `IRepository<T>` + Mongo-реалізація; спеціальні запити (пошук по email, перетин броней).
5. **DTO + AutoMapper**: Create/Update/Response + бізнес-DTO.
6. **Сервіси**: CRUD-сервіси + 3 бізнес-методи з `Result<T>`/винятками.
7. **Контролери**: тонкі, мапінг `Result` → HTTP-код.
8. **JWT**: `TokenService`, `AuthController`, refresh-ротація, хеш пароля.
9. **RBAC + Swagger**: `[Authorize]`, ролі, кнопка Authorize, seed Admin.
10. **Перевірка**: Swagger-сценарії (успіх/помилка × 3 задачі, 401/403, refresh).
11. **UML + звіт** (якщо потрібно): Component, Sequence, скриншоти Compass/Swagger.

---

## 6. Факти про середовище (перевірено)

- OS: Windows, робоча тека `D:\lab_code\lab_code\MIA_4LR`, **не git-репозиторій**.
- .NET SDK: `11.0.100`; середовища виконання: `Microsoft.AspNetCore.App 10.0.15`, `11.0.0`.
- Проєкт таргетит `net10.0` — збірка має працювати.
- **MongoDB не встановлено**: немає `mongod`, `mongosh`, теки `C:\Program Files\MongoDB`, служби MongoDB.
- **Docker не встановлено** (`docker` не знайдено).
- Отже, для Завдання 2 потрібно або встановити MongoDB Community Server локально, або використати MongoDB Atlas (хмара), або погодити тимчасовий in-memory/Mongo-сумісний fallback (не відповідає методичці).

---

## 7. Прийняті рішення (2026-11-28)

| Питання | Рішення |
|---|---|
| MongoDB | **Встановлюємо локально** (Community Server), `mongodb://localhost:27017` |
| Проєкт | **Новий `MIA_API_4LR`** поруч; `MIA_API_3LR_next_try` не чіпаємо |
| Обсяг здачі | **Лише код + Swagger UI** (UML/звіт/скриншоти не робимо) |
| FluentValidation | **Прибираємо**, валідація через DataAnnotations + перевірки в сервісі |
| Admin | **Автосідинг при старті**: `admin@coworking.local` / `Admin123!`, `user@coworking.local` / `User123!` |
| Мова | Українська: повідомлення API, Swagger-описи, README |

## 8. Стан реалізації (2026-11-28)

### Зроблено
- Створено `MIA_API_4LR/` (`net10.0`), `MIA_API_4LR.slnx`.
- Packages: `MongoDB.Driver 3.14.1`, `AutoMapper 15.1.4`, `BCrypt.Net-Next 4.2.0`,
  `Microsoft.AspNetCore.Authentication.JwtBearer 10.0.7`, `Swashbuckle.AspNetCore 10.2.3`.
- Моделі-документи з `[BsonId]`/`[BsonRepresentation]`: `Resident`, `Workspace`, `Booking`, `User`.
- Репозиторії: `IRepository<T>`, `MongoRepository<T>`, 4 конкретні репозиторії.
- Сервіси: Resident, Workspace, Booking (3 бізнес-задачі), Token, Auth.
- DTO + AutoMapper-профіль; `Result<T>` → HTTP-коди.
- JWT: access 15 хв, refresh 7 днів з ротацією, ролі User/Admin.
- Swagger з Bearer-авторизацією.
- Сідинг: admin/user + резиденти + робочі зони; індекси (unique email, refresh token, bookings).
- `README.md`, `MIA_API_4LR.http`, `dotnet build` — успішно, 0 попереджень.
- MongoDB: завантажується портативна збірка 8.0.4 у `D:\lab_code\tools\mongodb`,
  скрипт запуску `D:\lab_code\tools\start-mongodb.cmd`.

### Перевірено (2026-11-28)
- [x] AutoMapper 15.1.4 працює без ключа; у логах лише warning про ліцензію
      (дозволено для development/testing, не помилка).
- [x] MongoDB 8.0.4 (портативна) запущена на `127.0.0.1:27017`.
- [x] API стартує, сідинг та індекси проходять.
- [x] Автоматичний smoke-тест (25 сценаріїв) — **25/25 OK**:
      401 без токена; логін admin/user; читання довідників; створення (201, Pending);
      confirm (200: rental=1000, discount=200, cleaning=200, final=1000);
      cancel (200: refund=100%); 400 (тривалість 45 хв); 404 (неіснуючий резидент);
      409 (перетин); 403 (User → DELETE workspace); 204 (Admin DELETE); refresh + ротація.
- [x] Дані реально в MongoDB `coworking_lw4`: users=2, residents=3, workspaces=4, bookings=1;
      `_id` як ObjectId, ціни як Decimal128, enum як string.

### Оновлення 2026-11-28 (після здачі)
- З усіх `.cs` файлів прибрано коментарі (стан-машина, рядки з `mongodb://` не зачеплено).
  `dotnet build` — 0 errors / 0 warnings.
- Додано `TESTING.md` — покрокова інструкція перевірки у Swagger + контрольний список.
- API зупинено, порт 5135 вільний; `mongod` продовжує працювати.
- Причина помилки `address already in use`: фоновий екземпляр API, який я запускав для
  перевірки. Зупинено командою `Stop-Process` за PID із `Get-NetTCPConnection`.
- Прибрано дублікат LW3 у робочій теці: `MIA_4LR\MIA_API_3LR_next_try\` (23 файли,
  байт-в-байт копія оригіналу `D:\lab_code\lab_code\MIA_API_3LR_next_try\MIA_API_3LR_next_try`)
  і `MIA_4LR\MIA_API_3LR_next_try.slnx`. Оригінал LW3 недоторканий.
  `.vs/` не видалено — файли зайняті відкритим Visual Studio (це лише локальний кеш).
- Папку `scripts/` (smoke-test.ps1, start-all.cmd) видалено на прохання користувача.
  Резервна копія: `C:\Users\User\AppData\Local\Temp\opencode\mia4lr-scripts-backup`.

### Поточна структура теки
> Актуальна структура — у розділі 9 (тека `MIA_5LR`). Історично LW4 лежала в `MIA_4LR/`.

### Як запускати / зупиняти
```powershell
# MongoDB (портативна, без служби) — окреме вікно, не закривати
D:\lab_code\tools\start-mongodb.cmd

# API
cd D:\lab_code\lab_code\MIA_4LR\MIA_API_4LR
dotnet run

# Swagger
http://localhost:5135/swagger

# Зупинити
Get-Process mongod, MIA_API_4LR -ErrorAction SilentlyContinue | Stop-Process
```

- Дані MongoDB: `D:\lab_code\tools\mongodb-data`
- Лог MongoDB: `D:\lab_code\tools\mongodb-data\mongod.log`
- Архів інсталятора `D:\lab_code\tools\mongodb-8.0.4.zip` (740 МБ) можна видалити.

### Нотатки
- `Workspace.Type` додано спеціально для правила «переговорна кімната + >6 гостей → 200 грн».
- Час зберігається в UTC; `StartTime` без зміщення трактується як UTC.
- FluentValidation прибрано; валідація — DataAnnotations + сервіс.

---

## 9. LW5 — Автоматизоване тестування ПЗ (2026-11-28)

### Варіанти
| Пункт | Значення |
|---|---|
| Варіант | 14 |
| Завдання 1 (клас) | **14 → `CurrencyConverter`** (конвертація валют, `ArgumentException`) |
| Завдання 3 (TDD) | 14 + 5 = **19 → `NumberParser`** (`FormatException`) |

### Структура (тека `MIA_5LR`)
```
MIA_5LR/
├─ MIA_API_4LR/                     LW4 API (net10.0) + нові LINQ-агрегації в BookingService
├─ MIA_LW5.App/                     консольний застосунок, Services/CurrencyConverter + NumberParser
├─ MIA_LW5.App.Tests/               xUnit (завдання 1 + 3), 54 тести
├─ MIA_API_4LR.Tests.Unit/          xUnit + Moq (завдання 2), 33 тести
├─ MIA_API_4LR.Tests.Integration/   WebApplicationFactory + Mongo2Go (завдання 4), 27 тестів
├─ MIA_LW5.slnx                     solution з усіма 5 проєктами
├─ README_LW5.md                    опис виконання
└─ TDD_LOG.md                       історія Red → Green → Refactor
```

### Що зроблено
- **Завдання 1**: `CurrencyConverter` + `CurrencyInfo`; тести на всі категорії `Assert`
  (`Equal/NotEqual`, `True/False`, `Throws`, `Same/NotSame/Null/NotNull`,
  `Contains/StartsWith/Matches`, `InRange/NotInRange`) і всі 4 способи параметризації
  (`Fact`, `InlineData`, `MemberData`, `ClassData`).
- **Завдання 2**: у `BookingService` додано `GetStatisticsAsync(from, to)` та
  `GetResidentSummaryAsync(residentId)` — LINQ-агрегації, валідація, винятки.
  Нові endpoint-и: `GET /api/bookings/statistics` (Admin),
  `GET /api/bookings/residents/{id}/summary`. Тести — `Mock<I...Repository>`
  з `MockBehavior.Strict` + `Verify`.
- **Завдання 3**: `NumberParser` розроблено 3 циклами TDD; реальні результати
  `dotnet test` зафіксовано в `TDD_LOG.md` (11/11/9 падінь на етапах Red).
- **Завдання 4**: інтеграційні тести на `WebApplicationFactory<Program>` + `Mongo2Go 5.0.0`
  (MongoDB 8.0.26). Підміна `IMongoClient`/`IOptions<MongoDbSettings>` у
  `ConfigureTestServices`; перед кожним тестом `DropDatabaseAsync` + повторний сідинг.
  Покрито 200/201/204/400/401/403/404/409 і перевірку документів у тестовій БД.
- У `Program.cs` додано `public partial class Program;` для `WebApplicationFactory`.

### Пакети тестових проєктів
- `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`, `Microsoft.NET.Test.Sdk 17.14.1`,
  `coverlet.collector 6.0.4`.
- `Moq` (остання стабільна, 4.x).
- `Microsoft.AspNetCore.Mvc.Testing 10.0.15` (11.x несумісний з net10.0).
- `Mongo2Go 5.0.0` (бінарники MongoDB 8.0.26 у NuGet-кеші, інтернет не потрібен після restore).

### Як запускати
```powershell
cd D:\lab_code\lab_code\MIA_5LR
dotnet test MIA_LW5.slnx          # усі 114 тестів
dotnet run --project MIA_LW5.App  # демонстрація CurrencyConverter/NumberParser
```
Інтеграційним тестам не потрібен зовнішній MongoDB — Mongo2Go піднімає тимчасовий `mongod`.
Для ручної перевірки API — як у LW4: `start-mongodb.cmd` + `dotnet run`.

### Результати
| Проєкт | Тестів | Статус |
|---|---|---|
| `MIA_LW5.App.Tests` | 54 | ✅ |
| `MIA_API_4LR.Tests.Unit` | 33 | ✅ |
| `MIA_API_4LR.Tests.Integration` | 27 | ✅ |
| **Разом** | **114** | ✅ |

---

## 10. LW6 — Налаштування CI/CD для проєкту (2026-11-30)

### Що зроблено
- **`MIA_API_4LR/Program.cs`**:
  - Додано читання змінної середовища `PORT` і налаштування `Kestrel.ListenAnyIP(parsedPort)` для Railway (без конфліктів із локальним `launchSettings.json` та `WebApplicationFactory`).
  - Увімкнено Swagger UI безумовно (доступний у Production).
  - Додано `GET /health` (`AllowAnonymous`).
- **`MIA_API_4LR/Dockerfile` та `.dockerignore`**: multi-stage build для `net10.0`.
- **`.github/workflows/deploy.yml`**: CI/CD workflow (`ubuntu-latest`, `.NET 10.0.x`, `restore`, `build`, запуск 87 unit-тестів `MIA_LW5.App.Tests` + `MIA_API_4LR.Tests.Unit`, деплой через `@railway/cli`). Інтеграційні тести з `Mongo2Go` винесено з CI через обмеження Ubuntu-раннерів, але локально всі 114 тестів працюють.
- **Git**: ініціалізовано репозиторій на гілці `main`, створено `.gitignore`.
- **UML Deployment Diagram**: `docs/deployment-diagram.drawio` та `docs/deployment-diagram.svg`.
- **Документація**: `README_LW6.md` (опис діаграми, покрокова інструкція для GitHub/Railway/Secrets, відповіді на 10 контрольних питань).


