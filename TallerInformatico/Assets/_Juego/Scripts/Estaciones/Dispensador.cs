using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Caja de piezas: da una pieza nueva cada vez. Si le devuelves una igual, la guarda.</summary>
    public class Dispensador : Estacion
    {
        public ObjetoDef objeto;

        [HideInInspector] public bool esDecoradoPared;

        protected override void Awake()
        {
            base.Awake();
            if (objeto && !esDecoradoPared)
            {
                // muestra de la pieza encima de la caja
                var muestra = Objeto.Crear(objeto, ancla.position);
                muestra.Colocar(ancla);
                muestra.enabled = false;
                var et = muestra.transform.Find("Etiqueta"); if (et) et.gameObject.SetActive(false);

                // Hacer cogibles también los extintores 3D colgados en las paredes del escenario
                if (objeto.nombre != null && objeto.nombre.ToLowerInvariant().Contains("extintor"))
                    ActivarExtintoresDePared(objeto);
            }
        }

        /// <summary>Lo usa el creador de la escena: convierte un objeto decorado (el extintor colgado) en dispensador.</summary>
        public void ConfigurarDePared(ObjetoDef def, float alto, Vector3 lado)
        {
            objeto = def; esDecoradoPared = true; altoMesa = alto; frente = lado;
        }

        static void ActivarExtintoresDePared(ObjetoDef defExtintor)
        {
            var existentes = new System.Collections.Generic.List<Vector3>();
            foreach (var d0 in FindObjectsByType<Dispensador>())
                if (d0 && d0.objeto == defExtintor) existentes.Add(d0.transform.position);

            foreach (var col in FindObjectsByType<Collider>())
            {
                if (!col) continue;
                string nom = col.gameObject.name.ToLowerInvariant();
                if (!nom.Contains("extintor") || nom.Contains("cartel")) continue;
                if (col.GetComponentInParent<Dispensador>()) continue;

                var b = col.bounds;
                if (b.size.sqrMagnitude < 0.001f) continue;
                var posBase = new Vector3(b.center.x, 0f, b.center.z);

                bool yaHayUno = false;
                for (int i = 0; i < existentes.Count; i++)
                {
                    var dx = existentes[i].x - posBase.x;
                    var dz = existentes[i].z - posBase.z;
                    if (dx * dx + dz * dz < 1.0f) { yaHayUno = true; break; }
                }
                if (yaHayUno) continue;

                var go = new GameObject("Extintor_Pared");
                go.transform.position = posBase;
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = new Vector3(0f, Mathf.Max(0.6f, b.center.y), 0f);
                box.size = new Vector3(
                    Mathf.Max(0.85f, b.size.x + 0.35f),
                    Mathf.Max(1.2f, b.size.y + 0.3f),
                    Mathf.Max(0.85f, b.size.z + 0.35f));

                var d = go.AddComponent<Dispensador>();
                d.esDecoradoPared = true;
                d.objeto = defExtintor;
                d.altoMesa = Mathf.Max(0.8f, b.center.y);
                if (d.ancla) d.ancla.localPosition = new Vector3(0f, d.altoMesa, 0f);
                existentes.Add(posBase);
            }
        }

        public override void Pulsar(Jugador j)
        {
            if (!objeto) return;
            if (!j.ConCarrito && j.Lleva && j.Lleva.Def == objeto) { Destroy(j.Soltar().gameObject); return; }   // devolverla
            if (j.PuedeCoger) j.Coger(Objeto.Crear(objeto, ancla.position));
            else GestorPartida.Instancia?.Aviso(j.ConCarrito ? "El carrito está lleno" : "Ya llevas algo en la mano");
        }

        public override bool Acepta(ObjetoDef def) => false;
    }
}
