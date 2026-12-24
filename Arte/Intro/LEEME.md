# Intro de 9life Studio

Sale una vez al abrir el juego, antes del menú, y dura unos 6 segundos: nueve vidas en fila se juntan en una carta,
cae el 9 como un sello, se monta «9life», se teclea «STUDIO» y el corazón late y se abre sobre el menú.
Se salta con cualquier tecla o clic. Con el argumento `-sinintro` no sale. `intro_9life.mp4` es una muestra.

## Dónde está en el juego

- `Assets/_Juego/Scripts/UI/IntroEstudio.cs`: la animación entera, dibujada a partir del tiempo.
- `Assets/_Juego/Resources/Shaders/Intro.shader`
- `Assets/_Juego/Resources/Intro/`: `Carta.png`, `CartaDorso.png` e `Intro.wav`.

## Cómo rehacerla

Todo sale de `logo.png` y de estos guiones (Python con numpy, Pillow y opencv-python). Se ejecutan dentro de esta
carpeta, en orden, y lo que generan se copia a `Resources/Intro/`:

1. `python 1_separa.py`: separa las piezas del logo (`L.npy`).
2. `python 2_formas.py`: pasa las letras y los corazones a rectángulos (`formas.json`), los mismos que están escritos
   al final de `IntroEstudio.cs`.
3. `python 3_carta.py`: `Carta.png` y `CartaDorso.png`.
4. `python sonido.py`: `Intro.wav`, sintetizado, sin muestras de nadie.

Los tiempos van en negras de la música del menú (112 por minuto) y están en dos sitios: al principio de
`IntroEstudio.cs` y en la primera línea de `sonido.py`. Si se cambia uno, hay que cambiar el otro.
