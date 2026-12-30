param(
    [string]$GameDir = "",
    [string]$Configuration = "Release",
    [switch]$Deploy,
    [switch]$PackRelease
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$csproj = Join-Path $repoRoot "src\ZenGardenPlus.csproj"

# 解析本机 GameDir（命令行 > 环境变量 > Directory.Build.props.user）
if ([string]::IsNullOrWhiteSpace($GameDir)) {
    if (-not [string]::IsNullOrWhiteSpace($env:PVZRH_GAME_DIR)) {
        $GameDir = $env:PVZRH_GAME_DIR
    } else {
        $userProps = Join-Path $repoRoot "Directory.Build.props.user"
        if (Test-Path -LiteralPath $userProps) {
            [xml]$xml = Get-Content -LiteralPath $userProps -Encoding UTF8
            $node = $xml.SelectSingleNode("//GameDir")
            if ($node -and -not [string]::IsNullOrWhiteSpace($node.InnerText)) {
                $GameDir = $node.InnerText.Trim()
            }
        }
    }
}

$dotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
if (-not (Test-Path -LiteralPath $dotnet)) { $dotnet = "dotnet" }

$buildArgs = @("build", $csproj, "-c", $Configuration, "-v", "minimal")
if (-not [string]::IsNullOrWhiteSpace($GameDir)) {
    $buildArgs += "-p:GameDir=$GameDir"
}

& $dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$builtDll = Join-Path $repoRoot "src\bin\$Configuration\ZenGardenPlus.dll"
if (-not (Test-Path -LiteralPath $builtDll)) {
    throw "未找到编译产物: $builtDll"
}

Write-Host "Build succeeded: $builtDll ($((Get-Item -LiteralPath $builtDll).Length) bytes)" -ForegroundColor Green

if ($Deploy) {
    if ([string]::IsNullOrWhiteSpace($GameDir)) {
        throw "使用 -Deploy 时必须指定 -GameDir 或配置 Directory.Build.props.user"
    }
    $pluginsDir = Join-Path $GameDir "BepInEx\plugins"
    New-Item -ItemType Directory -Path $pluginsDir -Force | Out-Null
    $destPlugin = Join-Path $pluginsDir "ZenGardenPlus.dll"
    Copy-Item -LiteralPath $builtDll -Destination $destPlugin -Force
    Write-Host "Deployed to: $destPlugin" -ForegroundColor Cyan
}

if ($PackRelease) {
    [xml]$projXml = Get-Content -LiteralPath $csproj -Encoding UTF8
    $version = ($projXml.SelectSingleNode("//Version")).InnerText.Trim()
    if ([string]::IsNullOrWhiteSpace($version)) { $version = "1.0.0" }

    $distDir = Join-Path $repoRoot "dist"
    $stageDir = Join-Path $distDir "stage"
    $stagePlugins = Join-Path $stageDir "BepInEx\plugins"
    $zipPath = Join-Path $distDir "PVZRHGardenPlus-v$version.zip"

    if (Test-Path -LiteralPath $stageDir) { Remove-Item -LiteralPath $stageDir -Recurse -Force }
    if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }

    New-Item -ItemType Directory -Path $stagePlugins -Force | Out-Null
    Copy-Item -LiteralPath $builtDll -Destination (Join-Path $stagePlugins "ZenGardenPlus.dll") -Force

    $readmePath = Join-Path $repoRoot "README.md"
    if (Test-Path -LiteralPath $readmePath) {
        Copy-Item -LiteralPath $readmePath -Destination (Join-Path $stageDir "README.md") -Force
    }
    $licensePath = Join-Path $repoRoot "LICENSE"
    if (Test-Path -LiteralPath $licensePath) {
        Copy-Item -LiteralPath $licensePath -Destination (Join-Path $stageDir "LICENSE") -Force
    }

    Compress-Archive -Path (Join-Path $stageDir "*") -DestinationPath $zipPath -Force
    Remove-Item -LiteralPath $stageDir -Recurse -Force
    Write-Host "Release archive created: $zipPath ($((Get-Item -LiteralPath $zipPath).Length) bytes)" -ForegroundColor Green
}
