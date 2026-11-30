Set-Location -LiteralPath $PSScriptRoot

docker compose -f compose.yaml -f compose.db.yaml up -d --build
$exitCode = $LASTEXITCODE

if ($exitCode -eq 0) {
    docker compose -f compose.yaml -f compose.db.yaml ps
    $exitCode = $LASTEXITCODE
}

if ($exitCode -eq 0) {
    Write-Host "`nDeployment completed successfully." -ForegroundColor Green
} else {
    Write-Host "`nDeployment failed with exit code $exitCode." -ForegroundColor Red
}

Read-Host "`nPress Enter to close"
exit $exitCode