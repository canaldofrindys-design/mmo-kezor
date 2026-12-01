#!/usr/bin/env bash
# Soak de 2 canais x 100 bots (story soak-100-bots 003). Roda os bots DESTA máquina contra um servidor (o VPS de referência),
# os dois canais ao mesmo tempo, e guarda o resultado em production/qa/evidence/soak-2x100/.
# Uso: Tools/soak-2x100.sh <host> [praca|combate] [porta1,porta2] [pins]
#   ex.: Tools/soak-2x100.sh 203.0.113.10 combate 55901,55902
# Durante a rodada, no console do servidor, digite "status" a cada minuto (p99 do tick e ticks por minuto = 1800 para 30 Hz).
set -euo pipefail
HOST=${1:?informe o endereço do servidor}
SCEN=${2:-praca}
PORTS=${3:-55901,55902}
PINS=${4:-}
COUNT=${COUNT:-100}
SECONDS_RUN=${SECONDS_RUN:-600}
ROOT=$(cd "$(dirname "$0")/.." && pwd)
OUT="$ROOT/production/qa/evidence/soak-2x100"
mkdir -p "$OUT"
STAMP=$(date -u +%Y%m%d-%H%M)
dotnet build "$ROOT/Build/Bots" -c Release -v q > /dev/null
BOTS="$ROOT/Build/Bots/bin/Release/net8.0/Kezor.Bots.dll"
IFS=, read -r P1 P2 <<< "$PORTS"
EXTRA=(); [ -n "$PINS" ] && EXTRA=(--pins "$PINS")
echo "Soak $SCEN: $COUNT bots em $HOST:$P1 e $COUNT em $HOST:$P2, $SECONDS_RUN s. Logs em $OUT"
dotnet "$BOTS" --host "$HOST" --port "$P1" --count "$COUNT" --scenario "$SCEN" --seconds "$SECONDS_RUN" --prefix soa "${EXTRA[@]}" > "$OUT/$STAMP-$SCEN-canal1.log" 2>&1 &
A=$!
dotnet "$BOTS" --host "$HOST" --port "$P2" --count "$COUNT" --scenario "$SCEN" --seconds "$SECONDS_RUN" --prefix sob "${EXTRA[@]}" > "$OUT/$STAMP-$SCEN-canal2.log" 2>&1 &
B=$!
RA=0; RB=0
wait $A || RA=$?
wait $B || RB=$?
for f in "$OUT/$STAMP-$SCEN-canal1.log" "$OUT/$STAMP-$SCEN-canal2.log"; do echo "== $(basename "$f")"; sed -n '/^Resultado/,$p' "$f"; done
[ $RA -eq 0 ] && [ $RB -eq 0 ] && echo "OK: nenhum bot caiu nos dois canais" || echo "ATENÇÃO: houve bot caído (veja os logs)"
