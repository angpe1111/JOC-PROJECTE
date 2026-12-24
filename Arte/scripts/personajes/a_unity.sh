#!/bin/bash
# a_unity.sh N...: lleva el FBX, la textura y el retrato al juego (nombres del juego: Raul Albert2 Lisboa Clement JoanRamon)
cd "$(dirname "$0")"; export OPENBLAS_NUM_THREADS=1; W=$(cygpath -m "$PWD"); B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"; J=../../../TallerInformatico/Assets/_Juego
for P in "$@"; do "$B" --background --python retrato.py -- $W/o/r/$P/${P}_anim.blend $W/o/r/$P/retrato.png 2>&1 | grep -E "Error|line [0-9]+"
cp o/r/$P/$P.fbx o/r/$P/${P}_color.png $J/Modelos/$P/; magick o/r/$P/retrato.png -trim +repage -background none -gravity south -extent "%[fx:max(w,h)]x%[fx:max(w,h)]" -resize 512x512 $J/Resources/Retratos/$P.png; echo PASADO $P; done
