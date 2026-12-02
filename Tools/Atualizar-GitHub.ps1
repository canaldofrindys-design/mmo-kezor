# Baixa para C:\MuProtoUnity o que esta no GitHub (mmo-kezor, branch main).
# Uso: feche o Unity, de duplo clique em Atualizar-GitHub.bat e depois abra o Unity de novo.
#
# Nunca para com "conflito": a pasta fica igual ao GitHub. Antes disso, tudo o que existe so no seu PC e seria trocado
# (arquivo editado aqui, arquivo novo com o mesmo nome de um do GitHub, conflito de uma atualizacao antiga) e copiado para
# C:\MuProtoUnity-copias\<data e hora>, com as mesmas pastas. Arquivos novos que o GitHub nao tem ficam onde estao.
# Commits feitos aqui e nao enviados ficam guardados num branch "copia-local-<data e hora>".
# Para mandar ao GitHub algo que voce mudou, use o Enviar-GitHub.bat ANTES de atualizar.

$ErrorActionPreference = 'Continue'
$Projeto = 'C:\MuProtoUnity'
$Stamp   = Get-Date -Format 'yyyy-MM-dd_HHmm'
$Copias  = "C:\MuProtoUnity-copias\$Stamp"

function Passo($t) { Write-Host ""; Write-Host "==> $t" -ForegroundColor Cyan }
function Falha($t) { Write-Host ""; Write-Host "ERRO: $t" -ForegroundColor Red; Read-Host "Aperte Enter para fechar"; exit 1 }

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { Falha "Git nao encontrado. Rode antes o Enviar-GitHub.bat (ele instala o Git)." }
if (-not (Test-Path (Join-Path $Projeto '.git'))) { Falha "C:\MuProtoUnity ainda nao esta ligado ao GitHub. Rode antes o Enviar-GitHub.bat." }
Set-Location $Projeto

# 1. Unity aberto trava arquivos no Windows
if (Get-Process -Name 'Unity' -ErrorAction SilentlyContinue) {
    Write-Host "O Unity esta aberto. Feche o Unity (salve a cena antes, se quiser) e aperte Enter para continuar." -ForegroundColor Yellow
    Read-Host | Out-Null
    if (Get-Process -Name 'Unity' -ErrorAction SilentlyContinue) { Falha "O Unity continua aberto. Feche e rode de novo." }
}

# 2. Sobra de atualizacao antiga que parou no meio
Passo "Limpando atualizacao antiga que parou no meio (se houver)"
# trava esquecida por um git que fechou no meio (so apaga se nenhum git estiver rodando)
$trava = Join-Path $Projeto '.git\index.lock'
if ((Test-Path -LiteralPath $trava) -and -not (Get-Process -Name 'git' -ErrorAction SilentlyContinue)) {
    Remove-Item -LiteralPath $trava -Force -ErrorAction SilentlyContinue
}
git rebase --abort 2>$null | Out-Null
git merge --abort 2>$null | Out-Null
git cherry-pick --abort 2>$null | Out-Null
git am --abort 2>$null | Out-Null

# 3. O que esta no GitHub
Passo "Baixando a lista do GitHub"
git fetch origin main
if ($LASTEXITCODE -ne 0) { Falha "Nao consegui falar com o GitHub. Confira a internet (ou o login do GitHub) e rode de novo." }

# 4. Commits so deste PC ficam num branch de copia
$locais = 0
$head = git rev-parse --verify -q HEAD 2>$null
if ($head) {
    $locais = [int](git rev-list --count origin/main..HEAD 2>$null)
    if ($locais -gt 0) {
        git branch -f "copia-local-$Stamp" HEAD | Out-Null
        Write-Host "  $locais commit(s) deste PC que nao estao no GitHub guardados no branch copia-local-$Stamp" -ForegroundColor Yellow
    }
}

# 5. Copia de tudo o que seria trocado
Passo "Guardando uma copia do que existe so neste PC"
$copiados = 0
function Copiar($rel) {
    $origem = Join-Path $Projeto $rel
    if (-not (Test-Path -LiteralPath $origem -PathType Leaf)) { return }
    $destino = Join-Path $Copias $rel
    New-Item -ItemType Directory -Force (Split-Path $destino) | Out-Null
    Copy-Item -LiteralPath $origem -Destination $destino -Force
    $script:copiados++
}
$emGitHub = @{}
git ls-tree -r --name-only origin/main | ForEach-Object { $emGitHub[$_] = $true }
# arquivos do git mexidos aqui (editados, apagados, em conflito)
git -c core.quotepath=false diff --name-only HEAD 2>$null | ForEach-Object { Copiar $_ }
git -c core.quotepath=false diff --name-only --diff-filter=U 2>$null | ForEach-Object { Copiar $_ }
# arquivos novos daqui que tem o mesmo nome de um do GitHub (seriam trocados)
git -c core.quotepath=false ls-files --others --exclude-standard | Where-Object { $emGitHub.ContainsKey($_) } | ForEach-Object { Copiar $_ }
if ($copiados -gt 0) { Write-Host "  $copiados arquivo(s) copiados para $Copias" -ForegroundColor Yellow }
else { Write-Host "  nada a guardar" }

# 6. A pasta fica igual ao GitHub (arquivos novos que o GitHub nao tem continuam aqui)
Passo "Atualizando a pasta"
git checkout -f -B main origin/main
if ($LASTEXITCODE -ne 0) { Falha "Nao consegui atualizar (algum arquivo aberto em outro programa?). Feche o Unity e o Blender e rode de novo." }
git reset --hard origin/main | Out-Null
git branch --set-upstream-to=origin/main main 2>$null | Out-Null

Write-Host ""
git log -3 --pretty=format:"  %h  %s" ; Write-Host ""
Write-Host ""
Write-Host "PRONTO! Projeto igual ao GitHub. Abra o Unity e espere ele recarregar." -ForegroundColor Green
if ($copiados -gt 0) { Write-Host "Copia do que era so deste PC: $Copias" -ForegroundColor Yellow }
if ($locais -gt 0) { Write-Host "Commits deste PC guardados no branch: copia-local-$Stamp" -ForegroundColor Yellow }
Read-Host "Aperte Enter para fechar"
