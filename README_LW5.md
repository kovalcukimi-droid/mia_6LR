# LW5 — Автоматизоване тестування ПЗ (варіант 14)

Лабораторна робота виконується поверх LW4 (трирівневий API бронювання коворкінгу).
Усі тестові проєкти підключені до основного коду через `ProjectReference`.

| Завдання | Проєкт | Що перевіряється |
|---|---|---|
| 1. Unit-тести класу | `MIA_LW5.App` + `MIA_LW5.App.Tests` | `CurrencyConverter` (варіант 14) |
| 2. Unit-тести сервісу (Moq) | `MIA_API_4LR.Tests.Unit` | `BookingService` + нові LINQ-агрегації |
| 3. TDD | `MIA_LW5.App/Services/NumberParser.cs` | варіант 14 + 5 = 19 → `NumberParser` |
| 4. Інтеграційні тести | `MIA_API_4LR.Tests.Integration` | `BookingsController` + `AuthController` на Mongo2Go |

## Структура рішення

```
MIA_LW5.slnx
├─ MIA_API_4LR/                      основний вебпроєкт LW4 (net10.0)
├─ MIA_LW5.App/                      консольний застосунок
│  ├─ Services/CurrencyConverter.cs  Завдання 1 (варіант 14)
│  ├─ Services/NumberParser.cs       Завдання 3 (варіант 19, TDD)
│  └─ Program.cs                     демонстраційний запуск
├─ MIA_LW5.App.Tests/                xUnit: завдання 1 і 3
│  ├─ Services/CurrencyConverterTests.cs
│  ├─ Services/NumberParserTests.cs
│  └─ Services/InvalidConversionCases.cs (ClassData)
├─ MIA_API_4LR.Tests.Unit/           xUnit + Moq: завдання 2
│  ├─ Infrastructure/TestMapper.cs
│  ├─ Infrastructure/TestData.cs
│  └─ Services/CreateBookingTests.cs, ConfirmBookingTests.cs,
│     CancelBookingTests.cs, BookingStatisticsTests.cs
├─ MIA_API_4LR.Tests.Integration/    xUnit + WebApplicationFactory + Mongo2Go: завдання 4
│  ├─ Infrastructure/CoworkingApiFactory.cs
│  ├─ Infrastructure/IntegrationTestBase.cs
│  └─ Controllers/BookingsControllerTests.cs, AuthControllerTests.cs
└─ TDD_LOG.md                        історія Red → Green → Refactor
```

## Запуск

```powershell
# усі тести
cd D:\lab_code\lab_code\MIA_5LR
dotnet test MIA_LW5.slnx

# окремі рівні
dotnet test MIA_LW5.App.Tests\MIA_LW5.App.Tests.csproj
dotnet test MIA_API_4LR.Tests.Unit\MIA_API_4LR.Tests.Unit.csproj
dotnet test MIA_API_4LR.Tests.Integration\MIA_API_4LR.Tests.Integration.csproj

# консольна демонстрація
dotnet run --project MIA_LW5.App
```

Для інтеграційних тестів **не потрібен** запущений MongoDB: `Mongo2Go` сам піднімає
тимчасовий `mongod` на вільному порту (пакет `Mongo2Go 5.0.0`, MongoDB 8.0.26).

## Завдання 1 — `CurrencyConverter`

Клас містить шість публічних методів (зокрема перевантажений `Convert`): `GetCurrency`,
`FindCurrency`, `Convert(amount, rate)`, `Convert(amount, from, to)`, `ConvertToUah`,
`FormatAmount`, а також валідацію в конструкторі `CurrencyInfo`.

Покриття обов'язкових категорій `Assert`:

| Категорія | Приклад тесту |
|---|---|
| значення (`Equal`, `NotEqual`) | `Convert_WithPositiveRate_ReturnsProductRoundedToKopecks` |
| булеві умови (`True`, `False`) | `Convert_WithZeroAmount_ReturnsZero`, `FindCurrency_WithUnknownCode_ReturnsNull` |
| винятки (`Throws<T>`) | `Convert_WithNegativeAmount_ThrowsArgumentException` |
| референси (`Same`, `NotSame`, `Null`, `NotNull`) | `GetCurrency_WithDifferentLetterCase_ReturnsSameCachedInstance` |
| рядки (`Contains`, `StartsWith`, `Matches`) | `FormatAmount_ReturnsAmountWithCurrencyCode` |
| діапазони (`InRange`, `NotInRange`) | `Convert_WithPositiveRate_ReturnsProductRoundedToKopecks` |

Способи параметризації:

| Атрибут | Тест |
|---|---|
| `[Fact]` | `CurrencyInfo_WithInvalidCode_ThrowsArgumentException` |
| `[Theory]` + `[InlineData]` | `ConvertToUah_WithKnownCurrency_ReturnsExpectedAmount` |
| `[Theory]` + `[MemberData]` | `Convert_BetweenCurrencies_UsesCrossRate` (`CrossConversionCases`) |
| `[Theory]` + `[ClassData]` | `Convert_WithInvalidArguments_ThrowsExpectedException` (`InvalidConversionCases`) |

## Завдання 2 — `BookingService` + Moq

Сервіс розширено двома методами з LINQ-агрегацією та валідацією:

- `GetStatisticsAsync(from, to)` — кількість бронювань за статусами, виручка,
  середній чек, середня тривалість, відсоток скасувань, найпопулярніша зона
  (`GroupBy` / `Sum` / `Average` / `Count` / `OrderByDescending`);
  некоректний період (`from > to`) → `Result` з `ErrorType.Validation`;
- `GetResidentSummaryAsync(residentId)` — витрати, повернення, улюблена зона,
  останнє бронювання резидента; `null` → `ArgumentNullException`,
  порожній рядок → `ArgumentException`, відсутній резидент → `NotFound`.

Нові endpoint-и:

| Метод | Маршрут | Доступ |
|---|---|---|
| `GET` | `/api/bookings/statistics?from=&to=` | `Admin` |
| `GET` | `/api/bookings/residents/{residentId}/summary` | будь-який авторизований |

Тести (`MIA_API_4LR.Tests.Unit`, 33 тести) використовують `Mock<IRepository>` з
`MockBehavior.Strict`, тому будь-який зайвий виклик репозиторію призводить до падіння.
Перевіряється:

- бізнес-правила створення (активність зони, час у майбутньому, кратність 30 хв,
  місткість, перетин інтервалів) і коди `Validation` / `Conflict` / `NotFound`;
- розрахунок вартості підтвердження (години × тариф, знижка 20% за повний день або
  преміум-резидента, +200 грн за прибирання переговорної кімнати при > 6 гостей);
- компенсація при скасуванні (100% за > 24 год, штраф 50% інакше, межа рівно 24 год);
- агрегації на порожніх і змішаних колекціях, валідація аргументів;
- `Verify(...)` — факт виклику `GetAllAsync`, `CreateAsync`, `UpdateAsync`,
  `HasOverlappingBookingAsync` та відсутність зайвих звернень до БД.

## Завдання 3 — TDD

Варіант 14 + 5 = **19 → `NumberParser`** (`ParseInt`, `ParseDouble`, `TryParseInt`).
Виконано 3 повні цикли Red → Green → Refactor, історія з реальними результатами
`dotnet test` — у [`TDD_LOG.md`](TDD_LOG.md).

## Завдання 4 — інтеграційні тести

- `WebApplicationFactory<Program>` піднімає справжній HTTP-конвеєр
  `HttpClient → Controller → Service → Repository → MongoDB`.
- `Mongo2Go` (`MongoDbRunner.Start`) запускає тимчасовий `mongod`; реєстрації
  `IMongoClient` та `IOptions<MongoDbSettings>` підміняються в `ConfigureTestServices`.
- Ізоляція: перед кожним тестом база `coworking_lw5_integration` видаляється
  (`DropDatabaseAsync`) і заново ініціалізується сідингом та індексами.
- Перевіряються успішні сценарії (`200`, `201`, `204`), помилки валідації (`400`),
  відсутні ресурси (`404`), конфлікти стану (`409`), авторизація (`401`, `403`)
  та фактичне збереження/оновлення/видалення документів у тестовій БД.

## Результати

| Проєкт | Тестів | Статус |
|---|---|---|
| `MIA_LW5.App.Tests` | 54 | ✅ |
| `MIA_API_4LR.Tests.Unit` | 33 | ✅ |
| `MIA_API_4LR.Tests.Integration` | 27 | ✅ |
| **Разом** | **114** | ✅ |
