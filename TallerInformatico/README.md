# Taller Informático: sala de servidores

Juego en primera persona de caos estilo cocina, pero en una sala de servidores: los equipos se van
averiando y hay que arreglarlos con piezas y herramientas antes de que se caigan o se incendien.

Proyecto de Unity 6 (6000.6.11f1), pipeline integrado (Built-in), sin paquetes de terceros.
El personaje es **Poxe** (`Assets/_Juego/Modelos/Poxe`) y la sala está modelada en Blender
(`Assets/_Juego/Escenario`, original en `Arte/Escenario/Sala_Servidores.blend`).

## Cómo abrirlo

1. Unity Hub → *Add* → *Add project from disk* → esta carpeta (`TallerInformatico`).
2. Al abrirse se crea sola la escena `Assets/_Juego/Escenas/Taller.unity`.
   Si no aparece: menú **Taller → Crear escena de prueba**.
3. Abre la escena y dale a Play.

> **Ojo:** *Crear escena de prueba* rehace `Taller.unity` y la carpeta `Datos`. Si cambias la escena
> a mano, guarda una copia con otro nombre.

## Menús

- **Inicio**: Jugar (elegir turno), Tienda de mejoras, Opciones, Controles y Salir.
- **Pausa** (Esc o P): Continuar, Reiniciar turno, Opciones, Controles, Menú principal y Salir.
- **Opciones** (se guardan): volumen general, música y efectos, sensibilidad del ratón, invertir eje
  vertical, campo de visión, pantalla completa y calidad gráfica.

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
- Mejoras de la tienda: ventiladores, SAI, zapatillas, carrito y destornillador.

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
    UI/           HUD (menús, pausa y marcador, IMGUI)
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
