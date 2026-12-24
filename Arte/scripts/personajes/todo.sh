#!/bin/bash
# todo.sh [-p] N...: construye (salvo con -p), pinta y monta; dos a la vez
cd "$(dirname "$0")"; export OPENBLAS_NUM_THREADS=1; B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"; [ "$1" = "-p" ] && { SOLO=1; shift; }
f(){ [ -z "$SOLO" ] && "$B" --background --factory-startup --python construye.py -- $1 2>&1 | grep -E "CONSTR|Error|error|line [0-9]+"; python -X utf8 pinta.py $1 2>&1 | grep -E "PINTADO|texeles|Error|error|line [0-9]+"; "$B" --background --factory-startup --python monta.py -- $1 2>&1 | grep -E "Error|error|line [0-9]+"; magick montage o/$1_v[0-5].png -tile 6x1 -geometry +2+2 -quality 90 o/$1.jpg; }
i=0; for n in "$@"; do f $n & i=$((i+1)); [ $((i%2)) = 0 ] && wait; done; wait
