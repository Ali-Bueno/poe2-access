#!/bin/sh
# Re-run on release day: ./run.sh "<game dir>" "<work dir>" ; needs the built dumper (tools/research/gamedata/dumper, copy oo2core.dll beside it).
G="$1"; W="$2"; D="$(dirname "$0")/../gamedata/dumper/bin/Release/net10.0/dumper.exe"
mkdir -p "$W/dump/ot" "$W/dump/arm" "$W/dump/dat"
LIST=1 "$D" "$G" "$W/dump" x; mv "$(dirname "$D")/all.txt" "$W/dump/all.txt" 2>/dev/null
EXTS=.ot "$D" "$G" "$W/dump/ot" metadata/
EXTS=.arm "$D" "$G" "$W/dump/arm" metadata/terrain/gallows metadata/terrain/maps metadata/terrain/interlude
BIN=1 EXTS=.datc64 "$D" "$G" "$W/dump/dat" data/balance/clientstrings data/balance/spanish/clientstrings data/balance/worldareas data/balance/spanish/worldareas data/balance/minimapicons
python -I "$(dirname "$0")/subzones.py" "$W/dump" "$W/out"
