#!/usr/bin/env bash
set -euo pipefail

SONAR_HOST_URL="${SONAR_HOST_URL:-http://localhost:9000}"
PROJECT_KEY="${PROJECT_KEY:-MultiTERP}"
PROJECT_NAME="${PROJECT_NAME:-MultiTERP}"
CONFIGURATION="${CONFIGURATION:-Release}"
TOKEN="${SONAR_TOKEN:-}"

if [[ -z "$TOKEN" ]]; then
  echo "SONAR_TOKEN is not set. Create a token in SonarQube (My Account > Security), then export SONAR_TOKEN=<token>." >&2
  exit 1
fi

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
SOLUTION="$ROOT/MultiTERP.sln"
RUN_SETTINGS="$ROOT/tests/coverlet.runsettings"
RESULTS="$ROOT/artifacts/coverage"
COVERAGE_GLOB="artifacts/coverage/**/coverage.opencover.xml"

if [[ ! -f "$SOLUTION" ]]; then
  echo "Solution not found: $SOLUTION" >&2
  exit 1
fi

if ! command -v dotnet-sonarscanner >/dev/null 2>&1; then
  echo "Installing dotnet-sonarscanner..."
  dotnet tool install --global dotnet-sonarscanner
fi

rm -rf "$RESULTS"

cd "$ROOT"

dotnet sonarscanner begin \
  "/k:$PROJECT_KEY" \
  "/n:$PROJECT_NAME" \
  "/d:sonar.host.url=$SONAR_HOST_URL" \
  "/d:sonar.token=$TOKEN" \
  "/d:sonar.cs.opencover.reportsPaths=$COVERAGE_GLOB"

dotnet build "$SOLUTION" -c "$CONFIGURATION" --no-incremental

dotnet test "$SOLUTION" -c "$CONFIGURATION" --no-build \
  --settings "$RUN_SETTINGS" --results-directory "$RESULTS"

dotnet sonarscanner end "/d:sonar.token=$TOKEN"

echo "Analysis uploaded to $SONAR_HOST_URL (project: $PROJECT_KEY)."
