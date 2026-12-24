#!/bin/bash
# anima.sh N...: esqueleto + animaciones (deja o/r/<P>/<P>.blend, _anim.blend y .fbx). Dos a la vez
cd "$(dirname "$0")"; export OPENBLAS_NUM_THREADS=1; W=$(cygpath -m "$PWD"); B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"; A=..
f(){ P=$1; [ $1 = Albert ] && P=Albert2; mkdir -p o/r/$P
"$B" --background o/$1_malla.blend --python esqueleto.py -- $1 $P $W/o/r/$P > o/r/$P/esq.log 2>&1; grep -E "^ESQUELETO|^[A-Za-z]*Error|line [0-9]+" o/r/$P/esq.log
"$B" --background o/r/$P/$P.blend --python $A/animaciones_equipo.py -- $P $W/o/r/$P/${P}_anim.blend $W/o/r/$P/$P.fbx > o/r/$P/ani.log 2>&1; grep -E "^CABEZA|^LISTO|^[A-Za-z]*Error|line [0-9]+" o/r/$P/ani.log
"$B" --background o/r/$P/${P}_anim.blend --python estira.py 2>&1 | grep -E "^EST|^SUELO|^[A-Za-z]*Error|line [0-9]"; }
i=0; for n in "$@"; do f $n & i=$((i+1)); [ $((i%2)) = 0 ] && wait; done; wait
