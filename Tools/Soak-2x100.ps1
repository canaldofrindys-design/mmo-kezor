# Soak de 2 canais x 100 bots (story soak-100-bots 003): roda os bots DESTE PC contra o servidor (o VPS de referencia),
# os dois canais ao mesmo tempo, e guarda o resultado em production\qa\evidence\soak-2x100\.
# Uso: duplo clique em Soak-2x100.bat (pergunta o endereco e o cenario).
# Durante a rodada, no console do servidor, digite "status" a cada minuto (p99 do tick; 1800 ticks por minuto = 30 Hz).
# Versao Linux/macOS: Tools/soak-2x100.sh (a mesma coisa, testada no container).

$ErrorActionPreference = 'Stop'
$Projeto = Split-Path -Parent $PSScriptRoot
$Saida   = Join-Path $Projeto 'production\qa\evidence\soak-2x100'
$Bots    = Join-Path $Projeto 'Build\Bots'

$hostVps = (Read-Host "Endereco do servidor (ex.: 203.0.113.10)").Trim()
if ($hostVps -eq '') { Write-Host "Sem endereco, nada a fazer."; Read-Host "Enter para fechar"; exit 1 }
$cenario = (Read-Host "Cenario: praca ou combate [praca]").Trim().ToLower(); if ($cenario -eq '') { $cenario = 'praca' }
$portas  = (Read-Host "Portas dos 2 canais [55901,55902]").Trim(); if ($portas -eq '') { $portas = '55901,55902' }
$pins    = (Read-Host "Pin TLS do servidor (vazio = sem TLS)").Trim()
$p = $portas.Split(',')

New-Item -ItemType Directory -Force -Path $Saida | Out-Null
Write-Host "Montando os bots..."
dotnet build $Bots -c Release -v q | Out-Null
$dll = Join-Path $Bots 'bin\Release\net8.0\Kezor.Bots.dll'
$stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMdd-HHmm')
$procs = @()
for ($i = 0; $i -lt 2; $i++) {
    $log = Join-Path $Saida "$stamp-$cenario-canal$($i + 1).log"
    $argv = @("`"$dll`"", '--host', $hostVps, '--port', $p[$i].Trim(), '--count', '100', '--scenario', $cenario, '--seconds', '600', '--prefix', @('soa', 'sob')[$i])
    if ($pins -ne '') { $args += @('--pins', $pins) }
    $procs += Start-Process -FilePath 'dotnet' -ArgumentList $argv -RedirectStandardOutput $log -RedirectStandardError "$log.err" -NoNewWindow -PassThru
}
Write-Host "Rodando 10 min (mais ate 1 min de entrada). Nao feche esta janela."
$procs | Wait-Process
foreach ($i in 1, 2) {
    $log = Join-Path $Saida "$stamp-$cenario-canal$i.log"
    Write-Host "== canal $i"
    $dentro = $false
    foreach ($l in Get-Content $log) { if ($l -like 'Resultado*') { $dentro = $true }; if ($dentro) { Write-Host $l } }
}
Write-Host ""
Write-Host "Logs em $Saida. Anote os numeros do 'status' do servidor em production\qa\evidence\soak-2x100.md."
Read-Host "Enter para fechar"
