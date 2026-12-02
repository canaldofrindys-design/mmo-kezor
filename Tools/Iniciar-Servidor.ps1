# Liga o servidor dedicado do Kezor neste PC (o mesmo que roda no VPS), sem precisar do Unity aberto.
# Uso: duplo clique em Iniciar-Servidor.bat. A janela que abrir E o servidor: deixe aberta enquanto jogam.
# Para desligar: digite "sair" na janela (salva todo mundo) ou feche a janela.
# Depois: abra o jogo, escolha o servidor Kezor na lista (o endereco ja vem no jogo) e entre com a sua conta.
# Com -DoisCanais (Iniciar-Servidor-2canais.bat) liga o Canal 1 (55901) e o Canal 2 (55902) no mesmo servidor.
# Com -TesteCerco (Iniciar-Servidor-TesteCerco.bat) o relogio do servidor comeca no sabado desta semana as 20:58 (Brasilia), 2 min antes
# da batalha do cerco, e anda normal dai em diante. So para teste: os saves ficam numa pasta separada.
# Com -Relogio "AAAA-MM-DD HH:MM" o relogio comeca na hora dada (mesma pasta de teste). Ex.: domingo para inscrever as guildas,
# terca para as Insignias, e depois -TesteCerco para a batalha da mesma semana.
param([switch]$DoisCanais, [switch]$TesteCerco, [string]$Relogio = '')

$ErrorActionPreference = 'Continue'
$Projeto = Split-Path -Parent $PSScriptRoot
$Config  = Join-Path $PSScriptRoot 'servidor-local.txt'
$Saida   = Join-Path $Projeto 'Build\Publish\local'
$Unity   = Join-Path $env:USERPROFILE 'AppData\LocalLow\DefaultCompany\MuProtoUnity\kezor'
$Dados   = Join-Path $Unity 'servidor-dedicado'
$Porta   = 55901

function Passo($t) { Write-Host ""; Write-Host "==> $t" -ForegroundColor Cyan }
function Falha($t) { Write-Host ""; Write-Host "ERRO: $t" -ForegroundColor Red; Read-Host "Aperte Enter para fechar"; exit 1 }

# 1. .NET 8 SDK (para montar o servidor)
Passo "Verificando o .NET 8"
$temSdk = $false
if (Get-Command dotnet -ErrorAction SilentlyContinue) { $temSdk = (dotnet --list-sdks | Select-String '^8\.') -ne $null }
if (-not $temSdk) {
    Write-Host ".NET 8 SDK nao encontrado. Instalando pelo winget (vai pedir confirmacao)..."
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { Falha "winget nao existe neste Windows. Instale o .NET 8 SDK em https://dotnet.microsoft.com/download e rode de novo." }
    winget install --id Microsoft.DotNet.SDK.8 -e --source winget --accept-package-agreements --accept-source-agreements
    $env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Falha "O .NET foi instalado, mas precisa abrir uma janela nova. Feche esta e rode de novo." }
}

# 2. Conta GM (guardada em Tools\servidor-local.txt, que nao vai para o GitHub)
$gm = ''
if (Test-Path $Config) { foreach ($l in Get-Content $Config) { if ($l -match '^gm=(.*)$') { $gm = $Matches[1].Trim() } } }
else {
    $gm = (Read-Host "Sua conta no jogo que vai ser GM (pode deixar vazio)").Trim()
    Set-Content $Config @("gm=$gm") -Encoding ASCII
}

# 3. Porta livre? (o jogo com "Servidor deste PC" aberto ja usa a mesma porta)
$Portas = @($Porta); if ($DoisCanais) { $Portas += ($Porta + 1) }
foreach ($p in $Portas) {
    $ocupada = Get-NetTCPConnection -LocalPort $p -State Listen -ErrorAction SilentlyContinue
    if ($ocupada) { Falha "A porta $p ja esta em uso (outro servidor ja esta ligado). Feche o outro e rode de novo." }
}

# 4. Monta o servidor (so recompila o que mudou)
Passo "Montando o servidor"
dotnet build (Join-Path $Projeto 'Build\Headless\Kezor.Server.csproj') -c Release -o $Saida --nologo -v q
if ($LASTEXITCODE -ne 0) { Falha "A montagem do servidor falhou. Tire um print e mande para o Claude." }

# 5. Primeira vez: traz os herois do "Servidor deste PC" do jogo (os arquivos originais ficam onde estao)
if (-not (Test-Path $Dados)) {
    New-Item -ItemType Directory -Force $Dados | Out-Null
    $doJogo = Join-Path $Unity 'servidor'
    if (Test-Path (Join-Path $doJogo 'accounts')) {
        Copy-Item (Join-Path $doJogo '*') $Dados -Recurse -Force
        Write-Host "  Contas e herois do 'Servidor deste PC' copiados para o servidor dedicado."
    }
}

# 6. Liga (a janela vira o console do servidor: ajuda, online, aviso, banir, sair...)
Passo "Servidor ligado na porta $Porta"
Write-Host "  Agora abra o jogo, escolha o servidor Kezor na lista e entre com a sua conta."
Write-Host "  Saves em $Dados"
Write-Host "  Para desligar com seguranca, digite: sair"
$serv = @("$Porta", '--data', $Dados, '--name', "Servidor de $env:USERNAME")
if ($gm -ne '') { $serv += @('--gm-account', $gm) }
if ($DoisCanais) { $serv += @('--channels', ($Portas -join ',')); Write-Host "  Canais: $($Portas -join ', ')" }
if ($TesteCerco) {
    $hoje = Get-Date
    $dias = (([int][DayOfWeek]::Saturday) - [int]$hoje.DayOfWeek + 7) % 7
    $Relogio = $hoje.Date.AddDays($dias).ToString('yyyy-MM-dd') + ' 20:58'
}
if ($Relogio -ne '') {
    $serv[2] = Join-Path $Unity 'servidor-teste-cerco'
    $serv += @('--relogio', $Relogio)
    Write-Host "  TESTE: o relogio do servidor comeca em $Relogio (Brasilia). Saves em $($serv[2])" -ForegroundColor Yellow
}
& (Join-Path $Saida 'Kezor.Server.exe') @serv
Read-Host "Servidor desligado. Aperte Enter para fechar"
