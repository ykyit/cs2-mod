$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Root 'src\NeferitBotAI.csproj'
$Output = Join-Path $Root 'dist\NeferitBotAI'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error 'Не найден .NET SDK. Установи .NET 8 SDK (https://dotnet.microsoft.com/download/dotnet/8.0), перезапусти PowerShell и повтори запуск.'
}

$version = (& dotnet --version).Trim()
if ([version]($version.Split('-')[0]) -lt [version]'8.0') {
    Write-Error "Требуется .NET SDK 8.0 или новее. Найдена версия: $version"
}

Push-Location (Split-Path -Parent $Project)
try {
    dotnet restore $Project
    if ($LASTEXITCODE -ne 0) { throw 'dotnet restore завершился с ошибкой.' }
    dotnet build $Project -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build завершился с ошибкой.' }

    $BuiltDll = Join-Path (Split-Path -Parent $Project) 'bin\Release\net8.0\NeferitBotAI.dll'
    if (-not (Test-Path $BuiltDll)) { throw "Сборка завершилась, но DLL не найдена: $BuiltDll" }

    New-Item -ItemType Directory -Force -Path $Output | Out-Null
    Copy-Item $BuiltDll $Output -Force
    Copy-Item (Join-Path $Root 'configs') $Output -Recurse -Force
    Copy-Item (Join-Path $Root 'README_RU.md') $Output -Force
    Write-Host "ГОТОВО: $Output\NeferitBotAI.dll" -ForegroundColor Green
    Write-Host 'Установи папку dist/NeferitBotAI в addons/counterstrikesharp/plugins/.'
}
finally { Pop-Location }
