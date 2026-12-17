using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Un equipo de la sala (servidor, switch, climatización, SAI, fibra o el portátil de un usuario).
    /// Funciona hasta que le entra una avería. Reparar: mete la pieza (Acción) y mantén Reparar; si la avería
    /// pide una herramienta, hay que tenerla en la mano mientras se repara. Con el destornillador en la mano
    /// se repara el doble de rápido. Si nadie lo arregla a tiempo se cae y baja el uptime; si sigue caído, arde.
    /// Un rack vacío (empiezaVacio) se monta metiendo las piezas de instalación y manteniendo Reparar.
    /// </summary>
    public class Servidor : Estacion
    {
        public enum EstadoServidor { Vacio, Funcionando, Averiado, Caido }

        public string nombreServidor = "SRV-01";
        public TipoDispositivo tipo = TipoDispositivo.Servidor;
        [Tooltip("Alto del armario (para colocar luces y textos)")]
        public float altura = 2f;
        [Tooltip("Sin luces ni nombre (portátiles de los usuarios)")]
        public bool discreto;
        [Tooltip("Equipo escondido (p. ej. el servidor del armario del aula): no se avería solo, porque nadie sabría dónde buscarlo")]
        public bool escondido;

        [Header("Rack vacío")]
        public bool empiezaVacio;
        public List<ObjetoDef> piezasInstalacion = new List<ObjetoDef>();
        public float tiempoInstalacion = 4f;
        [Tooltip("Se activa al instalarlo (las bandejas del rack)")]
        public GameObject visualInstalado;

        public EstadoServidor Estado { get; private set; } = EstadoServidor.Funcionando;
        public AveriaDef Averia { get; private set; }
        public float Restante { get; private set; }
        public bool PiezaPuesta { get; private set; }
        public float Progreso { get; private set; }
        public bool EnLlamas { get; private set; }
        public float TiempoCaido { get; private set; }
        public float TiempoEnLlamas { get; private set; }
        public float TiempoAveriado { get; private set; }
        public bool YaContagio { get; set; }
        public float FraccionRestante => Averia && Averia.tiempoLimite > 0 ? Restante / Averia.tiempoLimite : 0;
        public bool Roto => Estado == EstadoServidor.Averiado || Estado == EstadoServidor.Caido;
        public IEnumerable<ObjetoDef> FaltanParaInstalar => faltan;

        Renderer[] leds;
        TextMesh texto;
        BarraProgreso barra;
        AveriaDef averiaAntesDelFuego;
        readonly List<ObjetoDef> faltan = new List<ObjetoDef>();
        readonly List<Objeto> puestas = new List<Objeto>();
        readonly List<Transform> llamas = new List<Transform>();
        Light luzAlarma;
        GameObject etiquetaNombre;
        float revisarNombre;

        /// <summary>Desde arriba, el nombre del equipo solo se ve si falla o si hay alguien cerca (si no, los de una fila se amontonan).</summary>
        void VerNombre()
        {
            if (!etiquetaNombre || Time.time < revisarNombre) return;
            revisarNombre = Time.time + 0.25f;
            var local = Jugador.Local;
            bool ver = !local || !local.vistaCenital || Roto || Estado == EstadoServidor.Vacio;
            if (!ver)
                foreach (var j in Jugador.Todos)
                    if (j && j.EsPropio && (j.transform.position - transform.position).sqrMagnitude < 3.5f * 3.5f) { ver = true; break; }
            if (etiquetaNombre.activeSelf != ver) etiquetaNombre.SetActive(ver);
        }
        ParticleSystem chispas, humo, espuma;
        float tiempoEspuma;
        bool usoDestornillador;

        protected override void Awake()
        {
            altoMesa = altura;
            ancla = new GameObject("Ranura").transform;
            ancla.SetParent(transform, false);
            ancla.localPosition = new Vector3(0, Mathf.Min(1.0f, altura * 0.55f), -0.42f);
            base.Awake();

            leds = new Renderer[discreto ? 0 : 4];
            for (int i = 0; i < leds.Length; i++)
                leds[i] = Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(-0.3f + i * 0.2f, altura - 0.25f, -0.46f),
                    new Vector3(0.1f, 0.06f, 0.02f), Color.green).GetComponent<Renderer>();
            texto = Paleta.Etiqueta(transform, "", new Vector3(0, altura + 0.55f, 0), 0.06f, new Color(1f, 0.85f, 0.2f));
            if (!discreto) etiquetaNombre = Paleta.Etiqueta(transform, nombreServidor, new Vector3(0, altura + 0.25f, 0), 0.04f, new Color(0.7f, 0.9f, 1f)).gameObject;
            barra = BarraProgreso.Crear(transform, new Vector3(0, altura + 0.9f, 0));

            if (empiezaVacio)
            {
                Estado = EstadoServidor.Vacio;
                faltan.AddRange(piezasInstalacion);
                if (visualInstalado) visualInstalado.SetActive(false);
            }
        }

        /// <summary>Lo usa el creador de escenas al montar la sala.</summary>
        public Servidor Configurar(string nombre, TipoDispositivo t, float alto)
        {
            nombreServidor = nombre; tipo = t; altura = alto;
            return this;
        }

        // ------------------------------------------------------------------ averías
        public bool Averiar(AveriaDef a)
        {
            if (Estado != EstadoServidor.Funcionando || a == null || a.dispositivo != tipo) return false;
            PonerAveria(a, a.tiempoLimite);
            TiempoAveriado = 0;
            YaContagio = false;
            Estado = EstadoServidor.Averiado;
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Averia, transform.position);
            return true;
        }

        void PonerAveria(AveriaDef a, float restante)
        {
            Averia = a;
            Restante = restante;
            PiezaPuesta = a.pieza == null || a.herramienta;
            Progreso = 0;
            TiempoCaido = 0;
        }

        /// <summary>Lo incendia: hay que apagarlo con el extintor antes de poder repararlo.</summary>
        public void Incendiar(AveriaDef incendio, AveriaDef siEstabaSano = null)
        {
            if (EnLlamas || incendio == null || Estado == EstadoServidor.Vacio) return;
            if (!Roto)
            {
                if (!siEstabaSano) return;
                PonerAveria(siEstabaSano, siEstabaSano.tiempoLimite);
            }
            averiaAntesDelFuego = Averia;
            if (Contenido) Destroy(Quitar().gameObject);   // la pieza metida se quema
            Averia = incendio;
            EnLlamas = true;
            TiempoEnLlamas = 0;
            Estado = EstadoServidor.Caido;
            PiezaPuesta = true;
            Progreso = 0;
            CrearLlamas();
            GestorPartida.Instancia?.CortarRacha();
            GestorPartida.Instancia?.Aviso($"¡FUEGO en {nombreServidor}! Trae el extintor");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Alarma, transform.position);
        }

        /// <summary>Vuelve a dejarlo funcionando sin puntos (al cancelar un ticket, por ejemplo).</summary>
        public void Resetear()
        {
            if (Contenido) Destroy(Quitar().gameObject);
            Averia = null; Estado = EstadoServidor.Funcionando; Progreso = 0; PiezaPuesta = false; TiempoCaido = 0;
            ApagarFuego();
        }

        /// <summary>Para pruebas y tutoriales.</summary>
        public void ForzarRestante(float segundos) { Restante = segundos; }
        public void ForzarTiempoCaido(float segundos) { TiempoCaido = segundos; }
        public void ForzarTiempoEnLlamas(float segundos) { TiempoEnLlamas = segundos; }
        public void ForzarTiempoAveriado(float segundos) { TiempoAveriado = segundos; }

        public override void Pulsar(Jugador j)
        {
            if (Estado == EstadoServidor.Vacio) { PulsarInstalacion(j); return; }
            if (!Roto)
            {
                if (j.Lleva != null) GestorPartida.Instancia?.Aviso($"{nombreServidor} funciona bien");
                return;
            }
            if (EnLlamas)
            {
                if (j.Lleva != null && Averia && j.Lleva.Def == Averia.pieza)
                {
                    // Pulsar E con el extintor también rocía espuma y ayuda a apagar el fuego
                    Trabajar(j, 0.45f);
                    if (EnLlamas) GestorPartida.Instancia?.Aviso("Mantén F (o clic izq.) para apagar el fuego con el extintor");
                }
                else
                {
                    GestorPartida.Instancia?.Aviso("¡Coge el extintor (E) para apagar el fuego!");
                }
                return;
            }
            if (PiezaPuesta)
            {
                if (j.Lleva != null && !Averia.herramienta && !j.Lleva.Def.aceleraReparacion) GestorPartida.Instancia?.Aviso("Ya tiene la pieza: mantén Reparar");
                return;
            }
            if (j.Lleva == null) return;
            if (j.Lleva.Def == Averia.pieza) { Poner(j.Soltar()); PiezaPuesta = true; GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position); }
            else GestorPartida.Instancia?.Aviso($"{nombreServidor} necesita {Averia.pieza.nombre}");
        }

        public override void Trabajar(Jugador j, float dt)
        {
            if (Estado == EstadoServidor.Vacio) { TrabajarInstalacion(j, dt); return; }
            if (!Roto || !PiezaPuesta) return;
            if (Averia.necesitaAltura && j.ojos.position.y < 2.0f)
            {
                GestorPartida.Instancia?.Aviso("No llegas: sube a una escalera");
                return;
            }
            if (Averia.herramienta && (j.Lleva == null || j.Lleva.Def != Averia.pieza))
            {
                GestorPartida.Instancia?.Aviso($"Necesitas {Averia.pieza.nombre} en la mano");
                return;
            }
            if (!Averia.herramienta && j.Lleva && j.Lleva.Def.aceleraReparacion) { dt *= 2f; usoDestornillador = true; }
            if (EnLlamas)
            {
                if (!espuma) espuma = Ambiente.Espuma(transform, new Vector3(0, altura * 0.65f, 0));
                if (j) espuma.transform.LookAt(transform.position + Vector3.up * (altura * 0.6f));
                tiempoEspuma = 0.25f;
            }
            Progreso += dt / Mathf.Max(0.1f, Averia.tiempoReparacion);
            j.Trabajando = true;
            if (Progreso >= 1f) Reparado(j);
        }

        /// <summary>¿Puede terminarlo un técnico contratado? (con la pieza puesta, sin fuego, sin escalera ni herramienta)</summary>
        public bool PuedeAyudante => Roto && PiezaPuesta && !EnLlamas && Averia && !Averia.herramienta && !Averia.necesitaAltura;

        /// <summary>Lo que hace el técnico contratado (<see cref="Ayudante"/>) cada frame que repara.</summary>
        public void TrabajarAyudante(float dt)
        {
            if (!PuedeAyudante) return;
            Progreso += dt / Mathf.Max(0.1f, Averia.tiempoReparacion);
            if (Progreso >= 1f) Reparado(null);
        }

        void Reparado(Jugador j)
        {
            if (j) j.StatReparaciones++;
            var gp = GestorPartida.Instancia;
            var son = GestorSonido.Instancia;
            if (usoDestornillador && j && j.Lleva && j.Lleva.Def.aceleraReparacion && j.Lleva.Gastar() && j.Lleva.Def.gastado)
            {
                j.Cambiar(j.Lleva.Def.gastado);
                gp?.Aviso("El destornillador se ha quedado sin batería");
            }
            usoDestornillador = false;

            if (EnLlamas)
            {
                // fuego apagado: vuelve la avería de antes, con algo de margen
                var apagado = Averia;
                ApagarFuego();
                gp?.Sumar(apagado.puntos);
                gp?.Aviso($"Fuego apagado en {nombreServidor}  +{apagado.puntos}");
                PonerAveria(averiaAntesDelFuego, averiaAntesDelFuego.tiempoLimite * 0.5f);
                Estado = EstadoServidor.Averiado;
                son?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
                GestorAverias.Instancia?.NotificarReparado(this, apagado, true);
                return;
            }

            if (Averia.diagnostico && GestorAverias.Instancia)
            {
                // diagnóstico hecho: ahora se sabe qué tiene de verdad
                var real = GestorAverias.Instancia.AveriaReal(tipo);
                if (real)
                {
                    float quedaba = Restante;
                    PonerAveria(real, Mathf.Max(quedaba, real.tiempoLimite * 0.6f));
                    gp?.Sumar(5);
                    gp?.Aviso($"Diagnóstico de {nombreServidor}: {real.nombre}");
                    son?.Tocar(GestorSonido.Sonido.Pitido, transform.position);
                    return;
                }
            }

            if (Contenido) Destroy(Quitar().gameObject);
            bool estabaCaido = Estado == EstadoServidor.Caido;
            // valor de la tarea (como los pedidos de los juegos de cocina): la avería vale sus puntos,
            // más una propina si se arregla con tiempo de sobra, más la racha de reparaciones seguidas sin caídas
            int pts = Averia.puntos + Mathf.RoundToInt(Averia.puntos * 0.5f * FraccionRestante);
            if (estabaCaido) pts = Mathf.Max(1, Averia.puntos / 2);
            int racha = 1;
            if (gp && !estabaCaido && tipo != TipoDispositivo.Portatil) racha = gp.SumarRacha();
            if (racha > 1) pts += Mathf.RoundToInt(pts * 0.25f * (racha - 1));
            pts = gp ? gp.Sumar(pts) : pts;
            TextoFlotante.Crear(transform.position + Vector3.up * (altura + 0.6f), racha > 1 ? $"+{pts}  x{racha}" : "+" + pts, Tema.Ok);
            gp?.Aviso(racha > 1 ? $"{nombreServidor} reparado  +{pts}  (racha x{racha})" : $"{nombreServidor} reparado  +{pts}");
            if (Averia.piezaRota && j && j.PuedeCoger) j.Coger(Objeto.Crear(Averia.piezaRota, j.transform.position));
            else if (Averia.piezaRota) EnSuelo.Crear(Objeto.Crear(Averia.piezaRota, transform.position), PuntoDeUso);
            var a = Averia;
            Averia = null;
            Estado = EstadoServidor.Funcionando;
            Progreso = 0;
            PiezaPuesta = false;
            TiempoCaido = 0;
            son?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
            GestorAverias.Instancia?.NotificarReparado(this, a, estabaCaido);
        }

        void CrearLlamas()
        {
            for (int i = 0; i < 4; i++)
                llamas.Add(Paleta.Forma(PrimitiveType.Cube, transform, Vector3.zero, Vector3.one * 0.2f, new Color(1f, 0.45f, 0.05f)).transform);
        }

        void ApagarFuego()
        {
            EnLlamas = false;
            TiempoEnLlamas = 0;
            foreach (var l in llamas) if (l) Destroy(l.gameObject);
            llamas.Clear();
        }

        // ------------------------------------------------------------------ instalación
        void PulsarInstalacion(Jugador j)
        {
            if (j.Lleva == null) return;
            if (faltan.Contains(j.Lleva.Def))
            {
                var o = j.Soltar();
                faltan.Remove(o.Def);
                puestas.Add(o);
                o.Colocar(ancla, new Vector3(0, 0.1f * (puestas.Count - 1), 0));
                Progreso = 0;
            }
            else
            {
                var falta = string.Join(", ", faltan.Select(f => f.nombre));
                GestorPartida.Instancia?.Aviso(faltan.Count > 0 ? $"Para montarlo falta: {falta}" : "Ya están todas las piezas: mantén Reparar");
            }
        }

        void TrabajarInstalacion(Jugador j, float dt)
        {
            if (faltan.Count > 0) return;
            j.Trabajando = true;
            if (j.Lleva && j.Lleva.Def.aceleraReparacion) dt *= 2f;
            Progreso += dt / Mathf.Max(0.1f, tiempoInstalacion);
            if (Progreso < 1f) return;
            foreach (var p in puestas) if (p) Destroy(p.gameObject);
            puestas.Clear();
            Progreso = 0;
            Estado = EstadoServidor.Funcionando;
            if (visualInstalado) visualInstalado.SetActive(true);
            GestorPartida.Instancia?.Sumar(20);
            GestorPartida.Instancia?.Aviso($"{nombreServidor} instalado y en marcha  +20");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
            GestorMisiones.Instancia?.Notificar(TipoMision.InstalarServidores);
        }

        public override bool Acepta(ObjetoDef def) => false;
        public override Vector3 PuntoDeUso => transform.position + transform.rotation * Vector3.back * 1.0f;

        // ------------------------------------------------------------------ cada frame
        void Update()
        {
            bool jugando = !GestorPartida.Instancia || GestorPartida.Instancia.Jugando;
            if (jugando && Red.Simula)
            {
                if (Roto) TiempoAveriado += Time.deltaTime;
                if (Estado == EstadoServidor.Averiado)
                {
                    Restante -= Time.deltaTime * Dificultad.PrisaAverias;
                    if (Restante <= 0)
                    {
                        Restante = 0;
                        Estado = EstadoServidor.Caido;
                        if (tipo != TipoDispositivo.Portatil) GestorPartida.Instancia?.CortarRacha();
                        GestorPartida.Instancia?.Aviso($"¡{nombreServidor} se ha caído!");
                        GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Alarma, transform.position);
                    }
                }
                else if (Estado == EstadoServidor.Caido)
                {
                    if (EnLlamas) TiempoEnLlamas += Time.deltaTime; else TiempoCaido += Time.deltaTime;
                }
            }

            // luces del frontal
            Color c = Color.green;
            if (Estado == EstadoServidor.Vacio) c = new Color(0.1f, 0.1f, 0.12f);
            else if (GestorEnergia.Instancia && GestorEnergia.Instancia.Apagon && !GestorEnergia.Instancia.HaySAI) c = new Color(0.05f, 0.08f, 0.05f);
            else if (Estado == EstadoServidor.Averiado)
            {
                float vel = 2f + 8f * (1f - FraccionRestante);
                c = Mathf.Repeat(Time.time * vel, 1f) > 0.5f ? new Color(1f, 0.7f, 0.1f) : new Color(0.25f, 0.18f, 0.05f);
            }
            else if (Estado == EstadoServidor.Caido)
                c = Mathf.Repeat(Time.time * 6f, 1f) > 0.5f ? Color.red : new Color(0.25f, 0.02f, 0.02f);
            var m = Paleta.Luz(c);
            foreach (var l in leds) l.sharedMaterial = m;

            Efectos();
            VerNombre();

            // texto y barra
            if (Estado == EstadoServidor.Vacio)
                texto.text = faltan.Count > 0 ? "Rack vacío\nFalta: " + string.Join(", ", faltan.Select(f => f.nombre)) : "Rack vacío\nMantén Reparar";
            else if (!Roto) texto.text = "";
            else if (EnLlamas) texto.text = "¡FUEGO!\nExtintor";
            else if (Estado == EstadoServidor.Caido) texto.text = PiezaPuesta ? "¡CAÍDO!\nReparar" : $"¡CAÍDO!\n{NombrePieza}";
            else texto.text = PiezaPuesta && !Averia.herramienta ? $"{Averia.nombre}\nMantén Reparar" : $"{Averia.nombre}\n{NombrePieza}";

            if (Progreso > 0) { barra.Mostrar(true); barra.Valor(Progreso, new Color(0.3f, 0.8f, 1f)); }
            else if (Estado == EstadoServidor.Averiado) { barra.Mostrar(true); barra.Valor(FraccionRestante, Color.Lerp(Color.red, new Color(1f, 0.8f, 0.1f), FraccionRestante)); }
            else barra.Mostrar(false);
        }

        void Efectos()
        {
            // llamas
            for (int i = 0; i < llamas.Count; i++)
            {
                float f = Time.time * (7f + i) + i * 1.7f;
                llamas[i].localPosition = new Vector3(Mathf.Sin(f) * 0.25f, altura + 0.1f + Mathf.Repeat(f * 0.3f, 1f) * 0.5f, Mathf.Cos(f * 0.8f) * 0.25f);
                llamas[i].localScale = Vector3.one * (0.35f - Mathf.Repeat(f * 0.3f, 1f) * 0.25f);
            }
            if (discreto) return;

            // luz de alarma giratoria si está caído
            bool caido = Estado == EstadoServidor.Caido;
            if (caido && !luzAlarma) luzAlarma = Ambiente.LuzAlarma(transform, altura + 0.15f);
            if (luzAlarma)
            {
                luzAlarma.enabled = caido;
                if (caido) luzAlarma.transform.localRotation = Quaternion.Euler(20, Time.time * 360f, 0);
            }
            // chispas si está averiado, humo si arde
            if (Estado == EstadoServidor.Averiado && !chispas) chispas = Ambiente.Chispas(transform, new Vector3(0, altura * 0.6f, -0.47f));
            if (chispas) { var em = chispas.emission; em.enabled = Estado == EstadoServidor.Averiado; }
            if (EnLlamas && !humo) humo = Ambiente.Humo(transform, new Vector3(0, altura + 0.2f, 0));
            if (humo) { var em = humo.emission; em.enabled = EnLlamas; }
            if (espuma)
            {
                if (tiempoEspuma > 0f) tiempoEspuma -= Time.deltaTime;
                var emE = espuma.emission; emE.enabled = EnLlamas && tiempoEspuma > 0f;
            }
        }

        // ------------------------------------------------------------------ red
        public override void EscribirRed(FastBufferWriter w)
        {
            base.EscribirRed(w);
            var gp = GestorPartida.Instancia;
            w.WriteValueSafe((byte)Estado);
            w.WriteValueSafe((short)(gp ? gp.IndiceAveria(Averia) : -1));
            w.WriteValueSafe(Restante); w.WriteValueSafe(PiezaPuesta); w.WriteValueSafe(Progreso); w.WriteValueSafe(EnLlamas);
            w.WriteValueSafe((byte)faltan.Count);
            foreach (var f in faltan) w.WriteValueSafe((short)(gp ? gp.IndiceObjeto(f) : -1));
        }

        public override void LeerRed(FastBufferReader r)
        {
            base.LeerRed(r);
            var gp = GestorPartida.Instancia;
            r.ReadValueSafe(out byte est); r.ReadValueSafe(out short av);
            r.ReadValueSafe(out float rest); r.ReadValueSafe(out bool puesta); r.ReadValueSafe(out float prog); r.ReadValueSafe(out bool llamasRed);
            r.ReadValueSafe(out byte nf);
            faltan.Clear();
            for (int i = 0; i < nf; i++) { r.ReadValueSafe(out short f); var d = gp ? gp.ObjetoPorIndice(f) : null; if (d) faltan.Add(d); }
            Estado = (EstadoServidor)est;
            Averia = gp ? gp.AveriaPorIndice(av) : null;
            Restante = rest; PiezaPuesta = puesta; Progreso = prog;
            if (llamasRed && !EnLlamas) { EnLlamas = true; CrearLlamas(); }
            else if (!llamasRed && EnLlamas) ApagarFuego();
            if (visualInstalado && visualInstalado.activeSelf != (Estado != EstadoServidor.Vacio)) visualInstalado.SetActive(Estado != EstadoServidor.Vacio);
        }

        string NombrePieza => Averia && Averia.pieza ? Averia.pieza.nombre : "manos";
    }
}
