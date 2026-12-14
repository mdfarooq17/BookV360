param([switch]$PublicTunnel)
$ErrorActionPreference = 'Stop'
$root = 'C:\Users\mdfar\source\repos\DevOps\app'
Set-Location $root
function Wait-Ready($label, [scriptblock]$check) {
    for ($i=0; $i -lt 90; $i++) {
        & $check
        if ($LASTEXITCODE -eq 0) { Write-Host "$label ready" -ForegroundColor Green; return }
        Start-Sleep -Seconds 5
    }
    throw "$label did not become ready. Check Docker Desktop."
}
if (-not (Get-Process 'Docker Desktop' -ErrorAction SilentlyContinue)) {
    Start-Process "$env:ProgramFiles\Docker\Docker\Docker Desktop.exe"
}
Wait-Ready 'Docker' { docker info 2>$null | Out-Null }
Wait-Ready 'Kubernetes' { kubectl --context docker-desktop get node docker-desktop 2>$null | Out-Null }
kubectl --context docker-desktop wait --for=condition=Ready node/docker-desktop --timeout=180s
if ($LASTEXITCODE) { throw 'Node not ready' }
if ((Get-Service Jenkins).Status -ne 'Running') { Start-Service Jenkins }
$token = kubectl --context docker-desktop -n default create token prometheus-monitor --duration=24h
if ($LASTEXITCODE -or -not $token) { throw 'Token creation failed' }
$token | Set-Content -Encoding ASCII -NoNewline "$root\monitoring\prometheus-token.txt"
Remove-Variable token
docker compose -f monitoring/docker-compose.yml up -d
if ($LASTEXITCODE) { throw 'Monitoring startup failed' }
docker compose -f monitoring/docker-compose.yml restart prometheus
if ($LASTEXITCODE) { throw 'Prometheus restart failed' }
kubectl --context docker-desktop -n default rollout status deployment/bookv360 --timeout=360s
if ($LASTEXITCODE) { throw 'Deployment not ready' }
$state = Join-Path $env:LOCALAPPDATA 'BookV360-DevOps'
New-Item -ItemType Directory -Force $state | Out-Null
$listener = Get-NetTCPConnection -LocalPort 5080 -State Listen -ErrorAction SilentlyContinue
if ($listener) {
    throw 'Port 5080 already in use. Close existing port-forward or other listener and rerun. Monitoring is already started.'
}
$p = Start-Process kubectl -ArgumentList '--context docker-desktop -n default port-forward service/bookv360-service 5080:5080 --address 127.0.0.1' -PassThru -RedirectStandardOutput "$state\forward.log" -RedirectStandardError "$state\forward-error.log"
$p.Id | Set-Content "$state\forward.pid"
$ready = $false
for ($i=0; $i -lt 30; $i++) {
    try { if ((Invoke-WebRequest http://127.0.0.1:5080 -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) { $ready=$true; break } } catch {}
    Start-Sleep 2
}
if (-not $ready) { throw 'Application HTTP check failed; inspect forward logs.' }
Write-Host 'BookV360: http://localhost:5080'
Write-Host 'Jenkins: http://localhost:8080'
Write-Host 'Prometheus: http://localhost:9090/targets'
Write-Host 'Grafana: http://localhost:3000/d/bookv360-monitoring'
if ($PublicTunnel) {
    if ((Read-Host 'Confirm dependencies patched and admin secured (YES)') -ne 'YES') { return }
    $t = Start-Process 'C:\DevOpsTools\cloudflared.exe' -ArgumentList 'tunnel --url http://127.0.0.1:5080' -PassThru
    $t.Id | Set-Content "$state\tunnel.pid"
}
