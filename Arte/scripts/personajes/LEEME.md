# Personajes del juego (Raúl, Albert, Artem, Clemente y Joan Ramon)

Estos scripts hacen los cinco muñecos: esculpen cabeza, ropa, pelo, manos y zapatos, pintan la textura, ponen el
esqueleto y hornean las 24 animaciones. El estilo es el del primer Raúl (`Personajes/Poxe/Poxe.blend`), que sigue
prestando el esqueleto y el reparto de pesos.

**Para retocar un personaje a mano no hace falta nada de esto:** abre `Arte/Personajes/<Nombre>/<Nombre>.blend`,
cámbialo en Blender y exporta el FBX encima de `TallerInformatico/Assets/_Juego/Modelos/<Nombre>/<Nombre>.fbx`.

## Rehacerlos desde cero

Hace falta Blender 5.3, Python con `numpy`, `opencv-python` y `Pillow`, e ImageMagick (para las vistas).
Si Blender no está en su carpeta normal, pon su ruta en la variable `BLENDER`.

1. Pon en `fotos/` los dibujos del equipo (están en el Drive): `cl_ia.jpg` (Clemente) y `al_ia.jpg` (Albert).
2. `python limpia.py && python linea.py && python tiras.py` prepara esos dibujos en `o/`;
   `python estampa.py && python dibujos_raul.py` dibuja los estampados y el pañuelo.
3. `bash todo.sh Raul Clement Albert JoanRamon Lisboa` construye, pinta y saca vistas en `o/<Nombre>.jpg`.
   Con `-p` solo vuelve a pintar.
4. `bash anima.sh Raul Clement Albert JoanRamon Lisboa` pone esqueleto y animaciones y deja el FBX en `o/r/<Nombre>/`.
5. `bash a_unity.sh Raul Clement Albert2 JoanRamon Lisboa` lleva el FBX, la textura y el retrato al juego.

En los archivos, Artem se llama `Lisboa`; Clemente, `Clement`, y Albert, `Albert2`.

## Dónde se toca cada cosa

| Qué | Archivo |
|---|---|
| Forma de la cabeza, nariz, ojos, boca, cejas y orejas | `cabezas.py` (`FICHAS`) |
| Cuerpo, ropa, manos y zapatos | `cuerpos.py` (`CUERPOS`) |
| Proporciones: cabeza, cuello, torso y piernas | `proporciones.py` (`CAB`, `ALTO`, `ANCHO`) |
| Peinados | `pelo.py` · Raúl: `pelo_raul.py` · barba de Albert: `barba.py` |
| Gafas, auricular, pendientes, reloj, llavero, pañuelo | `extras.py` |
| Color de la ropa y los estampados | `pintura.py` |
| Caras pintadas | `caras.py` y `caras2.py` |
| Esqueleto y pesos | `esqueleto.py` y `pesos.py` |
| Movimientos | `../animaciones_equipo.py` y `../bailes.py` |
| Bailes de la tienda | `../bailes_tienda.py` |
| Gorras, gafas, mochilas y demás accesorios | `../accesorios_tienda.py` (`Personajes/Accesorios.blend`) |

Cada personaje se esculpe y se pinta con unas medidas de taller (cabeza grande, torso largo) y `proporciones.py` lo
pasa a las de verdad: la cabeza al 82 %, el cuello y el torso cortos y las piernas largas, sin cambiar la estatura. Si
tocas esos números, rehaz también las animaciones y mira lo que el juego sabe por altura: `Anclas` en `CreadorEscena.cs`
(de dónde cuelgan los accesorios), `SubidaOjos` en `Jugador.cs` y los dibujos de `SkinJugador.shader`.

`apoyos.py` dice, en cada animación, hasta dónde bajan manos, cabeza y pies: sirve para ver si algo atraviesa el suelo.

Para ver un cambio sin rehacerlo todo: `prueba_cab.py`, `prueba_cuerpo.py` y `prueba_pelo.py` (unos segundos cada uno),
y `poses.py` para sacar fotos de las animaciones.

En la textura, el alfa a 0 marca los estampados: el color de jugador no los tiñe (shader `Taller/ColorJugador`).
