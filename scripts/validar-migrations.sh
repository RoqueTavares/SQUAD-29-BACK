#!/usr/bin/env bash
# Valida as migrations do EF Core contra o PostgreSQL do docker-compose.
# Pré-requisitos: Docker e .NET 10 SDK.
set -euo pipefail
cd "$(dirname "$0")/.."

[ -f .env ] || cp .env.example .env
set -a; . ./.env; set +a
POSTGRES_PORT="${POSTGRES_PORT:-5432}"

echo "==> Subindo o PostgreSQL"
docker compose up -d db
until docker compose exec -T db pg_isready -U "$POSTGRES_USER" -d rsiv >/dev/null 2>&1; do sleep 1; done

if ! docker compose port db 5432 >/dev/null 2>&1; then
  echo "ERRO: o container do banco não publicou a porta $POSTGRES_PORT." >&2; exit 1
fi
OUTROS=$(lsof -nP -iTCP:"$POSTGRES_PORT" -sTCP:LISTEN 2>/dev/null | awk 'NR>1 && $1 !~ /com\.docke|docker|vpnkit|ssh|limactl/ {print $1" (pid "$2")"}' | sort -u)
if [ -n "$OUTROS" ]; then
  echo "ERRO: outro processo também escuta na porta $POSTGRES_PORT: $OUTROS" >&2
  echo "      Pare-o (ex.: brew services stop postgresql@16) ou defina POSTGRES_PORT=5433 no .env e rode de novo." >&2
  exit 1
fi

echo "==> Restaurando ferramentas e pacotes"
dotnet tool restore
dotnet build src/RSIV.slnx

export ConnectionStrings__Default="Host=localhost;Port=$POSTGRES_PORT;Database=rsiv;Username=$POSTGRES_USER;Password=$POSTGRES_PASSWORD"
export ASPNETCORE_ENVIRONMENT=Production   # evita os logs de debug do EF
EF=(dotnet ef --no-build --project src/RSIV.Infrastructure --startup-project src/RSIV.Api)

echo "==> Conferindo se o modelo bate com o snapshot"
"${EF[@]}" migrations has-pending-model-changes

echo "==> Aplicando (Up), revertendo (Down) e aplicando de novo"
"${EF[@]}" database update
"${EF[@]}" database update 0
"${EF[@]}" database update

echo "==> Migrations válidas"
