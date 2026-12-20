# Builds the mod and packs dist\SnareTweaks-v<version>.zip (Mods\SnareTweaks.dll inside).
$ErrorActionPreference = "Stop"
$Version = [regex]::Match((Get-Content "$PSScriptRoot\Core.cs" -Raw), 'Version = "([^"]+)"').Groups[1].Value
$Stage = "$PSScriptRoot\dist\stage"
$Zip = "$PSScriptRoot\dist\SnareTweaks-v$Version.zip"

dotnet build "$PSScriptRoot\SnareTweaks.csproj" -c Release --nologo
if ($LASTEXITCODE) { throw "Build failed" }

Remove-Item -Recurse -Force $Stage -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force "$Stage\Mods" | Out-Null
Copy-Item "$PSScriptRoot\bin\Release\net6.0\SnareTweaks.dll" "$Stage\Mods"
Compress-Archive -Path "$Stage\Mods" -DestinationPath $Zip -Force
Remove-Item -Recurse -Force $Stage
Write-Host "Release package: $Zip" -ForegroundColor Green
