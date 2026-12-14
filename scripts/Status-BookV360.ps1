Get-Service Jenkins
 docker version --format '{{.Server.Version}}'
kubectl --context docker-desktop get nodes
kubectl --context docker-desktop -n default get deployments,pods,services
 docker compose -f 'C:\Users\mdfar\source\repos\DevOps\app\monitoring\docker-compose.yml' ps
foreach ($url in @('http://127.0.0.1:5080','http://localhost:8080/login','http://localhost:3000/api/health','http://localhost:9090/-/ready')) {
    try { Write-Host "$url : $((Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 5).StatusCode)" } catch { Write-Warning "$url : unavailable" }
}
try {
    $q = [uri]::EscapeDataString('up{job="kubernetes-cadvisor"}')
    $r = Invoke-RestMethod "http://localhost:9090/api/v1/query?query=$q" -TimeoutSec 5
    $r.data.result | ForEach-Object { Write-Host "Kubernetes metrics target: $($_.value[1]) (1=UP)" }
    if (-not $r.data.result) { Write-Warning 'No Kubernetes metrics target found' }
} catch { Write-Warning 'Prometheus query unavailable' }
