using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Eventos de la sala: fugas de agua, cables tirados por el suelo y los carritos del principio.</summary>
    public class GestorEventos : MonoBehaviour
    {
        public static GestorEventos Instancia { get; private set; }

        [Tooltip("Segundos entre fugas (0 = nunca)")] public float intervaloFuga = 0f;
        [Tooltip("Segundos entre cables por el suelo (0 = nunca)")] public float intervaloCables = 0f;
        public int maxCharcos = 3;
        public int maxCables = 4;
        public List<Vector3> puntosFuga = new List<Vector3>();
        public List<Vector3> puntosCable = new List<Vector3>();
        public List<Vector3> puntosCarrito = new List<Vector3>();
        public ObjetoDef fregona;
        public AveriaDef cortocircuito;

        float tFuga, tCable;

        void Awake() { Instancia = this; }

        void Start()
        {
            if (Red.Simula && !Mapas.EnCircuito && !Mapas.EnCiudad) foreach (var p in puntosCarrito) Carrito.Crear(p, Quaternion.identity, null);
            tFuga = intervaloFuga > 0 ? intervaloFuga : float.MaxValue;
            tCable = intervaloCables > 0 ? intervaloCables * 0.5f : float.MaxValue;
        }

        public void Configurar(NivelDef n)
        {
            intervaloFuga = n.intervaloFuga; intervaloCables = n.intervaloCables;
            tFuga = intervaloFuga > 0 ? intervaloFuga : float.MaxValue;
            tCable = intervaloCables > 0 ? intervaloCables * 0.5f : float.MaxValue;
        }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.Jugando || !Red.Simula) return;
            tFuga -= Time.deltaTime;
            if (tFuga <= 0) { tFuga = intervaloFuga * Random.Range(0.8f, 1.2f); CrearFuga(); }
            tCable -= Time.deltaTime;
            if (tCable <= 0) { tCable = intervaloCables * Random.Range(0.8f, 1.2f); CrearCable(); }
        }

        public Charco CrearFuga(Vector3? donde = null)
        {
            var charcos = FindObjectsByType<Charco>();
            if (!donde.HasValue)
            {
                if (charcos.Length >= maxCharcos) return null;
                var libres = puntosFuga.Where(p => charcos.All(c => Vector3.Distance(c.transform.position, p) > 1.5f)).ToList();
                if (libres.Count == 0) return null;
                donde = libres[Random.Range(0, libres.Count)];
            }
            GestorPartida.Instancia?.Aviso("¡Hay una gotera en la sala!");
            return Charco.Crear(donde.Value, fregona, cortocircuito);
        }

        /// <summary>Papeles que escupe la impresora atascada: resbalan como un charco, pero se recogen a mano
        /// y no estropean nada. Como mucho 4 montones a la vez.</summary>
        public Charco CrearPapeles(Vector3 donde)
        {
            int n = 0;
            foreach (var c in FindObjectsByType<Charco>()) if (c.EsPapel) n++;
            if (n >= 4) return null;
            var p = Charco.Crear(donde, null, null);
            p.PonerPapel();
            return p;
        }

        public CableSuelo CrearCable(Vector3? donde = null, float rotY = -1)
        {
            if (!donde.HasValue)
            {
                if (FindObjectsByType<CableSuelo>().Length >= maxCables || puntosCable.Count == 0) return null;
                donde = puntosCable[Random.Range(0, puntosCable.Count)];
            }
            return CableSuelo.Crear(donde.Value, rotY >= 0 ? rotY : Random.Range(0f, 180f));
        }
    }
}
