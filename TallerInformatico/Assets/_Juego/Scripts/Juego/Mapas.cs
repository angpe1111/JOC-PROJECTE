using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Los dos mapas de la escena: el taller de siempre y el circuito del contrarreloj, que viene apagado. Van en la misma escena
    /// para que el multijugador no tenga que cargar nada: cada ordenador enciende el que toca al saber el nivel.
    /// Al volver al menú o repetir se recarga la escena, y con ella vuelve el taller.
    /// </summary>
    public class Mapas : MonoBehaviour
    {
        public static Mapas Instancia { get; private set; }

        [Tooltip("Todo lo que es del taller")] public List<GameObject> taller = new List<GameObject>();
        public GameObject circuito;
        [Tooltip("Dónde zumban los racks del circuito")] public List<Vector3> zumbidoCircuito = new List<Vector3>();

        bool enCircuito;
        public static bool EnCircuito => Instancia && Instancia.enCircuito;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        public void Poner(bool aCircuito)
        {
            if (!circuito || enCircuito == aCircuito) return;
            enCircuito = aCircuito;
            if (aCircuito)
            {
                Recoger();
                foreach (var g in taller) if (g) g.SetActive(false);   // primero se apaga uno: las estaciones del otro miran al despertar lo que hay
                circuito.SetActive(true);
            }
            else
            {
                circuito.SetActive(false);
                foreach (var g in taller) if (g) g.SetActive(true);
            }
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
            if (Instancia.enCircuito) g.SetActive(false);
        }

        /// <summary>Lo que el taller ha creado suelto al empezar: el ordenador de la pizarra, la caja, la puerta de personal, los carritos...</summary>
        void Recoger()
        {
            foreach (var g in gameObject.scene.GetRootGameObjects())
            {
                if (g == circuito || taller.Contains(g)) continue;
                var e = g.GetComponent<Estacion>();
                if (e is EnSuelo || e is Charco || e is CableSuelo) continue;
                if (e is Carrito) { if (Red.Simula) Destroy(g); else g.SetActive(false); continue; }   // el invitado lo esconde ya; lo quita del todo la foto del anfitrión
                if (e || g.GetComponent<RecursosRumanos>()) taller.Add(g);
            }
        }
    }
}
