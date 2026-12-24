using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TallerInformatico
{
    /// <summary>
    /// Menú de turnos, cuenta atrás, tiempo del turno, puntos, uptime de la sala, estrellas y fin.
    /// En el fin: R repite el turno, M vuelve al menú.
    /// </summary>
    [DefaultExecutionOrder(-100)]   // antes que las estaciones, para que el material base ya esté puesto
    public class GestorPartida : MonoBehaviour
    {
        public static GestorPartida Instancia { get; private set; }
        /// <summary>Turno a empezar directamente al recargar la escena (R = repetir). -1 = menú.</summary>
        static int siguienteNivel = -1;

        public enum Estado { Menu, CuentaAtras, Jugando, Pausa, Fin }

        public List<NivelDef> niveles = new List<NivelDef>();
        [Tooltip("Duración del turno si no se elige nivel")]
        public float duracion = 300f;
        public float cuentaAtras = 3f;
        [Tooltip("Empieza sin menú (para probar rápido)")]
        public bool saltarMenu;
        [Tooltip("Material base para dar color a los objetos creados en juego")]
        public Material materialBase;
        public Material materialParticulas;
        [Header("Red")]
        [Tooltip("Jugador para el multijugador (NetworkObject)")]
        public GameObject prefabJugadorRed;
        [Tooltip("Todas las piezas y averías, en el mismo orden en todos los ordenadores")]
        public List<ObjetoDef> catalogoObjetos = new List<ObjetoDef>();
        public List<AveriaDef> catalogoAverias = new List<AveriaDef>();

        public Estado Fase { get; private set; } = Estado.Menu;
        public bool Jugando => Fase == Estado.Jugando;
        public NivelDef NivelActual { get; private set; }
        public float Restante { get; private set; }
        public float ProgresoPartida => duracion > 0 ? 1f - Restante / duracion : 1f;
        public float CuentaAtrasRestante { get; private set; }
        public int Puntos { get; private set; }
        /// <summary>Salud de la sala, de 0 a 100. A 0 se acaba la partida.</summary>
        public float Uptime { get; private set; } = 100f;
        public bool SalaCaida { get; private set; }
        public int EstrellasFinales { get; private set; }
        /// <summary>Dificultad de este turno (la elige el anfitrión; ver <see cref="Dificultad"/>).</summary>
        public Dificultad.Nivel DificultadPartida { get; private set; } = Dificultad.Nivel.Normal;
        /// <summary>Reparaciones seguidas sin que se caiga nada (1 = sin racha). Da propina, como los pedidos encadenados.</summary>
        public int Racha { get; private set; } = 1;
        public const int RachaMaxima = 4;
        /// <summary>Reparaciones seguidas sin caídas (sin tope) y la mejor cuenta del turno, para el resumen.</summary>
        public int Seguidas { get; private set; }
        public int MejorSeguidas { get; private set; }
        /// <summary>Segundos que se enseña la tarjeta de "novedades" del turno.</summary>
        public float TiempoNovedades { get; private set; }
        public bool EsRecord { get; private set; }
        public string MensajeAviso { get; private set; }
        public float TiempoAviso { get; private set; }
        /// <summary>Avisos recientes que otro más nuevo ha quitado del centro (el primero, el más reciente).</summary>
        public readonly List<(string texto, float queda)> Avisos = new List<(string texto, float queda)>();
        /// <summary>El jugador de este ordenador.</summary>
        public Jugador Jugador => Jugador.Local;
        /// <summary>Pausa solo en este ordenador (en red el turno sigue para los demás).</summary>
        public bool PausaLocal { get; private set; }
        public bool EnPausa => Fase == Estado.Pausa || PausaLocal;
        /// <summary>¿Puede moverse y usar cosas el jugador?</summary>
        public bool ControlActivo => Jugando && !PausaLocal && !PuestoVendedor.Abierta && !PuestoContratar.Abierta;   // con el catálogo del vendedor abierto no se anda

        void Awake()
        {
            Instancia = this;
            Time.timeScale = 1f;
            Opciones.Aplicar();
            DificultadPartida = Dificultad.Elegida;
            if (materialBase) Paleta.Base = materialBase;
            if (prefabJugadorRed) Red.PrefabJugador = prefabJugadorRed;
            AveriasNuevas.Preparar(this);
            // la pizarra de tareas (con su ordenador y la caja del pendrive) se crea aquí, igual en todos los ordenadores
            if (!FindAnyObjectByType<GestorPizarra>()) new GameObject("Gestor pizarra").AddComponent<GestorPizarra>();
            MuebleMesa.VestirBancos();
            if (!FindAnyObjectByType<GestorSucesos>()) new GameObject("Gestor sucesos").AddComponent<GestorSucesos>();
            if (!FindAnyObjectByType<RecursosRumanos>()) new GameObject("Recursos Rumanos").AddComponent<RecursosRumanos>();
            if (!FindAnyObjectByType<PowerUps>()) new GameObject("Power-ups").AddComponent<PowerUps>();
            if (!FindAnyObjectByType<AmbienteSala>()) new GameObject("Techo y luz del día").AddComponent<AmbienteSala>();
        }

        void Start()
        {
            Restante = duracion;
            if (Red.EsCliente) { Fase = Estado.Menu; return; }   // en la partida de otro, lo que manda es su foto
            if (siguienteNivel >= 0 && siguienteNivel < niveles.Count) { ElegirNivel(siguienteNivel); siguienteNivel = -1; }
            else if (saltarMenu || niveles.Count == 0) { Fase = Estado.CuentaAtras; CuentaAtrasRestante = cuentaAtras; }
            else Fase = Estado.Menu;
        }

        /// <summary>Configura todos los gestores para un turno y empieza la cuenta atrás.</summary>
        public void ElegirNivel(int i)
        {
            if (i < 0 || i >= niveles.Count || !Red.Simula) return;
            var n = niveles[i];
            NivelActual = n;
            DificultadPartida = Dificultad.Elegida;
            Racha = 1; Seguidas = 0; MejorSeguidas = 0;
            Marcas.Limpiar();
            TiempoNovedades = string.IsNullOrEmpty(n.novedades) ? 0 : 9f;
            duracion = n.duracion; Restante = duracion;
            GestorAverias.Instancia?.Configurar(n);
            GestorEnergia.Instancia?.Configurar(n.intervaloApagon);
            if (GestorEnergia.Instancia && n.luz < 0.99f) GestorEnergia.Instancia.AjustarLuz(n.luz);
            GestorEventos.Instancia?.Configurar(n);
            GestorTickets.Instancia?.Configurar(0);   // ya no vienen usuarios con el portátil: el mostrador es la oficina de personal
            if (GestorMisiones.Instancia) GestorMisiones.Instancia.intervalo = n.intervaloMisiones > 0 ? n.intervaloMisiones : 9999f;
            GestorAula.Instancia?.Configurar(n);
            GestorPizarra.Instancia?.Configurar(n);
            GestorSucesos.Instancia?.Configurar(i);
            PowerUps.Instancia?.Configurar();
            foreach (var j in FindObjectsByType<Jefe>(FindObjectsInactive.Include)) j.gameObject.SetActive(n.jefe);
            foreach (var b in FindObjectsByType<Becario>(FindObjectsInactive.Include)) b.gameObject.SetActive(n.becario);
            foreach (var a in FindObjectsByType<Ayudante>(FindObjectsInactive.Include)) a.Despedir();   // los contratados duran un turno
            Fase = Estado.CuentaAtras;
            CuentaAtrasRestante = cuentaAtras;
        }

        void Update()
        {
            for (int i = Avisos.Count - 1; i >= 0; i--)
            {
                var a = Avisos[i]; a.queda -= Time.deltaTime;
                if (a.queda <= 0) Avisos.RemoveAt(i); else Avisos[i] = a;
            }
            if (Red.EsCliente)
            {
                // el tiempo, los puntos y el final los decide el anfitrión
                if (TeclaPausa) { if (EnPausa) Reanudar(); else Pausar(); }
                if (TiempoAviso > 0) TiempoAviso -= Time.deltaTime;
                return;
            }
            switch (Fase)
            {
                case Estado.CuentaAtras:
                    CuentaAtrasRestante -= Time.deltaTime;
                    if (CuentaAtrasRestante <= 0) EmpezarYa();
                    break;
                case Estado.Jugando:
                    // reiniciar el turno en plena partida: la tecla dos veces seguidas (así no se hace sin querer)
                    if (!PausaLocal && Input.GetKeyDown(Teclas.Tecla(0, Teclas.Accion.Reiniciar)))
                    {
                        if (Time.unscaledTime - ultimoReinicio < 2f) { Repetir(); return; }
                        ultimoReinicio = Time.unscaledTime;
                        AvisoLocal($"Pulsa {Teclas.Nombre(Teclas.Tecla(0, Teclas.Accion.Reiniciar))} otra vez para reiniciar el turno");
                    }
                    if (Tutorial.Guiando) break;   // el reloj no corre mientras se aprende
                    Restante -= Time.deltaTime;
                    if (Restante <= 0) { Restante = 0; Terminar(); }
                    break;
                case Estado.Fin:
                    if (Input.GetKeyDown(KeyCode.R)) Repetir();
                    if (Input.GetKeyDown(KeyCode.M)) Menu();
                    break;
            }
            if (TeclaPausa)
            {
                if (EnPausa) Reanudar();
                else Pausar();
            }
            if (TiempoAviso > 0) TiempoAviso -= Time.deltaTime;
            if (TiempoNovedades > 0 && Fase == Estado.Jugando) TiempoNovedades -= Time.deltaTime;
        }

        /// <summary>¿Se acaba de pulsar la pausa? No cuenta si ese Esc cierra una ventana o cancela el cambio de una tecla.</summary>
        static bool TeclaPausa => !PuestoVendedor.Abierta && !PuestoContratar.Abierta && !HUD.CambiandoTecla
            && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.JoystickButton7));

        /// <summary>¿Se puede jugar ya este turno? El primero siempre; los demás, con al menos 1 estrella en el anterior.</summary>
        public bool Desbloqueado(int i)
        {
            if (i <= 0 || i >= niveles.Count) return i == 0;
            return Progreso.Estrellas(niveles[i - 1].nombre) > 0 || Progreso.Estrellas(niveles[i].nombre) > 0;
        }

        /// <summary>Salta la cuenta atrás (o el menú, con el primer turno).</summary>
        public void EmpezarYa()
        {
            if (Fase == Estado.Menu && niveles.Count > 0) ElegirNivel(0);
            Fase = Estado.Jugando;
            CuentaAtrasRestante = 0;
        }

        void Terminar()
        {
            if (Fase == Estado.Fin) return;
            Fase = Estado.Fin;
            if (NivelActual)
            {
                EstrellasFinales = SalaCaida ? 0 : Puntos >= NivelActual.estrella3 ? 3 : Puntos >= NivelActual.estrella2 ? 2 : Puntos >= NivelActual.estrella1 ? 1 : 0;
                EsRecord = Progreso.GuardarResultado(NivelActual.nombre, Puntos, EstrellasFinales);
            }
            if (EstrellasFinales > 0 || !NivelActual) GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Mision);   // sin estrellas, la cinemática de Recursos Rumanos pone lo suyo
        }

        Estado antesDePausa;
        float ultimoReinicio = -10f;

        /// <summary>Para el juego (Esc o P) y enseña el menú de pausa.</summary>
        public void Pausar()
        {
            if (Fase != Estado.Jugando && Fase != Estado.CuentaAtras) return;
            if (Red.Activa) { PausaLocal = true; return; }   // en red no se para el tiempo de los demás
            antesDePausa = Fase;
            Fase = Estado.Pausa;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        public void Reanudar()
        {
            if (PausaLocal) { PausaLocal = false; return; }
            if (Fase != Estado.Pausa) return;
            Fase = antesDePausa;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        public void SalirDelJuego()
        {
            Opciones.Guardar();
            if (Red.Activa) NetworkManager.Singleton.Shutdown();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy() { Time.timeScale = 1f; AudioListener.pause = false; }

        public void Repetir()
        {
            if (Red.EsCliente) return;   // lo decide el anfitrión
            Time.timeScale = 1f; AudioListener.pause = false;
            siguienteNivel = NivelActual ? niveles.IndexOf(NivelActual) : -1;
            Red.Recargar();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Menu()
        {
            if (Red.EsCliente) return;
            Time.timeScale = 1f; AudioListener.pause = false;
            siguienteNivel = -1;
            Red.Recargar();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Suma puntos. Lo que se gana se ajusta a los jugadores y la dificultad
        /// (<see cref="Dificultad.FactorPuntos"/>); lo que se pierde, no. Devuelve lo sumado de verdad.</summary>
        public int Sumar(int pts)
        {
            if (pts > 0) pts = Mathf.Max(1, Mathf.RoundToInt(pts * Dificultad.FactorPuntos * Progreso.FactorPuntos)) * PowerUps.FactorPuntos;
            Puntos = Mathf.Max(0, Puntos + pts);
            return pts;
        }

        /// <summary>Una reparación más sin caídas: sube la racha (hasta x4). Devuelve la racha con la que cuenta esta.</summary>
        public int SumarRacha() { int r = Racha; Seguidas++; MejorSeguidas = Mathf.Max(MejorSeguidas, Seguidas); Racha = Mathf.Min(RachaMaxima, Racha + 1); if (r == RachaMaxima) Red.DifundirLogro(Logros.Id.RachaMaxima); return r; }
        /// <summary>Se ha caído algo: se pierde la racha.</summary>
        public void CortarRacha() { if (Racha > 1 && Jugando) AvisoLocal("¡Racha perdida!"); Racha = 1; Seguidas = 0; }

        public void CambiarUptime(float delta)
        {
            if (!Jugando) return;
            Uptime = Mathf.Clamp(Uptime + delta, 0f, 100f);
            if (Uptime <= 0f) { SalaCaida = true; Terminar(); }
        }

        public void Aviso(string texto)
        {
            if (Red.Avisar(texto)) return;   // era para otro jugador: ya se le ha mandado
            AvisoLocal(texto);
        }

        public void AvisoLocal(string texto)
        {
            // el aviso anterior no se pierde: pasa a la lista pequeña de la izquierda unos segundos
            if (TiempoAviso > 0 && MensajeAviso != texto && !string.IsNullOrEmpty(MensajeAviso))
            {
                string viejo = MensajeAviso;
                Avisos.RemoveAll(a => a.texto == viejo);
                Avisos.Insert(0, (viejo, 6f));
                if (Avisos.Count > 4) Avisos.RemoveAt(Avisos.Count - 1);
            }
            Avisos.RemoveAll(a => a.texto == texto);
            MensajeAviso = texto;
            TiempoAviso = 2.6f;
        }

        // ------------------------------------------------------------------ red
        public int IndiceObjeto(ObjetoDef d) => d ? catalogoObjetos.IndexOf(d) : -1;
        public ObjetoDef ObjetoPorIndice(int i) => i >= 0 && i < catalogoObjetos.Count ? catalogoObjetos[i] : null;
        public int IndiceAveria(AveriaDef a) => a ? catalogoAverias.IndexOf(a) : -1;
        public AveriaDef AveriaPorIndice(int i) => i >= 0 && i < catalogoAverias.Count ? catalogoAverias[i] : null;

        public void EscribirRed(FastBufferWriter w)
        {
            w.WriteValueSafe((byte)(Fase == Estado.Pausa ? Estado.Jugando : Fase));
            w.WriteValueSafe((sbyte)(NivelActual ? niveles.IndexOf(NivelActual) : -1));
            w.WriteValueSafe(Restante); w.WriteValueSafe(CuentaAtrasRestante); w.WriteValueSafe(duracion);
            w.WriteValueSafe(Puntos); w.WriteValueSafe(Uptime); w.WriteValueSafe(SalaCaida); w.WriteValueSafe((byte)EstrellasFinales);
            w.WriteValueSafe((byte)DificultadPartida); w.WriteValueSafe((byte)Racha); w.WriteValueSafe(TiempoNovedades);
            w.WriteValueSafe((ushort)MejorSeguidas);
            GestorAverias.Instancia.EscribirResumen(w, Fase == Estado.Fin);
        }

        public void LeerRed(FastBufferReader r)
        {
            r.ReadValueSafe(out byte fase); r.ReadValueSafe(out sbyte nivel);
            r.ReadValueSafe(out float restante); r.ReadValueSafe(out float cuenta); r.ReadValueSafe(out duracion);
            r.ReadValueSafe(out int puntos); r.ReadValueSafe(out float uptime); r.ReadValueSafe(out bool caida); r.ReadValueSafe(out byte estrellas);
            r.ReadValueSafe(out byte dif); r.ReadValueSafe(out byte racha); r.ReadValueSafe(out float novedades);
            r.ReadValueSafe(out ushort seguidas); MejorSeguidas = seguidas;
            GestorAverias.Instancia.LeerResumen(r);
            DificultadPartida = (Dificultad.Nivel)dif; Racha = racha; TiempoNovedades = novedades;
            var n = nivel >= 0 && nivel < niveles.Count ? niveles[nivel] : null;
            if (n != NivelActual)
            {
                NivelActual = n;
                if (n && GestorEnergia.Instancia && n.luz < 0.99f) GestorEnergia.Instancia.AjustarLuz(n.luz);
            }
            var nueva = (Estado)fase;
            // se ha acabado un turno que hemos jugado: el dinero, las estrellas y el récord cuentan para todos, no solo para el anfitrión
            bool cobrar = nueva == Estado.Fin && (Fase == Estado.Jugando || Fase == Estado.CuentaAtras || Fase == Estado.Pausa);
            if (nueva == Estado.Fin && Fase != Estado.Fin && estrellas > 0) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Mision);   // sin estrellas suena la cinemática
            Fase = nueva;
            if (Fase != Estado.Jugando && Fase != Estado.CuentaAtras) PausaLocal = false;
            Restante = restante; CuentaAtrasRestante = cuenta; Puntos = puntos; Uptime = uptime; SalaCaida = caida; EstrellasFinales = estrellas;
            if (cobrar && NivelActual) EsRecord = Progreso.GuardarResultado(NivelActual.nombre, Puntos, EstrellasFinales);
        }
    }
}
