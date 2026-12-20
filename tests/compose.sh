#!/usr/bin/env bash
set -euo pipefail

# Run only against isolated, disposable projects, never a developer's Compose volumes.
export CIVIX_DB_PASSWORD=$(openssl rand -hex 32)
export CIVIX_SETUP_TOKEN=$(openssl rand -hex 32)
export CIVIX_BIND=127.0.0.1
export CIVIX_PORT=${TEST_PORT:-18080}
export TEST_URL=http://127.0.0.1:$CIVIX_PORT
export TEST_ARCHIVE=$(mktemp)
export CIVIX_VERSION=test-$(openssl rand -hex 6)
export CIVIX_ADMIN_EMAIL="" CIVIX_ADMIN_PASSWORD="" CIVIX_NAME="" CIVIX_RESTORE=""
export CIVIX_SECURE_COOKIES=false
compose() { docker compose --env-file /dev/null -p "civix-$CIVIX_VERSION-$project" -f compose.image.yaml "$@"; }
cleanup() {
  result=$?
  if ((result)); then compose logs --tail 80; fi
  for project in new restore env; do compose down --volumes; done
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
node tests/smoke.mjs new
compose down
export CIVIX_SETUP_TOKEN=""
start
node tests/smoke.mjs restart
compose down
project=restore
export CIVIX_SETUP_TOKEN=$(openssl rand -hex 32)
start
node tests/smoke.mjs restore
compose down
project=env
export CIVIX_SETUP_TOKEN="" CIVIX_NAME='Gruppo Civix Test'
export CIVIX_ADMIN_EMAIL='admin@example.test' CIVIX_ADMIN_PASSWORD='Test-only-020!'
start
node tests/smoke.mjs env
