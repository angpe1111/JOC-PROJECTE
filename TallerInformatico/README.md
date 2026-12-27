# Taller Informático: sala de servidores

Juego en primera persona de caos estilo cocina, pero en una sala de servidores: los equipos se van
averiando y hay que arreglarlos con piezas y herramientas antes de que se caigan o se incendien.

Proyecto de Unity 6 (6000.7.0f1), pipeline integrado (Built-in), sin paquetes de terceros.
El personaje es **Poxe** (`Assets/_Juego/Modelos/Poxe`) y la sala está modelada en Blender
(`Assets/_Juego/Escenario`, original en `Arte/Escenario/Sala_Servidores.blend`).

## Cómo abrirlo

Antes de abrir Unity, ejecuta `git lfs pull` desde la raíz para descargar los modelos y las texturas.

1. Unity Hub → *Add* → *Add project from disk* → esta carpeta (`TallerInformatico`).
2. Al abrirse se crea sola la escena `Assets/_Juego/Escenas/Taller.unity`.
   Si no aparece: menú **Taller → Crear escena de prueba**.
3. Abre la escena y dale a Play.

> **Ojo:** *Crear escena de prueba* rehace `Taller.unity` y la carpeta `Datos`. Si cambias la escena
> a mano, guarda una copia con otro nombre.

## Menús

- **Intro**: al abrir el juego sale la de 9life Studio (6 segundos). Se salta con cualquier tecla o clic, y con el
  argumento `-sinintro` no sale. Cómo está hecha: `Arte/Intro/LEEME.md`.
- **Inicio**: Jugar (elegir turno), Tienda (pasivas para el equipo y cosméticos), Taquilla (lo que lleva puesto
  tu personaje), Opciones, Controles y Salir.
- **Pausa** (Esc o P): Continuar, Reiniciar turno, Opciones, Controles, Menú principal y Salir.
- **Opciones** (se guardan): volumen general, música y efectos, sensibilidad del ratón, invertir eje
  vertical, campo de visión, pantalla completa y calidad gráfica.

## Modos

- **Turnos**: los cuatro de siempre, cada uno se abre con una estrella del anterior.
- **Tutorial**: opcional, sin reloj.
- **Contrarreloj**: en su propio mapa, el circuito (`Editor/CreadorCircuito.cs`). Reparar suma segundos y cada caída los quita;
  medallas por el tiempo aguantado y un récord por dificultad (`Scripts/Juego/Contrarreloj.cs`). Los dos mapas van en la misma
  escena y `Scripts/Juego/Mapas.cs` enciende el que toca.
- **Prop Hunt**: en el taller de siempre (`Scripts/Juego/PropHunt.cs`). 30 segundos para esconderse de mueble y 3 minutos de caza;
  a quien pillan se pasa a cazar y señalar un mueble de verdad quita 5 segundos. Jugando solo se buscan cinco muñecos.
- **Reparto loco**: la furgoneta del taller por una ciudad entera, contra el reloj (`Scripts/Juego/Reparto.cs`). Se recogen y entregan piezas
  y se arreglan averías; cada una suma segundos y euros, y los derrapes, los saltos y pasar rozando el tráfico dan propina. De vez en cuando
  se cae el centro de datos y hay que llevarle el servidor nuevo (`Scripts/Juego/CentroPatasArriba.cs`). Al final, carné de la D a la S.
  Los trucos llenan el turbo y las letras del **modo loco**: ocho segundos con turbo sin fin y dinero doble (`Scripts/Juego/RepartoTrucos.cs`).
  Por la calle hay seis potenciadores, un furgón de oro y la competencia, que roba pedidos y se le quitan a golpes (`Scripts/Juego/RepartoCalle.cs`).
  Entre rondas, el garaje: mejoras, adornos, nivel de repartidor y tres retos siempre en marcha (`Scripts/Juego/RepartoGaraje.cs`).
  Solo, a pantalla partida o en red, con lo ganado para todos. La ciudad se levanta por código (`Scripts/Ambiente/Ciudad*.cs`) y tiene
  su material y sus rótulos en `Resources/Shaders`; los rótulos salen de `Arte/Ciudad/hazlo.py` y la música, de `Arte/Musica/TemasF.cs`.
- **Más modos**: reto del día, turno infinito, turno relajado y una regla sorpresa por turno (`Scripts/Juego/Modificadores.cs`), con
  las misiones de la semana y el nivel de técnico (`Scripts/Juego/Retos.cs`).
- **Modo cine**: todas las cinemáticas, desde el menú (`Scripts/Juego/ModoCine.cs`).

## Multijugador

Hasta 6 jugadores, por internet (con un código de sala) o en la misma red. Lo de internet está más abajo; en red
local (wifi o cable) no hace falta internet ni servicios de pago
(Netcode for GameObjects 3.2.1 + Unity Transport, puerto UDP 7777).

1. Uno entra en **Multijugador → Red local → Crear partida local**. Le sale su IP (p. ej. `192.168.1.35`).
2. Los demás, en **Multijugador → Red local**, escriben esa IP y le dan a **Unirse**.
3. Cuando estén todos, el anfitrión elige el turno.

- Todos tienen que tener **la misma versión** del juego.
- La primera vez Windows pide permiso de red: hay que permitirlo en **redes privadas**.
- Si no conecta: la red de Windows tiene que estar marcada como privada, y algunas wifis (institutos,
  sitios públicos) no dejan que los ordenadores se vean; la zona wifi de un móvil suele funcionar.
- Para probarlo en un solo PC: abre el juego dos veces y únete a `127.0.0.1`.

Cómo funciona por dentro: el anfitrión simula toda la partida; cada jugador mueve a su personaje y le
pide al anfitrión las acciones (coger, meter piezas, reparar...). El anfitrión manda unas 15 veces por
segundo una "foto" del estado de la sala (`Scripts/Red/Red.cs`), de la que solo viaja lo que ha cambiado desde la
anterior (`Scripts/Red/FotoCorta.cs`). En red, la pausa no para el juego.

**Taller → Compilar para Windows** deja el juego en `Build/` (no se sube a GitHub) y
**Taller → Prueba de red** prueba una partida real: el editor hace de anfitrión y el juego compilado
se une como segundo jugador.

## Controles

| Tecla | Acción |
|---|---|
| WASD / Ratón | Andar / mirar |
| Mayús | Correr |
| Espacio | Saltar |
| E | Coger, dejar o meter pieza |
| Clic izquierdo o F (mantener) | Reparar, fregar, atender... |
| Q | Soltar al suelo |
| G | Aparcar el carrito |
| Tab | Cambiar la pieza del carrito |
| V | Primera / tercera persona |
| Esc o P | Pausa |

En **Reparto loco**: WASD conduce, Mayús derrapa, F es el turbo (y la llave en las averías), E el claxon y V cambia la cámara. En el aire, Mayús con A o D hace trompos. Al acabar, R repite y G abre el garaje.

## Cómo se juega

- Hay tres turnos (**Turno de mañana**, **Turno de noche** y **Black Friday**), cada uno más difícil.
  Según los puntos se ganan hasta 3 estrellas y dinero para la tienda.
- Los equipos (servidores, switches, climatización, SAI, fibra) se averían. Encima pone qué les pasa
  y qué pieza o herramienta necesitan. Coge la pieza del almacén, métela y mantén *Reparar*.
- La pieza rota que te queda va a **Reciclaje**.
- Si una avería se agota, el equipo **se cae** y baja el **uptime**; si sigue caído, **se incendia**
  y el fuego pasa a los de al lado (hace falta el extintor).
- Otros problemas: apagones (rearma el cuadro eléctrico; los SAI aguantan un rato), fugas de agua
  (fregona, resbalan), cables por el suelo (si corres con algo en la mano, tropiezas), hackeos que
  se contagian, averías desconocidas (portátil de diagnóstico), fibra en el techo (escalera).
- También hay misiones, llamadas de teléfono, tickets en el mostrador, el **jefe** (bronca si hay
  equipos caídos) y el **becario** (hace travesuras).
- **Pasivas de la tienda** (tres niveles cada una): ventiladores, SAI, zapatillas, carrito, herramientas, cafetera,
  detector de humo, cortafuegos, monitorización, contrato premium, amuleto, suelas de goma, proveedor amigo, buen
  ambiente y redundancia. Los precios y lo que da cada nivel están en `Scripts/Juego/Progreso.cs`.
- Cada personaje tiene además **dos pasivas** (`Scripts/Jugador/Personajes.cs`).
- En multijugador todo se comparte: de cada pasiva cuenta la más alta del grupo, las de los personajes valen para
  todos y al acabar el turno cada uno cobra lo mismo.

## Estructura

```
Assets/_Juego/
  Scripts/
    Datos/        ObjetoDef, AveriaDef, ProcesoDef, MisionDef, NivelDef
    Nucleo/       Objeto, Paleta, MirarCamara...
    Estaciones/   Servidor, Dispensador, EstacionProceso, Papelera, Telefono, Carrito,
                  Charco, CableSuelo, CuadroElectrico, EnSuelo
    Jugador/      Jugador (primera persona)
    Personajes/   Npc, Jefe, Becario, Cliente
    Juego/        GestorPartida, GestorAverias, GestorMisiones, GestorEnergia, GestorEventos,
                  GestorTickets, Progreso (guardado), Opciones
    Ambiente/     Ambiente (alarmas, humo, chispas), GestorSonido (sonido generado), PantallaGrafica
    UI/           HUD (menús, pausa y marcador, IMGUI), IntroEstudio (intro de 9life Studio)
    Pruebas/      PruebaPartida (prueba automática)
  Editor/         CreadorEscena (datos y escena), PruebaAutomatica, ImportarPoxe
  Escenario/      modelos de la sala (FBX) y texturas
  Modelos/Poxe/   personaje, textura y controlador de animaciones
  Datos/          .asset de piezas, averías, misiones y turnos (se generan)
```

## Prueba automática

**Taller → Prueba automática** juega sola una partida (reparar, clonar, instalar servidores, fuego,
apagón, carrito, fregona, cable, diagnóstico, escalera, tickets, jefe, becario...) y escribe el
resultado en la consola y en `Temp/resultado_prueba_taller.txt`. Pásala después de cambiar código.
Unity tiene que estar en primer plano mientras se ejecuta.

## Novedades y pruebas de la versión 0.6

- Para jugar por internet, abre **Multijugador → Online**, crea una sala y comparte el código de seis caracteres con hasta cinco amigos. El anfitrión elige el turno. Todos deben usar la misma versión.
- El modo online usa autenticación anónima y Unity Relay mediante DTLS. La configuración apunta al proyecto de Unity Cloud de la build. Coordina con el equipo cualquier cambio de vinculación. No se necesitan credenciales de administrador para jugar.
- Para jugar por LAN, elige **Multijugador → Red local**. Para dos jugadores en un PC, activa la pantalla partida en **Opciones**.

## Compilar y comprobar

Usa **Taller → Compilar para Windows**. El resultado se guarda en `Build/`. Distribuye la carpeta completa salvo las copias de seguridad de Unity marcadas con `DontShip`.

Con la build recién generada, ejecuta **Taller → Prueba de red (necesita compilar antes)** para probar la conexión local entre el editor y el ejecutable. Para probar Relay, crea antes un archivo vacío `Temp/prueba_con_relay` dentro del proyecto. La prueba consume ese archivo y guarda el informe en `Temp/resultado_red.txt`. Consulta el informe antes de cerrar Unity.
