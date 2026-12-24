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
        /// <summary>Ya ha provocado su avería en cadena (una por caída).</summary>
        public bool YaEncadeno { get; set; }
        public float FraccionRestante => Averia && Averia.tiempoLimite > 0 ? Restante / Averia.tiempoLimite : 0;
        public bool Roto => Estado == EstadoServidor.Averiado || Estado == EstadoServidor.Caido;
        public IEnumerable<ObjetoDef> FaltanParaInstalar => faltan;

        Renderer[] leds;
        EquipoSala aspecto;
        TextMesh texto;
        BarraProgreso barra;
        AveriaDef averiaAntesDelFuego;
        readonly List<ObjetoDef> faltan = new List<ObjetoDef>();
        readonly List<Objeto> puestas = new List<Objeto>();
        ParticleSystem fuego;
        Renderer piloto;
        /// <summary>Avería para dos: uno solo va muy despacio; con un compañero reparando a la vez, a buen ritmo. Solo sale con 2 o más jugadores.</summary>
        public bool Doble { get; private set; }
        public void PonerDoble() { if (Roto && !EnLlamas) Doble = true; }
        readonly Dictionary<Jugador, float> trabajando = new Dictionary<Jugador, float>();
        float trabajoAyudante = -9f;
        /// <summary>¿Hay alguien más reparándolo ahora mismo?</summary>
        bool HayOtro(Jugador yo)
        {
            if (yo && Time.time - trabajoAyudante < 0.3f) return true;
            foreach (var t in trabajando) if (t.Key && t.Key != yo && Time.time - t.Value < 0.3f) return true;
            return false;
        }

        // ---- el equipo que tiene al lado cada jugador de este ordenador: solo ese enseña el texto entero ----
        static readonly List<Servidor> cercanos = new List<Servidor>();
        static int fotogramaCercanos = -1;
        bool EsCercano
        {
            get
            {
                if (fotogramaCercanos != Time.frameCount)
                {
                    fotogramaCercanos = Time.frameCount;
                    cercanos.Clear();
                    var ga = GestorAverias.Instancia;
                    foreach (var j in Jugador.Todos)
                    {
                        if (!j || !j.EsPropio) continue;
                        var s = j.Mirando as Servidor;
                        if (!s && !j.Mirando && ga)
                        {
                            float d = 2.6f * 2.6f;
                            for (int i = 0; i < ga.Equipos.Count; i++)
                            {
                                var e = ga.Equipos[i];
                                if (!e) continue;
                                float x = (e.transform.position - j.transform.position).sqrMagnitude;
                                if (x < d) { d = x; s = e; }
                            }
                        }
                        if (s) cercanos.Add(s);
                    }
                }
                return cercanos.Contains(this);
            }
        }
        Light luzAlarma;
        GameObject etiquetaNombre;
        float revisarNombre;

        /// <summary>El nombre solo se ve en el equipo que se tiene al lado (los de una fila se amontonaban).</summary>
        void VerNombre()
        {
            if (!etiquetaNombre || Time.time < revisarNombre) return;
            revisarNombre = Time.time + 0.25f;
            var local = Jugador.Local;
            bool ver = !local || EsCercano && !Roto;   // averiado, su nombre ya sale abajo, con lo que necesita
            if (etiquetaNombre.activeSelf != ver) etiquetaNombre.SetActive(ver);
        }
        ParticleSystem chispas, humo, espuma;
        float tiempoEspuma;
        bool usoDestornillador;

        protected override void Awake()
        {
            // la fila C daba la espalda a la sala: se gira hacia el pasillo B y se arrima a la pared, para que quepa quien la repara
            if (nombreServidor.StartsWith("SRV-C"))
                transform.SetPositionAndRotation(new Vector3(transform.position.x, transform.position.y, -9.35f), Quaternion.Euler(0, 180f, 0));
            altoMesa = altura;
            ancla = new GameObject("Ranura").transform;
            ancla.SetParent(transform, false);
            ancla.localPosition = new Vector3(0, Mathf.Min(1.0f, altura * 0.55f), -0.42f);
            base.Awake();

            aspecto = EquipoSala.Vestir(this);
            leds = new Renderer[discreto || aspecto ? 0 : 4];
            for (int i = 0; i < leds.Length; i++)
                leds[i] = Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(-0.3f + i * 0.2f, altura - 0.25f, -0.46f),
                    new Vector3(0.1f, 0.06f, 0.02f), Color.green).GetComponent<Renderer>();
            var oc = GetComponent<Ocultable>();
            if (oc && aspecto) oc.renderers = GetComponentsInChildren<Renderer>();   // que esconda el modelo nuevo, no el de la escena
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

        /// <summary>La fila C ocupa ahora el sitio de tres estanterías vacías del aula: se quitan.</summary>
        void Start()
        {
            if (!nombreServidor.StartsWith("SRV-C")) return;
            Physics.SyncTransforms();
            foreach (var c in Physics.OverlapBox(transform.position + new Vector3(0, 1f, 0.6f), new Vector3(0.42f, 0.9f, 0.95f)))
            {
                if (!c.name.StartsWith("Colisión ") || !(c.name.Contains("lambert2SG") || c.name.Contains("Armario_Bajo"))) continue;
                var mueble = GameObject.Find(c.name.Substring("Colisión ".Length));
                if (mueble) mueble.SetActive(false);
                c.gameObject.SetActive(false);
            }
        }

        /// <summary>Lo usa el creador de escenas al montar la sala.</summary>
        public Servidor Configurar(string nombre, TipoDispositivo t, float alto)
        {
            nombreServidor = nombre; tipo = t; altura = alto;
            return this;
        }

        // ------------------------------------------------------------------ averías
        /// <summary>Hasta cuándo no se puede volver a averiar solo (lo ha reparado Clement).</summary>
        public float SinFalloHasta { get; private set; }
        public bool Protegido => Time.time < SinFalloHasta;

        public bool Averiar(AveriaDef a)
        {
            if (Estado != EstadoServidor.Funcionando || a == null || a.dispositivo != tipo) return false;
            PonerAveria(a, a.tiempoLimite);
            TiempoAveriado = 0;
            YaContagio = YaEncadeno = false;
            Estado = EstadoServidor.Averiado;
            GestorSonido.Instancia?.Tocar(Familias.Sonido(Familias.De(a)), transform.position);   // cada tipo suena distinto
            return true;
        }

        void PonerAveria(AveriaDef a, float restante)
        {
            Averia = a;
            Doble = false;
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
            Doble = false;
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
            Averia = null; Doble = false; Estado = EstadoServidor.Funcionando; Progreso = 0; PiezaPuesta = false; TiempoCaido = 0;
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
                if (j.Lleva != null && Averia && Sirve(j.Lleva.Def))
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
            if (Sirve(j.Lleva.Def)) { Poner(j.Soltar()); PiezaPuesta = true; GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position); }
            else GestorPartida.Instancia?.Aviso($"{nombreServidor} necesita {Averia.pieza.nombre}");
        }

        /// <summary>Con el modo admin (power-up) se repara en un momento, sin pieza, herramienta ni escalera.</summary>
        public bool AlInstante => Roto && PowerUps.Activo(PowerUps.Tipo.Admin);
        bool directo, deGolpe;
        public bool DeGolpe => deGolpe;

        /// <summary>Reinicio total: apagado y arreglado, valga lo que valga. La mitad de puntos, como a distancia.</summary>
        public void ArreglarDeGolpe()
        {
            if (!Roto) return;
            if (EnLlamas) { ApagarFuego(); Averia = averiaAntesDelFuego; }
            if (!Averia) { Resetear(); return; }
            aDistancia = deGolpe = true;
            Reparado(null);
            aDistancia = deGolpe = false;
        }

        public override void Trabajar(Jugador j, float dt)
        {
            if (Estado == EstadoServidor.Vacio) { TrabajarInstalacion(j, dt); return; }
            if (AlInstante)
            {
                j.Trabajando = true;
                Progreso += dt / 0.35f;
                if (Progreso < 1f) return;
                directo = true; Reparado(j); directo = false;
                return;
            }
            if (!Roto || !PiezaPuesta) return;
            if (Averia.necesitaAltura && j.ojos.position.y < 2.0f)
            {
                GestorPartida.Instancia?.Aviso("No llegas: sube a una escalera");
                return;
            }
            if (Averia.herramienta && (j.Lleva == null || !Sirve(j.Lleva.Def)))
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
            dt *= TallerInformatico.Progreso.RitmoReparar;   // mejora de la tienda
            if (j && !EnLlamas) dt *= Personajes.RitmoReparar(j.Personaje);
            if (Doble && j)
            {
                trabajando[j] = Time.time;
                if (HayOtro(j)) dt *= 0.75f;   // entre los dos, vez y media más rápido que uno en una avería normal
                else { dt *= 0.25f; GestorPartida.Instancia?.Aviso("Esta avería es para dos: que un compañero repare a la vez"); }
            }
            Progreso += dt / Mathf.Max(0.1f, Averia.tiempoReparacion * Dificultad.TiempoReparar);
            j.Trabajando = true;
            if (Progreso >= 1f) Reparado(j);
        }

        /// <summary>¿Puede terminarlo un técnico contratado? (con la pieza puesta, sin fuego, sin escalera ni herramienta)</summary>
        public bool PuedeAyudante => Roto && PiezaPuesta && !EnLlamas && Averia && !Averia.herramienta && !Averia.necesitaAltura;

        /// <summary>Lo que hace el técnico contratado (<see cref="Ayudante"/>) cada frame que repara.</summary>
        public void TrabajarAyudante(float dt)
        {
            if (!PuedeAyudante) return;
            trabajoAyudante = Time.time;
            if (Doble) dt *= HayOtro(null) ? 0.75f : 0.25f;
            Progreso += dt / Mathf.Max(0.1f, Averia.tiempoReparacion * Dificultad.TiempoReparar);
            if (Progreso >= 1f) Reparado(null);
        }

        /// <summary>¿Vale este objeto para la avería que tiene? La pieza que pide, o el comodín (la patata), que no apaga fuegos.</summary>
        bool Sirve(ObjetoDef d) => d && Averia && (d == Averia.pieza || (d.comodin && Averia.pieza && !EnLlamas));

        bool aDistancia;
        /// <summary>Habilidad de Raúl: lo deja arreglado sin ir hasta él. Vale la mitad de puntos y no saca pieza rota.</summary>
        public void Hackear(Jugador j)
        {
            if (!Roto || EnLlamas || !Averia) return;
            if (j) j.StatReparaciones++;
            aDistancia = true;
            Reparado(null);
            aDistancia = false;
        }

        void Reparado(Jugador j)
        {
            if (j)
            {
                j.StatReparaciones++;
                if (j.Personaje == Personajes.Albert) j.DarImpulso(Jugador.Impulso.Subidon, Jugador.SegundosSubidon);
                // un comodín usado como herramienta (en vez del USB) también se gasta
                if (!directo && !EnLlamas && Averia.herramienta && j.Lleva && j.Lleva.Def.comodin && j.Lleva.Def != Averia.pieza) Destroy(j.Soltar().gameObject);
            }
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
                if (j) j.StatFuegos++;
                ApagarFuego();
                int ptsFuego = gp ? gp.Sumar(apagado.puntos) : apagado.puntos;
                gp?.Aviso($"Fuego apagado en {nombreServidor}  +{ptsFuego}");
                PonerAveria(averiaAntesDelFuego, averiaAntesDelFuego.tiempoLimite * 0.5f);
                Estado = EstadoServidor.Averiado;
                son?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
                GestorAverias.Instancia?.NotificarReparado(this, apagado, true);
                return;
            }

            if (Averia.diagnostico && !aDistancia && !directo && GestorAverias.Instancia)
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
            if (aDistancia) pts = Mathf.Max(1, pts / 2);
            int racha = 1;
            if (gp && !estabaCaido && tipo != TipoDispositivo.Portatil) racha = gp.SumarRacha();
            if (Doble && !aDistancia) pts = pts * 3 / 2;
            if (racha > 1) pts += Mathf.RoundToInt(pts * 0.25f * (racha - 1));
            pts *= GestorSucesos.FactorPuntos;   // hora punta: el doble
            if (j && j.Personaje == Personajes.Clement && !directo) { pts = Mathf.CeilToInt(pts * 1.15f); SinFalloHasta = Time.time + Personajes.SegundosSinFallo; }   // trabajo fino
            pts = gp ? gp.Sumar(pts) : pts;
            TextoFlotante.Crear(transform.position + Vector3.up * (altura + 0.6f), racha > 1 ? $"+{pts}  x{racha}" : "+" + pts, Tema.Ok);
            if (deGolpe) { }   // ya lo dice el cartel del reinicio
            else if (aDistancia) gp?.Aviso($"{nombreServidor} hackeado a distancia  +{pts}");
            else gp?.Aviso(racha > 1 ? $"{nombreServidor} reparado  +{pts}  (racha x{racha})" : $"{nombreServidor} reparado  +{pts}");
            if (aDistancia || directo) { }
            else if (Averia.piezaRota && j && j.PuedeCoger) j.Coger(Objeto.Crear(Averia.piezaRota, j.transform.position));
            else if (Averia.piezaRota) EnSuelo.Crear(Objeto.Crear(Averia.piezaRota, transform.position), PuntoDeUso);
            var a = Averia;
            Averia = null;
            Doble = false;
            trabajando.Clear();
            Estado = EstadoServidor.Funcionando;
            Progreso = 0;
            PiezaPuesta = false;
            TiempoCaido = 0;
            son?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
            GestorAverias.Instancia?.NotificarReparado(this, a, estabaCaido);
        }

        void CrearLlamas()
        {
            if (!fuego) fuego = Ambiente.Fuego(transform, new Vector3(0, altura * 0.75f, -0.1f));
            var em = fuego.emission; em.enabled = true;
        }

        void ApagarFuego()
        {
            EnLlamas = false;
            TiempoEnLlamas = 0;
            if (fuego) { var em = fuego.emission; em.enabled = false; }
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
            int pts = GestorPartida.Instancia ? GestorPartida.Instancia.Sumar(20) : 20;
            GestorPartida.Instancia?.Aviso($"{nombreServidor} instalado y en marcha  +{pts}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
            GestorMisiones.Instancia?.Notificar(TipoMision.InstalarServidores);
        }

        public override bool Acepta(ObjetoDef def) => false;
        public override Vector3 PuntoDeUso => transform.position + transform.rotation * Vector3.back * 1.0f;

        // ------------------------------------------------------------------ cada frame
        void Update()
        {
            bool jugando = !GestorPartida.Instancia || GestorPartida.Instancia.Jugando;
            if (jugando && Red.Simula && !PowerUps.Congelado)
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
            // funcionando, un verde tranquilo: lo que tiene que saltar a la vista son las averías
            Color c = aspecto ? new Color(0.08f, 0.5f, 0.3f) : Color.green;
            bool sinCorriente = GestorEnergia.Instancia && GestorEnergia.Instancia.Apagon && !GestorEnergia.Instancia.HaySAI;
            if (Estado == EstadoServidor.Vacio) c = new Color(0.1f, 0.1f, 0.12f);
            else if (sinCorriente) c = new Color(0.05f, 0.08f, 0.05f);
            else if (Estado == EstadoServidor.Averiado)
            {
                // el color dice qué tipo de avería es; parpadea más rápido cuanto menos tiempo queda
                float vel = 2f + 8f * (1f - FraccionRestante);
                var fam = Familias.De(Averia);
                var luz = Familias.Luz(fam);
                bool encendida = fam == FamiliaAveria.Virus ? Mathf.PerlinNoise(Time.time * 9f, transform.position.x) > 0.45f : Mathf.Repeat(Time.time * vel, 1f) > 0.5f;
                if (PowerUps.Congelado) c = new Color(0.45f, 0.85f, 1f);   // helado: ni parpadea
                else c = encendida ? luz : new Color(luz.r * 0.22f, luz.g * 0.22f, luz.b * 0.22f);
            }
            else if (Estado == EstadoServidor.Caido)
                c = Mathf.Repeat(Time.time * 6f, 1f) > 0.5f ? Color.red : new Color(0.25f, 0.02f, 0.02f);
            var m = Paleta.Luz(c);
            foreach (var l in leds) l.sharedMaterial = m;
            if (aspecto) aspecto.Poner(m, !sinCorriente);
            Piloto(m);

            Efectos();
            VerNombre();

            // texto y barra
            if (Estado == EstadoServidor.Vacio)
                texto.text = !EsCercano ? "" : faltan.Count > 0 ? "Rack vacío\nFalta: " + string.Join(", ", faltan.Select(f => f.nombre)) : "Rack vacío\nMantén Reparar";
            else if (!Roto) texto.text = "";
            else if (!discreto && !EsCercano)
            {
                // de lejos, solo una señal: el nombre y la pieza se leen al acercarse (y en las tarjetas de arriba)
                texto.text = EnLlamas ? "¡FUEGO!" : Doble ? "! x2" : "!";
                texto.color = EnLlamas ? new Color(1f, 0.55f, 0.15f) : Estado == EstadoServidor.Caido ? new Color(1f, 0.33f, 0.28f) : Familias.Luz(Familias.De(Averia));
            }
            else if (EnLlamas) texto.text = "¡FUEGO!\nExtintor";
            else if (Estado == EstadoServidor.Caido) texto.text = PiezaPuesta ? "¡CAÍDO!\nReparar" : $"¡CAÍDO!\n{NombrePieza}";
            else texto.text = Doble && PiezaPuesta ? $"{Averia.nombre}\nReparad entre dos" : PiezaPuesta && !Averia.herramienta ? $"{Averia.nombre}\nMantén Reparar" : $"{Averia.nombre}\n{NombrePieza}";
            // desde arriba basta con la pieza: la avería y el nombre salen abajo, y dos renglones tapaban a los de al lado
            if (Roto && !discreto && EsCercano && Jugador.Local && Jugador.Local.vistaCenital)
                texto.text = EnLlamas ? "Extintor" : PiezaPuesta && !Averia.herramienta ? Doble ? "Reparad entre dos" : "Mantén Reparar" : NombrePieza;
            if (AlInstante && EsCercano) texto.text = "Mantén Reparar";
            if (EsCercano || discreto) texto.color = new Color(1f, 0.85f, 0.2f);

            if (Progreso > 0) { barra.Mostrar(true); barra.Valor(Progreso, new Color(0.3f, 0.8f, 1f)); }
            else if (Estado == EstadoServidor.Averiado) { barra.Mostrar(true); barra.Valor(FraccionRestante, Color.Lerp(Color.red, new Color(1f, 0.8f, 0.1f), FraccionRestante)); }
            else barra.Mostrar(false);
        }

        int nivelHumo;

        /// <summary>Piloto de encima del equipo: se enciende al averiarse, del mismo color que las luces (se ve desde arriba).</summary>
        void Piloto(Material m)
        {
            if (discreto) return;
            if (Roto && !piloto)
            {
                piloto = Paleta.Forma(PrimitiveType.Sphere, transform, new Vector3(0, altura + 0.14f, 0), new Vector3(0.3f, 0.22f, 0.3f), Color.gray).GetComponent<Renderer>();
                piloto.name = "Piloto";
                piloto.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (!piloto) return;
            if (piloto.enabled != Roto) piloto.enabled = Roto;
            if (Roto) piloto.sharedMaterial = m;
        }

        void Efectos()
        {
            if (discreto) return;

            // luz de alarma giratoria si está caído
            bool caido = Estado == EstadoServidor.Caido;
            if (caido && !luzAlarma) luzAlarma = Ambiente.LuzAlarma(transform, altura + 0.15f);
            if (luzAlarma)
            {
                luzAlarma.enabled = caido;
                if (caido) luzAlarma.transform.localRotation = Quaternion.Euler(20, Time.time * 360f, 0);
            }
            // averiado: chispas si es eléctrico, vapor si es de calor. Con poco tiempo empieza a humear; caído, humo oscuro; ardiendo, mucho
            var fam = Familias.De(Averia);
            bool averiado = Estado == EstadoServidor.Averiado, conChispas = averiado && Familias.EchaChispas(fam);
            if (conChispas && !chispas) chispas = Ambiente.Chispas(transform, new Vector3(0, altura * 0.6f, -0.47f));
            if (chispas) { var em = chispas.emission; em.enabled = conChispas; }
            int nivel = EnLlamas ? 4 : caido ? 3 : averiado && fam == FamiliaAveria.Calor ? 2 : averiado && FraccionRestante < 0.35f ? 1 : 0;
            if (nivel != nivelHumo)
            {
                nivelHumo = nivel;
                if (nivel > 0 && !humo) humo = Ambiente.Humo(transform, new Vector3(0, altura + 0.2f, 0));
                if (humo)
                {
                    var em = humo.emission; em.enabled = nivel > 0; em.rateOverTime = nivel == 4 ? 12 : nivel == 3 ? 9 : nivel == 2 ? 6 : 3;
                    var main = humo.main;
                    main.startColor = nivel == 2 ? new Color(1f, 1f, 1f, 0.75f) : nivel >= 3 ? new Color(0.3f, 0.3f, 0.32f, 1f) : new Color(0.7f, 0.7f, 0.72f, 0.7f);
                }
            }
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
            w.WriteValueSafe(Restante); w.WriteValueSafe(PiezaPuesta); w.WriteValueSafe(Progreso); w.WriteValueSafe(EnLlamas); w.WriteValueSafe(Doble);
            w.WriteValueSafe((byte)faltan.Count);
            foreach (var f in faltan) w.WriteValueSafe((short)(gp ? gp.IndiceObjeto(f) : -1));
        }

        public override void LeerRed(FastBufferReader r)
        {
            base.LeerRed(r);
            var gp = GestorPartida.Instancia;
            r.ReadValueSafe(out byte est); r.ReadValueSafe(out short av);
            r.ReadValueSafe(out float rest); r.ReadValueSafe(out bool puesta); r.ReadValueSafe(out float prog); r.ReadValueSafe(out bool llamasRed); r.ReadValueSafe(out bool doble);
            r.ReadValueSafe(out byte nf);
            faltan.Clear();
            for (int i = 0; i < nf; i++) { r.ReadValueSafe(out short f); var d = gp ? gp.ObjetoPorIndice(f) : null; if (d) faltan.Add(d); }
            Estado = (EstadoServidor)est;
            Averia = gp ? gp.AveriaPorIndice(av) : null;
            Restante = rest; PiezaPuesta = puesta; Progreso = prog; Doble = doble;
            if (llamasRed && !EnLlamas) { EnLlamas = true; CrearLlamas(); }
            else if (!llamasRed && EnLlamas) ApagarFuego();
            if (visualInstalado && visualInstalado.activeSelf != (Estado != EstadoServidor.Vacio)) visualInstalado.SetActive(Estado != EstadoServidor.Vacio);
        }

        string NombrePieza => Averia && Averia.pieza ? Averia.pieza.nombre : "manos";
    }
}
