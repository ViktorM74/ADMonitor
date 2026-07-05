# ADMonitor

Кросс-платформенное приложение (.NET MAUI) для ежедневного мониторинга артериального давления на **Windows** и **Android**.

## Возможности

- Быстрый ввод: систолическое / диастолическое давление и пульс
- Учёт принятых лекарств с автодополнением из каталога
- История: таблица и графики за 7 / 30 / 90 дней
- Синхронизация с **Google Таблицей** (OAuth)
- Поиск лекарств в aптеках через WebView: [tabletka.by](https://tabletka.by/), Uteka, Zdravcity
- Локальный кэш SQLite — работает без интернета

## Запуск

### Windows

```powershell
cd G:\YandexDisk\Programming\C#\ADMonitor
dotnet build src/ADMonitor/ADMonitor.csproj -f net9.0-windows10.0.19041.0
dotnet run --project src/ADMonitor/ADMonitor.csproj -f net9.0-windows10.0.19041.0
```

Или откройте `ADMonitor.sln` в Visual Studio 2022 и запустите проект **ADMonitor** (Windows Machine).

### Android

Подключите устройство или эмулятор, затем:

```powershell
dotnet build src/ADMonitor/ADMonitor.csproj -f net9.0-android
dotnet build -t:Run -f net9.0-android src/ADMonitor/ADMonitor.csproj
```

## Настройка Google OAuth (обязательно для синхронизации)

Без **Desktop Client ID** кнопка «Войти через Google» покажет диалог с инструкцией — браузер не откроется.

### Шаг 1. Google Cloud Console

1. Создайте проект в [Google Cloud Console](https://console.cloud.google.com/)
2. Включите **Google Sheets API** и **Google Drive API**
3. **OAuth consent screen** → режим **Testing** → добавьте свой Google-email в **Test users**
4. **Credentials** → **Create Credentials** → **OAuth client ID** → **Desktop app**
5. Скопируйте **Client ID** (строка `123456789-abc.apps.googleusercontent.com`)

### Шаг 2. Укажите Client ID в приложении

**Вариант A — в настройках приложения (без пересборки):**

1. Откройте **Настройки**
2. Вставьте Client ID в поле **Client ID (Desktop app)**
3. Нажмите **Сохранить настройки**
4. Нажмите **Войти через Google**

**Вариант B — через файл конфигурации:**

```powershell
copy src\ADMonitor\Resources\Raw\google-oauth.sample.json src\ADMonitor\Resources\Raw\google-oauth.json
```

Отредактируйте `google-oauth.json`:

```json
{
  "clientId": "123456789012-abcdefg.apps.googleusercontent.com"
}
```

Пересоберите и запустите приложение.

### Шаг 3. Вход

**Настройки** → **Войти через Google** → выберите аккаунт в браузере → email отобразится в приложении.

При первой синхронизации создаётся таблица **ADMonitor** в Google Drive.

### Windows

- Тип клиента: **Desktop app**
- Redirect URI: `http://127.0.0.1` (настраивается автоматически)
- OAuth выполняется в фоновом потоке, браузер открывается автоматически

> Ошибка «Client missing a project id» — неверный Client ID. Не вставляйте email или JSON-файл целиком.

### Android

1. OAuth client типа **Web application**
2. Redirect URI: `com.admonitor://oauth2redirect`

## Структура проекта

```
src/
  ADMonitor/              MAUI UI (бело-синяя тема)
  ADMonitor.Core/         Модели и интерфейсы
  ADMonitor.Infrastructure/  SQLite, Google Sheets, sync
```

## Цветовая схема UI

- Фон: `#F0F6FF`
- Основной синий: `#1565C0`
- Карточки: белые с мягкой синей обводкой
