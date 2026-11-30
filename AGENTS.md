# AGENTS.md

Перед будь-якою роботою прочитай `CONTEXT.md` у корені цієї теки — там повний контекст
LW4 (варіант 14, бронювання коворкінгу) і LW5 (автоматизоване тестування ПЗ).

Коротко:
- Робоча тека `MIA_6LR`, solution `MIA_LW6.slnx`, усі проєкти — `net10.0`.
- Основний API: `MIA_API_4LR` — Controller → Service → Repository → MongoDB,
  DTO + AutoMapper, JWT + Refresh Token + RBAC.
- LW5:
  - `MIA_LW5.App` — `Services/CurrencyConverter` (варіант 14) і `Services/NumberParser` (TDD, 14+5=19);
  - `MIA_LW5.App.Tests` — xUnit (Assert-категорії, Fact/InlineData/MemberData/ClassData);
  - `MIA_API_4LR.Tests.Unit` — Moq-тести `BookingService` + LINQ-агрегації;
  - `MIA_API_4LR.Tests.Integration` — `WebApplicationFactory` + `Mongo2Go`.
- Запуск тестів: `dotnet test MIA_LW6.slnx` (114 тестів; зовнішній MongoDB не потрібен).
- Деталі виконання LW5 — `README_LW5.md`, журнал TDD — `TDD_LOG.md`, LW6 — `README_LW6.md`.
- Мова спілкування та повідомлень API: українська.
