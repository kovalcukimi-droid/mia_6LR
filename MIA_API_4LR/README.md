# Coworking Booking API — LW4 (варіант 14)

Трирівнева архітектура RESTful API на ASP.NET Core:

```
Client → Controller → Service → Repository → MongoDB
```

- **Controller** — приймає HTTP-запит, перевіряє DTO, викликає сервіс, повертає HTTP-код.
- **Service** — бізнес-логіка варіанта 14: бронювання, розрахунок вартості, скасування.
- **Repository** — лише CRUD-операції з колекціями MongoDB.

Додатково: DI, DTO + AutoMapper, JWT + Refresh Token, рольова авторизація (User/Admin).

> Покрокова інструкція з перевірки всіх сценаріїв — у [`../TESTING.md`](../TESTING.md).

## Швидкий старт

Потрібні два процеси — MongoDB і API (у двох окремих вікнах термінала).

### 1. MongoDB

Потрібен запущений MongoDB на `mongodb://localhost:27017`.

Якщо встановлено як службу Windows — вона стартує автоматично. Перевірка:

```powershell
Get-Service MongoDB
```

Портативний варіант (без інсталяції) вже розпакований у `D:\lab_code\tools\mongodb`,
дані — у `D:\lab_code\tools\mongodb-data`:

```powershell
D:\lab_code\tools\start-mongodb.cmd
```

> MongoDB запускається у окремому вікні. Поки воно відкрите — база доступна на
> `mongodb://127.0.0.1:27017`. Після перезавантаження комп'ютера запустіть скрипт знову.

### 2. Запуск API

```powershell
cd D:\lab_code\lab_code\MIA_4LR\MIA_API_4LR
dotnet run
```

Swagger UI: <http://localhost:5135/swagger>

При першому запуску створюються індекси, тестові резиденти, робочі зони та користувачі.

> **AutoMapper:** версія 15.1.4 у логах пише попередження про відсутність ліцензійного
> ключа. Для навчального/development-використання це дозволено і не впливає на роботу.

## Тестові користувачі

| Роль | Email | Пароль |
|---|---|---|
| Admin | `admin@coworking.local` | `Admin123!` |
| User | `user@coworking.local` | `User123!` |

Отримати токен: `POST /api/auth/login`, потім у Swagger натиснути **Authorize** і вставити `accessToken`.

## Ендпоінти

| Метод | Шлях | Доступ | Опис |
|---|---|---|---|
| POST | `/api/auth/register` | анонім | Реєстрація (роль User) |
| POST | `/api/auth/login` | анонім | Вхід, пара access/refresh |
| POST | `/api/auth/refresh` | анонім | Оновлення пари токенів |
| GET | `/api/residents` | User/Admin | Список резидентів |
| GET | `/api/residents/{id}` | User/Admin | Резидент за Id |
| POST | `/api/residents` | User/Admin | Створити резидента |
| PUT | `/api/residents/{id}` | User/Admin | Оновити резидента |
| DELETE | `/api/residents/{id}` | **Admin** | Видалити резидента |
| GET | `/api/workspaces` | User/Admin | Список зон |
| GET | `/api/workspaces/{id}` | User/Admin | Зона за Id |
| POST | `/api/workspaces` | **Admin** | Створити зону |
| PUT | `/api/workspaces/{id}` | **Admin** | Оновити зону |
| DELETE | `/api/workspaces/{id}` | **Admin** | Видалити зону |
| GET | `/api/bookings` | User/Admin | Список бронювань |
| GET | `/api/bookings/{id}` | User/Admin | Бронювання за Id |
| POST | `/api/bookings` | User/Admin | **Задача 1**: створити заявку |
| PUT | `/api/bookings/{id}/confirm` | User/Admin | **Задача 2**: підтвердити + розрахунок |
| PUT | `/api/bookings/{id}/cancel` | User/Admin | **Задача 3**: скасувати + компенсація |
| GET | `/api/bookings/statistics?from=&to=` | **Admin** | LW5: статистика бронювань (LINQ-агрегації) |
| GET | `/api/bookings/residents/{residentId}/summary` | User/Admin | LW5: зведення по резиденту |
| DELETE | `/api/bookings/{id}` | **Admin** | Видалити бронювання |

## Бізнес-правила (варіант 14)

### 1. Створення заявки
- зона активна (`IsActive == true`);
- час початку в майбутньому, тривалість ≥ 60 хв і кратна 30;
- кількість гостей ≤ `MaxCapacity`;
- інтервал не перетинається з підтвердженими або активними (у межах 15-хв вікна) бронями;
- статус `Pending`, слот блокується на 15 хвилин.

### 2. Підтвердження та розрахунок
- лише `Pending`, 15-хвилинне вікно не минуло;
- `години × погодинний тариф`;
- знижка 20%, якщо ≥ 8 годин **або** резидент Premium;
- для переговорної кімнати з гостями > 6 — збір за прибирання 200 грн;
- статус `Confirmed`, сума фіксується.

### 3. Скасування
- лише `Confirmed`;
- > 24 год до початку — повернення 100%;
- < 24 год — штраф 50%, решта повертається;
- статус `Cancelled`, слот звільняється.

## Структура проєкту

```
MIA_API_4LR/
├─ Controllers/        тонкі контролери
├─ Services/           бізнес-логіка (I*Service + *Service)
├─ Repositories/       доступ до MongoDB (IRepository<T> + MongoRepository<T>)
├─ Models/             документи MongoDB (BSON-атрибути, ObjectId)
├─ DTOs/               Create/Update/Response DTO
├─ Mapping/            профіль AutoMapper
├─ Data/               MongoDbContext, MongoDbInitializer (індекси + сідинг)
├─ Settings/           MongoDbSettings, JwtSettings
├─ Common/             Result<T>, мапінг у HTTP
└─ Program.cs          DI, JWT, Swagger
```

## Перевірка сценаріїв у Swagger

1. `POST /api/auth/login` з `admin@coworking.local` / `Admin123!`.
2. Authorize → вставити `accessToken`.
3. `GET /api/residents` і `GET /api/workspaces` — скопіювати `id`.
4. `POST /api/bookings`:
   ```json
   {
     "residentId": "<id резидента>",
     "workspaceId": "<id кімнати>",
     "startTime": "2026-12-01T10:00:00Z",
     "durationMinutes": 120,
     "numberOfGuests": 8
   }
   ```
5. `PUT /api/bookings/{id}/confirm` — перевірити розрахунок.
6. `PUT /api/bookings/{id}/cancel` — перевірити повернення.
7. Помилкові сценарії: неіснуючий `residentId` → 404; зайнятий інтервал → 409; тривалість 45 хв → 400.
8. Без токена → 401; `user@coworking.local` на `DELETE /api/workspaces/{id}` → 403.
