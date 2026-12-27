#!/bin/bash
# shoot.sh <shot> <day|dusk> <percent> <samples> <work folder>: one picture -> <work folder>/<shot>-<time>.png
here="$(cd "$(dirname "$0")" && pwd -W)"; work="$(cygpath -m "$5")"
[ -f "$work/tex/label.png" ] || py -3.14 -P -X utf8 "$here/textures.py" "$work/tex"
bash /c/Programming/N3A-Studios/gpu.sh "${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}" -b --factory-startup --python-exit-code 3 \
  --python "$here/render.py" -- "$1" "$2" "$3" "$4" "$work/$1-$2.png" "$work/tex" > "$work/$1-$2.log" 2>&1
s=$?; grep -E "DEVICE|SIGN|MARK|FLAT|BUILT|DONE|Error|error|line |waiting" "$work/$1-$2.log"; exit $s
