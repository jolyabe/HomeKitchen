# Домашняя кухня

Мобильное приложение для подбора блюд по продуктам дома, планирования меню и ведения списка покупок. Клиент на .NET MAUI, API на ASP.NET Core, данные хранятся в SQLite. При первом запуске API добавляет тосты, омлет, пасту, базовые ингредиенты и несколько блюд на текущую неделю.

[Интерактивный макет Figma](https://www.figma.com/proto/AFP6Vv3DMykecqYtZl8pIV/?node-id=3-88&starting-point-node-id=3%3A2&scaling=scale-down)

## Android с серверным API

Соберите локальный APK и установите его на телефон или эмулятор. Приложение обращается к учебному серверу. Проверьте его доступность на [странице состояния API](https://projectdomain.ru/kitchen/health).

Обычная сборка использует `https://projectdomain.ru/kitchen/`. Устройства, подключённые к одному API, работают с общей базой. Для сборки нужны .NET SDK 10, рабочая нагрузка .NET MAUI для Android, Android SDK и JDK. Выполните команду из корня проекта.

```powershell
dotnet build src/HomeKitchen.Maui/HomeKitchen.Maui.csproj -f net10.0-android -c Debug -p:EmbedAssembliesIntoApk=true
```

Подписанный файл для установки находится в `src/HomeKitchen.Maui/bin/Debug/net10.0-android/local.homekitchen.maui-Signed.apk`. Откройте его на Android или установите через ADB.

```powershell
adb install -r src/HomeKitchen.Maui/bin/Debug/net10.0-android/local.homekitchen.maui-Signed.apk
```

Для другого сервера при сборке передайте `-p:KitchenApiBaseUrl=https://example.com/kitchen/`. Адрес должен содержать путь, под которым прокси публикует API.

## Запуск API в Docker

На сервере с Docker и Docker Compose выполните команды из корня проекта.

```sh
docker compose up -d --build
curl -fsS http://127.0.0.1:5278/health
docker compose logs -f kitchen-api
```

Контейнер слушает порт `8080`. На сервере порт `5278` доступен только на `127.0.0.1`. Именованный том `home-kitchen_kitchen-data` хранит базу SQLite и загруженные фото между пересозданиями контейнера. API применяет миграции EF Core при запуске.

Настройте HTTPS на обратном прокси. Запрос `/kitchen/health` должен поступать в API как `/health`, а `/kitchen/api/recipes` как `/api/recipes`. Прокси, запущенный на сервере, может использовать `127.0.0.1:5278`. Для Caddy, подключённого к сети Compose `home-kitchen_default`, добавьте этот блок в конфигурацию сайта.

```caddyfile
handle_path /kitchen/* {
    reverse_proxy kitchen-api:8080 {
        header_down Location ^/api/photos/ /kitchen/api/photos/
    }
}
```

После настройки проверьте `https://projectdomain.ru/kitchen/health` и `https://projectdomain.ru/kitchen/api/recipes`. Если на прокси задано ограничение размера запроса, для загрузки фотографий нужно разрешить 5 МБ.

### Автодеплой через GitHub Actions

При отправке изменений в `main` workflow **Deploy Home Kitchen** проверяет тесты, собирает образ API и передаёт его на учебный сервер по SSH. Workflow также можно запустить вручную из Actions для ветки `main`. После обновления проверяются API, каталог рецептов и HTTPS снаружи.

На сервере скрипт `deploy/homekitchen-deploy.sh` устанавливается в `/usr/local/sbin/homekitchen-deploy`, а правило `deploy/homekitchen-deploy.sudoers` — в `/etc/sudoers.d/homekitchen-deploy`. SSH-ключ пользователя `homekitchen-deploy` запускает только этот скрипт через `sudo`. Скрипт использует конфигурацию Compose из `/opt/course-apps/kitchen` и обновляет сервис `kitchen-api` с существующим томом SQLite. При сбое проверки скрипт возвращает прежний образ, если он доступен. Для отката изменений схемы базы нужна резервная копия.

В настройках GitHub Actions нужны два секрета. В `KITCHEN_DEPLOY_SSH_KEY` хранится приватный ключ пользователя развёртывания. В `KITCHEN_DEPLOY_KNOWN_HOSTS` хранится проверенный публичный ключ SSH-сервера. Для переезда на другой сервер также обновите адрес в workflow.

## Демоверсия для проверки на Android

Нужны .NET SDK 10, рабочая нагрузка .NET MAUI для Android, Android SDK, JDK и запущенный эмулятор. Выполняйте команды из корня проекта.

```powershell
dotnet build src/HomeKitchen.Maui/HomeKitchen.Maui.csproj -f net10.0-android -t:Run -p:EmbedAssembliesIntoApk=true -p:KitchenUseFakes=true
```

«Домашняя кухня (демо)» устанавливается отдельно. Каталог, меню, покупки, коллекция и пользовательские рецепты работают с тестовыми данными в памяти. Демоверсия запускается без API и интернета. После завершения процесса изменения сбрасываются.

## Запуск Android с локальным API

1. Запустите API в отдельном терминале и оставьте его открытым.

   ```powershell
   dotnet run --project src/HomeKitchen.Api --launch-profile http
   ```

2. Запустите Android-эмулятор в диспетчере устройств. Из второго терминала соберите и установите приложение.

   ```powershell
   dotnet build src/HomeKitchen.Maui/HomeKitchen.Maui.csproj -f net10.0-android -t:Run -p:EmbedAssembliesIntoApk=true -p:KitchenUseLocalApi=true
   ```

«Домашняя кухня (локально)» устанавливается отдельным пакетом. API слушает `http://127.0.0.1:5278`. Android-эмулятор подключается к этому компьютеру по `http://10.0.2.2:5278`. База создаётся в `src/HomeKitchen.Api/data/kitchen.db`. Путь можно изменить через `Kitchen__DatabasePath`. API применяет миграции EF Core при запуске. Совместимая база предыдущей версии сохраняет свои записи.

Для сборки и запуска iOS Simulator нужны macOS, Xcode и MAUI/iOS. Сборка с `-p:KitchenUseLocalApi=true` на iOS подключается к API через `http://localhost:5278`.

Для своих рецептов можно выбрать фото в JPEG или PNG размером до 5 МБ.

## Что попробовать

На главной откройте «Из продуктов дома», затем выберите тосты. Добавьте их в меню на ужин и перенесите хлеб в покупки. Отметьте хлеб купленным, вернитесь к тостам и пройдите шаги готовки. Через закладку в карточке рецепт можно сохранить в коллекцию «Быстрые ужины».

## Проверка

```powershell
dotnet test tests/HomeKitchen.Api.Tests
dotnet test tests/HomeKitchen.Presentation.Tests
```

Тесты API работают с временной SQLite и проверяют функции приложения и обновление базы. Тесты `HomeKitchen.Presentation` проверяют переходы, поиск, пошаговую готовку и демоданные.

Для полной проверки на эмуляторе соберите API и локальный установочный пакет Debug. При свободном порте 5278 скрипт запускает API с отдельной базой и проверяет сохранение данных после перезапуска. Для демоверсии соберите пакет с `-p:KitchenUseFakes=true` и используйте `-Demo`.

```powershell
dotnet build src/HomeKitchen.Api
dotnet build src/HomeKitchen.Maui/HomeKitchen.Maui.csproj -f net10.0-android -p:EmbedAssembliesIntoApk=true -p:KitchenUseLocalApi=true
pwsh -File scripts/Test-AndroidFlow.ps1
pwsh -File scripts/Test-AndroidFlow.ps1 -Demo
```

## Структура

В MAUI экраны сгруппированы по функциям. Навигация, состояние поиска и шаги готовки находятся в `HomeKitchen.Presentation`. Экран обращается к одному интерфейсу данных, который реализуют HTTP-клиент и демоверсия. В API маршруты, валидация и операции с данными сгруппированы по рецептам, продуктам дома, меню, покупкам и фотографиям.

Фотографии блюд и основные иконки взяты из предоставленного макета. Шрифт Golos Text используется по [SIL Open Font License](src/HomeKitchen.Maui/Resources/Fonts/GolosText-OFL.txt).
