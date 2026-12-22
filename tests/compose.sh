#!/usr/bin/env bash
set -euo pipefail

# Run only against isolated, disposable projects, never a developer's Compose volumes.
export CIVIX_DB_PASSWORD=$(openssl rand -hex 32)
export CIVIX_BIND=127.0.0.1
export CIVIX_PORT=${TEST_PORT:-18080}
export TEST_URL=http://127.0.0.1:$CIVIX_PORT
export TEST_ARCHIVE=$(mktemp)
export CIVIX_VERSION=test-$(openssl rand -hex 6)
compose() { docker compose --env-file /dev/null -p "civix-$CIVIX_VERSION-$project" -f compose.image.yaml "$@"; }
cleanup() {
  result=$?
  if ((result)); then compose logs --tail 80; fi
  for project in new restore; do compose down --volumes; done
  rm -f "$TEST_ARCHIVE"
}
start() {
  compose up --pull never -d
  curl -fsS --retry 30 --retry-all-errors --retry-delay 1 "$TEST_URL/" -o /dev/null
}
project=new
trap cleanup EXIT
docker compose --env-file /dev/null config -q
docker build -t "ghcr.io/teo230/civix:$CIVIX_VERSION" .
compose pull db
start
curl -fsS "$TEST_URL/licenza" | cmp LICENSE -
curl -fsS "$TEST_URL/attribuzioni" | cmp THIRD-PARTY-NOTICES.md -
if [[ -f src/Civix.Web/Distribution/civix-source.zip ]]; then
  curl -fsS "$TEST_URL/sorgenti" | cmp src/Civix.Web/Distribution/civix-source.zip -
fi
read_code() { compose exec -T web cat /data/files/audit/setup.log | sed -n 's/.*token=\([A-F0-9]\{64\}\)$/\1/p'; }
code=$(read_code)
[[ ${#code} == 64 ]]
compose down
start
[[ $(read_code) == "$code" ]]
TEST_SETUP_CODE="$code" node tests/smoke.mjs new
[[ -z $(read_code) ]]
if compose logs web | grep -F "$code" >/dev/null; then exit 1; fi
compose down
start
compose exec -T db psql -U civix -v ON_ERROR_STOP=1 <<'SQL'
INSERT INTO "Accounts" ("Id", "Email", "PasswordHash", "RoleId")
SELECT gen_random_uuid(), 'assigned@example.test', '', "Id" FROM "Roles" WHERE "Name" = 'Volontario';
SQL
TEST_ASSIGNED_ROLE=1 node tests/smoke.mjs restart
[[ $(compose exec -T db psql -U civix -Atc 'SELECT r."Name" FROM "Accounts" a JOIN "Roles" r ON a."RoleId" = r."Id" WHERE a."Email" = $$assigned@example.test$$') == Volontario ]]
compose down
project=restore
start
TEST_SETUP_CODE="$(read_code)" node tests/smoke.mjs restore
[[ -z $(read_code) ]]
