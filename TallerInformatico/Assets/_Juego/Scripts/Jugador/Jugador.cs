using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Técnico en primera persona (teclado y ratón).
    /// WASD andar · Mayús correr · Espacio saltar · ratón mirar · E coger/dejar/meter pieza ·
    /// clic izquierdo o F mantener = reparar · Q soltar al suelo · G dejar el carrito · Tab cambiar pieza del carrito ·
    /// V primera/tercera persona.
    /// El modelo (Poxe) va de hijo; en primera persona solo se ve su sombra.
    ///
    /// En red: cada uno mueve a su personaje; las acciones (coger, reparar...) las hace el anfitrión
    /// (ver <see cref="Red"/> y <see cref="JugadorRed"/>).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public partial class Jugador : MonoBehaviour
    {
        /// <summary>El jugador de este ordenador.</summary>
        public static Jugador Local;
        /// <summary>Todos los jugadores de la sala (en red hay uno por persona).</summary>
        public static readonly List<Jugador> Todos = new List<Jugador>();

        [Header("Teclas")]
        public KeyCode arriba = KeyCode.W;
        public KeyCode abajo = KeyCode.S;
        public KeyCode izquierda = KeyCode.A;
        public KeyCode derecha = KeyCode.D;
        public KeyCode correr = KeyCode.LeftShift;
        public KeyCode accion = KeyCode.E;
        public KeyCode trabajar = KeyCode.F;
        public KeyCode soltarSuelo = KeyCode.Q;
        public KeyCode dejarCarrito = KeyCode.G;
        public KeyCode cambiarPieza = KeyCode.Tab;
        public KeyCode cambiarVista = KeyCode.V;
        public KeyCode habilidad = KeyCode.H;
        public KeyCode marcar = KeyCode.C;
        public KeyCode saltar = KeyCode.None;
        [Tooltip("El salto está quitado del juego; activarlo lo vuelve a permitir (sin tecla asignada)")]
        public bool puedeSaltar;

        [Header("Jugadores en el mismo ordenador")]
        [Tooltip("0 = jugador 1 (teclado y ratón), 1 = jugador 2 (flechas)")]
        public int numeroLocal;
        [Tooltip("¿Usa el ratón? (solo el jugador 1)")]
        public bool usaRaton = true;
        [Tooltip("Mando que usa (1, 2...; 0 = ninguno)")]
        public int mando = 1;

        [Header("Movimiento")]
        [Tooltip("Lo rápido que arranca (por segundo, de 0 a 1)")]
        public float aceleracion = 7f;
        [Tooltip("Lo rápido que frena")]
        public float frenada = 11f;
        [Tooltip("Lo rápido que gira la dirección al cambiarla (radianes por segundo)")]
        public float giroRapidez = 8f;
        Vector3 movSuave;
        float velGiroCuerpo;
        public float velocidad = 4.6f;   // a juego con la zancada de la animación de andar
        public float velocidadCorrer = 7.4f;
        public float sensibilidad = 2.2f;
        [Tooltip("Altura del salto en metros")]
        public float alturaSalto = 1.1f;
        [Tooltip("Distancia máxima para usar una estación")]
        public float alcance = 2.4f;

        [Header("Cámara")]
        [Tooltip("Pivote a la altura de los ojos (la cámara cuelga de aquí)")]
        public Transform ojos;
        public Camera camara;
        public bool primeraPersona = true;
        [Tooltip("Vista desde arriba (cámara fija inclinada que sigue al jugador; se anda según la pantalla)")]
        public bool vistaCenital = true;
        [Tooltip("Distancia de la cámara cenital (la rueda del ratón acerca y aleja)")]
        public float distanciaCenital = 20f;
        [Tooltip("Inclinación de la cámara cenital (90 = justo desde arriba)")]
        public float inclinacionCenital = 60f;
        Vector3 focoCamara;
        bool focoListo;
        static readonly Collider[] cercanos = new Collider[48];
        public Vector3 offsetTerceraPersona = new Vector3(0.5f, 0.35f, -2.6f);

        [Tooltip("Donde se lleva el objeto")]
        public Transform mano;
        [Tooltip("Animator del modelo (parámetros 'Velocidad' float y 'Trabajando' bool)")]
        public Animator animator;

        /// <summary>Parte de red (null jugando solo).</summary>
        [System.NonSerialized] public JugadorRed red;

        // ---- estado ----
        Objeto enMano;
        readonly List<Objeto> carga = new List<Objeto>();
        int seleccion;
        public bool ConCarrito { get; private set; }
        public int CapacidadCarrito => 3 + Progreso.Nivel(Progreso.Mejora.Carrito);
        public IReadOnlyList<Objeto> Carga => carga;
        public int Seleccion => seleccion;
        public Objeto EnMano => enMano;

        /// <summary>Lo que tiene en la mano (o la pieza elegida del carrito).</summary>
        public Objeto Lleva => ConCarrito ? (carga.Count > 0 ? carga[Mathf.Clamp(seleccion, 0, carga.Count - 1)] : null) : enMano;
        /// <summary>¿Le cabe algo más?</summary>
        public bool PuedeCoger => ConCarrito ? carga.Count < CapacidadCarrito : enMano == null;
        public bool Trabajando { get; set; }
        public Estacion Mirando { get; private set; }
        public float Pitch { get; private set; }
        public bool Resbalando { get; private set; }
        public float Aturdido { get; private set; }
        public float VelocidadActual => velActual;
        /// <summary>Fin del turno con alguna estrella: el personaje lo celebra.</summary>
        public bool Celebrando
        {
            get { var gp = GestorPartida.Instancia; return gp && gp.Fase == GestorPartida.Estado.Fin && !gp.SalaCaida && (gp.EstrellasFinales > 0 || !gp.NivelActual || gp.EsTutorial || gp.EsContrarreloj || gp.EsPropHunt && PropHunt.Instancia.Gana(this) || gp.EsReparto); }
        }
        /// <summary>La cámara se ha puesto delante para verte celebrar.</summary>
        public bool VistaDeCelebracion { get; private set; }
        float tAire;

        // ---- ruleta de bailes ----
        public KeyCode ruleta = KeyCode.B;
        /// <summary>Baile que está haciendo (0 = ninguno, 1..Bailes.Cantidad).</summary>
        public int Baile { get; private set; }
        /// <summary>¿Tiene abierta la ruleta (manteniendo B)?</summary>
        public bool RuletaAbierta { get; private set; }
        /// <summary>Casilla señalada en la ruleta (1..Bailes.Ruleta.Count) o 0 si ninguna.</summary>
        public int RuletaSeleccion { get; private set; }
        Vector2 ruletaRaton;

        /// <summary>Empieza un baile (1..Bailes.Cantidad) o lo para (0). Lo ven todos.</summary>
        public void Bailar(int n)
        {
            n = Mathf.Clamp(n, 0, Bailes.Cantidad);
            Baile = n;
            if (red && red.IsOwner && red.baile.Value != n) red.baile.Value = (byte)n;
        }

        void ActualizarRuleta(bool jugando)
        {
            bool tecla = jugando && Input.GetKey(ruleta);
            if (tecla && !RuletaAbierta) { RuletaAbierta = true; RuletaSeleccion = 0; ruletaRaton = Vector2.zero; }
            if (!RuletaAbierta) return;
            int casillas = Bailes.Ruleta.Count;
            if (tecla)
            {
                // el ratón señala una porción (arriba = 1, en el sentido del reloj)
                if (usaRaton) ruletaRaton += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
                if (ruletaRaton.magnitude > 3f) ruletaRaton = ruletaRaton.normalized * 3f;   // 8 porciones de 45°
                if (ruletaRaton.magnitude > 0.6f)
                {
                    float ang = Mathf.Repeat(Mathf.Atan2(ruletaRaton.x, ruletaRaton.y) * Mathf.Rad2Deg, 360f);
                    RuletaSeleccion = Mathf.RoundToInt(ang / (360f / casillas)) % casillas + 1;
                }
                for (int i = 1; i <= casillas; i++)
                    if (i <= 10 && Input.GetKeyDown(i == 10 ? KeyCode.Alpha0 : KeyCode.Alpha0 + i)) { Bailar(Bailes.Ruleta[i - 1]); RuletaAbierta = false; return; }   // teclas 1..9, y el 0 para el décimo
                return;
            }
            // al soltar la B se baila lo señalado
            RuletaAbierta = false;
            if (RuletaSeleccion > 0 && RuletaSeleccion <= casillas) Bailar(Bailes.Ruleta[RuletaSeleccion - 1]);
        }

        /// <summary>¿Lo controla este ordenador?</summary>
        public bool EsPropio => !red || red.IsOwner;
        /// <summary>Es el mío pero la partida es de otro: las acciones se le piden al anfitrión.</summary>
        bool PideAlAnfitrion => red && red.IsOwner && Red.EsCliente;

        CharacterController cc;
        Vector3 velVertical, velHorizontal;
        float velActual;
        bool saltoPendiente;
        Transform carro;
        /// <summary>
        /// Los personajes tienen los hombros 15 cm más arriba que cuando se hizo la escena (piernas más largas). La vista y las manos suben con ellos;
        /// lo que se decide por altura (alcances, escalera) sigue contando desde donde siempre, en <see cref="PuntoDeAlcance"/>.
        /// </summary>
        const float SubidaOjos = 0.14f;
        [SerializeField, HideInInspector] bool ojosSubidos;   // el 2.º jugador del mismo PC es una copia: ya viene subido
        /// <summary>Desde dónde se mide lo que tiene a mano.</summary>
        public Vector3 PuntoDeAlcance => ojos.position - Vector3.up * SubidaOjos;

        Vector3 posAnterior;
        Estacion trabajoPedido;
        bool trabajandoEspejo;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (!ojos)
            {
                ojos = new GameObject("Ojos").transform;
                ojos.SetParent(transform, false);
                ojos.localPosition = new Vector3(0, 1.42f, 0.14f);
            }
            if (!camara) camara = GetComponentInChildren<Camera>();
            if (!mano)
            {
                mano = new GameObject("Mano").transform;
                mano.SetParent(ojos, false);   // delante de los ojos: vale para primera y tercera persona
                mano.localPosition = new Vector3(0.12f, -0.36f, 0.52f);   // al alcance de las dos manos
            }
            if (!ojosSubidos)
            {
                ojosSubidos = true;
                ojos.localPosition += Vector3.up * SubidaOjos;
                offsetTerceraPersona.y -= SubidaOjos;   // la cámara de detrás se queda donde estaba
            }
            CrearCarroVisual();
            if (!GetComponent<ColorJugador>()) gameObject.AddComponent<ColorJugador>();   // color de la ropa, aro y nombre
            AplicarVista();
            if (!GetComponent<JugadorRed>() || numeroLocal > 0) Teclas.Aplicar(this);   // las teclas elegidas en Controles
            Todos.Add(this);
            if (!GetComponent<JugadorRed>() && numeroLocal == 0) Local = this;   // jugando solo (el 2.º jugador del mismo PC no)
            posAnterior = transform.position;
        }

        void OnDestroy()
        {
            Todos.Remove(this);
            if (Local == this) Local = null;
        }

        void OnDisable() { if (EsPropio) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }

        float Multiplicador
        {
            get
            {
                float m = 1f + 0.1f * Progreso.Nivel(Progreso.Mejora.Zapatillas);
                if (Time.time < impulsoHasta) m *= FuerzaImpulso[(int)impulso];
                m *= Personajes.Ritmo;   // Joan Ramon juega
                if (ConCarrito) m *= 0.75f;
                else if (enMano) m *= enMano.Def.velocidadAlLlevar;
                if (ConCarrito || enMano) m *= Modificadores.RitmoCargado;
                return m;
            }
        }
        // ---- impulsos de velocidad: café, bebida energética y la habilidad de Albert ----
        public enum Impulso : byte { Cafe, Bebida, Subidon, Turbo }
        static readonly float[] FuerzaImpulso = { 1.35f, 1.5f, 1.25f, 1.6f };
        Impulso impulso;
        float impulsoHasta;
        public bool ConImpulso => Time.time < impulsoHasta;
        public Impulso ImpulsoActual => impulso;
        public float ImpulsoRestante => Mathf.Max(0, impulsoHasta - Time.time);
        /// <summary>Va más rápido unos segundos (lo decide el anfitrión; al dueño se le avisa).</summary>
        public void DarImpulso(Impulso tipo, float segundos)
        {
            if (tipo == Impulso.Cafe || tipo == Impulso.Bebida) segundos *= Progreso.DuraCafe;
            ImpulsoLocal(tipo, segundos);
            if (red && !red.IsOwner) red.ImpulsoRpc((byte)tipo, segundos);
        }
        public void ImpulsoLocal(Impulso tipo, float segundos)
        {
            // uno más flojo no pisa a otro más fuerte que aún dura
            if (ConImpulso && FuerzaImpulso[(int)impulso] > FuerzaImpulso[(int)tipo]) return;
            impulsoHasta = Mathf.Max(Time.time + segundos, impulso == tipo ? impulsoHasta : 0);
            impulso = tipo;
        }

        // ---- habilidades de cada personaje ----
        ModelosJugador modelos;
        /// <summary>Personaje que lleva puesto (índice en Personajes.Nombres).</summary>
        public int Personaje
        {
            get { if (!modelos) modelos = GetComponent<ModelosJugador>(); return modelos ? Mathf.Max(0, modelos.Actual) : 0; }
        }
        /// <summary>Segundos entre hackeos de Raúl.</summary>
        public const float EsperaHackeo = 15f;
        /// <summary>Segundos que Albert va más rápido después de reparar.</summary>
        public const float SegundosSubidon = 6f;
        float hackeoListoEn;
        public bool PuedeHackear => Personaje == Personajes.Raul;
        public float HackeoRestante => Mathf.Max(0, hackeoListoEn - Time.time);

        /// <summary>El servidor averiado más urgente que se puede arreglar a distancia (los que arden, no: hay que apagarlos).</summary>
        static Servidor ObjetivoHackeo()
        {
            var ga = GestorAverias.Instancia;
            if (!ga) return null;
            Servidor mejor = null; float urgencia = float.MaxValue;
            foreach (var s in ga.Equipos)
            {
                if (!s || s.tipo != TipoDispositivo.Servidor || !s.Roto || s.EnLlamas || !s.Averia) continue;
                float u = s.Estado == Servidor.EstadoServidor.Caido ? -s.TiempoCaido : s.Restante;
                if (u < urgencia) { urgencia = u; mejor = s; }
            }
            return mejor;
        }

        /// <summary>Tecla de habilidad: Raúl repara un servidor a distancia. (Las pasivas funcionan solas.)</summary>
        public void UsarHabilidad()
        {
            var gp = GestorPartida.Instancia;
            if (!PuedeHackear) { gp?.AvisoLocal("Las pasivas funcionan solas y valen para todo el equipo"); return; }
            if (HackeoRestante > 0) { gp?.AvisoLocal($"[hackear] [reloj] {Mathf.CeilToInt(HackeoRestante)} s"); return; }
            if (!ObjetivoHackeo()) { gp?.AvisoLocal("[hackear] [cruz]"); return; }
            if (PideAlAnfitrion) { hackeoListoEn = Time.time + EsperaHackeo; red.Pedir(Red.Accion.Habilidad, 0); return; }
            using (Red.Como(this)) EjecutarHabilidad();
        }

        public void EjecutarHabilidad()
        {
            // medio segundo de margen: al que juega en red su reloj le puede ir un poco por delante
            if (!PuedeHackear || HackeoRestante > 0.5f) return;
            var gp = GestorPartida.Instancia;
            if (gp && !gp.Jugando) return;
            var s = ObjetivoHackeo();
            if (!s) return;
            hackeoListoEn = Time.time + EsperaHackeo;
            s.Hackear(this);
        }

        /// <summary>Se bebe la bebida energética que lleva (tecla de reparar).</summary>
        public void Beber()
        {
            if (!Lleva || Lleva.Def.segundosBebida <= 0) return;
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.Beber, 0); return; }
            using (Red.Como(this)) EjecutarBeber();
        }

        public void EjecutarBeber()
        {
            if (!Lleva || Lleva.Def.segundosBebida <= 0) return;
            float seg = Lleva.Def.segundosBebida;
            Destroy(Soltar().gameObject);
            DarImpulso(Impulso.Bebida, seg);
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Cafe, transform.position);
            GestorPartida.Instancia?.Aviso("[zapatilla] [rayo]");
        }

        // ---- estadísticas del turno (las cuenta quien lleva la partida) ----
        public int StatReparaciones { get; set; }
        public int StatTropiezos { get; set; }
        public int StatPiezas { get; set; }
        public int StatFuegos { get; set; }
        public int StatPases { get; set; }
        public float StatMetros { get; private set; }
        // lo que enseña el resumen: en red, lo que cuenta el anfitrión (los clientes no ejecutan las acciones)
        bool StatsDeRed => red && red.IsSpawned && Red.EsCliente;
        public int ReparacionesTotal => StatsDeRed ? red.statReparaciones.Value : StatReparaciones;
        public int TropiezosTotal => StatsDeRed ? red.statTropiezos.Value : StatTropiezos;
        public int FuegosTotal => StatsDeRed ? red.statFuegos.Value : StatFuegos;
        public int PasesTotal => StatsDeRed ? red.statPases.Value : StatPases;
        public int PiezasTotal => StatsDeRed ? red.statPiezas.Value : StatPiezas;
        public float MetrosTotal => red && red.IsSpawned && !EsPropio ? red.statMetros.Value : StatMetros;
        float tPaso;
        public static float PasosPorSegundo(float v)
        {
            if (v <= 4.6f) return 2.85f * Mathf.Sqrt(Mathf.Max(0,v)/4.6f);
            return Mathf.Min(5.2f,2.85f+(v-4.6f)*.45f);
        }

        // ---- entrada: teclado, ratón y mando ----
        KeyCode Boton(int n) => mando > 0 ? (KeyCode)((int)KeyCode.Joystick1Button0 + (mando - 1) * 20 + n) : KeyCode.None;
        bool MandoPulsado(int n) => mando > 0 && Input.GetKeyDown(Boton(n));
        bool MandoMantenido(int n) => mando > 0 && Input.GetKey(Boton(n));
        Vector2 Palanca()
        {
            if (mando <= 0) return Vector2.zero;
            try
            {
                var v = new Vector2(Input.GetAxisRaw($"Mando{mando} X"), -Input.GetAxisRaw($"Mando{mando} Y"));
                return v.magnitude > 0.25f ? v : Vector2.zero;
            }
            catch (System.ArgumentException) { return Vector2.zero; }   // sin ejes de mando en el Input Manager
        }
        // botones del mando (Xbox): A=0 coger · B=1 soltar · X=2 reparar · Y=3 saltar · LB=4 correr · RB=5 pieza · Back=6 carrito · Start=7 pausa
        bool PulsaAccion => Input.GetKeyDown(accion) || MandoPulsado(0);
        bool PulsaTrabajo => Input.GetKeyDown(trabajar) || (usaRaton && Input.GetMouseButtonDown(0)) || MandoPulsado(2);
        bool MantieneTrabajo => Input.GetKey(trabajar) || (usaRaton && Input.GetMouseButton(0)) || MandoMantenido(2);

        bool Pesado => ConCarrito || (enMano && enMano.Def.velocidadAlLlevar < 0.99f);

        void Update()
        {
            if (red && !red.IsSpawned) return;
            if (AlVolante()) return;   // repartiendo por la ciudad
            if (!EsPropio) { ActualizarRemoto(); return; }

            var gp = GestorPartida.Instancia;
            bool jugando = !gp || gp.ControlActivo;
            if (JugadoresLocales.Compartida && !vistaCenital) { vistaCenital = true; AplicarVista(); }   // los dos en la misma cámara: solo desde arriba
            if (camara && transT <= 0 && !RecursosRumanos.LlevaCamara && Mathf.Abs(camara.fieldOfView - FovVista) > 0.1f) camara.fieldOfView = FovVista;   // volando entre vistas lo mezcla LateUpdate
            if (usaRaton)
            {
                Cursor.lockState = jugando ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !jugando;
            }
            if (Aturdido > 0) Aturdido -= Time.deltaTime;
            MoverCaida();

            Vector3 dir = Vector3.zero;
            bool corriendo = false;
            bool propHunt = PropHunt.Activo;   // disfrazado o cazando: ni bailes, ni piezas, ni estaciones
            ActualizarRuleta(jugando && !propHunt);
            if (jugando && !RuletaAbierta)
            {
                float s = sensibilidad * Opciones.Sensibilidad;
                if (!vistaCenital)
                {
                    if (usaRaton) Girar(Input.GetAxis("Mouse X") * s, (Opciones.InvertirY ? 1 : -1) * Input.GetAxis("Mouse Y") * s);
                    // en primera persona, alejar con la rueda vuelve a subir al cielo
                    if (usaRaton && primeraPersona && !propHunt && Input.mouseScrollDelta.y < 0) { distanciaCenital = 10f; PonerVista(true, false); }
                }
                else
                {
                    if (Mathf.Abs(Pitch) > 0.01f) PonerPitch(0);
                    if (usaRaton)
                    {
                        // la rueda acerca la cámara; acercándola del todo se baja a primera persona
                        float rueda = Input.mouseScrollDelta.y;
                        if (rueda > 0 && distanciaCenital <= 10.01f && !JugadoresLocales.Compartida && !propHunt) PonerVista(false, true);
                        else distanciaCenital = Mathf.Clamp(distanciaCenital - rueda * 1.5f, 10f, 30f);
                    }
                }
                if (Aturdido <= 0)
                {
                    // en la vista desde arriba se anda según la pantalla (W = hacia arriba) y el personaje se gira solo
                    var mando2 = Palanca();
                    if (Input.GetKey(arriba)) mando2.y += 1;
                    if (Input.GetKey(abajo)) mando2.y -= 1;
                    if (Input.GetKey(derecha)) mando2.x += 1;
                    if (Input.GetKey(izquierda)) mando2.x -= 1;
                    dir = DireccionSegunVista(mando2);
                    if (Opciones.CorrerFijo) { if (Input.GetKeyDown(correr) || MandoPulsado(4)) correrPuesto = !correrPuesto; } else correrPuesto = Input.GetKey(correr) || MandoMantenido(4);
                    corriendo = correrPuesto && !Pesado;
                }
                if (propHunt)
                {
                    var ph = PropHunt.Instancia;
                    ph.Teclas(this, PulsaAccion, Input.GetKeyDown(soltarSuelo) || MandoPulsado(1), PulsaTrabajo, Input.GetKeyDown(habilidad) || MandoPulsado(3));
                    if (ph.Parado(this)) { dir = Vector3.zero; corriendo = false; }
                    if (Input.GetKeyDown(cambiarVista) && !primeraPersona) PonerVista(!vistaCenital, false);   // el cazador, siempre en primera persona
                }
                else
                {
                if (Input.GetKeyDown(cambiarVista)) SiguienteVista();
                if (Input.GetKeyDown(soltarSuelo) || MandoPulsado(1)) SoltarAlSuelo();
                if (Input.GetKeyDown(dejarCarrito) || MandoPulsado(6)) DejarCarrito();
                if (PulsaLanzar) Lanzar();
                if (Input.GetKeyDown(cambiarPieza) || MandoPulsado(5)) CambiarSeleccion();
                if (Input.GetKeyDown(habilidad) || MandoPulsado(3)) UsarHabilidad();
                if (Input.GetKeyDown(marcar) || (usaRaton && Input.GetMouseButtonDown(2)) || MandoPulsado(9)) MarcarAqui();
                }
            }
            // movimiento fluido: la dirección gira en curva hacia la pulsada y la velocidad sube y baja poco a poco
            // (con teclado deja de ir solo en 8 direcciones; con mando, la palanca vale en cualquier ángulo e intensidad)
            dir.y = 0; movSuave.y = 0;
            var objetivo = dir.sqrMagnitude > 1f ? dir.normalized : dir;
            float dt = Time.deltaTime;
            // al lado contrario (A y D seguidas) no hay curva que valga: se frena y se sale recto hacia el otro lado
            bool contrario = objetivo.sqrMagnitude > 0.0001f && movSuave.sqrMagnitude > 0.0004f && Vector3.Dot(movSuave.normalized, objetivo.normalized) < -0.5f;
            if (objetivo.sqrMagnitude < 0.0001f)
                movSuave = Vector3.MoveTowards(movSuave, Vector3.zero, frenada * dt);
            else if (movSuave.sqrMagnitude < 0.0004f)
                movSuave = Vector3.MoveTowards(movSuave, objetivo, aceleracion * dt);
            else if (contrario)
                movSuave = Vector3.MoveTowards(movSuave, objetivo, (frenada + aceleracion) * dt);
            else
            {
                // girar la dirección actual hacia la nueva (arco) y ajustar la rapidez
                var d = Vector3.RotateTowards(movSuave.normalized, objetivo.normalized, giroRapidez * dt, 0f);
                float m = Mathf.MoveTowards(movSuave.magnitude, objetivo.magnitude, (objetivo.magnitude > movSuave.magnitude ? aceleracion : frenada) * dt);
                movSuave = d * m;
            }
            // el cuerpo gira siempre de pie y con algo de inercia: dando toques a los lados no va a tirones
            if (vistaCenital && movSuave.sqrMagnitude > 0.01f && dt > 0)
            {
                var mira = contrario ? objetivo : movSuave;
                float rumbo = Mathf.SmoothDampAngle(transform.eulerAngles.y, Mathf.Atan2(mira.x, mira.z) * Mathf.Rad2Deg, ref velGiroCuerpo, 0.06f, 1440f, dt);
                transform.rotation = Quaternion.Euler(0, rumbo, 0);
            }
            else velGiroCuerpo = 0;
            Mover(movSuave * (corriendo ? velocidadCorrer / velocidad : 1f), dt);
            // moverse, saltar, tropezar o ponerse a hacer algo corta el baile
            if (Baile > 0 && (dir.sqrMagnitude > 0.01f || Aturdido > 0 || !jugando || tAire > 0.15f
                || (jugando && (PulsaAccion || MantieneTrabajo))))
                Bailar(0);

            if (!propHunt) BuscarEstacion();
            else if (Mirando) { Mirando.Resaltar(false); Mirando = null; }
            if (Mirando) Mirando.AnimarMarco();
            if (PideAlAnfitrion)
            {
                // lo que se pidió reparar desde el último fotograma (teclado o prueba) se le dice al anfitrión
                int r = Red.Ref(trabajoPedido);
                if (red.trabajandoEn.Value != r) red.trabajandoEn.Value = r;
                Trabajando = trabajoPedido;
                trabajoPedido = null;
            }
            else Trabajando = false;
            if (jugando && Aturdido <= 0 && !propHunt)
            {
                if (PulsaAccion) PulsarAccion();
                if (PulsaTrabajo && Lleva && Lleva.Def.segundosBebida > 0) Beber();
                if (MantieneTrabajo) MantenerTrabajo(Time.deltaTime);
            }
            Animar();
            Pasos();
        }

        // ---- cambiar de vista andando: "adelante" significa otra cosa en cada vista. Mientras no se suelte o cambie la
        // dirección pulsada se sigue yendo hacia donde se iba (si no, el personaje pegaba un volantazo al pulsar V).
        bool rumboGuardado;
        float rumboGiro;          // grados que hay que sumar a los ejes de la vista nueva
        Vector2 rumboTeclas, ultimasTeclas;

        float EjeVista => vistaCenital ? 0 : transform.eulerAngles.y;

        Vector3 DireccionSegunVista(Vector2 teclas)
        {
            ultimasTeclas = teclas;
            if (rumboGuardado && (teclas.sqrMagnitude < 0.04f || Vector2.Angle(teclas, rumboTeclas) > 30f)) rumboGuardado = false;
            float eje = EjeVista + (rumboGuardado ? rumboGiro : 0);
            return Quaternion.Euler(0, eje, 0) * new Vector3(teclas.x, 0, teclas.y);
        }

        /// <summary>Cambia de vista conservando el rumbo y volando la cámara desde donde está.</summary>
        void PonerVista(bool cenital, bool primera)
        {
            float antes = EjeVista + (rumboGuardado ? rumboGiro : 0);
            vistaCenital = cenital; primeraPersona = primera && !cenital;
            if (cenital) { focoListo = false; PonerPitch(0); }
            rumboGuardado = ultimasTeclas.sqrMagnitude >= 0.04f;
            rumboTeclas = ultimasTeclas;
            rumboGiro = Mathf.DeltaAngle(EjeVista, antes);
            AplicarVista(true);
        }

        /// <summary>Pasos: un "tap" suave al andar (más seguido al correr) y metros recorridos.</summary>
        void Pasos()
        {
            if (velActual < 0.5f || tAire > 0.15f) { tPaso = 0; return; }
            StatMetros += velActual * Time.deltaTime;
            tPaso -= Time.deltaTime * PasosPorSegundo(velActual);
            if (tPaso > 0) return;
            tPaso += 1f;
            GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Paso, transform.position);
            PolvoAlCorrer();
        }

        ParticleSystem polvo;
        float tPolvo;
        /// <summary>Al correr, cada paso levanta una nubecita de polvo (también se ve en los demás jugadores).</summary>
        void PolvoAlCorrer()
        {
            if (velActual < 5.2f) return;
            if (!polvo) polvo = Ambiente.PolvoPasos(transform);
            polvo.Emit(QualitySettings.GetQualityLevel() == 0 ? 1 : 3);
        }

        /// <summary>Los jugadores de los demás no pasan por Pasos(): mismo ritmo de pasos, solo para el polvo.</summary>
        void PolvoRemoto()
        {
            if (velActual < 5.2f) { tPolvo = 0; return; }
            tPolvo -= Time.deltaTime * PasosPorSegundo(velActual);
            if (tPolvo > 0) return;
            tPolvo += 1f;
            PolvoAlCorrer();
        }

        /// <summary>Personaje de otro jugador: se mueve solo (le llega por la red). En el anfitrión, además repara lo que pida.</summary>
        void ActualizarRemoto()
        {
            float dt = Time.deltaTime;
            var d = transform.position - posAnterior; d.y = 0;
            posAnterior = transform.position;
            if (dt > 0) velActual = Mathf.Lerp(velActual, d.magnitude / dt, 0.5f);
            if (Aturdido > 0) Aturdido -= dt;
            MoverCaida();
            if (Red.EsServidor)
            {
                Trabajando = false;
                var e = Red.Resolver(red.trabajandoEn.Value);
                if (e && Alcanza(e, 2.5f))
                {
                    ForzarMirando(e);
                    using (Red.Como(this)) e.Trabajar(this, dt);
                }
            }
            else Trabajando = trabajandoEspejo;
            if (red) Baile = red.baile.Value;
            Animar();
            PolvoRemoto();
        }

        void Animar()
        {
            if (!animator) return;
            animator.SetFloat("Velocidad", velActual, velActual < 0.35f ? 0.045f : 0.095f, Time.deltaTime);
            bool rocia = Trabajando && EnMano && EnMano.EsExtintor && TieneParametro("Rociando");
            animator.SetBool("Trabajando", Trabajando && !rocia);
            if (TieneParametro("Rociando")) animator.SetBool("Rociando", rocia);
            if (TieneParametro("Patinando")) animator.SetBool("Patinando", velActual > 0.6f && !Trabajando && !Celebrando && Baile == 0 && Aturdido <= 0 && (EsPropio ? Resbalando : SobreCharco() && !Personajes.NadieResbala));
            // en el aire: el mío lo sabe por el CharacterController; los de los demás, mirando si hay suelo debajo
            bool aire;
            if (EsPropio) { tAire = cc && !cc.isGrounded ? tAire + Time.deltaTime : 0; aire = tAire > 0.15f; }
            else aire = !Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.35f, ~0, QueryTriggerInteraction.Ignore);
            animator.SetBool("EnElAire", aire);
            animator.SetBool("Celebrando", Celebrando);
            animator.SetInteger("Baile", Baile);
            // andar con algo en las manos (solo si el modelo trae esa animación, p. ej. Raúl)
            if (TieneParametro("Llevando")) animator.SetBool("Llevando", Lleva != null || ConCarrito);
        }

        Animator animParametros;
        readonly System.Collections.Generic.HashSet<string> parametros = new System.Collections.Generic.HashSet<string>();
        bool TieneParametro(string nombre)
        {
            if (animParametros != animator)
            {
                animParametros = animator; parametros.Clear();
                if (animator && animator.runtimeAnimatorController) foreach (var p in animator.parameters) parametros.Add(p.name);
            }
            return parametros.Contains(nombre);
        }

        void AnimarTropiezo() { if (animator && animator.isActiveAndEnabled) animator.SetTrigger("Tropezar"); }

        /// <summary>En los demás ordenadores: el anfitrión dice que este jugador está aturdido (ha tropezado).</summary>
        public void EspejoAturdido(bool aturdido)
        {
            if (aturdido && Aturdido <= 0 && !Tumbado && Time.time > aSalvoHasta - SegundosASalvo + 0.4f) { Aturdido = 0.8f; AnimarTropiezo(); }
        }

        [Tooltip("Segundos que tarda la cámara en volar de una vista a otra")]
        public float duracionTransicion = 0.45f;
        float zoomSuave;
        Vector3 transDesdePos;      // respecto al jugador: si va andando, el punto de salida va con él
        Quaternion transDesdeRot; float transDesdeFov, transT;
        float FovVista => vistaCenital ? 40f : Opciones.CampoVision;

        void EmpezarTransicion()
        {
            if (!camara || duracionTransicion <= 0) return;
            transDesdePos = camara.transform.position - transform.position;
            transDesdeRot = camara.transform.rotation;
            transDesdeFov = camara.fieldOfView;
            transT = duracionTransicion;
        }

        void LateUpdate()
        {
            if (VolanteTarde()) return;
            if (!camara || !EsPropio) return;
            if (RecursosRumanos.LlevaCamara) { transT = 0; return; }   // la cinemática de despido
            if (JugadoresLocales.Compartida && numeroLocal > 0) return;   // la cámara de los dos la lleva el jugador 1
            AjustarPlanoCercano();
            ColocarCamara();   // siempre deja la cámara en su sitio definitivo, sin arrastrar nada del fotograma anterior
            if (transT <= 0) return;
            // del sitio viejo al nuevo con una curva suave (sin saltos al cambiar de vista)
            transT = Mathf.Max(0, transT - Time.deltaTime);
            float k = Mathf.SmoothStep(0, 1, 1 - transT / duracionTransicion);
            if (transT > 0)
                camara.transform.SetPositionAndRotation(
                    Vector3.Lerp(transform.position + transDesdePos, camara.transform.position, k),
                    Quaternion.Slerp(transDesdeRot, camara.transform.rotation, k));
            camara.fieldOfView = Mathf.Lerp(transDesdeFov, FovVista, k);
        }

        void ColocarCamara()
        {
            // fin del turno o bailando: la cámara se pone delante para verte
            bool cel = Celebrando || (Baile > 0 && !JugadoresLocales.Compartida);
            if (cel != VistaDeCelebracion)
            {
                VistaDeCelebracion = cel;
                if (!cel) AplicarVista(true);
                else EmpezarTransicion();
            }
            if (cel)
            {
                // Elevar la cámara si una mesa se interpone durante el baile.
                Vector3 centro = transform.position + Vector3.up * 1.05f;
                Vector3 offset = transform.forward * 2.65f + Vector3.up * 0.52f;
                for (int i=0; i<5; i++)
                {
                    if (!Physics.SphereCast(centro,0.17f,offset.normalized,out var obstaculo,offset.magnitude,~0,QueryTriggerInteraction.Ignore)
                        || obstaculo.transform.IsChildOf(transform)) break;
                    offset = transform.forward * (2.5f-i*.39f) + Vector3.up * (1.1f+i*.41f);
                }
                camara.transform.position = centro + offset;
                camara.transform.rotation = Quaternion.LookRotation(transform.position + Vector3.up * 1.0f - camara.transform.position);
                return;
            }
            if (vistaCenital)
            {
                // como en los juegos de cocina cooperativos: cámara alta e inclinada que sigue al jugador con suavidad
                var objetivo = transform.position + Vector3.up * 0.9f;
                float distancia = distanciaCenital;
                var otro = JugadoresLocales.Compartida ? JugadoresLocales.Segundo : null;
                if (otro)
                {
                    // cámara para los dos: en medio de ambos y lo bastante lejos para que quepan (con 3 m de aire alrededor)
                    var sep = otro.transform.position - transform.position;
                    objetivo += sep * 0.5f;
                    float tan = Mathf.Tan(camara.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    float ancho = (Mathf.Abs(sep.x) * 0.5f + 3f) / (tan * camara.aspect);
                    float fondo = (Mathf.Abs(sep.z) * 0.5f * Mathf.Sin(inclinacionCenital * Mathf.Deg2Rad) + 3f) / tan
                                  + Mathf.Abs(sep.z) * 0.5f * Mathf.Cos(inclinacionCenital * Mathf.Deg2Rad);
                    distancia = Mathf.Min(Mathf.Max(distancia, ancho, fondo), 42f);
                }
                focoCamara = focoListo ? Vector3.Lerp(focoCamara, objetivo, 1f - Mathf.Exp(-6f * Time.deltaTime)) : objetivo;
                focoListo = true;
                zoomSuave = zoomSuave <= 0 || transT > 0 ? distancia :
                    Mathf.Lerp(zoomSuave, distancia, 1f - Mathf.Exp(-13f * Time.deltaTime));
                var rot = Quaternion.Euler(inclinacionCenital, 0, 0);
                camara.transform.SetPositionAndRotation(focoCamara - rot * Vector3.forward * zoomSuave, rot);
                OcultarLoQueTapa(transform.position);
                if (otro) OcultarLoQueTapa(otro.transform.position);
                return;
            }
            // el giro se repone siempre: durante el vuelo entre vistas se escribe encima, y si no se quedaba torcida para siempre
            camara.transform.localRotation = Quaternion.identity;
            if (primeraPersona) { camara.transform.localPosition = Vector3.zero; CamaraCaida(); return; }
            if (PropHunt.Disfrazado(this))
            {
                // de mueble: la cámara va por encima y mira abajo, que una caja en el suelo se tiene que ver
                var pie = transform.position + Vector3.up * 0.75f;
                var giro = ojos.rotation * Quaternion.Euler(22f, 0, 0);
                float lejos = 3.4f;
                if (Physics.SphereCast(pie, 0.2f, giro * Vector3.back, out var tope, lejos, ~0, QueryTriggerInteraction.Ignore) && !tope.collider.transform.IsChildOf(transform))
                    lejos = Mathf.Max(0.6f, tope.distance - 0.1f);
                camara.transform.SetPositionAndRotation(pie - giro * Vector3.forward * lejos, giro);
                return;
            }
            // en tercera persona, la cámara se acerca si hay algo detrás (no atraviesa racks ni paredes)
            var deseada = ojos.TransformPoint(offsetTerceraPersona);
            var dir = deseada - ojos.position;
            if (Physics.SphereCast(ojos.position, 0.2f, dir.normalized, out var hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform))
                camara.transform.position = ojos.position + dir.normalized * Mathf.Max(0.3f, hit.distance - 0.1f);
            else
                camara.transform.localPosition = offsetTerceraPersona;
        }

        static readonly RaycastHit[] tapan = new RaycastHit[16];
        /// <summary>Lo alto que queda entre la cámara y el personaje (racks, armarios) se vuelve invisible un momento (su sombra sigue).</summary>
        static readonly float[] alturasTapa = { 0.3f, 1.0f, 1.6f };
        void OcultarLoQueTapa(Vector3 pies)
        {
            var origen = camara.transform.position;
            foreach (var alto in alturasTapa)
            {
                var destino = pies + Vector3.up * alto;
                var d = destino - origen;
                int n = Physics.SphereCastNonAlloc(origen, 0.35f, d.normalized, tapan, d.magnitude - 0.4f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var o = tapan[i].collider ? tapan[i].collider.GetComponentInParent<Ocultable>() : null;
                    if (o) o.Ocultar();
                }
            }
        }

        /// <summary>¿Hay que esconder la cabeza del personaje? (primera persona, salvo con otro jugador en la misma pantalla, que la vería faltar)</summary>
        /// Cuenta dónde está la cámara de verdad: al volar entre vistas, la cabeza no desaparece hasta llegar ni tapa la imagen al salir.
        public bool CabezaOculta => EsPropio && camara && ojos && !JugadoresLocales.Segundo && (Tumbado && primeraPersona || (camara.transform.position - ojos.position).sqrMagnitude < 0.35f * 0.35f);

        /// <summary>
        /// Primera persona: pegado a una pared, lo que la cámara no dibuja por estar demasiado cerca (30 cm) era la propia
        /// pared, y se veía la sala de al lado. Con algo cerca, ese margen baja a 5 cm; la cabeza ya está escondida.
        /// </summary>
        void AjustarPlanoCercano()
        {
            if (!primeraPersona || vistaCenital || VistaDeCelebracion) return;
            bool cerca = false;
            int n = Physics.OverlapSphereNonAlloc(ojos.position, 0.85f, cercanos, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n && !cerca; i++) cerca = !cercanos[i].transform.IsChildOf(transform);
            camara.nearClipPlane = cerca ? 0.05f : CabezaOculta ? 0.12f : 0.3f;
        }

        // ------------------------------------------------------------------ red
        /// <summary>Lo llama JugadorRed al aparecer: cámara y oído solo en el mío; los demás se ven enteros.</summary>
        public void PrepararRed(bool propio)
        {
            if (camara)
            {
                camara.enabled = propio;
                camara.tag = propio ? "MainCamera" : "Untagged";
                var oido = camara.GetComponent<AudioListener>();
                if (oido) oido.enabled = propio;
            }
            if (!propio) { primeraPersona = false; AplicarVista(); }
            posAnterior = transform.position;
        }

        public void PonerPitch(float p)
        {
            Pitch = p;
            ojos.localRotation = Quaternion.Euler(Pitch, 0, 0);
        }

        public void ForzarMirando(Estacion e) { Mirando = e; }

        /// <summary>¿Está lo bastante cerca para usarla? (el anfitrión lo comprueba antes de hacer caso)</summary>
        public bool Alcanza(Estacion e, float margen = 1.2f)
        {
            var c = e.GetComponent<Collider>();
            var p = c && c.enabled ? c.ClosestPoint(PuntoDeAlcance) : e.transform.position;
            return Vector3.Distance(p, PuntoDeAlcance) <= alcance + margen;
        }

        public void Aturdir(float segundos) { if (segundos > 0 && Aturdido <= 0) AnimarTropiezo(); Aturdido = Mathf.Max(Aturdido, segundos); }

        public void Teletransportar(Vector3 p)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
            velVertical = Vector3.zero; velHorizontal = Vector3.zero; movSuave = Vector3.zero;
            posAnterior = p;
        }

        /// <summary>Tira lo que lleve (al empezar un turno nuevo).</summary>
        public void Vaciar()
        {
            if (enMano) Destroy(enMano.gameObject);
            enMano = null;
            foreach (var o in carga) if (o) Destroy(o.gameObject);
            carga.Clear();
            ConCarrito = false;
            if (carro) carro.gameObject.SetActive(false);
        }

        /// <summary>En los demás ordenadores: copia lo que lleva según la foto del anfitrión.</summary>
        public void EspejoEstado(bool conCarro, int sel, bool trabajando, Objeto mano, List<Objeto> lista)
        {
            if (ConCarrito != conCarro) { ConCarrito = conCarro; carro.gameObject.SetActive(conCarro); }
            seleccion = sel;
            trabajandoEspejo = trabajando;
            enMano = mano;
            carga.Clear();
            carga.AddRange(lista);
        }

        // ------------------------------------------------------------------ movimiento
        /// <summary>Salta si está en el suelo y no lleva nada pesado.</summary>
        public void Saltar()
        {
            if (!puedeSaltar) return;   // el salto está quitado del juego
            if (Pesado) { GestorPartida.Instancia?.Aviso("Con esto encima no puedes saltar"); return; }
            if (cc.isGrounded || Mathf.Abs(velVertical.y + 0.5f) < 0.01f) saltoPendiente = true;
        }

        public void Girar(float yaw, float pitch)
        {
            transform.Rotate(0, yaw, 0);
            Pitch = Mathf.Clamp(Pitch + pitch, -80f, 80f);
            ojos.localRotation = Quaternion.Euler(Pitch, 0, 0);
        }

        /// <summary>Orienta la vista hacia un punto del mundo.</summary>
        public void MirarA(Vector3 punto)
        {
            var d = punto - ojos.position;
            var plano = new Vector3(d.x, 0, d.z);
            if (plano.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(plano);
            Pitch = Mathf.Clamp(-Mathf.Atan2(d.y, plano.magnitude) * Mathf.Rad2Deg, -80f, 80f);
            ojos.localRotation = Quaternion.Euler(Pitch, 0, 0);
        }

        bool SobreCharco() => Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var suelo, 0.6f, ~0, QueryTriggerInteraction.Collide)
                              && suelo.collider.GetComponentInParent<Charco>();

        /// <summary>Mueve en coordenadas del mundo. 'dir' incluye el extra de correr (1 = andar).</summary>
        public void Mover(Vector3 dir, float dt)
        {
            // ¿pisando un charco? Se resbala: cuesta frenar y girar
            Resbalando = SobreCharco() && !PowerUps.Activo(PowerUps.Tipo.Overclock) && !Personajes.NadieResbala;
            var deseada = dir * velocidad * Multiplicador;
            velHorizontal = Resbalando ? Vector3.Lerp(velHorizontal, deseada, dt * (0.9f + 4.5f * Progreso.Agarre)) : deseada;

            if (saltoPendiente) { velVertical = Vector3.up * Mathf.Sqrt(2f * -Physics.gravity.y * alturaSalto); saltoPendiente = false; }
            else if (cc.isGrounded && velVertical.y <= 0) velVertical = Vector3.down * 0.5f;
            else velVertical += Physics.gravity * dt;

            var antes = transform.position;
            cc.Move((velHorizontal + velVertical) * dt);
            var d = transform.position - antes; d.y = 0;
            velActual = dt > 0 ? d.magnitude / dt : 0;
            posAnterior = transform.position;
        }

        float pisaFirme;
        /// <summary>Tropieza (cable por el suelo): se le cae lo que lleva y se queda un momento quieto.
        /// Lo decide quien lleva la partida.</summary>
        public void Tropezar()
        {
            if (Aturdido > 0 || Time.time < pisaFirme || PowerUps.Activo(PowerUps.Tipo.Overclock)) return;
            if (Random.value < Progreso.Agarre) { pisaFirme = Time.time + 1.2f; return; }   // suelas de goma: pasa por encima sin engancharse
            Aturdido = 0.8f;
            StatTropiezos++;
            AnimarTropiezo();
            using (Red.Como(this))
            {
                if (Lleva) EjecutarSoltarAlSuelo();
                GestorPartida.Instancia?.Aviso("¡Tropiezas con un cable!");
            }
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Error, transform.position);
            if (red && !red.IsOwner) red.AturdirRpc(0.8f);
        }

        // ------------------------------------------------------------------ vista
        public void CambiarVista(bool primera) { primeraPersona = primera; vistaCenital = false; AplicarVista(); }
        /// <summary>Vuelve a la vista desde arriba.</summary>
        public void PonerCenital() => PonerVista(true, false);
        /// <summary>V: desde arriba → primera persona → tercera persona → desde arriba.</summary>
        public void SiguienteVista()
        {
            if (JugadoresLocales.Compartida) { GestorPartida.Instancia?.AvisoLocal("Con la cámara compartida solo hay vista desde arriba"); return; }
            if (vistaCenital) PonerVista(false, true);
            else if (primeraPersona) PonerVista(false, false);
            else PonerVista(true, false);
        }
        /// <summary>Vuelve a aplicar la vista (p. ej. tras cambiar de personaje).</summary>
        public void RefrescarVista() => AplicarVista();

        /// <param name="suave">Con transición: la cámara vuela desde donde estaba (V y la rueda del ratón).</param>
        void AplicarVista(bool suave = false)
        {
            if (suave) EmpezarTransicion(); else transT = 0;
            if (animator)
                foreach (var r in animator.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;   // también en primera persona: te ves el cuerpo (CuerpoJugador esconde la cabeza)
            if (!camara) return;
            if (vistaCenital) primeraPersona = false;
            camara.transform.localPosition = primeraPersona ? Vector3.zero : offsetTerceraPersona;
            camara.transform.localRotation = Quaternion.identity;
            camara.nearClipPlane = 0.12f;   // en primera persona lo ajusta AjustarPlanoCercano
        }

        // ------------------------------------------------------------------ interacción
        /// <summary>Busca la estación a la que apunta el punto de mira.</summary>
        public void BuscarEstacion()
        {
            Estacion e = null;
            if (vistaCenital) e = EstacionDelante();
            else
            {
                var rayo = new Ray(ojos.position, ojos.forward);
                if (Physics.SphereCast(rayo, 0.12f, out var hit, alcance, ~0, QueryTriggerInteraction.Collide) && !hit.collider.transform.IsChildOf(transform))
                    e = hit.collider.GetComponentInParent<Estacion>();
            }
            if (Mirando != e)
            {
                if (Mirando) Mirando.Resaltar(false);
                if (e) e.Resaltar(true);
                Mirando = e;
            }
        }

        /// <summary>Vista desde arriba: la estación más a mano delante del personaje (sin punto de mira).</summary>
        Estacion EstacionDelante()
        {
            var adelante = transform.forward; adelante.y = 0; adelante.Normalize();
            var manos = PuntoDeAlcance + adelante * 0.6f;
            int n = Physics.OverlapSphereNonAlloc(transform.position + adelante * 0.8f + Vector3.up * 1.0f, 1.7f, cercanos, ~0, QueryTriggerInteraction.Collide);
            Estacion mejor = null; float mejorPunt = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = cercanos[i];
                if (!c || c.transform.IsChildOf(transform)) continue;
                var e = c.GetComponentInParent<Estacion>();
                if (!e || !e.isActiveAndEnabled || e.transform.IsChildOf(transform)) continue;
                var p = c.bounds.ClosestPoint(manos);
                var d = p - manos;
                var plano = new Vector3(d.x, 0, d.z);
                // lo que queda detrás no cuenta
                var haciaE = p - transform.position; haciaE.y = 0;
                if (haciaE.sqrMagnitude > 0.04f && Vector3.Dot(haciaE.normalized, adelante) < 0.1f) continue;
                // una pieza en el suelo está siempre baja: con las manos libres no se penaliza por eso (si no, ganaba el mueble de al lado).
                // Llevando algo sí, para que no estorbe al ir a usarlo en el equipo que hay detrás
                bool pieza = !Lleva && !Trabajando && e is EnSuelo;
                float punt = plano.magnitude + (pieza ? 0f : Mathf.Abs(d.y) * 0.3f);
                // No ampliar el alcance. Desempatar por dirección y estabilizar el foco entre vecinos.
                if (punt >= 1.6f) continue;
                float lateral = Mathf.Abs(Vector3.Dot(haciaE, transform.right));
                punt += lateral * 0.24f;
                if (e == Mirando) punt -= Trabajando ? 0.32f : 0.09f;
                if (punt < mejorPunt && Alcanza(e)) { mejorPunt = punt; mejor = e; }
            }
            return mejor;
        }

        public void PulsarAccion()
        {
            if (Mirando is PuestoVendedor pv) { pv.Abrir(this); return; }   // el catálogo se abre en este ordenador
            if (Mirando is PuestoContratar pc) { pc.Abrir(this); return; }   // la oficina de personal, igual
            if (!Mirando && Lleva && Companero()) { SoltarAlSuelo(); return; }   // con un compañero delante: se lo da en la mano
            if (PideAlAnfitrion) { if (Mirando) red.Pedir(Red.Accion.Pulsar, Red.Ref(Mirando)); return; }
            using (Red.Como(this)) EjecutarPulsar();
        }

        public void MantenerTrabajo(float dt)
        {
            if (PideAlAnfitrion) { trabajoPedido = Mirando; return; }
            using (Red.Como(this)) { if (Mirando) Mirando.Trabajar(this, dt); }
        }

        /// <summary>Deja lo que lleva en el suelo, delante.</summary>
        public void SoltarAlSuelo()
        {
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.SoltarSuelo, 0); return; }
            using (Red.Como(this)) EjecutarSoltarAlSuelo();
        }

        /// <summary>Aparca el carrito delante, con lo que lleve.</summary>
        public void DejarCarrito()
        {
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.DejarCarrito, 0); return; }
            using (Red.Como(this)) EjecutarDejarCarrito();
        }

        /// <summary>Un clic en el catálogo del vendedor (añadir, quitar o hacer el pedido): lo hace el anfitrión.</summary>
        public void PedirAlVendedor(int codigo)
        {
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.Vendedor, codigo); return; }
            using (Red.Como(this)) PuestoVendedor.Instancia?.Encargar(this, codigo);
        }

        /// <summary>Contratar al ayudante i de la oficina de personal (lo hace el anfitrión).</summary>
        public void PedirContratar(int i)
        {
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.Contratar, i); return; }
            using (Red.Como(this)) PuestoContratar.Instancia?.Contratar(this, i);
        }

        float ultimaMarca = -9f;
        /// <summary>Señala a los compañeros lo que tiene delante (o el sitio donde está).</summary>
        public void MarcarAqui()
        {
            if (Time.time - ultimaMarca < Marcas.Espera) return;
            ultimaMarca = Time.time;
            var e = Marcas.Objetivo(this);
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.Marcar, Red.Ref(e)); return; }
            EjecutarMarcar(e);
        }

        /// <summary>Quién es en esta partida: el mismo número y nombre en todos los ordenadores.</summary>
        public int IdPartida => red && red.IsSpawned ? (int)red.OwnerClientId : numeroLocal;
        public string NombrePartida => red && red.IsSpawned ? red.NombreMostrado : numeroLocal == 1 ? "Jugador 2" : "Jugador 1";

        float ultimaMarcaHecha = -9f;
        public void EjecutarMarcar(Estacion e)
        {
            if (Time.time - ultimaMarcaHecha < Marcas.Espera * 0.5f) return;   // quien juega en red no puede llenar la pantalla de marcas
            ultimaMarcaHecha = Time.time;
            var pos = e ? e.transform.position : transform.position;
            int dueno = IdPartida;
            string quien = NombrePartida;
            var cj = GetComponent<ColorJugador>();
            string texto = Marcas.Texto(e);
            Marcas.Poner(dueno, quien, ColorJugador.De(this), pos, texto);
            Red.DifundirMarca(dueno, quien, cj ? cj.Indice : 0, pos, texto);
        }

        public void CambiarSeleccion()
        {
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.CambiarSeleccion, 0); return; }
            EjecutarCambiarSeleccion();
        }

        // ---- lo que hace de verdad quien lleva la partida ----
        public void EjecutarPulsar() { if (Mirando) Mirando.Pulsar(this); }

        public void EjecutarSoltarAlSuelo()
        {
            var amigo = Companero();
            var o = Soltar();
            if (!o) return;
            if (!amigo) { EnSuelo.Crear(o, PuntoSuelo(), transform.rotation); return; }
            StatPases++;
            int piezas = amigo.StatPiezas;
            amigo.Coger(o);
            amigo.StatPiezas = piezas;   // recibirla no es haberla ido a buscar
            GestorPartida.Instancia?.Aviso($"[p:{o.Def.nombre}] [flecha] {amigo.NombrePartida}");
        }

        /// <summary>El compañero que tiene delante, a un paso y con sitio en las manos: lo que suelte se lo queda él.</summary>
        public Jugador Companero()
        {
            Jugador mejor = null; float cerca = 1.9f;
            for (int i = 0; i < Todos.Count; i++)
            {
                var x = Todos[i];
                if (!x || x == this || !x.isActiveAndEnabled || !x.PuedeCoger) continue;
                var d = x.transform.position - transform.position; d.y = 0; float m = d.magnitude;
                if (m < cerca && (m < 0.3f || Vector3.Dot(d / m, transform.forward) > 0.6f)) { cerca = m; mejor = x; }
            }
            return mejor;
        }

        public void EjecutarCambiarSeleccion()
        {
            if (carga.Count < 2) return;
            seleccion = (seleccion + 1) % carga.Count;
            RecolocarCarga();
        }

        public void EjecutarDejarCarrito()
        {
            if (!ConCarrito) return;
            ConCarrito = false;
            carro.gameObject.SetActive(false);
            var p = PuntoSuelo() + transform.forward * 0.3f;
            Carrito.Crear(p, transform.rotation, new List<Objeto>(carga));
            carga.Clear();
        }

        public void Coger(Objeto o)
        {
            if (o == null) return;
            StatPiezas++;
            if (!PuedeCoger) { EnSuelo.Crear(o, PuntoSuelo(), transform.rotation); return; }
            if (ConCarrito)
            {
                carga.Add(o);
                seleccion = carga.Count - 1;
                RecolocarCarga();
            }
            else
            {
                enMano = o;
                o.Colocar(mano);
                var et = o.transform.Find("Etiqueta"); if (et) et.gameObject.SetActive(false);   // el nombre sale en el HUD
            }
            if (EsPropio)
                foreach (var r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position);
        }

        public Objeto Soltar()
        {
            Objeto o;
            if (ConCarrito)
            {
                if (carga.Count == 0) return null;
                seleccion = Mathf.Clamp(seleccion, 0, carga.Count - 1);
                o = carga[seleccion];
                carga.RemoveAt(seleccion);
                seleccion = Mathf.Clamp(seleccion, 0, Mathf.Max(0, carga.Count - 1));
                RecolocarCarga();
            }
            else { o = enMano; enMano = null; }
            if (o)
            {
                o.transform.localScale = Vector3.one;
                foreach (var r in o.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var et = o.transform.Find("Etiqueta"); if (et) et.gameObject.SetActive(true);
            }
            return o;
        }

        /// <summary>Cambia lo que lleva en la mano por otro objeto (p. ej. el destornillador se queda sin batería).</summary>
        public void Cambiar(ObjetoDef nuevo)
        {
            var viejo = Soltar();
            if (viejo) Destroy(viejo.gameObject);
            Coger(Objeto.Crear(nuevo, transform.position));
        }

        Vector3 PuntoSuelo()
        {
            var p = transform.position + transform.forward * 0.9f;
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            return p;
        }

        // ------------------------------------------------------------------ carrito
        void CrearCarroVisual()
        {
            carro = new GameObject("Carrito (empujando)").transform;
            carro.SetParent(transform, false);
            carro.localPosition = new Vector3(0, 0, 0.78f);
            Carrito.ConstruirVisual(carro);
            carro.gameObject.SetActive(false);
        }

        /// <summary>Empieza a empujar un carrito (con lo que llevara dentro).</summary>
        public bool CogerCarrito(List<Objeto> contenido)
        {
            if (ConCarrito || enMano) { GestorPartida.Instancia?.Aviso("[t:Soltar] [soltar] [flecha] [carro]"); return false; }
            ConCarrito = true;
            carro.gameObject.SetActive(true);
            carga.Clear();
            carga.AddRange(contenido);
            seleccion = 0;
            RecolocarCarga();
            return true;
        }

        void RecolocarCarga()
        {
            for (int i = 0; i < carga.Count; i++)
            {
                var o = carga[i];
                o.Colocar(carro, new Vector3(-0.25f + 0.25f * (i % 3), 0.82f + 0.25f * (i / 3), 0));
                var et = o.transform.Find("Etiqueta"); if (et) et.gameObject.SetActive(true);
                o.transform.localScale = Vector3.one * (i == seleccion ? 1.15f : 0.85f);
            }
        }
    }
}
