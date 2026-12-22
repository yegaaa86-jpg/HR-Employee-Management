# Учёт работников организации (Этап I)

Настольное приложение (Desktop-клиент) для HR-отдела на **C# / Windows Forms (.NET 10 LTS)** с прямым подключением к **PostgreSQL**, развёрнутому на виртуальной машине **Ubuntu Server LTS (VMware Workstation Pro)**.

> В репозитории полностью реализован **I этап (обязательный)** задания (разработка велась в ветке `Develop` и слита в `main`; без компонентов II этапа: ASP.NET Core, EF Core, Docker, React и Aspose).

---

## Возможности приложения

- **Список работников организации (`EmployeeListForm`)**:
  - Отображение перечня работников в таблице `DataGridView` строго в режиме **только чтение** (редактирование прямо в таблице запрещено).
  - Поиск и фильтрация:
    - по **ФИО** (частичное совпадение без учёта регистра по фамилии, имени и отчеству, поддержка нескольких слов);
    - по **подразделению** (включая пункт «Все подразделения»);
    - по **периоду даты рождения** (можно задать только дату «С», только дату «ПО», обе даты или не задавать вовсе).
  - Создание, открытие/редактирование (кнопкой или двойным кликом по строке), удаление с подтверждением, обновление списка.
- **Карточка работника (`EmployeeDetailForm`)**:
  - При создании открывается **незаполненной**; сохранение невозможно без обязательных полей (`Фамилия`, `Имя`, `Отчество`, `Дата рождения`, `Место рождения`).
  - Выбор `Места рождения`, `Должности` и `Подразделения` из справочных таблиц PostgreSQL.
  - Валидация формата **телефонного номера**, **email** (регулярное выражение + `System.Net.Mail.MailAddress`), даты рождения (не в будущем) и зарплаты (неотрицательное значение).
  - Загрузка и удаление **фотографии** работника с хранением в PostgreSQL (`BYTEA`), проверкой формата (`JPG`, `JPEG`, `PNG`, `BMP`, включая проверку бинарной сигнатуры файла) и строгим ограничением размера **до 10 МБ**.
  - Кнопка **«Обновить из БД»** для повторного заполнения полей актуальными значениями из PostgreSQL.
  - Все кнопки снабжены чёткими программными GDI+ иконками, текстовыми подписями и всплывающими подсказками (`ToolTip`).

---

## Требования к окружению

### Клиент (Windows 11)
- Windows 11 (x64)
- [.NET 10 SDK (LTS)](https://dotnet.microsoft.com/download/dotnet/10.0) (целевая платформа `net10.0-windows`)
- Сетевой доступ к виртуальной машине с PostgreSQL по TCP-порту `5432`

### Сервер БД (виртуальная машина)
- **VMware Workstation Pro** (бесплатна для личного/коммерческого использования после регистрации на [Broadcom Support Portal](https://support.broadcom.com/))
- **Ubuntu Server 26.04.1 LTS** (актуальная LTS-версия)
- **PostgreSQL** (`postgresql`, `postgresql-contrib`)

---

## Архитектура и структура проекта (SOLID / SRP)

Код разделён на независимые слои с инъекцией зависимостей через конструкторы (`Program.cs` выступает точкой сборки зависимостей):

```text
HR-Employee-Management/
├── EmployeeAccounting.sln
├── EmployeeAccounting/
│   ├── Program.cs                        # Точка входа, загрузка конфига, автоинициализация БД, DI-сборка
│   ├── appsettings.example.json          # Шаблон конфигурации подключения (в Git, без паролей)
│   ├── appsettings.json                  # Локальный конфиг с реальным IP и паролем (в .gitignore!)
│   ├── Models/                           # Доменные сущности
│   │   ├── Department.cs
│   │   ├── Position.cs
│   │   ├── Locality.cs
│   │   └── Employee.cs
│   ├── DTOs/                             # Объекты переноса данных
│   │   ├── EmployeeListItemDto.cs        # Строка таблицы списка (без загрузки BYTEA-фото)
│   │   ├── EmployeeFilterDto.cs          # Критерии поиска и фильтрации
│   │   └── EmployeeEditDto.cs            # Данные формы создания/редактирования
│   ├── DAL/                              # Слой доступа к данным (Npgsql + параметризованный SQL)
│   │   ├── DatabaseSettings.cs
│   │   ├── DatabaseConfigurationLoader.cs
│   │   ├── ConfigurationMissingException.cs
│   │   ├── IDbConnectionFactory.cs / NpgsqlConnectionFactory.cs
│   │   ├── IDatabaseInitializer.cs / DatabaseInitializer.cs
│   │   ├── CsvSeedReader.cs
│   │   ├── ILookupRepository.cs / LookupRepository.cs
│   │   └── IEmployeeRepository.cs / EmployeeRepository.cs
│   ├── BLL/                              # Слой бизнес-логики и валидации
│   │   ├── ValidationConstants.cs
│   │   ├── ValidationResult.cs
│   │   ├── IPhotoValidator.cs / PhotoValidator.cs
│   │   ├── IEmployeeValidator.cs / EmployeeValidator.cs
│   │   ├── ILookupService.cs / LookupService.cs
│   │   └── IEmployeeService.cs / EmployeeService.cs
│   ├── UI/                               # Слой пользовательского интерфейса (Windows Forms)
│   │   ├── EmployeeListForm.cs           # Форма общего списка работников
│   │   ├── EmployeeDetailForm.cs         # Форма детальной карточки работника
│   │   ├── ButtonIconFactory.cs          # Генерация векторных GDI+ иконок кнопок и заглушки фото
│   │   ├── UiControlHelper.cs            # Единый стиль кнопок, иконок и ToolTip
│   │   └── UiErrorHelper.cs              # Локализованные сообщения об ошибках БД и сети
│   └── SeedData/                         # UTF-8 CSV-справочники (CopyToOutputDirectory=PreserveNewest)
│       ├── departments.csv
│       ├── positions.csv
│       └── localities.csv
└── scripts/
    ├── setup_postgres.sh                 # Автонастройка PostgreSQL на Ubuntu Server LTS
    └── test_db_connection.ps1            # Проверка TCP-порта 5432 с Windows 11
```

---

## Схема базы данных и автоинициализация

При каждом запуске клиентского приложения `DatabaseInitializer` выполняет идемпотентную инициализацию:

1. Подключается к системной базе `postgres` на сервере из `appsettings.json`, проверяет существование целевой базы (`DatabaseName`, по умолчанию `hr_employees`) и создаёт её при отсутствии (`CREATE DATABASE ... WITH ENCODING = 'UTF8'`).
2. Подключается к целевой базе и создаёт нормализованную схему (`CREATE TABLE IF NOT EXISTS`):
   - `departments (id SERIAL PRIMARY KEY, name VARCHAR(200) UNIQUE NOT NULL)`
   - `positions (id SERIAL PRIMARY KEY, name VARCHAR(200) UNIQUE NOT NULL)`
   - `localities (id SERIAL PRIMARY KEY, name VARCHAR(200) UNIQUE NOT NULL)`
   - `employees`:
     - `id SERIAL PRIMARY KEY`
     - `last_name`, `first_name`, `middle_name` (`VARCHAR(100) NOT NULL`)
     - `birth_date` (`DATE NOT NULL`)
     - `birth_place_id` (`INTEGER NOT NULL REFERENCES localities(id) ON DELETE RESTRICT`)
     - `phone` (`VARCHAR(50)`), `email` (`VARCHAR(255)`), `address` (`VARCHAR(500)`)
     - `position_id` (`INTEGER REFERENCES positions(id) ON DELETE SET NULL`)
     - `department_id` (`INTEGER REFERENCES departments(id) ON DELETE SET NULL`)
     - `salary` (`NUMERIC(18,2) CHECK (salary IS NULL OR salary >= 0)`)
     - `notes` (`TEXT`), `photo` (`BYTEA`)
3. Загружает справочные значения из UTF-8 файлов `SeedData/departments.csv`, `SeedData/positions.csv`, `SeedData/localities.csv` в транзакции через `INSERT ... ON CONFLICT (name) DO NOTHING` (повторный запуск не создаёт дубликатов).

---

## Развёртывание PostgreSQL на Ubuntu Server LTS в VMware

### Вариант А. Быстрый запуск из готовой экспортированной ВМ (`.ova`)

Если вы запускаете готовую экспортированную виртуальную машину `Ubuntu-HR-Postgres.ova` (с уже установленным PostgreSQL, базой `hr_employees`, справочниками и демонстрационными сотрудниками):

1. В **VMware Workstation Pro** выберите **File → Open...** и укажите файл `Ubuntu-HR-Postgres.ova`, задайте папку импорта (вне Git-репозитория) и нажмите **Import**.
2. Включите виртуальную машину (**Power on this virtual machine**).
3. После загрузки на экране входа консоли Ubuntu отобразится выданный DHCP **IP-адрес ВМ** (`VM IPv4: ...`; при необходимости логин/пароль консоли ОС: `ubuntu` / `ubuntu`, команда `hostname -I`).
4. Укажите этот IP-адрес и пароль роли `hr_admin` (из сопроводительного файла к ВМ) в `EmployeeAccounting/appsettings.json` и запустите клиент (см. раздел «Настройка и запуск Desktop-клиента» ниже).

---

### Вариант Б. Создание виртуальной машины с нуля (5 шагов)

> Храните ISO-образ и файлы ВМ строго **вне** Git-репозитория (например, в `D:\VM_HR_Postgres`).

1. Откройте **VMware Workstation Pro** → **Create a New Virtual Machine** → **Typical** → **Installer disc image file (iso)** и укажите скачанный образ Ubuntu Server LTS (`ubuntu-26.04.1-live-server-amd64.iso`).
2. Задайте имя ВМ (например, `Ubuntu-HR-Postgres`) и каталог расположения вне репозитория (`D:\VM_HR_Postgres\Ubuntu-HR-Postgres`).
3. Размер диска: **20 GB**, выберите **Store virtual disk as a single file** (удобно для последующего экспорта ВМ).
4. Нажмите **Customize Hardware**: задайте **2 GB RAM**, **2 CPU**, сетевой адаптер **NAT** (или **Bridged**, если нужна видимость из локальной сети) → **Finish** и включите ВМ.
5. Пройдите стандартную установку Ubuntu Server (на шаге SSH отметьте **Install OpenSSH server**), затем перезагрузите ВМ и войдите в консоль.

### 2. Автоматическая установка и настройка PostgreSQL на ВМ

Выполните внутри Ubuntu Server (скрипт сам установит `postgresql` и `postgresql-contrib`, определит версию в `/etc/postgresql/`, пропишет `listen_addresses = '*'`, добавит правило `scram-sha-256` в `pg_hba.conf`, создаст роль `hr_admin` с правом `CREATEDB`, откроет порт `5432` в `ufw` при активном фаерволе и выведет IP-адрес ВМ):

```bash
curl -fsSL https://raw.githubusercontent.com/yegaaa86-jpg/HR-Employee-Management/main/scripts/setup_postgres.sh -o setup_postgres.sh
sudo bash setup_postgres.sh hr_admin
```

*(Также скрипт можно передать на ВМ с Windows по `scp scripts/setup_postgres.sh <user>@<IP_ВМ>:~/` и запустить `sudo bash ~/setup_postgres.sh hr_admin`.)*

Скрипт запросит пароль для роли `hr_admin` (введите тот же пароль, который указан в вашем локальном `EmployeeAccounting/appsettings.json`) и в конце выведет **IP-адрес ВМ**.

### 3. Проверка подключения с Windows 11

В PowerShell из корня репозитория проверьте доступность порта `5432`:

```powershell
.\scripts\test_db_connection.ps1 -HostName <IP_ВМ>
```

---

## Настройка и запуск Desktop-клиента (Windows 11)

1. Скопируйте шаблон конфигурации в локальный файл (не отслеживается Git):
   ```powershell
   Copy-Item EmployeeAccounting\appsettings.example.json EmployeeAccounting\appsettings.json
   ```
2. Откройте `EmployeeAccounting\appsettings.json` и укажите реальный IP виртуальной машины и пароль пользователя `hr_admin`:
   ```json
   {
     "Database": {
       "Host": "192.168.X.X",
       "Port": 5432,
       "DatabaseName": "hr_employees",
       "Username": "hr_admin",
       "Password": "<ВАШ_ПАРОЛЬ_БД>",
       "AdminDatabase": "postgres",
       "ConnectTimeoutSeconds": 10,
       "CommandTimeoutSeconds": 30
     }
   }
   ```
3. Соберите, запустите модульные тесты и откройте приложение:
   ```powershell
   dotnet build EmployeeAccounting.sln
   dotnet test EmployeeAccounting.sln
   dotnet run --project EmployeeAccounting
   ```
   При первом запуске база `hr_employees`, таблицы и справочники создадутся и заполнятся автоматически.
   *(Для первичного наполнения пустой БД демонстрационными сотрудниками с фотографиями можно запустить: `dotnet run --project EmployeeAccounting -- --seed-demo --launch`.)*
