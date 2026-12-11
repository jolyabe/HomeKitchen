<#
.SYNOPSIS
Exercises the Home Kitchen Android app with a disposable SQLite database or offline demo data.

.DESCRIPTION
Build HomeKitchen.Api and a signed Debug Android APK with KitchenUseLocalApi=true
and embedded assemblies first.
For -Demo, build the APK with KitchenUseFakes=true. The demo needs no API build.
Start and unlock an Android emulator. Close any API already listening on port 5278.
The test installs the APK in place, preserving application data. A failed run keeps
its temporary UI dump and API logs. Pass -KeepArtifacts to keep successful runs too.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File scripts/Test-AndroidFlow.ps1

.EXAMPLE
powershell -ExecutionPolicy Bypass -File scripts/Test-AndroidFlow.ps1 -DeviceSerial emulator-5554 -ApkPath path/to/local.homekitchen.maui.local-Signed.apk
#>
[CmdletBinding()]
param(
    [string] $DeviceSerial,
    [string] $AdbPath,
    [string] $ApkPath,
    [string] $ApiDllPath = (Join-Path $PSScriptRoot '../src/HomeKitchen.Api/bin/Debug/net10.0/HomeKitchen.Api.dll'),
    [switch] $Demo,
    [switch] $KeepArtifacts
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$package = if ($Demo) { 'local.homekitchen.maui.demo' } else { 'local.homekitchen.maui.local' }
$outputDirectory = if ($Demo) { 'Debug/demo' } else { 'Debug/local' }
$ApkPath = if ($ApkPath) { $ApkPath } else {
    Join-Path $PSScriptRoot "../src/HomeKitchen.Maui/bin/$outputDirectory/net10.0-android/$package-Signed.apk"
}
$apiPort = 5278
$apiRoot = "http://127.0.0.1:$apiPort"
$toastTitle = 'Горячие тосты с сыром и помидорами'
$omeletTitle = 'Омлет с сыром и помидорами'
$pastaTitle = 'Паста с томатами'

function Invoke-Native([string] $Program, [string[]] $Arguments) {
    $ErrorActionPreference = 'Continue'
    $PSNativeCommandUseErrorActionPreference = $false
    $output = & $Program @Arguments 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) {
        throw "$([IO.Path]::GetFileName($Program)) exited with code $LASTEXITCODE. $($output.Trim())"
    }
    return $output.Trim()
}

function Invoke-Device {
    Invoke-Native $AdbPath (@('-s', $DeviceSerial) + $args)
}

function Wait-For([string] $Description, [scriptblock] $Condition, [int] $Seconds = 25) {
    $elapsed = [Diagnostics.Stopwatch]::StartNew()
    do {
        $result = & $Condition
        if ($result) {
            return $result
        }
        Start-Sleep -Milliseconds 250
    } while ($elapsed.Elapsed.TotalSeconds -lt $Seconds)
    throw "Timed out waiting for $Description."
}

function Assert-That([bool] $Condition, [string] $Message) {
    if (!$Condition) {
        throw $Message
    }
}

function Read-Api([string] $Path) {
    Invoke-RestMethod -Uri "$apiRoot$Path" -TimeoutSec 5 | Write-Output
}

function Assert-FreePort {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $apiPort)
    try {
        $listener.Start()
    } catch {
        throw "The smoke test needs exclusive use of loopback port $apiPort. Close the server using it and retry."
    } finally {
        $listener.Stop()
    }
}

function Start-SmokeApi([string] $LogName) {
    Assert-FreePort
    $startInfo = [Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = $dotnet
    $startInfo.Arguments = '"' + $ApiDllPath + '" --urls ' + $apiRoot
    $startInfo.WorkingDirectory = Split-Path -Parent $ApiDllPath
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    $startInfo.EnvironmentVariables['Kitchen__DatabasePath'] = $database
    $startInfo.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Production'
    $startInfo.EnvironmentVariables['ASPNETCORE_ENVIRONMENT'] = 'Production'

    $script:apiProcess = [Diagnostics.Process]::Start($startInfo)
    $script:apiOutput = $apiProcess.StandardOutput.ReadToEndAsync()
    $script:apiErrors = $apiProcess.StandardError.ReadToEndAsync()
    $script:apiLog = Join-Path $artifacts $LogName
    $null = Wait-For 'the isolated API to become healthy' {
        if ($apiProcess.HasExited) {
            throw "The isolated API exited with code $($apiProcess.ExitCode)."
        }
        try {
            (Read-Api '/health').status -eq 'healthy' -and (Test-Path -LiteralPath $database -PathType Leaf)
        } catch {
            $false
        }
    }
    $listener = @(Get-NetTCPConnection -LocalAddress '127.0.0.1' -LocalPort $apiPort -State Listen)
    Assert-That ($listener.Count -eq 1 -and $listener[0].OwningProcess -eq $apiProcess.Id) 'The API listener does not belong to this test.'
}

function Stop-SmokeApi {
    if ($null -eq $apiProcess) {
        return
    }

    try {
        if (!$apiProcess.HasExited) {
            $apiProcess.Kill()
        }
        if (!$apiProcess.WaitForExit(5000)) {
            throw 'The isolated API did not stop in time.'
        }
        $apiOutput.GetAwaiter().GetResult() | Set-Content -LiteralPath "$apiLog.stdout.log" -Encoding UTF8
        $apiErrors.GetAwaiter().GetResult() | Set-Content -LiteralPath "$apiLog.stderr.log" -Encoding UTF8
    } finally {
        $apiProcess.Dispose()
        $script:apiProcess = $null
    }
}

function Read-Ui {
    try {
        $output = Invoke-Device shell uiautomator dump $remoteUi
        if (!$output.Contains($remoteUi)) {
            return $null
        }
        $null = Invoke-Device pull $remoteUi $localUi
        $document = [Xml.XmlDocument]::new()
        $document.Load($localUi)
        return ,$document
    } catch {
        Write-Verbose "Could not read the Android UI: $_"
        return $null
    }
}

function Find-UiNode([Xml.XmlDocument] $Document, [string] $Label, [string] $Class = '') {
    $normalized = ($Label -replace '\s+', ' ').Trim()
    foreach ($node in $Document.SelectNodes('//node')) {
        if ($node.GetAttribute('package') -ne $package -or
            ($Class -and $node.GetAttribute('class') -ne $Class)) {
            continue
        }
        $description = ($node.GetAttribute('content-desc') -replace '\s+', ' ').Trim()
        $labelText = ($node.GetAttribute('text') -replace '\s+', ' ').Trim()
        if ($description -ceq $normalized -or $labelText -ceq $normalized) {
            return $node
        }
    }
}

function Get-UiBounds([Xml.XmlElement] $Node) {
    $bounds = $Node.GetAttribute('bounds')
    if ($bounds -notmatch '^\[(\d+),(\d+)\]\[(\d+),(\d+)\]$') {
        throw "Unexpected Android UI bounds '$bounds'."
    }
    $left = [int] $Matches[1]
    $top = [int] $Matches[2]
    $width = [int] $Matches[3] - $left
    $height = [int] $Matches[4] - $top
    Assert-That ($width -gt 0 -and $height -gt 0) "Empty Android UI bounds '$bounds'."
    return @{ Left = $left; Top = $top; Width = $width; Height = $height }
}

function Swipe-Ui([Xml.XmlDocument] $Document, [string] $Scroll) {
    $scrollView = $Document.SelectSingleNode("//node[@package='$package' and @scrollable='true']")
    if (!$scrollView) {
        return
    }

    $bounds = Get-UiBounds $scrollView
    $x = [int] ($bounds.Left + $bounds.Width / 2)
    $startY = [int] ($bounds.Top + $bounds.Height * 0.8)
    $endY = [int] ($bounds.Top + $bounds.Height * 0.2)
    if ($Scroll -eq 'Up') {
        $startY, $endY = $endY, $startY
    }
    $null = Invoke-Device shell input swipe $x $startY $x $endY 325
}

function Wait-Ui([string] $Label, [string] $Class = '', [ValidateSet('', 'Up', 'Down')] [string] $Scroll = '') {
    Wait-For "Android UI label '$Label'" {
        $document = Read-Ui
        if (!$document) {
            return
        }

        $node = Find-UiNode $document $Label $Class
        if ($node) {
            return $node
        }
        if ($Scroll) {
            Swipe-Ui $document $Scroll
        }
    }
}

function Tap-Ui([string] $Label, [string] $Class = '', [string] $Scroll = '') {
    $node = Wait-Ui $Label -Class $Class -Scroll $Scroll
    Assert-That ($node.GetAttribute('enabled') -eq 'true') "Android UI label '$Label' is disabled."
    $bounds = Get-UiBounds $node
    $x = [int] ($bounds.Left + $bounds.Width / 2)
    $y = [int] ($bounds.Top + $bounds.Height / 2)
    $null = Invoke-Device shell input tap $x $y
}

function Wait-UiAbsent([string] $Label) {
    $null = Wait-For "'$Label' to disappear from Android UI" {
        $document = Read-Ui
        if ($document) {
            $null -eq (Find-UiNode $document $Label)
        }
    }
}

function Assert-Dinner {
    if ($Demo) { return }
    $menu = @(Read-Api "/api/menu?from=$monday")
    $dinner = @($menu | Where-Object { $_.date -eq $menuDate -and $_.meal -eq 'dinner' })
    Assert-That ($dinner.Count -eq 1 -and $dinner[0].recipeId -eq 'toast') "The API did not return toasts for dinner on $menuDate."
}

function Assert-Bread([bool] $Purchased) {
    if ($Demo) { return }
    $items = @(Read-Api '/api/shopping')
    Assert-That ($items.Count -eq 1 -and $items[0].id -eq 'bread' -and $items[0].name -eq 'Хлеб' -and
        $items[0].amount -eq '4 ломтика' -and $items[0].purchased -eq $Purchased) "Unexpected shopping state for bread (purchased=$Purchased)."
}

$sdkRoots = @($env:ANDROID_SDK_ROOT, $env:ANDROID_HOME, (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Android/android-sdk'))
if (!$AdbPath) {
    $adb = Get-Command adb -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($adb) {
        $AdbPath = $adb.Source
    } else {
        $AdbPath = $sdkRoots | Where-Object { $_ } | ForEach-Object { Join-Path $_ 'platform-tools/adb.exe' } |
            Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    }
}
Assert-That ([bool] $AdbPath) 'ADB was not found. Pass -AdbPath or set ANDROID_HOME.'
$AdbPath = (Get-Command $AdbPath -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$ApkPath = (Resolve-Path -LiteralPath $ApkPath).Path
if (!$Demo) {
    $dotnet = (Get-Command dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    $ApiDllPath = (Resolve-Path -LiteralPath $ApiDllPath).Path
}
$sdkRoots = @((Split-Path (Split-Path $AdbPath -Parent) -Parent)) + $sdkRoots
$aapt = $sdkRoots | Where-Object { $_ } |
    ForEach-Object { Get-ChildItem -LiteralPath (Join-Path $_ 'build-tools') -Directory -ErrorAction SilentlyContinue } |
    Sort-Object Name -Descending |
    ForEach-Object { Join-Path $_.FullName 'aapt.exe' } |
    Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
Assert-That ([bool] $aapt) 'Android SDK build-tools (aapt.exe) are required to verify the APK package before installation.'
$badging = Invoke-Native $aapt @('dump', 'badging', $ApkPath)
Assert-That ($badging -match "(?m)^package: name='$([regex]::Escape($package))' ") "The APK must have the package ID $package."
$activity = [regex]::Match($badging, "(?m)^launchable-activity: name='([^']+)'")
Assert-That $activity.Success 'The APK must declare a launcher activity.'
$component = "$package/$($activity.Groups[1].Value)"

if (!$DeviceSerial) {
    $emulators = @((Invoke-Native $AdbPath @('devices')) -split '\r?\n' | ForEach-Object {
        if ($_ -match '^(emulator-\d+)\s') { $Matches[1] }
    })
    Assert-That ($emulators.Count -eq 1) 'Start one Android emulator or select it with -DeviceSerial emulator-5554.'
    $DeviceSerial = $emulators[0]
}
Assert-That ($DeviceSerial -match '^emulator-\d+$') '-DeviceSerial must select a local Android emulator.'
Assert-FreePort

$runId = [Guid]::NewGuid().ToString('N')
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$artifacts = Join-Path $tempRoot "home-kitchen-android-$runId"
$null = New-Item -ItemType Directory -Path $artifacts
$database = Join-Path $artifacts 'kitchen.db'
$localUi = Join-Path $artifacts 'last-ui.xml'
$remoteUi = "/sdcard/home-kitchen-android-$runId.xml"
$apiProcess = $null
$appInstalled = $false
$completed = $false

try {
    Write-Host "Waiting for Android emulator $DeviceSerial."
    $null = Wait-For 'Android to finish booting' {
        try {
            (Invoke-Device shell getprop sys.boot_completed) -eq '1' -and
                (Invoke-Device shell pm path android) -match 'package:'
        } catch {
            $false
        }
    } -Seconds 180
    $deviceDate = [datetime]::ParseExact((Invoke-Device shell date '+%F'), 'yyyy-MM-dd',
        [Globalization.CultureInfo]::InvariantCulture)
    $weekStart = $deviceDate.AddDays(-(([int] $deviceDate.DayOfWeek + 6) % 7))
    $monday = $weekStart.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)
    $menuDate = $weekStart.AddDays(2).ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)

    if (!$Demo) {
        Start-SmokeApi 'api'
        Assert-That (@(Read-Api '/api/shopping').Count -eq 0) 'The smoke API must start with an empty shopping list.'
        $seededToast = Read-Api '/api/recipes/toast'
        Assert-That (($seededToast.ingredients | Where-Object foodId -eq 'bread').atHome -eq $false) 'The smoke API must start without bread in the pantry.'
    }
    $install = Invoke-Device install -r $ApkPath
    Assert-That ($install -match '(?m)^Success\s*$') "APK installation did not succeed. $install"
    $appInstalled = $true
    $null = Invoke-Device shell am force-stop $package
    $launch = Invoke-Device shell am start -W -n $component
    Assert-That ($launch -match '(?m)^Status: ok\s*$') "Android could not launch $package. $launch"

    Write-Host 'Checking the recipe search and time filter.'
    Tap-Ui 'Найти рецепт'
    $null = Wait-Ui 'Результаты'
    $null = Wait-Ui $pastaTitle -Scroll Down
    Tap-Ui 'Фильтры' -Class 'android.widget.Button' -Scroll Up
    $null = Wait-Ui 'Время приготовления'
    Tap-Ui 'До 20 минут'
    Tap-Ui 'Применить'
    Wait-UiAbsent 'Применить'
    $null = Wait-Ui 'До 20 минут'
    $null = Wait-Ui $toastTitle
    $null = Wait-Ui $omeletTitle -Scroll Down
    Wait-UiAbsent $pastaTitle
    Tap-Ui 'тосты' -Class 'android.widget.Button' -Scroll Up
    Wait-UiAbsent $omeletTitle
    $null = Wait-Ui $toastTitle
    $null = Invoke-Device shell input keyevent KEYCODE_BACK

    Write-Host 'Checking pantry matching and adding toasts to dinner.'
    Tap-Ui 'Из продуктов дома   ›'
    $null = Wait-Ui 'Можно приготовить сейчас'
    $null = Wait-Ui $omeletTitle
    $null = Wait-Ui 'Нужно докупить' -Scroll Down
    $null = Wait-Ui 'Не хватает: хлеб' -Scroll Down
    Tap-Ui $toastTitle -Scroll Down
    Tap-Ui 'Добавить в меню' -Class 'android.widget.Button'
    Tap-Ui 'Выберите приём пищи'
    Tap-Ui 'Ужин'
    Tap-Ui 'Добавить' -Class 'android.widget.Button'
    $null = Wait-Ui 'Добавлено в меню'
    Assert-Dinner
    $null = Invoke-Device shell input keyevent KEYCODE_BACK
    Wait-UiAbsent 'Добавлено в меню'

    Write-Host 'Checking shopping and cooking.'
    Tap-Ui 'В список покупок' -Class 'android.widget.Button'
    $null = Wait-Ui 'Хлеб · 4 ломтика'
    Tap-Ui 'Добавить' -Class 'android.widget.Button'
    Tap-Ui 'Открыть покупки'
    $null = Wait-Ui 'Список покупок'
    $null = Wait-Ui 'Нужно купить'
    Assert-Bread $false
    Tap-Ui 'Хлеб' -Scroll Down
    $null = Wait-Ui 'Пока нечего покупать'
    $null = Wait-Ui 'Хлеб' -Scroll Down
    Assert-Bread $true
    $null = Invoke-Device shell input keyevent KEYCODE_BACK

    Tap-Ui 'Посмотреть шаги' -Class 'android.widget.Button'
    $null = Wait-Ui 'Готовим тосты'
    $null = Wait-Ui 'ШАГ 1 ИЗ 3'
    $null = Wait-Ui 'Подготовьте продукты' -Scroll Down
    Tap-Ui 'Далее'
    $null = Wait-Ui 'ШАГ 2 ИЗ 3' -Scroll Up
    $null = Wait-Ui 'Соберите тосты' -Scroll Down
    Tap-Ui 'Назад' -Class 'android.widget.Button'
    $null = Wait-Ui 'ШАГ 1 ИЗ 3' -Scroll Up
    Tap-Ui 'Далее'
    Tap-Ui 'Далее'
    $null = Wait-Ui 'ШАГ 3 ИЗ 3'
    $null = Wait-Ui 'Подрумяньте тосты' -Scroll Down
    Tap-Ui 'Готово'
    $null = Wait-Ui 'Посмотреть шаги'

    if ($Demo) {
        Assert-FreePort
    } else {
        Write-Host 'Checking that dinner and the completed purchase survive restarting the isolated API.'
        $null = Invoke-Device shell am force-stop $package
        Stop-SmokeApi
        Start-SmokeApi 'api-restarted'
        Assert-Dinner
        Assert-Bread $true
    }
    $completed = $true
} finally {
    if ($appInstalled) {
        try {
            $null = Invoke-Device shell am force-stop $package
            $null = Invoke-Device shell rm -f $remoteUi
        } catch {
            Write-Warning "Could not finish Android cleanup: $_"
        }
    }
    try {
        Stop-SmokeApi
    } finally {
        if ($completed -and !$KeepArtifacts) {
            # Remove only direct files that this run owns and its now-empty directory.
            Get-ChildItem -LiteralPath $artifacts -File | Remove-Item -Force
            Remove-Item -LiteralPath $artifacts
        } else {
            Write-Host "Smoke test artifacts: $artifacts"
        }
    }
}

Write-Host 'Android smoke test passed.'
