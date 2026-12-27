using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Dos jugadores en el mismo ordenador (opción del menú, solo sin red): copia al jugador 1,
    /// parte la pantalla en dos (o usa una sola cámara más alejada que sigue a los dos) y le da al 2.º las flechas (o un mando).
    /// Jugador 2: flechas mover · Enter coger/dejar · Mayús dcha. reparar · Ctrl dcho. soltar · Retroceso carrito · Fin cambiar pieza.
    /// </summary>
    public class JugadoresLocales : MonoBehaviour
    {
        public static Jugador Segundo { get; private set; }
        /// <summary>¿Los dos en la misma cámara (sin partir la pantalla)?</summary>
        public static bool Compartida { get; private set; }
        /// <summary>Modo con el que se montó esta escena (ver <see cref="Opciones.ModoLocal"/>).</summary>
        public static int ModoAplicado { get; private set; }

        void Start()
        {
            Compartida = false; ModoAplicado = Red.Activa ? 0 : Opciones.ModoLocal;
            var j1 = Jugador.Local;
            int mandos = 0;
            foreach (var n in Input.GetJoystickNames()) if (!string.IsNullOrEmpty(n)) mandos++;
            if (!j1) return;
            if (!Opciones.DosJugadores || Red.Activa) { j1.mando = mandos > 0 ? 1 : 0; return; }

            // copia desactivada para configurarla antes de que despierte
            j1.gameObject.SetActive(false);
            var copia = Instantiate(j1.gameObject, j1.transform.position + Vector3.right * 1.2f, j1.transform.rotation);
            j1.gameObject.SetActive(true);
            copia.name = "Jugador 2";
            var j2 = copia.GetComponent<Jugador>();
            j2.numeroLocal = 1;
            j2.usaRaton = false;
            j2.saltar = KeyCode.None;   // el resto de teclas: las del jugador 2 en Controles (Teclas.Aplicar al despertar)
            // mandos: con dos, uno cada uno; con uno, para el jugador 2
            j1.mando = mandos >= 2 ? 1 : 0;
            j2.mando = mandos >= 2 ? 2 : mandos == 1 ? 1 : 0;
            copia.SetActive(true);
            Segundo = j2;
            var mj = copia.GetComponent<ModelosJugador>();
            if (mj) mj.Poner((Opciones.Personaje + 1) % Personajes.Cantidad);

            if (Opciones.ModoLocal == 2)
            {
                // una sola cámara: la del jugador 1, que se coloca entre los dos y se aleja lo que haga falta
                if (j2.camara) j2.camara.gameObject.SetActive(false);
                j2.camara = j1.camara;
                Compartida = true;
                return;
            }

            // pantalla partida: jugador 1 a la izquierda, jugador 2 a la derecha
            if (j1.camara) j1.camara.rect = new Rect(0, 0, 0.5f, 1);
            if (j2.camara)
            {
                j2.camara.rect = new Rect(0.5f, 0, 0.5f, 1);
                j2.camara.tag = "Untagged";
                var oido = j2.camara.GetComponent<AudioListener>();
                if (oido) oido.enabled = false;
            }
        }

        static bool partida;
        /// <summary>Por la ciudad cada uno va por su lado: si se jugaba con una sola cámara, se parte la pantalla mientras dura.</summary>
        public static void Partir(bool si)
        {
            if (si == partida || !Segundo || !Jugador.Local || !Jugador.Local.camara || si && !Compartida) return; Camera suya = null; foreach (var c in Segundo.GetComponentsInChildren<Camera>(true)) if (c != Jugador.Local.camara) suya = c; if (!suya) return;
            partida = si; Compartida = !si; suya.gameObject.SetActive(si); Segundo.camara = si ? suya : Jugador.Local.camara; suya.tag = "Untagged"; suya.rect = new Rect(0.5f, 0, 0.5f, 1); Jugador.Local.camara.rect = si ? new Rect(0, 0, 0.5f, 1) : new Rect(0, 0, 1, 1); if (suya.GetComponent<AudioListener>() is AudioListener o) o.enabled = false;
        }

        void OnDestroy() { Segundo = null; Compartida = partida = false; }
    }
}
