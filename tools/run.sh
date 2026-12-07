#!/bin/sh
# Usage: sh tools/run.sh control|fixed [profile] [natural]
# With natural, the game (or a mod like LethalLevelLoader) chooses each building as usual: use it for a copy of a modpack.
# It only takes profiles called ColliderFix-something, so it can never use a real pack.
# Runs the collider test once (in the ColliderFix-Test profile unless told otherwise), without the fix (control) or with it (fixed). The game quits by
# itself. EACH RUN NEEDS THE USER'S YES. Never runs while the game is open, or with less than 5.5 GB of memory free.
case "$1" in control) EXTRA="--collider-control";; fixed) EXTRA="";; *) echo "control or fixed?"; exit 2;; esac
PROFILE="${2:-ColliderFix-Test}"
case "$PROFILE" in ColliderFix-*) ;; *) echo "Only profiles called ColliderFix-something"; exit 2;; esac
[ "$3" = "natural" ] && EXTRA="$EXTRA --collider-natural"
BASE="$APPDATA/Thunderstore Mod Manager/DataFolder/LethalCompany/profiles/$PROFILE"
OUT="$BASE/BepInEx/ColliderFix-results/$1"
STEAM="/c/Program Files (x86)/Steam/steam.exe"
running() { tasklist //FI "IMAGENAME eq Lethal Company.exe" //NH | grep -qi "lethal company"; }

if running; then echo "Lethal Company is already running: not starting."; exit 2; fi
# Her settings and saves are shared by every profile: snapshot them now, put them back when this script exits (guard.sh, 2026-12-07).
GUARD="$(dirname "$0")/../../modpack-builder/tools/smoketest/guard.sh"
if [ -f "$GUARD" ]; then . "$GUARD"; guard_begin || exit 4; else echo "WARNING: $GUARD not found, so her settings file is NOT protected"; fi
[ -d "$BASE" ] || { echo "No $PROFILE profile"; exit 2; }
FREE=$(powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1024)" | tr -d '\r')
echo "Memory available: $FREE MB"
[ "$FREE" -ge 5500 ] || { echo "Not enough memory: not starting."; exit 3; }
REPO="$(cd "$(dirname "$0")/.." && pwd)"
# the measuring code is only in Debug builds (release builds have no test code)
dotnet build -c Debug "$(cygpath -w "$REPO/src/ColliderFix")" -v q -nologo || { echo "The Debug build failed."; exit 2; }
mkdir -p "$BASE/BepInEx/plugins/ColliderFix"
cp "$REPO/src/ColliderFix/bin/Debug/netstandard2.1/ColliderFix.dll" "$BASE/BepInEx/plugins/ColliderFix/" || exit 2
rm -f "$OUT/status.txt"
PRELOADER="$(cygpath -w "$BASE/BepInEx/core/BepInEx.Preloader.dll")"
# Blame Finder in every mod test (her rule, 2026-12-05); skipped with MB_NO_BLAME=1
[ -f "$(dirname "$0")/../../blame-finder/tools/add-to-profile.sh" ] && sh "$(dirname "$0")/../../blame-finder/tools/add-to-profile.sh" "$BASE"
# Core essentials in every mod test (her rule, 2026-12-05): adds whatever the profile is missing; MB_NO_CORE=1 skips (bare control runs only)
CORE="$(dirname "$0")/../../modpack-builder/tools/smoketest/core.py"
if [ -f "$CORE" ]; then python -I "$CORE" ensure "$PROFILE" || { echo "Core essentials missing: not starting."; exit 2; }; else echo "WARNING: $CORE not found, so the Core essentials were not checked"; fi
echo "Starting Lethal Company ($1)..."
"$STEAM" -applaunch 1966720 --doorstop-enabled true --doorstop-target-assembly "$PRELOADER" --collider-test $EXTRA >/dev/null 2>&1 </dev/null &

for i in $(seq 1 60); do running && break; sleep 2; done
running || { echo "The game didn't start."; exit 1; }
for i in $(seq 1 1260); do
  if [ -f "$OUT/status.txt" ] && ! grep -q '^RUNNING' "$OUT/status.txt"; then break; fi
  running || break
  sleep 2
done
for i in $(seq 1 30); do running || break; sleep 2; done
running && echo "WARNING: the game is still open."
cp "$BASE/BepInEx/LogOutput.log" "$OUT/LogOutput.log" 2>/dev/null
cat "$OUT/status.txt" 2>/dev/null || { echo "No result. See $BASE/BepInEx/LogOutput.log"; exit 1; }
echo
grep -q '^OK' "$OUT/status.txt"
