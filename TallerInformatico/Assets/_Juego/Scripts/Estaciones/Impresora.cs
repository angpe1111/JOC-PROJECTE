using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Impresora del aula: a veces se atasca y escupe papeles al suelo (resbalan como los charcos).
    /// Se desatasca manteniendo Reparar.
    /// </summary>
    public class Impresora : Estacion
    {
        public float tiempoArreglo = 2.5f;
        public float cadaPapel = 7f;
        public int puntos = 15;
        [Tooltip("¿Escupe papeles que resbalan? (hace falta la fregona para quitarlos)")]
        public bool escupePapeles;

        public bool Atascada { get; private set; }
        public float Progreso { get; private set; }
        float tPapel;
        GameObject luz;

        protected override string IconoCartel => "impresora";
        public override bool Acepta(ObjetoDef def) => false;

        protected override void Awake()
        {
            base.Awake();
            var l = transform.Find("Luz de atasco");
            if (l) luz = l.gameObject;
        }

        public void Atascar()
        {
            if (Atascada) return;
            Atascada = true; Progreso = 0; tPapel = 1.5f;
            GestorPartida.Instancia?.Aviso("[impresora] [aviso] [papel]");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Impresora, transform.position);
        }

        public override void Pulsar(Jugador j)
        {
            if (!Atascada) GestorPartida.Instancia?.Aviso("[impresora] [hecho]");
        }

        public override void Trabajar(Jugador j, float dt)
        {
            if (!Atascada) return;
            j.Trabajando = true;
            Progreso += dt / tiempoArreglo;
            if (Progreso < 1f) return;
            Atascada = false; Progreso = 0;
            GestorPartida.Instancia?.Sumar(puntos);
            TextoFlotante.Crear(transform.position + Vector3.up * 1.8f, "+" + puntos, Tema.Ok);
            GestorPartida.Instancia?.Aviso($"[impresora] [hecho] +{puntos}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
            if (j.EsPropio) Logros.Conseguir(Logros.Id.Impresora);
        }

        void Update()
        {
            if (luz && luz.activeSelf != Atascada) luz.SetActive(Atascada);
            cartel.SoloCerca = !Atascada;
            cartel.Escala = Atascada ? 1.25f + 0.08f * Mathf.Sin(Time.time * 7f) : 1f;
            var f = CartelIcono.Dibujo("impresora", Progreso > 0 ? Tema.Info : Atascada ? Tema.Peligro : Tema.Linea, Progreso > 0 ? Progreso : 1f);
            if (Atascada) { f.aviso = "llave"; f.colorAviso = Tema.Acento; }
            cartel.Poner(f);
            if (!Atascada || !Red.Simula || !escupePapeles) return;
            var gp = GestorPartida.Instancia;
            if (gp && !gp.Jugando) return;
            tPapel -= Time.deltaTime;
            if (tPapel > 0) return;
            tPapel = cadaPapel;
            var ge = GestorEventos.Instancia;
            if (!ge) return;
            var lado = frente.sqrMagnitude > 0.01f ? frente.normalized : Vector3.back;
            var p = transform.position + lado * 1.6f + new Vector3(Random.Range(-1.2f, 1.2f), 0, Random.Range(-0.6f, 0.6f));
            p.y = 0;
            ge.CrearPapeles(p);   // papeles, no una gotera (antes salía "¡Hay una gotera!" y hacían cortocircuito)
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Impresora, transform.position);
        }

        public override void EscribirRed(FastBufferWriter w)
        {
            base.EscribirRed(w);
            w.WriteValueSafe(Atascada); w.WriteValueSafe(Progreso);
        }

        public override void LeerRed(FastBufferReader r)
        {
            base.LeerRed(r);
            r.ReadValueSafe(out bool a); r.ReadValueSafe(out float p);
            Atascada = a; Progreso = p;
        }
    }
}
