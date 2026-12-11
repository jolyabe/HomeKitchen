# Домашняя кухня

Мобильное приложение для подбора блюд по продуктам дома, планирования меню и ведения списка покупок. Клиент на .NET MAUI, API на ASP.NET Core, данные хранятся в SQLite. При первом запуске API добавляет тосты, омлет, пасту, базовые ингредиенты и несколько блюд на текущую неделю.

[Интерактивный макет Figma](https://www.figma.com/proto/AFP6Vv3DMykecqYtZl8pIV/?node-id=3-88&starting-point-node-id=3%3A2&scaling=scale-down)

[APK файл](https://drive.google.com/file/d/1QhQcbGXZKUHeYxJKB2bobYCo6R30Nb2i/view?usp=sharing)
# Запуск
## Android

Соберите локальный APK и установите его на телефон или эмулятор. Приложение обращается к серверу.

```powershell
dotnet build src/HomeKitchen.Maui/HomeKitchen.Maui.csproj -f net10.0-android -c Debug -p:EmbedAssembliesIntoApk=true
```
Подписанный файл для установки находится в `src/HomeKitchen.Maui/bin/Debug/net10.0-android/local.homekitchen.maui-Signed.apk`. Откройте его на Android или установите через ADB.

```powershell
adb install -r src/HomeKitchen.Maui/bin/Debug/net10.0-android/local.homekitchen.maui-Signed.apk
```

## Запуск API в Docker

На ПК с Docker и Docker Compose выполните команды из корня проекта.

```sh
docker compose up -d --build
curl -fsS http://127.0.0.1:5278/health
docker compose logs -f kitchen-api
```

Контейнер слушает порт `8080`. На сервере порт `5278` доступен только на `127.0.0.1`. Именованный том `home-kitchen_kitchen-data` хранит базу SQLite и загруженные фото между пересозданиями контейнера. API применяет миграции EF Core при запуске.

### Автодеплой через GitHub Actions

При отправке изменений в `main` workflow **Deploy Home Kitchen** проверяет тесты, собирает образ API и передаёт его на сервер по SSH. Workflow также можно запустить вручную из Actions для ветки `main`. После обновления проверяются API, каталог рецептов и HTTPS снаружи.

## Запуск Android с локальным API

1. Запустите API в отдельном терминале и оставьте его открытым.

   ```powershell
   dotnet run --project src/HomeKitchen.Api --launch-profile http
   ```

2. Запустите Android-эмулятор в диспетчере устройств. Из второго терминала соберите и установите приложение.

   ```powershell
   dotnet build src/HomeKitchen.Maui/HomeKitchen.Maui.csproj -f net10.0-android -t:Run -p:EmbedAssembliesIntoApk=true -p:KitchenUseLocalApi=true
   ```

Для сборки и запуска iOS Simulator нужны macOS, Xcode и MAUI/iOS. Сборка с `-p:KitchenUseLocalApi=true` на iOS подключается к API через `http://localhost:5278`.

Для своих рецептов можно выбрать фото в JPEG или PNG размером до 5 МБ.

## Что попробовать

На главной откройте "Из продуктов дома", затем выберите тосты. Добавьте их в меню на ужин и перенесите хлеб в покупки. Отметьте хлеб купленным, вернитесь к тостам и пройдите шаги готовки. Через закладку в карточке рецепт можно сохранить в коллекцию «Быстрые ужины».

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
