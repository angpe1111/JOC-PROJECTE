# Personajes del juego (Raúl, Albert, Artem, Klemen y Joan Ramon)

Estos scripts hacen los cinco muñecos: esculpen cabeza, ropa, pelo, manos y zapatos, pintan la textura, ponen el
esqueleto y hornean las 24 animaciones. El estilo es el del primer Raúl (`Personajes/Poxe/Poxe.blend`), que sigue
prestando el esqueleto y el reparto de pesos.

**Para retocar un personaje a mano no hace falta nada de esto:** abre `Arte/Personajes/<Nombre>/<Nombre>.blend`,
cámbialo en Blender y exporta el FBX encima de `TallerInformatico/Assets/_Juego/Modelos/<Nombre>/<Nombre>.fbx`.

## Rehacerlos desde cero

Hace falta Blender 5.3, Python con `numpy`, `opencv-python` y `Pillow`, e ImageMagick (para las vistas).
Si Blender no está en su carpeta normal, pon su ruta en la variable `BLENDER`.

1. Pon en `fotos/` los dibujos del equipo (están en el Drive): `cl_ia.jpg` (Klemen) y `al_ia.jpg` (Albert).
2. `python limpia.py && python linea.py && python tiras.py` prepara esos dibujos en `o/`;
   `python estampa.py && python dibujos_raul.py` dibuja los estampados y el pañuelo.
3. `bash todo.sh Raul Clement Albert JoanRamon Lisboa` construye, pinta y saca vistas en `o/<Nombre>.jpg`.
   Con `-p` solo vuelve a pintar.
4. `bash anima.sh Raul Clement Albert JoanRamon Lisboa` pone esqueleto y animaciones y deja el FBX en `o/r/<Nombre>/`.
5. `bash a_unity.sh Raul Clement Albert2 JoanRamon Lisboa` lleva el FBX, la textura y el retrato al juego.

En los archivos, Artem se llama `Lisboa`; Klemen, `Clement`, y Albert, `Albert2`.

## Dónde se toca cada cosa

| Qué | Archivo |
|---|---|
| Forma de la cabeza, nariz, ojos, boca, cejas y orejas | `cabezas.py` (`FICHAS`) |
| Cuerpo, ropa, manos y zapatos | `cuerpos.py` (`CUERPOS`) |
| Peinados | `pelo.py` · Raúl: `pelo_raul.py` · barba de Albert: `barba.py` |
| Gafas, auricular, pendientes, reloj, llavero, pañuelo | `extras.py` |
| Color de la ropa y los estampados | `pintura.py` |
| Caras pintadas | `caras.py` y `caras2.py` |
| Esqueleto y pesos | `esqueleto.py` |
| Movimientos | `../animaciones_equipo.py` y `../bailes.py` |

Para ver un cambio sin rehacerlo todo: `prueba_cab.py`, `prueba_cuerpo.py` y `prueba_pelo.py` (unos segundos cada uno),
y `poses.py` para sacar fotos de las animaciones.

En la textura, el alfa a 0 marca los estampados: el color de jugador no los tiñe (shader `Taller/ColorJugador`).
