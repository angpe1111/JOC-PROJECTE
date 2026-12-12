using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El becario "ayuda": de vez en cuando desenchufa un servidor sin querer o deja una pieza tirada por medio.
    /// </summary>
    public class Becario : Npc
    {
        public float cadaTravesura = 35f;
        public AveriaDef desenchufado;
        public List<ObjetoDef> piezasQueDeja = new List<ObjetoDef>();

        float t;
        public int Travesuras { get; private set; }

        protected override void Start()
        {
            nombreVisible = "BECARIO";
            colorCuerpo = new Color(0.9f, 0.55f, 0.15f);
            velocidad = 2.0f;
            base.Start();
            t = cadaTravesura * 0.6f;
        }

        protected override void ConstruirCuerpo()
        {
            base.ConstruirCuerpo();
            var c = transform.Find("Cuerpo");
            Paleta.Forma(PrimitiveType.Cylinder, c, new Vector3(0, 1.76f, 0), new Vector3(0.36f, 0.05f, 0.36f), new Color(0.2f, 0.4f, 0.9f));   // gorra
            Paleta.Forma(PrimitiveType.Cube, c, new Vector3(0, 1.74f, 0.2f), new Vector3(0.25f, 0.03f, 0.18f), new Color(0.2f, 0.4f, 0.9f));
        }

        protected override void Update()
        {
            base.Update();
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.Jugando || !Red.Simula) return;
            t -= Time.deltaTime;
            if (t <= 0) { t = cadaTravesura * Random.Range(0.7f, 1.3f); Travesura(); }
        }

        /// <summary>Hace una trastada (también lo usa la prueba).</summary>
        public void Travesura()
        {
            Travesuras++;
            var gp = GestorPartida.Instancia;
            var ga = GestorAverias.Instancia;
            if (Random.value < 0.5f && desenchufado && ga)
            {
                Servidor cerca = null; float mejor = 4f;
                foreach (var s in ga.Equipos)
                {
                    float d = Vector3.Distance(s.transform.position, transform.position);
                    if (s.tipo == TipoDispositivo.Servidor && s.Estado == Servidor.EstadoServidor.Funcionando && d < mejor) { mejor = d; cerca = s; }
                }
                if (cerca && ga.Romper(cerca, desenchufado, true)) { gp?.Aviso($"El becario ha desenchufado {cerca.nombreServidor} sin querer"); return; }
            }
            if (piezasQueDeja.Count > 0)
            {
                var def = piezasQueDeja[Random.Range(0, piezasQueDeja.Count)];
                var p = transform.position - transform.forward * 0.6f; p.y = 0;
                EnSuelo.Crear(Objeto.Crear(def, p), p);
                gp?.Aviso($"El becario ha dejado {def.nombre} tirado por el suelo");
            }
        }
    }
}
