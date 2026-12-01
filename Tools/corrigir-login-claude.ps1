# Remove restos de um proxy local do Claude Code (variaveis ANTHROPIC_* e hook UserPromptSubmit).
Write-Host "=== Variaveis de ambiente ANTHROPIC_* ===" -ForegroundColor Cyan
foreach ($s in "User","Machine") {
  $all = [Environment]::GetEnvironmentVariables($s)
  foreach ($k in @($all.Keys)) {
    if ($k -like "ANTHROPIC_*") {
      if ($s -eq "User") {
        [Environment]::SetEnvironmentVariable($k,$null,"User")
        Write-Host "REMOVIDA: $k (usuario)" -ForegroundColor Green
      } else {
        Write-Host "ATENCAO: $k esta no nivel Maquina (precisa de administrador)" -ForegroundColor Yellow
      }
    }
  }
}

$f = Join-Path $HOME ".claude\settings.json"
Write-Host "`n=== $f ===" -ForegroundColor Cyan
if (Test-Path $f) {
  $j = Get-Content $f -Raw | ConvertFrom-Json
  $mudou = $false
  if ($j.env) {
    foreach ($k in @($j.env.PSObject.Properties.Name)) {
      if ($k -like "ANTHROPIC_*") { $j.env.PSObject.Properties.Remove($k); $mudou = $true; Write-Host "REMOVIDA do env: $k" -ForegroundColor Green }
    }
  }
  if ($j.PSObject.Properties.Name -contains "model" -and $j.model -like "auto*") {
    $j.PSObject.Properties.Remove("model"); $mudou = $true; Write-Host "REMOVIDO: model = auto" -ForegroundColor Green
  }
  if ($j.hooks -and ($j.hooks.PSObject.Properties.Name -contains "UserPromptSubmit")) {
    Write-Host "Hook UserPromptSubmit encontrado:" -ForegroundColor Yellow
    ($j.hooks.UserPromptSubmit | ConvertTo-Json -Depth 20) | Write-Host
    $j.hooks.PSObject.Properties.Remove("UserPromptSubmit"); $mudou = $true
    Write-Host "REMOVIDO: hook UserPromptSubmit (fica no backup)" -ForegroundColor Green
  }
  if ($mudou) {
    $bak = "$f.bak-" + (Get-Date -Format "yyyyMMdd-HHmmss")
    Copy-Item $f $bak -Force
    [IO.File]::WriteAllText($f, ($j | ConvertTo-Json -Depth 50), (New-Object Text.UTF8Encoding $false))
    Write-Host "Backup salvo em $bak" -ForegroundColor Gray
  } else { Write-Host "Nada para mudar no settings.json." }
} else { Write-Host "Arquivo nao existe." }

Write-Host "`n=== Perfil do PowerShell ===" -ForegroundColor Cyan
foreach ($p in $PROFILE.CurrentUserAllHosts, $PROFILE.CurrentUserCurrentHost) {
  if (Test-Path $p) {
    $hits = Select-String -Path $p -Pattern "ANTHROPIC"
    if ($hits) { Write-Host "ATENCAO: $p define variaveis:" -ForegroundColor Yellow; $hits | % { Write-Host "  linha $($_.LineNumber): $($_.Line)" } }
  }
}
Write-Host "`nPronto. FECHE todas as janelas do PowerShell e abra uma nova antes de rodar 'claude'." -ForegroundColor Cyan
Read-Host "Aperte Enter para fechar"
