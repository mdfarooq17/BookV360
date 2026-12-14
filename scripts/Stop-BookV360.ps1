$root = 'C:\Users\mdfar\source\repos\DevOps\app'
$state = Join-Path $env:LOCALAPPDATA 'BookV360-DevOps'
foreach ($item in @(@{File='tunnel.pid';Name='cloudflared';Match='tunnel --url http://127.0.0.1:5080'},@{File='forward.pid';Name='kubectl';Match='port-forward service/bookv360-service 5080:5080'})) {
    $file = Join-Path $state $item.File
    if (Test-Path $file) {
        $processId = [int](Get-Content $file)
        $p = Get-CimInstance Win32_Process -Filter "ProcessId=$processId" -ErrorAction SilentlyContinue
        if ($p -and $p.Name -eq ($item.Name + '.exe') -and $p.CommandLine -like ('*'+$item.Match+'*')) { Stop-Process -Id $processId }
        Remove-Item $file
    }
}
docker compose -f "$root\monitoring\docker-compose.yml" stop
Write-Host 'Monitoring stopped. Kubernetes deployment, Jenkins, images and volumes preserved.'
