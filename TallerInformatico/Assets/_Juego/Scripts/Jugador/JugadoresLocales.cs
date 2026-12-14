using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Dos jugadores en el mismo ordenador (opción del menú, solo sin red): copia al jugador 1,
    /// parte la pantalla en dos y le da al 2.º las flechas (o un mando).
    /// Jugador 2: flechas mover · Enter coger/dejar · Mayús dcha. reparar · Ctrl dcho. soltar · Retroceso carrito · Fin cambiar pieza.
    /// </summary>
    public class JugadoresLocales : MonoBehaviour
    {
        public static Jugador Segundo { get; private set; }

        void Start()
        {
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
            j2.arriba = KeyCode.UpArrow; j2.abajo = KeyCode.DownArrow; j2.izquierda = KeyCode.LeftArrow; j2.derecha = KeyCode.RightArrow;
            j2.accion = KeyCode.Return; j2.trabajar = KeyCode.RightShift; j2.soltarSuelo = KeyCode.RightControl;
            j2.dejarCarrito = KeyCode.Backspace; j2.cambiarPieza = KeyCode.End; j2.correr = KeyCode.None; j2.saltar = KeyCode.None;
            j2.cambiarVista = KeyCode.None; j2.ruleta = KeyCode.None;
            // mandos: con dos, uno cada uno; con uno, para el jugador 2
            j1.mando = mandos >= 2 ? 1 : 0;
            j2.mando = mandos >= 2 ? 2 : mandos == 1 ? 1 : 0;
            copia.SetActive(true);
            Segundo = j2;
            var mj = copia.GetComponent<ModelosJugador>();
            if (mj) mj.Poner((Opciones.Personaje + 1) % Personajes.Cantidad);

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

        void OnDestroy() { Segundo = null; }
    }
}
