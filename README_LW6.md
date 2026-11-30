# LW6 — Налаштування CI/CD для проєкту (Варіант 14, Ковальчук Роман)

Лабораторна робота №6 базується на проєкті LW4/LW5 (**Coworking Booking API**, `MIA_LW5.slnx`, `.NET 10`).

---

## 1. Що підготовлено в коді та репозиторії

- **`MIA_API_4LR/Program.cs`**:
  - Налаштовано прослуховування порту зі змінної середовища `PORT` (`Environment.GetEnvironmentVariable("PORT")`), яку автоматично передає Railway (`options.ListenAnyIP(parsedPort)`). Якщо `PORT` не задано (локальний запуск або тести `WebApplicationFactory`), використовується стандартна конфігурація.
  - Увімкнено Swagger UI (`app.UseSwagger()` + `app.UseSwaggerUI()`) безумовно, включно з Production-середовищем на Railway (`/swagger`).
  - Додано анонімний health-ендпойнт `GET /health` для швидкої перевірки стану сервісу.
- **`MIA_API_4LR/Dockerfile` та `MIA_API_4LR/.dockerignore`**:
  - Multi-stage збірка на образах `mcr.microsoft.com/dotnet/sdk:10.0` та `mcr.microsoft.com/dotnet/aspnet:10.0` гарантує коректну збірку `net10.0` на Railway.
- **`.github/workflows/deploy.yml`**:
  - Автоматичний CI/CD пайплайн на кожен `push` у гілку `main` (та ручний запуск `workflow_dispatch`):
    1. `actions/checkout@v4` — завантаження коду.
    2. `actions/setup-dotnet@v4` (`dotnet-version: 10.0.x`) — встановлення .NET 10 SDK.
    3. `dotnet restore MIA_LW6.slnx` — відновлення залежностей.
    4. `dotnet build MIA_LW6.slnx --configuration Release --no-restore` — збірка рішення.
    5. `Run tests` — запуск 87 unit-тестів (`MIA_LW5.App.Tests` — 54 тести + `MIA_API_4LR.Tests.Unit` — 33 тести). Якщо хоча б один тест падає, деплой на Railway не виконується.
       *(Примітка: інтеграційні тести `MIA_API_4LR.Tests.Integration` на базі `Mongo2Go` не запускаються в стандартному `ubuntu-latest` раннері GitHub Actions згідно з приміткою методички, але повністю працюють локально через `dotnet test MIA_LW6.slnx`).*
    6. `npm i -g @railway/cli` та `railway up --service ${{ secrets.RAILWAY_SERVICE_ID }} --ci` з токеном `RAILWAY_TOKEN`.
- **`.gitignore` та Git**:
  - Ініціалізовано Git-репозиторій на гілці `main`, додано `.gitignore` для .NET (`bin/`, `obj/`, `.vs/`, `TestResults/`).
- **UML Deployment Diagram**:
  - [`docs/deployment-diagram.drawio`](docs/deployment-diagram.drawio) — редагована діаграма для draw.io.
  - [`docs/deployment-diagram.svg`](docs/deployment-diagram.svg) — векторне зображення для перегляду та вставки у звіт.

---

## 2. Опис UML Deployment Diagram (Завдання 1)

Діаграма моделює фізичну архітектуру та процес безперервної інтеграції й розгортання (CI/CD) системи **Coworking Booking API**:

1. **Вузол `<<device>> Developer Workstation`** — робоча станція розробника:
   - `<<artifact>> MIA_LW6.slnx` — вихідний код API (`MIA_API_4LR`), консольного застосунку (`MIA_LW5.App`) і тестових проєктів (`MIA_LW5.App.Tests`, `MIA_API_4LR.Tests.Unit`, `MIA_API_4LR.Tests.Integration`).
   - `<<component>> Git CLI / IDE` — середовище розробки та клієнт контролю версій, який відправляє коміти до GitHub через HTTPS (`git push`).
2. **Вузол `<<cloud>> GitHub`** — хмарний сервіс хостингу коду та CI/CD:
   - `<<execution environment>> GitHub Repository (main)` — центральний репозиторій із файлом опису пайплайна `<<artifact>> .github/workflows/deploy.yml`.
   - `<<execution environment>> GitHub Actions Runner (ubuntu-latest)` — ізольований віртуальний раннер, що запускається за подією `on: push [main]` і містить:
     - `<<component>> .NET 10 SDK` — виконує `dotnet restore` та `dotnet build --configuration Release`;
     - `<<component>> xUnit Runner` — запускає 87 unit-тестів як обов'язковий quality gate перед розгортанням;
     - `<<component>> Railway CLI` — виконує команду `railway up --ci` із секретом `RAILWAY_TOKEN`.
3. **Вузол `<<cloud>> Railway Cloud Platform`** — хмарна PaaS-платформа розгортання:
   - `<<execution environment>> Docker Container (aspnet:10.0)` — контейнер виконання ASP.NET Core застосунку:
     - `<<artifact>> MIA_API_4LR.dll + Dockerfile` — скомпільований застосунок;
     - `<<component>> Kestrel Web Server (0.0.0.0:$PORT)` — веб-сервер, що приймає HTTP-запити на порту зі змінної `PORT`;
     - `<<component>> Coworking Booking REST API` — бізнес-логіка (Controller → Service → Repository), JWT/RBAC, Swagger UI (`/swagger`) та `/health`;
     - змінні середовища (`PORT`, `MongoDb__*`, `Jwt__*`, `AllowedHosts`).
   - `<<execution environment>> MongoDB Service / Atlas` — сервіс бази даних із `<<database>> MongoDB (coworking_lw4)` (колекції `users`, `residents`, `workspaces`, `bookings`), з яким API взаємодіє за протоколом MongoDB Wire Protocol (TCP/TLS).
4. **Вузол `<<device>> Client Browser`** — клієнтський пристрій користувача або тестувальника, що містить `<<component>> Swagger UI / HTTP Client` та звертається до API по HTTPS (REST/JSON).

---

## 3. Кроки для розгортання на GitHub і Railway (Завдання 2 і 3)

### Крок 1. Завантаження коду на GitHub
1. Створіть новий репозиторій на GitHub (наприклад, `MIA_LW6_Coworking`).
2. Виконайте в корені проєкту:
   ```powershell
   git add .
   git commit -m "LW6: prepare API for Railway and GitHub Actions CI/CD"
   git remote add origin https://github.com/<ваш-логін>/<ваш-репозиторій>.git
   git push -u origin main
   ```

### Крок 2. Розгортання на Railway (Завдання 2)
1. Увійдіть на [railway.app](https://railway.app) через GitHub.
2. Натисніть **New Project → Deploy from GitHub repo** і виберіть ваш репозиторій.
3. У налаштуваннях сервісу API (**Settings → Source → Add Root Directory**) вкажіть `/MIA_API_4LR` (там лежать `MIA_API_4LR.csproj` і `Dockerfile`).
4. Додайте базу даних MongoDB у цей самий проєкт Railway (**+ New → Database → Add MongoDB**) або використайте рядок підключення MongoDB Atlas.
5. Перейдіть на вкладку **Variables → Raw Editor** сервісу API та додайте змінні (зверніть увагу на подвійне підкреслення `__` для секцій `appsettings.json`):
   ```env
   MongoDb__ConnectionString=<рядок підключення MongoDB з Railway або Atlas>
   MongoDb__DatabaseName=coworking_lw4
   Jwt__Secret=MIA_API_4LR-super-secret-key-production-min-32-chars
   Jwt__Issuer=MIA_API_4LR
   Jwt__Audience=MIA_API_4LR_Client
   Jwt__AccessTokenMinutes=15
   Jwt__RefreshTokenDays=7
   AllowedHosts=*
   ```
6. Натисніть **Update Variables** та **Deploy**. Дочекайтеся статусу **Active**.
7. У **Settings → Networking** натисніть **Generate Domain** та відкрийте:
   - `https://<ваш-домен>.up.railway.app/health`
   - `https://<ваш-домен>.up.railway.app/swagger`

### Крок 3. Підключення GitHub Actions CI/CD (Завдання 3)
1. У Railway відкрийте **Project Settings → Tokens**, створіть токен (Environment: `production`) і скопіюйте його значення.
2. Скопіюйте `RAILWAY_SERVICE_ID` (з вкладки **Variables → Variables added by Railway** або з URL сервісу).
3. У репозиторії GitHub перейдіть у **Settings → Secrets and variables → Actions → New repository secret** і додайте два секрети:
   - `RAILWAY_TOKEN`
   - `RAILWAY_SERVICE_ID`
4. У Railway в **Settings → Source** увімкніть перемикач **Wait for CI**, щоб Railway чекав успішного завершення GitHub Actions перед деплоєм.
5. У вкладці **Actions** на GitHub перезапустіть останній workflow (або зробіть новий push у `main`). Переконайтеся, що всі кроки (`Restore`, `Build`, `Run tests`, `Deploy to Railway`) зелені.

### Крок 4. Перевірка захисту від регресій
1. Тимчасово змініть очікуване значення в будь-якому unit-тесті (наприклад, у `MIA_LW5.App.Tests` або `MIA_API_4LR.Tests.Unit`), закомітьте і запуште в `main`.
2. Переконайтеся в GitHub Actions, що крок `Run tests` завершився помилкою, а крок `Deploy to Railway` не запустився.
3. Поверніть правильне значення в тесті, закомітьте і запуште — пайплайн пройде тести й оновить сервіс на Railway.

---

## 4. Відповіді на контрольні питання

1. **Що таке CI/CD і які його основні переваги?**
   CI (Continuous Integration) — регулярна інтеграція змін коду в спільну гілку з автоматичною збіркою та тестуванням. CD (Continuous Delivery / Deployment) — автоматизоване доставлення та розгортання перевіреного коду на сервер. Переваги: швидке виявлення помилок, захист від регресій, скорочення часу виходу релізів, відсутність ручних помилок під час деплою.
2. **Які інструменти можна використовувати для налаштування CI/CD?**
   GitHub Actions, GitLab CI/CD, Jenkins, Azure DevOps Pipelines, CircleCI, TeamCity, Bitbucket Pipelines.
3. **Що таке Deployment Diagram і як вона допомагає в процесі розгортання?**
   Deployment Diagram — UML-діаграма фізичної архітектури, яка показує апаратні/хмарні вузли, середовища виконання, артефакти, компоненти та мережеві зв'язки між ними. Вона допомагає візуалізувати інфраструктуру, залежності та точки інтеграції.
4. **Як налаштувати GitHub Actions для автоматичного тестування і деплою проєкту?**
   Створити YAML-файл у `.github/workflows/deploy.yml`, задати тригер (`on: push: branches: [main]`), описати `jobs` та `steps` (checkout, setup SDK, restore, build, test, deploy через CLI з використанням GitHub Secrets).
5. **Які кроки потрібно виконати для розгортання проєкту на віддаленому сервері Railway?**
   Налаштувати порт із `PORT` у `Program.cs`, розмістити код у GitHub, створити проєкт у Railway з GitHub-репозиторію, вказати Root Directory (для Solution), задати змінні середовища (`Variables`) і згенерувати публічний домен (`Networking`).
6. **Як додати етап автоматичного тестування в CI/CD pipeline?**
   Додати крок запуску тестів (`dotnet test --configuration Release --no-build`) у YAML-файл workflow перед кроком деплою. При падінні будь-якого тесту runner повертає ненульовий код виходу і зупиняє пайплайн.
7. **Що таке pipelines в контексті CI/CD і як вони працюють?**
   Pipeline (конвеєр) — послідовність автоматизованих етапів (stages/jobs/steps), через які проходить код від коміту до продакшну (збірка → тестування → пакування → розгортання).
8. **Що таке environment variables і як їх використовувати в CI/CD процесах?**
   Environment variables (змінні середовища) — пари ключ-значення, що передаються процесу на рівні ОС або контейнера для конфігурації без зміни коду (в ASP.NET Core вкладені секції `appsettings.json` передаються через `__`, наприклад `Jwt__Secret`).
9. **Як можна забезпечити безпеку секретів (наприклад, токенів доступу) в CI/CD процесах?**
   Зберігати чутливі дані не в коді, а в зашифрованому сховищі платформи (GitHub Actions Secrets, Railway Variables), обмежувати права токенів, маскувати їх у логах і регулярно ротувати.
10. **Які є кращі практики для налаштування CI/CD в проєктах розробки програмного забезпечення?**
    Швидкі та надійні unit-тести перед деплоєм, ідемпотентні скрипти збірки, використання Docker/фіксованих версій SDK, зберігання конфігурації через змінні середовища, захист гілки `main`, автоматичний rollback або блокування деплою при падінні тестів.
