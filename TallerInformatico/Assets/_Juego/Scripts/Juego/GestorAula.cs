using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Eventos del aula (sala sureste y alrededores):
    /// · el ordenador del profe se cuelga con la clase esperando;
    /// · la impresora se atasca;
    /// · examen online: que no caiga la red;
    /// · alarma de incendios: todos al punto de encuentro;
    /// · obras que cortan pasos según el turno;
    /// · secretos: servidor del armario, becario pillado vapeando.
    /// Lo que decide la partida solo pasa en quien la lleva; los avisos llegan a todos.
    /// </summary>
    public class GestorAula : MonoBehaviour
    {
        public static GestorAula Instancia { get; private set; }

        [Header("Clase")]
        public Servidor pcProfe;
        public List<AveriaDef> averiasProfe = new List<AveriaDef>();
        public float cadaClase = 70f;

        [Header("Impresora")]
        public Impresora impresora;
        public float cadaAtasco = 65f;

        [Header("Examen online")]
        public float cadaExamen = 95f;
        public float duracionExamen = 35f;
        [Tooltip("Segundos con un switch roto que se aguantan durante el examen")]
        public float margenExamen = 12f;

        [Header("Alarma de incendios")]
        public float cadaAlarma = 130f;
        public float duracionAlarma = 15f;
        [Tooltip("Punto de encuentro (x, z, ancho, fondo)")]
        public Rect puntoEncuentro = new Rect(-3.4f, -2.2f, 6.8f, 5.3f);

        [Header("Obras (según NivelDef.obras)")]
        public List<Rect> tramosObras = new List<Rect>();

        [Header("Secretos")]
        public Servidor servidorArmario;
        public Becario becario;

        float tClase, tAtasco, tExamen, tAlarma;
        float examen, examenRoto, alarma;
        bool armarioVisto, becarioPillado;
        int obrasPuestas = -1;
        readonly List<GameObject> barreras = new List<GameObject>();
        bool algunaCaida, profeRoto, profeCayo;

        /// <summary>Texto grande del evento en curso (para el HUD) o null.</summary>
        public string Banner
        {
            get
            {
                if (examen > 0) return $"EXAMEN ONLINE: que no caiga la red ({Mathf.CeilToInt(examen)} s)";
                if (alarma > 0) return $"ALARMA DE INCENDIOS: ¡todos al pasillo central! ({Mathf.CeilToInt(alarma)} s)";
                return null;
            }
        }
        public Rect PuntoEncuentro => puntoEncuentro;
        public bool HayAlarma => alarma > 0;

        // qué eventos hay en el turno (NivelDef): se van añadiendo poco a poco
        bool conProfe = true, conImpresora = true, conExamen = true, conSimulacro = true;

        /// <summary>Activa los eventos del aula que tocan en este turno.</summary>
        public void Configurar(NivelDef n)
        {
            conProfe = n.profe; conImpresora = n.impresora; conExamen = n.examen; conSimulacro = n.simulacro;
        }

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Start()
        {
            tClase = cadaClase * 0.5f; tAtasco = cadaAtasco * 0.7f; tExamen = cadaExamen; tAlarma = cadaAlarma;
        }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp) return;
            Obras(gp.NivelActual ? gp.NivelActual.obras : 0);
            if (!gp.Jugando) { if (gp.Fase == GestorPartida.Estado.Fin) AlAcabar(gp); return; }
            float dt = Time.deltaTime;
            Secretos();
            if (examen > 0) examen -= dt;   // también en los clientes, para el cartel
            if (alarma > 0) alarma -= dt;
            if (!Red.Simula) return;

            var ga = GestorAverias.Instancia;
            if (ga) foreach (var s in ga.Rotos) if (s && s.Estado == Servidor.EstadoServidor.Caido && s.tipo != TipoDispositivo.Portatil) algunaCaida = true;

            // --- la clase ---
            if (conProfe && pcProfe && averiasProfe.Count > 0 && (tClase -= dt) <= 0)
            {
                tClase = cadaClase * Random.Range(0.8f, 1.25f);
                if (!pcProfe.Roto && ga && ga.Romper(pcProfe, averiasProfe[Random.Range(0, averiasProfe.Count)], true))
                    gp.Aviso("¡Al ordenador del profe le pasa algo y la clase está esperando!");
            }
            // ¿han arreglado el ordenador del profe antes de que se cayera?
            if (pcProfe)
            {
                if (!profeRoto && pcProfe.Roto) profeCayo = false;
                if (pcProfe.Estado == Servidor.EstadoServidor.Caido) profeCayo = true;
                if (profeRoto && !pcProfe.Roto && !profeCayo) Red.DifundirLogro(Logros.Id.Profe);
                profeRoto = pcProfe.Roto;
            }
            // --- impresora ---
            if (conImpresora && impresora && (tAtasco -= dt) <= 0) { tAtasco = cadaAtasco * Random.Range(0.8f, 1.3f); impresora.Atascar(); }
            // --- examen online ---
            if (conExamen && examen <= 0 && alarma <= 0 && (tExamen -= dt) <= 0)
            {
                tExamen = cadaExamen * Random.Range(0.9f, 1.3f);
                EmpezarExamen();
            }
            if (examen > 0)
            {
                // solo cuenta la red CAÍDA (un switch averiado pero aún en pie no corta el examen)
                if (ga) foreach (var s in ga.Rotos) if (s && s.tipo == TipoDispositivo.Switch && s.Estado == Servidor.EstadoServidor.Caido) { examenRoto += dt; break; }
                if (examen - dt <= 0) AcabarExamen();
            }
            // --- alarma de incendios ---
            if (conSimulacro && alarma <= 0 && examen <= 0 && (tAlarma -= dt) <= 0)
            {
                tAlarma = cadaAlarma * Random.Range(0.9f, 1.3f);
                alarma = duracionAlarma;
                gp.Aviso("¡Simulacro de incendio! Todos al pasillo central");
                GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Alarma);
                Red.DifundirEventoAula(2, duracionAlarma);
            }
            if (alarma > 0 && alarma - dt <= 0) AcabarAlarma();
        }

        public void EmpezarExamen()
        {
            examen = duracionExamen; examenRoto = 0;
            var gp = GestorPartida.Instancia;
            gp?.Aviso("Examen online en el aula: ¡que no caiga la red!");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Mision);
            Red.DifundirEventoAula(1, duracionExamen);
            // para que haya tensión: a veces falla un switch justo al empezar
            var ga = GestorAverias.Instancia;
            // (una de cada cuatro veces, y una avería que se arregla en el sitio: el cable de "Puerto caído"
            // está en la otra punta del mapa y no daba tiempo)
            if (ga && Random.value < 0.25f)
            {
                var sw = ga.Equipos.FindAll(s => s.tipo == TipoDispositivo.Switch && !s.Roto);
                var colgado = ga.averias.Find(a => a && a.dispositivo == TipoDispositivo.Switch && !a.pieza);
                if (sw.Count > 0) ga.Romper(sw[Random.Range(0, sw.Count)], colgado);
            }
        }

        void AcabarExamen()
        {
            var gp = GestorPartida.Instancia;
            if (examenRoto <= margenExamen) { int pts = gp ? gp.Sumar(40) : 40; gp?.Aviso($"Examen entregado sin cortes  +{pts}"); Red.DifundirLogro(Logros.Id.ExamenAprobado); }
            else { gp?.Sumar(-30); gp?.Aviso("Se cayó la red en pleno examen  -30"); }
        }

        void AcabarAlarma()
        {
            var gp = GestorPartida.Instancia;
            int fuera = 0; bool alguno = false;
            foreach (var j in Jugador.Todos)
            {
                if (!j) continue;
                bool dentro = puntoEncuentro.Contains(new Vector2(j.transform.position.x, j.transform.position.z));
                if (!dentro) fuera++;
                else alguno = true;
            }
            if (alguno) Red.DifundirLogro(Logros.Id.Evacuacion);   // para todo el equipo
            if (fuera == 0) { int pts = gp ? gp.Sumar(15) : 15; gp?.Aviso($"Simulacro superado: todos en el punto de encuentro  +{pts}"); }
            else { gp?.Sumar(-15 * fuera); gp?.Aviso($"Simulacro: {fuera} sin evacuar  -{15 * fuera}"); }
        }

        /// <summary>En los clientes: el anfitrión avisa de que empieza un examen (1) o una alarma (2).</summary>
        public void EventoRemoto(int tipo, float duracion)
        {
            if (tipo == 1) examen = duracion;
            else if (tipo == 2) alarma = duracion;
        }

        void Secretos()
        {
            foreach (var j in Jugador.Todos)
            {
                if (!j) continue;
                if (!armarioVisto && servidorArmario && Vector3.Distance(j.transform.position, servidorArmario.transform.position) < 2.6f)
                {
                    armarioVisto = true;
                    if (Red.Simula) GestorPartida.Instancia?.Aviso("Hay un servidor aquí que no sale en ningún inventario… Mejor que siga funcionando");
                    if (j.EsPropio) Red.DifundirLogro(Logros.Id.ServidorArmario);
                }
                // pillar al becario vapeando: para que no te chives, te trae una pieza que haga falta
                if (!becarioPillado && becario && becario.isActiveAndEnabled && becario.Vapeando
                    && Vector3.Distance(j.transform.position, becario.transform.position) < 1.8f)
                {
                    becarioPillado = true;
                    if (j.EsPropio) Red.DifundirLogro(Logros.Id.BecarioPillado);
                    if (Red.Simula) BecarioAyuda(j);
                }
            }
            if (becario && !becario.Vapeando) becarioPillado = false;
        }

        void BecarioAyuda(Jugador j)
        {
            var gp = GestorPartida.Instancia;
            ObjetoDef pieza = null;
            var ga = GestorAverias.Instancia;
            if (ga) foreach (var s in ga.Rotos) if (s && s.Averia && s.Averia.pieza && !s.PiezaPuesta) { pieza = s.Averia.pieza; break; }
            if (!pieza && becario.piezasQueDeja.Count > 0) pieza = becario.piezasQueDeja[Random.Range(0, becario.piezasQueDeja.Count)];
            if (!pieza) return;
            var p = j.transform.position + j.transform.forward * 0.9f; p.y = 0;
            EnSuelo.Crear(Objeto.Crear(pieza, p), p);
            gp?.Aviso($"¡Pillado! El becario, para que no te chives, te trae: {pieza.nombre}");
        }

        public bool TramoCerrado(int i) => obrasPuestas >= 0 && (obrasPuestas & (1 << i)) != 0;
        void Obras(int cuales)
        {
            if (cuales == obrasPuestas) return;
            obrasPuestas = cuales;
            foreach (var b in barreras) if (b) Destroy(b);
            barreras.Clear();
            for (int i = 0; i < tramosObras.Count; i++)
                if ((cuales & (1 << i)) != 0) barreras.Add(Barrera(tramosObras[i]));
        }

        static GameObject Barrera(Rect r)
        {
            var go = new GameObject("Obras");
            go.transform.position = new Vector3(r.center.x, 0, r.center.y);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(Mathf.Max(r.width, 0.3f), 2.5f, Mathf.Max(r.height, 0.3f)); col.center = new Vector3(0, 1.25f, 0);
            bool largoX = r.width >= r.height;
            float largo = largoX ? r.width : r.height;
            int n = Mathf.Max(1, Mathf.RoundToInt(largo / 0.5f));
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n - 0.5f;
                var p = largoX ? new Vector3(t * r.width, 0.55f, 0) : new Vector3(0, 0.55f, t * r.height);
                var tabla = Paleta.Forma(PrimitiveType.Cube, go.transform, p, largoX ? new Vector3(largo / n, 0.25f, 0.08f) : new Vector3(0.08f, 0.25f, largo / n),
                    i % 2 == 0 ? new Color(0.95f, 0.75f, 0.1f) : new Color(0.12f, 0.12f, 0.14f));
                tabla.name = "Valla";
            }
            foreach (var e in new[] { -0.5f, 0.5f })
            {
                var p = largoX ? new Vector3(e * r.width, 0.35f, 0) : new Vector3(0, 0.35f, e * r.height);
                Paleta.Forma(PrimitiveType.Cylinder, go.transform, p, new Vector3(0.3f, 0.35f, 0.3f), new Color(1f, 0.45f, 0.1f)).name = "Cono";
            }
            var cartel = CartelIcono.Crear(go.transform, new Vector3(0, 1.25f, 0), 0.5f);
            cartel.name = "Cartel obras";
            cartel.Poner(CartelIcono.Dibujo("aviso", Tema.Acento, 1f, Tema.Acento));
            return go;
        }

        bool acabado;
        void AlAcabar(GestorPartida gp)
        {
            if (acabado || gp.EsTutorial || gp.EsContrarreloj || gp.EsPropHunt || gp.EsReparto) return;
            acabado = true;
            if (!gp.SalaCaida && !algunaCaida && Red.Simula) Red.DifundirLogro(Logros.Id.SinCaidas);   // para todo el equipo: solo el anfitrión sabe si se ha caído algo
            if (gp.EstrellasFinales >= 3) Logros.Conseguir(Logros.Id.TresEstrellas);
            int locales = 0; foreach (var j in Jugador.Todos) if (j && j.EsPropio) locales++;
            if (locales >= 2) Red.DifundirLogro(Logros.Id.DosJugadores);
        }
    }
}
