using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Fuga de agua: gotea del techo y deja un charco que resbala. Se seca con la fregona en la mano
    /// (mantener Reparar). Si se deja mucho rato, provoca un cortocircuito en el servidor más cercano.
    /// </summary>
    public class Charco : Estacion
    {
        public ObjetoDef fregona;
        public AveriaDef cortocircuito;
        public float tiempoSecado = 2.5f;
        public float segundosHastaCorto = 25f;

        float progreso, vida;
        /// <summary>Lo que se lleva fregado o recogido (0 a 1).</summary>
        public float Hecho => progreso;
        bool hizoCorto;
        Transform agua;
        readonly Transform[] gotas = new Transform[3];

        public float Progreso => progreso;
        /// <summary>Papeles de la impresora (no es agua): sin goteo, sin cortocircuito y se recogen a mano.</summary>
        public bool EsPapel { get; private set; }

        /// <summary>Lo convierte en un montón de papeles (lo llama quien lo crea; en red llega con su estado).</summary>
        public void PonerPapel()
        {
            if (EsPapel) return;
            EsPapel = true;
            if (agua) foreach (var r in agua.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Paleta.De(new Color(0.95f, 0.95f, 0.9f));
            foreach (var g in gotas) if (g) g.gameObject.SetActive(false);
        }

        public static Charco Crear(Vector3 pos, ObjetoDef fregona, AveriaDef corto)
        {
            var go = new GameObject("Charco");
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.6f, 0.04f, 1.6f);
            col.center = new Vector3(0, 0.02f, 0);
            col.isTrigger = true;
            var c = go.AddComponent<Charco>();
            c.fregona = fregona; c.cortocircuito = corto;
            return c;
        }

        protected override void Awake()
        {
            altoMesa = 0.03f;
            base.Awake();
            agua = Paleta.Forma(PrimitiveType.Cylinder, transform, new Vector3(0, 0.01f, 0), new Vector3(1.5f, 0.005f, 1.5f), new Color(0.35f, 0.6f, 0.95f)).transform;
            for (int i = 0; i < gotas.Length; i++)
                gotas[i] = Paleta.Forma(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * 0.06f, new Color(0.5f, 0.75f, 1f)).transform;
            cartel = CartelIcono.Crear(transform, new Vector3(0, 1.2f, 0), 0.52f);
        }

        void Start()
        {
            if (Red.Simula && !EsPapel) GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Gota, transform.position);
        }

        /// <summary>Agua: la fregona. Papeles: se recogen a mano.</summary>
        void Cartel()
        {
            var aro = progreso > 0 ? Tema.Info : EsPapel ? Tema.Crema : Tema.Hex(0x7FCBFF);
            var f = EsPapel ? CartelIcono.Dibujo("papel", aro) : fregona ? CartelIcono.Foto(fregona, aro) : CartelIcono.Dibujo("gota", aro);
            if (progreso > 0) f.relleno = progreso;
            f.aviso = EsPapel ? "mano" : fregona ? "gota" : null; f.colorAviso = EsPapel ? Tema.Acento : Tema.Info;
            cartel.Poner(f);
        }

        void Update()
        {
            Cartel();
            if (GestorPartida.Instancia && !GestorPartida.Instancia.Jugando) return;
            if (Red.Simula) vida += Time.deltaTime;
            float crece = Mathf.Min(1f, 0.5f + vida / 20f);
            agua.localScale = new Vector3(1.5f * crece, 0.005f, 1.5f * crece);
            for (int i = 0; i < gotas.Length && !EsPapel; i++)
            {
                float t = Mathf.Repeat(Time.time * 0.9f + i * 0.33f, 1f);
                gotas[i].localPosition = new Vector3((i - 1) * 0.25f, 3.1f * (1 - t * t), 0.1f * i);
            }
            if (Red.Simula && !EsPapel && !hizoCorto && vida > segundosHastaCorto && cortocircuito && GestorAverias.Instancia)
            {
                hizoCorto = true;
                Servidor cerca = null; float mejor = 3.5f;
                foreach (var s in GestorAverias.Instancia.Equipos)
                {
                    float d = Vector3.Distance(s.transform.position, transform.position);
                    if (s.tipo == TipoDispositivo.Servidor && s.Estado == Servidor.EstadoServidor.Funcionando && d < mejor) { mejor = d; cerca = s; }
                }
                if (cerca && GestorAverias.Instancia.Romper(cerca, cortocircuito, true))
                    GestorPartida.Instancia?.Aviso($"[gota] [flecha] [rayo] {cerca.Corto}");
            }
        }

        public override void Pulsar(Jugador j) { }
        public override bool Acepta(ObjetoDef def) => false;

        public override void EscribirRed(FastBufferWriter w) { base.EscribirRed(w); w.WriteValueSafe(vida); w.WriteValueSafe(progreso); w.WriteValueSafe(EsPapel); }
        public override void LeerRed(FastBufferReader r)
        {
            base.LeerRed(r); r.ReadValueSafe(out vida); r.ReadValueSafe(out progreso);
            r.ReadValueSafe(out bool papel);
            if (papel) PonerPapel();
        }

        public override void Trabajar(Jugador j, float dt)
        {
            if (EsPapel)
            {
                // los papeles se recogen a mano (rápido)
                j.Trabajando = true;
                progreso += dt / 1.2f;
                if (progreso < 1f) return;
                int pts = GestorPartida.Instancia ? GestorPartida.Instancia.Sumar(3) : 3;
                GestorPartida.Instancia?.Aviso($"[papel] [hecho] +{pts}");
                GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position);
                Destroy(gameObject);
                return;
            }
            if (!j.Lleva || j.Lleva.Def != fregona) { GestorPartida.Instancia?.Aviso($"[gota] [flecha] [p:{fregona.nombre}]"); return; }
            j.Trabajando = true;
            progreso += dt / tiempoSecado;
            if (progreso >= 1f)
            {
                int pts = GestorPartida.Instancia ? GestorPartida.Instancia.Sumar(8) : 8;
                GestorPartida.Instancia?.Aviso($"[gota] [hecho] +{pts}");
                GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
                Destroy(gameObject);
            }
        }

        public override Vector3 PuntoDeUso => transform.position + Vector3.back * 1.3f;
    }
}
