using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Va rompiendo equipos al azar, cada vez más a menudo. Si la climatización está averiada, la sala se
    /// calienta y todo se rompe antes. Los equipos caídos bajan el uptime; si siguen caídos, se incendian
    /// y el fuego pasa al de al lado. Los hackeos se contagian al equipo vecino.
    /// </summary>
    public class GestorAverias : MonoBehaviour
    {
        public static GestorAverias Instancia { get; private set; }

        public List<AveriaDef> averias = new List<AveriaDef>();
        [Tooltip("Avería que se pone cuando un servidor arde (necesita extintor)")]
        public AveriaDef averiaIncendio;
        [Tooltip("Avería que se le pone a un servidor sano cuando le llega el fuego del vecino")]
        public AveriaDef averiaQuemado;
        [Tooltip("Segundos caído antes de incendiarse")]
        public float tiempoHastaIncendio = 15f;
        [Tooltip("Segundos ardiendo antes de que el fuego pase al equipo de al lado")]
        public float tiempoPropagacion = 18f;

        [Header("Ritmo")]
        public float intervaloInicial = 7f;
        public float intervaloFinal = 2.8f;
        public float primeraAveria = 3f;
        public int maxSimultaneas = 9;

        [Header("Uptime")]
        [Tooltip("Uptime (%) que se pierde por segundo por cada equipo caído (los que arden cuentan doble)")]
        public float perdidaPorCaido = 0.8f;
        [Tooltip("Uptime (%) que se recupera por segundo cuando no hay ninguno caído")]
        public float recuperacion = 0.4f;

        [Tooltip("Para pruebas: no rompe nada por su cuenta")]
        public bool pausado;

        public List<Servidor> Equipos { get; private set; } = new List<Servidor>();
        public List<Servidor> Servidores => Equipos.Where(e => e.tipo == TipoDispositivo.Servidor).ToList();
        public int Reparados { get; private set; }
        public event Action<Servidor, AveriaDef> AlAveriar;
        public event Action<Servidor, AveriaDef, bool> AlReparar;   // equipo, avería, estaba caído

        /// <summary>Cuántas se han arreglado de cada tipo en este turno (para el resumen).</summary>
        public readonly Dictionary<AveriaDef, int> PorTipo = new Dictionary<AveriaDef, int>();
        [Tooltip("Con 2 o más jugadores, parte de las averías de servidor que son para dos")]
        public float probabilidadDoble = 0.15f;

        float siguiente;

        void Awake() { Instancia = this; AveriasNuevas.Anadir(averias); }

        void Start()
        {
            BuscarEquipos();
            siguiente = primeraAveria;
        }

        /// <summary>Los equipos del mapa que está puesto.</summary>
        public void BuscarEquipos() => Equipos = FindObjectsByType<Servidor>().OrderBy(s => s.nombreServidor).ToList();

        public void Configurar(NivelDef n)
        {
            if (!n) return;
            intervaloInicial = n.intervaloInicial; intervaloFinal = n.intervaloFinal; maxSimultaneas = n.maxSimultaneas;
        }

        /// <summary>Equipos que cuentan para la sala (los portátiles de los usuarios no).</summary>
        IEnumerable<Servidor> DeSala => Equipos.Where(e => e.tipo != TipoDispositivo.Portatil);
        public IEnumerable<Servidor> Rotos => Equipos.Where(s => s.Roto);
        // (sin LINQ: el HUD, los monitores y cada equipo lo preguntan varias veces por fotograma)
        public int Caidos { get { int n = 0; for (int i = 0; i < Equipos.Count; i++) if (Equipos[i].tipo != TipoDispositivo.Portatil && Equipos[i].Estado == Servidor.EstadoServidor.Caido) n++; return n; } }
        public int CuantosRotos { get { int n = 0; for (int i = 0; i < Equipos.Count; i++) if (Equipos[i].Roto) n++; return n; } }
        int Ardiendo { get { int n = 0; for (int i = 0; i < Equipos.Count; i++) if (Equipos[i].EnLlamas) n++; return n; } }
        public int ClimatizacionRota
        {
            get { int n = 0; for (int i = 0; i < Equipos.Count; i++) if (Equipos[i].tipo == TipoDispositivo.Climatizacion && Equipos[i].Roto) n++; return n; }
        }
        /// <summary>Temperatura de la sala (para mostrarla): sube con la climatización rota y los equipos caídos.</summary>
        public float Temperatura => 21f + 7f * ClimatizacionRota + 1.5f * Caidos + Ardiendo * 4f;
        float MultiplicadorCalor => 1f + 0.6f * ClimatizacionRota;

        /// <summary>Peso máximo de caídos que cuenta para bajar el uptime.</summary>
        const int PesoMaximo = 3;
        /// <summary>La pérdida de uptime por caído se reduce a la mitad (la sala aguantaba muy poco sin reparar nada).</summary>
        const float SuavizadoPerdida = 0.5f;
        /// <summary>Ritmo de averías según jugadores y dificultad (ver <see cref="Dificultad"/>).</summary>
        public static float RitmoJugadores => Dificultad.RitmoAverias;
        /// <summary>Averías a la vez: las del nivel, ajustadas a los jugadores y la dificultad (mínimo 3).</summary>
        public int MaxSimultaneas => Mathf.Max(3, maxSimultaneas + Dificultad.ExtraSimultaneas);

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.Jugando || !Red.Simula || gp.EsTutorial || gp.EsPropHunt || gp.EsReparto) return;   // en el tutorial ni se cae la sala ni se extiende el fuego

            int peso = 0;   // (bucles sin LINQ: esto corre en cada fotograma y creaba basura)
            for (int i = 0; i < Equipos.Count; i++)
                if (Equipos[i].tipo != TipoDispositivo.Portatil && Equipos[i].Estado == Servidor.EstadoServidor.Caido) peso += Equipos[i].EnLlamas ? 2 : 1;
            // la pérdida tiene un tope, para que la sala no se hunda en un minuto cuando se juntan muchas caídas
            gp.CambiarUptime(peso > 0 ? PowerUps.Congelado ? 0 : -perdidaPorCaido * SuavizadoPerdida * Dificultad.PerdidaUptime * Mathf.Min(peso, PesoMaximo) * Time.deltaTime : recuperacion * Progreso.RitmoUptime * Time.deltaTime);

            for (int i = 0; i < Equipos.Count; i++)
            {
                var e = Equipos[i];
                if (e.Estado == Servidor.EstadoServidor.Caido && !e.YaEncadeno && e.TiempoCaido > SegundosCadena) Encadenar(e);
                if (e.tipo != TipoDispositivo.Servidor) continue;
                // incendio si lleva mucho caído
                if (e.Estado == Servidor.EstadoServidor.Caido && !e.EnLlamas && e.TiempoCaido > tiempoHastaIncendio * Progreso.MargenFuego)
                    e.Incendiar(averiaIncendio);
                // el fuego pasa al vecino
                if (e.EnLlamas && e.TiempoEnLlamas > tiempoPropagacion * Progreso.MargenFuego)
                {
                    e.ForzarTiempoEnLlamas(0);
                    var v = Vecino(e, x => !x.EnLlamas && x.Estado != Servidor.EstadoServidor.Vacio);
                    if (v) { v.Incendiar(averiaIncendio, averiaQuemado ? averiaQuemado : averias.FirstOrDefault()); gp.Aviso($"[llama] {e.Corto} [flecha] {v.Corto}"); }
                }
                // el hackeo se contagia
                if (e.Roto && !e.YaContagio && e.Averia && e.Averia.seContagia && e.TiempoAveriado > e.Averia.segundosParaContagiar * Progreso.MargenHackeo * Personajes.MargenHackeo)
                {
                    e.YaContagio = true;
                    var v = Vecino(e, x => x.Estado == Servidor.EstadoServidor.Funcionando && !x.Protegido);
                    if (v && Romper(v, e.Averia, true)) gp.Aviso($"[hackear] {e.Corto} [flecha] {v.Corto}");
                }
            }

            if (pausado || PowerUps.Congelado) return;
            siguiente -= Time.deltaTime * MultiplicadorCalor * RitmoJugadores * GestorSucesos.FactorRitmo;
            if (gp.EsContrarreloj && CuantosRotos < 2) siguiente = Mathf.Min(siguiente, 0.8f);   // con el reloj en marcha siempre tiene que haber qué arreglar
            if (siguiente <= 0)
            {
                Romper();
                siguiente = Mathf.Lerp(intervaloInicial, intervaloFinal, gp.ProgresoPartida) * UnityEngine.Random.Range(0.75f, 1.25f);
            }
        }

        const float SegundosCadena = 7f;
        /// <summary>
        /// Averías en cadena (desde el segundo turno): el clima caído recalienta un servidor, el SAI caído le quema la fuente y el switch
        /// caído lo deja sin cable. Arreglar el origen a tiempo lo evita. El disipador caído quema el procesador (ver NotificarReparado).
        /// </summary>
        void Encadenar(Servidor e)
        {
            e.YaEncadeno = true;
            if (!AveriasNuevas.Activas || pausado || PowerUps.Congelado) return;
            var a = e.tipo == TipoDispositivo.Climatizacion ? AveriasNuevas.DisipadorRoto : e.tipo == TipoDispositivo.SAI ? averias.Find(x => x && x.nombre == "Fuente quemada")
                : e.tipo == TipoDispositivo.Switch ? averias.Find(x => x && x.nombre == "Cable suelto") : null;
            if (!a) return;
            var v = Romper(null, a, true);
            if (v) GestorPartida.Instancia?.Aviso($"[aviso] {e.Corto} [flecha] {v.Corto}");
        }

        /// <summary>El servidor más cercano (a menos de 1,6 m) que cumpla la condición.</summary>
        public Servidor Vecino(Servidor s, Func<Servidor, bool> cond)
        {
            Servidor mejor = null; float d = 1.6f;
            foreach (var x in Equipos)
            {
                if (x == s || x.tipo != TipoDispositivo.Servidor || !cond(x)) continue;
                float dx = Vector3.Distance(x.transform.position, s.transform.position);
                if (dx < d) { d = dx; mejor = x; }
            }
            return mejor;
        }

        /// <summary>Rompe un equipo. Sin parámetros elige avería y equipo al azar.</summary>
        public Servidor Romper(Servidor s = null, AveriaDef a = null, bool ignorarLimite = false)
        {
            bool alAzar = s == null;
            if (s == null && !ignorarLimite && Rotos.Count(r => r.tipo != TipoDispositivo.Portatil) >= MaxSimultaneas) return null;
            for (int intento = 0; intento < 6 && s == null; intento++)
            {
                var cand = a ?? AveriaAlAzar();
                if (cand == null) return null;
                // el servidor escondido del armario no se rompe solo: nadie sabría dónde está
                var sanos = Equipos.Where(x => x.Estado == Servidor.EstadoServidor.Funcionando && x.tipo == cand.dispositivo && !x.escondido && !x.Protegido).ToList();
                if (sanos.Count == 0) { if (a != null) return null; continue; }
                s = sanos[UnityEngine.Random.Range(0, sanos.Count)];
                a = cand;
            }
            if (s == null) return null;
            if (a == null) a = AveriaAlAzar(s.tipo);
            if (a == null || !s.Averiar(a)) return null;
            if (alAzar && s.tipo == TipoDispositivo.Servidor && !a.herramienta && !a.diagnostico && Dificultad.Jugadores >= 2 && UnityEngine.Random.value < probabilidadDoble) s.PonerDoble();
            AlAveriar?.Invoke(s, a);
            return s;
        }

        float Peso(AveriaDef a)
        {
            float p = a.probabilidad;
            if (a.nombre == "Sobrecalentamiento") p *= MultiplicadorCalor / (1f + 0.5f * Progreso.Nivel(Progreso.Mejora.Ventiladores));
            return p;
        }

        AveriaDef AveriaAlAzar(TipoDispositivo? solo = null)
        {
            bool nuevas = AveriasNuevas.Activas;
            var lista = averias.Where(a => a && a.probabilidad > 0 && a.dispositivo != TipoDispositivo.Portatil && (nuevas || !AveriasNuevas.Es(a)) && (solo == null || a.dispositivo == solo)).ToList();
            float total = lista.Sum(Peso);
            float r = UnityEngine.Random.value * total;
            foreach (var a in lista) { r -= Peso(a); if (r <= 0) return a; }
            return lista.LastOrDefault();
        }

        /// <summary>Una avería "de verdad" para un equipo (lo que sale al diagnosticar una avería desconocida).</summary>
        public AveriaDef AveriaReal(TipoDispositivo tipo)
        {
            var lista = averias.Where(a => a && a.dispositivo == tipo && a.probabilidad > 0 && !a.diagnostico && !a.seContagia && (AveriasNuevas.Activas || !AveriasNuevas.Es(a))).ToList();
            return lista.Count > 0 ? lista[UnityEngine.Random.Range(0, lista.Count)] : null;
        }

        /// <summary>El resumen que manda el anfitrión al acabar el turno.</summary>
        public void EscribirResumen(Unity.Netcode.FastBufferWriter w, bool fin)
        {
            var gp = GestorPartida.Instancia;
            w.WriteValueSafe((ushort)Reparados);
            w.WriteValueSafe((byte)(fin ? Mathf.Min(PorTipo.Count, 255) : 0));
            if (fin) foreach (var p in PorTipo.Take(255)) { w.WriteValueSafe((short)gp.IndiceAveria(p.Key)); w.WriteValueSafe((ushort)p.Value); }
        }
        public void LeerResumen(Unity.Netcode.FastBufferReader r)
        {
            var gp = GestorPartida.Instancia;
            r.ReadValueSafe(out ushort rep); r.ReadValueSafe(out byte n);
            Reparados = rep; PorTipo.Clear();
            for (int i = 0; i < n; i++)
            {
                r.ReadValueSafe(out short k); r.ReadValueSafe(out ushort c);
                var a = gp ? gp.AveriaPorIndice(k) : null; if (a) PorTipo[a] = c;
            }
        }

        public void NotificarReparado(Servidor s, AveriaDef a, bool estabaCaido)
        {
            Reparados++;
            if (a) { PorTipo.TryGetValue(a, out int n); PorTipo[a] = n + 1; }
            GestorPartida.Instancia?.GanarTiempo(s, a, estabaCaido);
            AlReparar?.Invoke(s, a, estabaCaido);
            // sin disipador demasiado rato, el procesador también se ha quemado
            if (estabaCaido && a && a == AveriasNuevas.DisipadorRoto && Red.Simula && !s.DeGolpe && !s.Protegido && s.Averiar(AveriasNuevas.ProcesadorQuemado))
            {
                AlAveriar?.Invoke(s, AveriasNuevas.ProcesadorQuemado);
                GestorPartida.Instancia?.Aviso($"{s.Corto} [p:{a.pieza.nombre}] [flecha] [aviso] [p:{AveriasNuevas.Procesador.nombre}]");
            }
        }
    }
}
