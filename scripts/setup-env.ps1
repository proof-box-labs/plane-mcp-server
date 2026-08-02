# Sets PLANE_API_KEY (read by .mcp.json) from .env.local, if not already set.
# Run once per machine:  .\scripts\setup-env.ps1

if ([Environment]::GetEnvironmentVariable('PLANE_API_KEY', 'User')) {
    Write-Host "PLANE_API_KEY already set."
    return
}

$envFile = Join-Path (Split-Path -Parent $PSScriptRoot) '.env.local'
if (-not (Test-Path $envFile)) {
    Write-Error "Missing .env.local - create it with: PLANE_API_KEY=<your-key>"
    return
}

$key = (Get-Content $envFile | Where-Object { $_ -match '^PLANE_API_KEY\s*=\s*(.+)' } |
        ForEach-Object { $Matches[1].Trim() } | Select-Object -First 1)

if (-not $key) {
    Write-Error "PLANE_API_KEY has no value in .env.local."
    return
}

[Environment]::SetEnvironmentVariable('PLANE_API_KEY', $key, 'User')
$env:PLANE_API_KEY = $key
Write-Host "PLANE_API_KEY set. Restart VS Code so it picks up the variable."
