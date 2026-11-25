param([switch]$Bedrock)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$Root = (Get-Location).Path
$Python = Join-Path $Root '.venv\Scripts\python.exe'
$Web = Join-Path $Root 'web'
$Api = @(Get-ChildItem (Join-Path $Root 'api') -Filter '*.csproj' -File -Recurse | Where-Object { (Get-Content $_.FullName -Raw) -match 'Microsoft.NET.Sdk.Web' })
if ($Api.Count -ne 1) { throw 'Projeto da API não identificado.' }
if (-not (Test-Path $Python) -or -not (Test-Path "$Web\node_modules")) { throw 'Execute primeiro os passos de instalação do README.' }
$Out = Join-Path $Root '.local\gateway'
dotnet build $Api[0].FullName --output $Out --nologo
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o gateway.' }
$Dll = Join-Path $Out 'Fluxo.Api.dll'
function New-DemoSecret {
  $b = New-Object byte[] 32
  $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
  try { $rng.GetBytes($b) } finally { $rng.Dispose() }
  return [Convert]::ToBase64String($b)
}
if (-not $env:FLUXO_JWT_KEY) { $env:FLUXO_JWT_KEY = New-DemoSecret }
if (-not $env:FLUXO_INTERNAL_TOKEN) { $env:FLUXO_INTERNAL_TOKEN = New-DemoSecret }
if (-not $env:FLUXO_DEMO_PASSCODE) { $env:FLUXO_DEMO_PASSCODE = (New-DemoSecret).Substring(0, 14) }
if (-not $env:FLUXO_UPSTREAM_TIMEOUT_SECONDS) { $env:FLUXO_UPSTREAM_TIMEOUT_SECONDS = '120' }
$env:FLUXO_PROVIDER = if ($Bedrock) { 'bedrock' } else { 'onnx' }
if (-not $Bedrock) {
  if (-not $env:FLUXO_ONNX_DIR) { $env:FLUXO_ONNX_DIR = Join-Path $Root '.local\onnx-qwen' }
  if (-not $env:FLUXO_MODEL) { $env:FLUXO_MODEL = 'qwen2.5-0.5b-onnx' }
}
$jobs = @()
try {
  $jobs += Start-Job -ScriptBlock { param($r,$p); Set-Location $r; & $p -m uvicorn ai.app:app --host 127.0.0.1 --port 8056 --no-access-log } -ArgumentList $Root,$Python
  $jobs += Start-Job -ScriptBlock { param($r,$a); Set-Location $r; dotnet $a --urls http://127.0.0.1:5086 } -ArgumentList $Root,$Dll
  $jobs += Start-Job -ScriptBlock { param($w); Set-Location $w; node node_modules/@angular/cli/bin/ng.js serve --host 127.0.0.1 } -ArgumentList $Web
  Write-Host 'Angular: http://127.0.0.1:4200 | Swagger: http://127.0.0.1:5086/swagger'
  Write-Host "Passe de demonstração (somente nesta sessão): $env:FLUXO_DEMO_PASSCODE"
  while (@($jobs | Where-Object State -Match 'Running|NotStarted').Count -eq 3) {
    Receive-Job $jobs
    Start-Sleep -Seconds 1
  }
  Receive-Job $jobs
  throw 'Um dos serviços parou. Verifique as mensagens acima.'
} finally {
  $jobs | Stop-Job -ErrorAction SilentlyContinue
  $jobs | Remove-Job -Force -ErrorAction SilentlyContinue
}
