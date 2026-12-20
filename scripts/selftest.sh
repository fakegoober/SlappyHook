#!/usr/bin/env bash
# runs the self test in the game: builds with SelfTest=true, waits for "SelfTest done", prints the result and builds
# normally again. needs the game running with slappyhook as a dev plugin that reloads by itself, and slappy loaded.
# "selftest.sh --windows" also checks window stacking and the catching of slappy's windows. only after changing those.
set -euo pipefail
windows=false
if [[ "${1:-}" == --windows ]]; then windows=true; fi
"$(dirname "$0")/check-colours.sh"
cd "$(dirname "$0")/../SlappyHook"
# move the log first, the normal build packs everything in bin/Release into latest.zip
trap 'mv -f bin/Release/selftest.log obj/selftest.log 2>/dev/null || true; dotnet build -c Release --nologo -v q >/dev/null && echo "Normal build restored."' EXIT
# written by SelfTestLog.cs, dalamud's own log stops at 100 MB
own="bin/Release/selftest.log"
rm -f "$own"
new() { [ -f "$own" ] && grep -a '\[SlappyHook\]' "$own" || true; }
dotnet build -c Release --nologo -v q -p:SelfTest=true -p:SelfTestWindows=$windows | grep -E ' error |warning|Build succeeded' || true
for _ in $(seq 300); do
  sleep 1
  if new | grep -q 'SelfTest done'; then break; fi
done
out="$(new)"
if ! grep -q 'SelfTest done' <<<"$out"; then
  if [ -f "$own" ]; then
    echo "SlappyHook reloaded but the self test did not finish. Is the game window showing (not minimised)?" >&2
  else
    echo "SlappyHook was not reloaded. Is the game open, SlappyHook a dev plugin, automatic reload on?" >&2
  fi
  exit 1
fi
echo "$out" | grep -E 'SelfTest (start|frames|stack|theme|situational size|side panel|main window size|Slappy tab content|Slappy tab fit|Slappy tab layout|Sync card|sync|contrast|round buttons|controls|skipped|state|catch|DPS|power|Settings|settings state|phrases|greying|New from|presets|holes|situational|carry styles|hold styles|dangle|debug|asking size|reset)|BROKEN|MISSING|needs|UNLISTED|Text does not fit|failed|FAILED|SelfTest summary' | sed 's/^.*\[SlappyHook\] //' || true
! grep -qE 'SelfTest member (MISSING [^(]|UNLISTED)|SelfTest setting MISSING|Text does not fit|Slappy member .* failed|SelfTest catch FAILED|SelfTest stack FAILED|SelfTest situational MISSING|SelfTest phrase BROKEN|SelfTest greying WRONG|SelfTest skipped|SelfTest contrast [A-Za-z]+ LOW|SelfTest controls MISSING|SelfTest power FAILED|SelfTest DPS widths .* CHANGES|SelfTest main window size .* CHANGES|SelfTest Slappy tab fit .* (TOO TALL|MOVES)|SelfTest sync (MISSING|FAILED)|SelfTest round buttons .*(MISSING|OFF CENTRE)|SelfTest side panel OFF|SelfTest debug (line MISSING|FAILED|setting FAILED)|SelfTest asking size (CHANGES|MISSING)|SelfTest reset (default|menu) MISSING|SelfTest holes cleanup FAILED' <<<"$out"
