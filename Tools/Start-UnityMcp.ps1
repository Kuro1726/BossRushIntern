param([string]$UnityEditor = 'C:/Program Files/Unity/Hub/Editor/6000.3.14f1/Editor/Unity.exe')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sourceRoot = Join-Path $PSScriptRoot 'Local/unity-mcp'
New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot 'Local') -Force | Out-Null
if (-not (Test-Path -LiteralPath $sourceRoot)) {
    git clone --depth 1 --branch v10.0.0 https://github.com/CoplayDev/unity-mcp.git $sourceRoot
    if ($LASTEXITCODE -ne 0) { throw 'Failed to obtain pinned Unity MCP source.' }
}
$serverRoot = Join-Path $sourceRoot 'Server'
$uv = (Get-Command uv -ErrorAction Stop).Source
& $uv sync --project $serverRoot --python 3.12
if ($LASTEXITCODE -ne 0) { throw 'Failed to install MCP server environment.' }
$running = $false
try { $response = Invoke-WebRequest -Uri 'http://127.0.0.1:8087/health' -TimeoutSec 2; $running = $response.StatusCode -eq 200 } catch { }
if (-not $running) {
    Start-Process -FilePath (Join-Path $serverRoot '.venv/Scripts/mcp-for-unity.exe') -ArgumentList @('--transport','http','--http-url','http://127.0.0.1:8087','--default-instance','BossRushUnity') -WindowStyle Hidden -RedirectStandardOutput (Join-Path $PSScriptRoot 'Local/mcp-server.log') -RedirectStandardError (Join-Path $PSScriptRoot 'Local/mcp-server-error.log')
}
$unityRoot = Join-Path $projectRoot 'BossRushUnity'
$existing = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like "*$unityRoot*" -or $_.CommandLine -like '*BossRushUnity*' }
if (-not $existing) {
    Start-Process -FilePath $UnityEditor -ArgumentList @('-projectPath', $unityRoot, '-logFile', (Join-Path $PSScriptRoot 'Local/UnityEditor.log'))
}
Write-Output 'Unity MCP endpoint: http://127.0.0.1:8087/mcp'
