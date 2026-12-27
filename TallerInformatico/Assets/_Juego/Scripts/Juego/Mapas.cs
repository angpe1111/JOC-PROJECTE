using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Los mapas: el taller de siempre y el circuito del contrarreloj, que viene apagado, van en la misma escena para que el multijugador
    /// no tenga que cargar nada: cada ordenador enciende el que toca al saber el nivel. En la ciudad del reparto (la levanta <see cref="Ciudad"/>
    /// por código) no hace falta ninguno de los dos.
    /// Al volver al menú o repetir se recarga la escena, y con ella vuelve el taller.
    /// </summary>
    public class Mapas : MonoBehaviour
    {
        public static Mapas Instancia { get; private set; }

        [Tooltip("Todo lo que es del taller")] public List<GameObject> taller = new List<GameObject>();
        public GameObject circuito;
        [Tooltip("Dónde zumban los racks del circuito")] public List<Vector3> zumbidoCircuito = new List<Vector3>();

        public enum Cual { Taller, Circuito, Ciudad }
        Cual puesto;
        public static bool EnCircuito => Instancia && Instancia.puesto == Cual.Circuito;
        public static bool EnCiudad => Instancia && Instancia.puesto == Cual.Ciudad;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        public void Poner(Cual c)
        {
            if (puesto == c || c == Cual.Circuito && !circuito) return;
            var antes = puesto; puesto = c;
            // primero se apaga uno: las estaciones del otro miran al despertar lo que hay
            if (antes == Cual.Taller) { Recoger(); foreach (var g in taller) if (g) g.SetActive(false); }
            else if (antes == Cual.Circuito) circuito.SetActive(false);
            if (c == Cual.Circuito) circuito.SetActive(true);
            else if (c == Cual.Taller) foreach (var g in taller) if (g) g.SetActive(true);
            Physics.SyncTransforms();
            GestorAverias.Instancia?.BuscarEquipos();
            Minimapa.Instancia?.Rehacer();
            GestorSonido.Instancia?.Zumbar();
        }

        /// <summary>Algo del taller que se crea jugando: se enciende y se apaga con él.</summary>
        public static void DelTaller(GameObject g)
        {
            if (!Instancia || !g) return;
            Instancia.taller.Add(g);
            if (Instancia.puesto != Cual.Taller) g.SetActive(false);
        }

        /// <summary>Lo que el taller ha creado suelto al empezar: el ordenador de la pizarra, la caja, la puerta de personal, los carritos...</summary>
        void Recoger()
        {
            foreach (var g in gameObject.scene.GetRootGameObjects())
            {
                if (g == circuito || taller.Contains(g)) continue;
                var e = g.GetComponent<Estacion>();
                if (e is EnSuelo || e is Charco || e is CableSuelo || e is Reparto) continue;   // el reparto lleva la partida por la ciudad: no se apaga con el taller
                if (e is Carrito) { if (Red.Simula) Destroy(g); else g.SetActive(false); continue; }   // el invitado lo esconde ya; lo quita del todo la foto del anfitrión
                if (e || g.GetComponent<RecursosRumanos>()) taller.Add(g);
            }
        }
    }
}
