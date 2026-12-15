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

        [Tooltip("Zona del váter (x, z, ancho, fondo): ahí se para a vapear")]
        public Rect zonaVater = new Rect(-3.5f, -9.1f, 2.4f, 2.6f);
        public float segundosVapeando = 7f;
        GameObject vape;
        float siguienteNube;
        /// <summary>¿Está en el váter con el vape? (se calcula por su posición, así se ve igual en todos los ordenadores)</summary>
        public bool Vapeando => vape && vape.activeSelf;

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
            // el vape, en la mano junto a la boca (escondido hasta que llega al váter)
            vape = new GameObject("Vape");
            vape.transform.SetParent(c, false);
            vape.transform.localPosition = new Vector3(0.1f, 1.43f, 0.24f);
            vape.transform.localRotation = Quaternion.Euler(-60, 0, 0);
            Paleta.Forma(PrimitiveType.Cube, vape.transform, Vector3.zero, new Vector3(0.045f, 0.13f, 0.025f), new Color(0.12f, 0.12f, 0.16f));
            Paleta.Forma(PrimitiveType.Cube, vape.transform, new Vector3(0, 0.075f, 0), new Vector3(0.025f, 0.03f, 0.02f), new Color(0.75f, 0.3f, 0.9f));
            Paleta.Forma(PrimitiveType.Cube, vape.transform, new Vector3(0, -0.02f, 0.014f), new Vector3(0.012f, 0.012f, 0.005f), new Color(0.2f, 1f, 0.9f));
            vape.SetActive(false);
        }

        protected override void AlLlegar(int punto)
        {
            if (!EnElVater) return;
            pausaExtra = segundosVapeando;
            GestorPartida.Instancia?.Aviso("El becario se ha escondido en el váter a echarse un vape");
        }

        bool EnElVater => zonaVater.Contains(new Vector2(transform.position.x, transform.position.z));

        void ActualizarVape()
        {
            bool si = EnElVater;
            if (vape && vape.activeSelf != si) vape.SetActive(si);
            if (!si || Time.time < siguienteNube) return;
            siguienteNube = Time.time + Random.Range(0.9f, 1.6f);
            // bocanada: unas nubecitas que suben, crecen y se van
            var boca = vape.transform.position + transform.forward * 0.12f;
            for (int i = 0; i < 4; i++)
            {
                var n = Paleta.Forma(PrimitiveType.Sphere, null, boca + Random.insideUnitSphere * 0.05f, Vector3.one * 0.07f,
                    Color.Lerp(new Color(0.85f, 0.85f, 0.92f), new Color(0.8f, 0.7f, 0.95f), Random.value));
                n.name = "Nube de vape";
                n.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                n.AddComponent<NubeVape>().velocidad = (transform.forward * 0.35f + Vector3.up * 0.4f + Random.insideUnitSphere * 0.15f);
            }
        }

        protected override void Update()
        {
            base.Update();
            ActualizarVape();
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.Jugando || !Red.Simula) return;
            if (Vapeando) return;   // en su descanso no hace trastadas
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
            // deja tirada una pieza ROTA (antes eran piezas nuevas: era un regalo, no una trastada).
            // Hay que llevarla al reciclaje; si se queda en el suelo, estorba.
            var rotas = new List<ObjetoDef>();
            if (gp) foreach (var d in gp.catalogoObjetos) if (d && d.esRoto) rotas.Add(d);
            var def = rotas.Count > 0 ? rotas[Random.Range(0, rotas.Count)] : piezasQueDeja.Count > 0 ? piezasQueDeja[Random.Range(0, piezasQueDeja.Count)] : null;
            if (def)
            {
                var p = transform.position - transform.forward * 0.6f; p.y = 0;
                EnSuelo.Crear(Objeto.Crear(def, p), p);
                gp?.Aviso($"El becario ha tirado {def.nombre} por el suelo: ¡al reciclaje!");
            }
        }
    }

    /// <summary>Nube del vape del becario: sube, crece y desaparece.</summary>
    public class NubeVape : MonoBehaviour
    {
        public Vector3 velocidad;
        float vida;
        void Update()
        {
            vida += Time.deltaTime;
            transform.position += velocidad * Time.deltaTime;
            velocidad *= 1f - Time.deltaTime * 0.8f;
            transform.localScale = Vector3.one * Mathf.Lerp(0.07f, 0.45f, vida / 2.2f) * (vida > 1.7f ? Mathf.InverseLerp(2.2f, 1.7f, vida) : 1f);
            if (vida > 2.2f) Destroy(gameObject);
        }
    }
}
