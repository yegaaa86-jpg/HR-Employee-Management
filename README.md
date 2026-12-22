# Учёт работников организации

Клиент-серверная система учёта работников для HR-отдела на **C# (.NET 10 LTS)**:
- **Серверная часть**: веб-сервер **Kestrel / ASP.NET Core Web API**, построенный по принципам **Чистой архитектуры (`Domain` / `Application` / `Infrastructure` / `Api`)** и **SOLID**, с ORM **Entity Framework Core (PostgreSQL)**, документацией **Swagger UI**, защищённым взаимодействием только по **HTTPS** (самоподписанный SSL-сертификат + автоматический редирект с HTTP), аутентификацией по токену через **Middleware**, генерацией карточек работников в **`.docx` через `Aspose.Words`** по бинарному шаблону с элементами управления содержимым из БД и развёртыванием в **Docker Compose** на **Ubuntu Server LTS (VMware)**.
- **Клиентская часть**: настольное приложение **Windows Forms (`net10.0-windows`, Windows 11)**, отвечающее исключительно за пользовательский интерфейс и взаимодействующее с сервером только по **HTTPS REST API**.

---

## Ключевые возможности

### Серверная часть (ASP.NET Core + EF Core + Docker)
- **Чистая архитектура и SOLID**:
  - `EmployeeAccounting.Domain` — доменные сущности (`Employee`, `Department`, `Position`, `Locality`, `DocumentTemplate`) и константы предметной области без внешних зависимостей.
  - `EmployeeAccounting.Application` — бизнес-правила, валидаторы (`EmployeeValidator`, `PhotoValidator`), DTO, интерфейсы репозиториев и генератора отчётов, сервисы `EmployeeService` и `LookupService`.
  - `EmployeeAccounting.Infrastructure` — `AppDbContext` (**EF Core + Npgsql**), миграции, репозитории, автоинициализатор БД (`EfDatabaseInitializer`), кроссплатформенный генератор демо-портретов и сервис построения отчётов **`AsposeWordReportGenerator`** (`Aspose.Words`).
  - `EmployeeAccounting.Api` — контроллеры REST API (`EmployeesController`, `LookupsController`), **Swagger / OpenAPI**, `HttpsEnforcementMiddleware`, `ApiTokenAuthenticationMiddleware`, автогенерация/загрузка самоподписанного X.509 SSL-сертификата.
- **Автосоздание БД и наполнение при первом старте веб-сервера**:
  - Автоматически создаёт базу PostgreSQL и применяет миграции EF Core (`Database.MigrateAsync()`).
  - Идемпотентно наполняет справочники подразделений (`departments.csv`), должностей (`positions.csv`) и населённых пунктов (`localities.csv`) из файлов `SeedData/`.
  - Сохраняет эталонный Word-шаблон `employee_card_template.docx` (с элементами управления содержимым — **Content Controls / `StructuredDocumentTag`**) в таблицу `document_templates` в бинарном виде (`BYTEA`).
- **Генерация `.docx` карточки работника (`Aspose.Words`)**:
  - Endpoint `GET /api/employees/{id}/document` загружает бинарный шаблон из PostgreSQL, заполняет все Content Controls данными сотрудника и встраивает его фотографию из БД (`BYTEA`).
- **Безопасность и контейнеризация (`docker compose`)**:
  - Любые обращения по HTTP (`8080`) автоматически перенаправляются (`307 Temporary Redirect`) на HTTPS (`8443`), незашифрованный HTTP не обслуживается.
  - Все endpoint'ы API защищены `ApiTokenAuthenticationMiddleware` (постоянное время сравнения токена из заголовка `X-Api-Token` / `Authorization: Bearer`).
  - В `docker-compose.yml` контейнер **PostgreSQL 17** работает исключительно во внутренней сети Docker `hr_internal` без публикации порта `5432` наружу хоста (доступен только контейнеру веб-сервера).

### Клиентская часть (Windows Forms, Windows 11)
- Отвечает только за UI и обмен с веб-сервером по **HTTPS REST API** (прямой доступ к БД отсутствует).
- **Форма 1 — «Список работников организации» (`EmployeeListForm`)**:
  - Таблица `DataGridView` строго в режиме **только чтение** (`ReadOnly = true`).
  - Поиск по ФИО (без учёта регистра, по нескольким словам), подразделению и периоду даты рождения (только «С», только «ПО» или оба).
  - Кнопки с программными векторными GDI+ иконками и `ToolTip`: **«Создать»**, **«Открыть / Редактировать»**, **«Сформировать DOCX»**, **«Удалить»**, **«Обновить список»**.
- **Форма 2 — «Карточка работника» (`EmployeeDetailForm`)**:
  - При создании открывается незаполненной; серверная валидация обязательных полей (`Фамилия`, `Имя`, `Отчество`, `Дата рождения`, `Место рождения`), форматов телефона и email, даты рождения, зарплаты и фотографии (форматы `JPG`/`JPEG`/`PNG`/`BMP`, лимит до **10 МБ**) с подсветкой полей через `ErrorProvider`.
  - Загрузка и удаление фотографии, кнопки **«Обновить из БД»**, **«Сформировать DOCX»**, **«Сохранить»**, **«Закрыть»**.

---

## Структура репозитория

```text
HR-Employee-Management/
├── EmployeeAccounting.sln
├── Dockerfile                            # Multi-stage сборка ASP.NET Core 10 LTS для Linux-контейнера
├── docker-compose.yml                    # Веб-сервер (HTTPS 8443, HTTP->HTTPS 8080) + закрытый внутри сети PostgreSQL 17
├── .env.example                          # Шаблон переменных окружения Docker Compose (без секретов)
├── src/Server/
│   ├── EmployeeAccounting.Domain/        # Сущности и константы предметной области
│   ├── EmployeeAccounting.Application/   # Сервисы бизнес-логики, валидаторы, DTO и интерфейсы
│   ├── EmployeeAccounting.Infrastructure/# EF Core DbContext, миграции, репозитории, Aspose.Words генератор .docx
│   └── EmployeeAccounting.Api/           # Kestrel HTTPS, Middleware токена и редиректа, контроллеры, Swagger, SeedData
├── EmployeeAccounting/                   # Desktop-клиент Windows Forms (только UI + HTTPS REST API клиент)
│   ├── appsettings.example.json          # Шаблон конфигурации клиента (HTTPS URL + токен)
│   ├── ApiClient/                        # EmployeeApiClient (HTTPS + SSL callback + X-Api-Token), загрузчик конфига
│   ├── DTOs/                             # Клиентские модели обмена с REST API
│   └── UI/                               # Формы списка и карточки, экспорт .docx, генератор GDI+ иконок, ToolTip
├── EmployeeAccounting.Tests/             # 43 автотеста xUnit (валидаторы, сервисы, Middleware, Aspose .docx, STA UI)
└── scripts/
    ├── deploy_docker_server.sh           # Авторазвёртывание Docker + Docker Compose на Ubuntu Server LTS
    ├── test_api_connection.ps1           # Проверка HTTPS 8443 и закрытости PostgreSQL 5432 с Windows 11
    ├── setup_postgres.sh                 # Вспомогательный скрипт установки автономного PostgreSQL
    └── test_db_connection.ps1            # Проверка TCP-порта
```

---

## Развёртывание серверной части (VMware + Ubuntu Server LTS + Docker Compose)

### Вариант А. Быстрый запуск из готовой экспортированной ВМ (`Ubuntu-HR-Postgres.ova`)

1. В **VMware Workstation Pro** откройте **File → Open...**, выберите `Ubuntu-HR-Postgres.ova`, укажите папку импорта вне репозитория и нажмите **Import**.
2. Включите виртуальную машину. Docker-контейнеры `hr_employees_postgres` и `hr_employees_api` запускаются автоматически (`restart: unless-stopped`).
3. На экране входа консоли Ubuntu отобразится текущий DHCP **IP-адрес ВМ** и адрес **Swagger UI** (`https://<IP_ВМ>:8443/swagger`). Консольный/SSH-логин ОС при необходимости: `ubuntu` / `ubuntu`.
4. Укажите `https://<IP_ВМ>:8443` и токен `ApiToken` (из сопроводительного файла к ВМ) в локальном `EmployeeAccounting/appsettings.json` на Windows 11 и запустите клиент.

### Вариант Б. Развёртывание на чистой Ubuntu Server LTS с нуля

1. Склонируйте репозиторий на виртуальной машине Ubuntu Server LTS:
   ```bash
   git clone https://github.com/yegaaa86-jpg/HR-Employee-Management.git
   cd HR-Employee-Management
   ```
2. Запустите скрипт автоматического развёртывания Docker Compose, передав пароль БД и статический API-токен:
   ```bash
   sudo bash scripts/deploy_docker_server.sh '<ПАРОЛЬ_БД>' '<СЕКРЕТНЫЙ_API_ТОКЕН>'
   ```
   Скрипт установит Docker и Docker Compose, отключит хостовый PostgreSQL (если был установлен), создаст локальный `.env` (игнорируется Git), соберёт образы и поднимет контейнеры. При первом старте контейнер `api` автоматически создаст базу в контейнере `postgres` через миграции EF Core, загрузит справочники из CSV и бинарный шаблон `.docx` с Content Controls.
3. Страница документации всех endpoint'ов **Swagger UI** будет доступна по адресу:
   `https://<IP_ВМ>:8443/swagger` *(запросы на `http://<IP_ВМ>:8080` автоматически перенаправляются на HTTPS `8443`, а порт PostgreSQL `5432` изолирован внутри сети Docker и не виден снаружи хоста).*

---

## Настройка и запуск Desktop-клиента (Windows 11)

Требуется [.NET 10 SDK (LTS)](https://dotnet.microsoft.com/download/dotnet/10.0) на Windows 11.

1. Создайте локальный файл конфигурации клиента из шаблона (файл `appsettings.json` исключён через `.gitignore`):
   ```powershell
   Copy-Item EmployeeAccounting\appsettings.example.json EmployeeAccounting\appsettings.json
   ```
2. Укажите в `EmployeeAccounting\appsettings.json` HTTPS-адрес вашего сервера и токен (совпадающий с `API_AUTH_TOKEN` в `.env` на сервере):
   ```json
   {
     "Api": {
       "BaseUrl": "https://192.168.X.X:8443",
       "ApiToken": "<ВАШ_СЕКРЕТНЫЙ_API_ТОКЕН>",
       "AllowSelfSignedCertificate": true,
       "PinnedCertificateThumbprint": "",
       "TimeoutSeconds": 30
     }
   }
   ```
3. Проверьте сетевую доступность HTTPS-сервера и изоляцию БД, прогоните автотесты и запустите клиент:
   ```powershell
   .\scripts\test_api_connection.ps1
   dotnet build EmployeeAccounting.sln
   dotnet test EmployeeAccounting.sln
   dotnet run --project EmployeeAccounting
   ```
