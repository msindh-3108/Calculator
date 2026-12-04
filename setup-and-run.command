#!/bin/bash
# Sets up .NET 10, restores packages, runs tests and starts the calculator.
set -euo pipefail
cd "$(dirname "$0")"
URL="https://localhost:7043"

has_sdk10() { [ -x "$1" ] && "$1" --list-sdks 2>/dev/null | grep -q '^10\.'; }

DOTNET=""
for c in "$(command -v dotnet || true)" /usr/local/share/dotnet/dotnet "$HOME/.dotnet/dotnet"; do
  if [ -n "$c" ] && has_sdk10 "$c"; then DOTNET="$c"; break; fi
done

if [ -z "$DOTNET" ]; then
  echo "==> Installing .NET 10 SDK into ~/.dotnet (from Microsoft, no admin password)"
  tmp="$(mktemp -d)"
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$tmp/dotnet-install.sh"
  bash "$tmp/dotnet-install.sh" --channel 10.0 --install-dir "$HOME/.dotnet"
  DOTNET="$HOME/.dotnet/dotnet"
  export DOTNET_ROOT="$HOME/.dotnet"
elif [ "$DOTNET" = "$HOME/.dotnet/dotnet" ]; then
  export DOTNET_ROOT="$HOME/.dotnet"
fi
export PATH="$(dirname "$DOTNET"):$PATH:$HOME/.dotnet/tools"
echo "==> Using .NET SDK $(dotnet --version)"

echo "==> Restoring packages and building"
dotnet build src/Calculator.Web

echo "==> Running tests with coverage"
rm -rf TestResults coverage
if dotnet test Calculator.slnx --settings coverage.runsettings \
     --collect:"XPlat Code Coverage" --results-directory TestResults; then
  { command -v reportgenerator >/dev/null || dotnet tool install --global dotnet-reportgenerator-globaltool; } \
    && reportgenerator '-reports:TestResults/**/coverage.cobertura.xml' '-targetdir:coverage' \
         '-reporttypes:Html;MarkdownSummaryGithub' \
    && rm -rf TestResults \
    || echo "!! Coverage report failed (the app will still start)"
else
  echo "!! Tests failed (the app will still start)"
fi

echo "==> Trusting the local HTTPS certificate (macOS may ask for your password)"
dotnet dev-certs https --trust || echo "!! Certificate not trusted; your browser may warn you"

echo "==> Starting $URL  (press Control+C to stop)"
( for _ in $(seq 1 90); do
    if curl -ks -o /dev/null "$URL/Login"; then open "$URL"; break; fi
    sleep 1
  done ) &
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Calculator.Web --urls "$URL"
