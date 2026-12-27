using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// «Reparto loco»: cada uno con su furgoneta por la ciudad, llevando piezas y arreglando averías contra un reloj que sube con cada
    /// entrega. Las propinas salen de conducir mal: rozar coches, derrapar, saltar y pillar monedas, encadenadas en un combo.
    /// De vez en cuando se cae el centro de datos y hay que llevarle un servidor nuevo.
    ///
    /// Lo lleva el anfitrión mirando dónde está y a qué velocidad va cada furgoneta; las propinas las cuenta quien conduce y se las manda.
    /// Es una estación más (sin caja de choque ni mueble) para que su estado viaje en la foto de la partida.
    /// </summary>
    public partial class Reparto : Estacion
    {
        public static Reparto Instancia { get; private set; }
        public enum Tipo : byte { Pieza, Averia, Triple, Vip, Centro, Fragil, Bomba }
        /// <summary>Lo que cuenta un encargo que acaba (o empieza): así cada ordenador pone sus dibujos y sus sonidos.</summary>
        public enum Que : byte { Recogido, Entregado, Parada, Arreglado, Perdido, SeCae, Levantado, Robado, Golpeado, Tumbado, Aparece, SeVa, Potencia, Loco, Rajado, Roto, Explota }

        public const int Nadie = int.MinValue, NoHay = 255;
        public const float Empieza = 70f, Cerca = 4.4f, Parado = 2.6f;
        /// <summary>Lo que hay que ganar para cada letra del carné: D, C, B, A y S.</summary>
        public static readonly int[] Notas = { 0, 200, 450, 800, 1300 };
        public static readonly string[] Letras = { "D", "C", "B", "A", "S" };
        public static int Nota(int euros) { int n = 0; for (int i = 0; i < Notas.Length; i++) if (euros >= Notas[i]) n = i; return n; }

        public class Encargo
        {
            public byte id, origen, a = NoHay, b = NoHay, c = NoHay, pieza, persona, cual; public Tipo tipo; public int de = Nadie; public float queda, total, hecho;
            public bool Libre => de == Nadie;
            public float Paciencia => total > 0 ? Mathf.Clamp01(queda / total) : 0;
            /// <summary>Las paradas que faltan (0, 1 y 2: la que ya está hecha vale <see cref="NoHay"/>).</summary>
            public byte Parada(int i) => i == 0 ? a : i == 1 ? b : c;
            public void Hecha(int i) { if (i == 0) a = NoHay; else if (i == 1) b = NoHay; else c = NoHay; }
            public int Quedan => (a != NoHay ? 1 : 0) + (b != NoHay ? 1 : 0) + (c != NoHay ? 1 : 0);
            internal float tVida, tGolpe;
        }
        public class Cuenta { public int id, garaje; public ushort euros; public byte entregas, /** lo que lleva puesto: 1 loco, 2 gigante, 4 escudo, 8 imán, 16 doble */ estado; }
        public struct Suceso { public byte n; public Que que; public byte sitio, tipo, nota, persona, pieza; public int de; public ushort euros; public byte segundos; }

        public readonly List<Encargo> Todos = new List<Encargo>(); public readonly List<Cuenta> Cuentas = new List<Cuenta>(); readonly List<Suceso> sucesos = new List<Suceso>();
        public int Euros { get; private set; }
        public int Entregas { get; private set; }
        public int Perdidas { get; private set; }
        public bool CentroCaido { get; private set; }
        ushort semilla; byte siguienteId, siguienteSuceso = 1;
        public Ciudad.Hora Hora => (Ciudad.Hora)(semilla % 4);
        public ushort Semilla => semilla;

        /// <summary>¿Se está en la ciudad? También al acabar, mientras se enseña el resultado.</summary>
        public static bool Activo { get { var gp = GestorPartida.Instancia; return Instancia && gp && gp.EsReparto && gp.Fase != GestorPartida.Estado.Menu && Instancia.semilla != 0; } }
        /// <summary>Dos en el mismo teclado comparten el número de la partida: el segundo lleva el suyo aparte.</summary>
        public static int Id(Jugador j) => j.IdPartida + (j.red ? 0 : j.numeroLocal * 1000 * (j.IdPartida == j.numeroLocal ? 0 : 1));
        public static Jugador DeId(int id) { foreach (var j in Jugador.Todos) if (j && Id(j) == id) return j; return null; }
        public Encargo De(Jugador j) { if (!j) return null; int id = Id(j); for (int i = 0; i < Todos.Count; i++) if (Todos[i].de == id) return Todos[i]; return null; }
        public Cuenta CuentaDe(int id) { for (int i = 0; i < Cuentas.Count; i++) if (Cuentas[i].id == id) return Cuentas[i]; var c = new Cuenta { id = id }; Cuentas.Add(c); return c; }
        /// <summary>Entre más de dos cobran todos lo mismo, pero no todo de cada uno.</summary>
        public int Paga() { int n = Mathf.Max(1, Cuentas.Count); return Mathf.RoundToInt(Euros * (n > 2 ? 2f / n : 1)); }
        public static int Record => PlayerPrefs.GetInt("Taller.reparto.mejor", 0);
        public bool EsMejor { get; private set; }
        static Ciudad.Sitio S(int i) => Ciudad.Instancia.sitios[i];

        public static void Crear()
        {
            if (FindAnyObjectByType<Reparto>(FindObjectsInactive.Include)) return;
            var go = new GameObject("Reparto por la ciudad"); go.transform.position = new Vector3(0, -42f, 0); go.AddComponent<Reparto>(); go.AddComponent<CentroPatasArriba>(); go.AddComponent<RepartoIntro>(); go.AddComponent<MusicaReparto>();   // fuera de la vista: no es un mueble
        }
        protected override void Awake() { Instancia = this; GetComponent<BoxCollider>().enabled = false; }   // sin la base: ni mesa, ni marco, ni cartel
        void OnDestroy() { if (Instancia == this) Instancia = null; if (puesta) Ciudad.Salir(); }

        // ================================================================ empezar
        bool cobrado, puesta; ushort colocada; float proximaCaida, tRelleno; int caidas;
        public void Configurar()
        {
            Todos.Clear(); Cuentas.Clear(); sucesos.Clear(); Capsulas.Clear(); Moviles.Clear(); proximoRival = 20; proximoOro = 48; tCapsula = 1; ultimoLoco.Clear(); Euros = Entregas = Perdidas = caidas = 0; CentroCaido = cobrado = EsMejor = false; proximaCaida = 38; ushort antes = semilla; do semilla = (ushort)Random.Range(1, 65535); while (semilla % 4 == antes % 4);
            if (PideHora >= 0) semilla = (ushort)(semilla / 4 * 4 + PideHora + 4); Ciudad.Levantar();
        }
        /// <summary>Los repartos que se han empezado desde que se abrió el juego (las teclas solo se enseñan en los primeros).</summary>
        public static int Rondas { get; private set; }
        /// <summary>Para las pruebas y las fotos: fija la hora del día.</summary>
        public static int PideHora = -1;

        /// <summary>Levanta la ciudad y pone a cada uno al volante de la suya, en el patio del taller.</summary>
        void Preparar()
        {
            var c = Ciudad.Levantar();
            if (colocada != semilla)
            {
                colocada = semilla; Rondas++; Recoger(); c.Recomponer(); c.Entrar(Hora); puesta = true; Efectos.Limpiar(); Huellas.Limpiar(); Ciudad.Reloj = 0; visto = siguienteSuceso; propinas.Clear(); QuitarVistas(); RepartoGaraje.Hechos.Clear(); RepartoGaraje.AlConseguir = r => Avisos.Add(new Aviso { titulo = "¡Reto conseguido!", icono = r.icono, euros = r.premio, color = Tema.Hex(0xB58CFF), dura = 1.8f }); foreach (var f in Furgo.Todas.ToList()) if (f && !f.DeCine) { Furgo.Todas.Remove(f); Destroy(f.gameObject); }
                if (GetComponent<CentroPatasArriba>() is CentroPatasArriba cp) cp.Montar();
            }
            var orden = Jugador.Todos.Where(j => j && j.isActiveAndEnabled && (!j.red || j.red.IsSpawned)).OrderBy(Id).ToList();
            for (int i = 0; i < orden.Count; i++)
            {
                var j = orden[i]; var f = Furgo.De(j); if (f) { f.Pintar(ColorJugador.De(j)); continue; }
                f = Furgo.Crear(j, ColorJugador.De(j)); if (j.EsPropio) { Escuchar(f); f.paquete = -1; Garajes(0); f.Colocar(Ciudad.Salida(i % 6), Ciudad.GiroSalida); } else f.Colocar(Ciudad.ALocal(j.transform.position), j.transform.eulerAngles.y);
            }
        }
        void Quitar()
        {
            if (!puesta) return; puesta = false; colocada = 0; semilla = 0; Todos.Clear(); QuitarCamiones(); foreach (var f in Furgo.Todas.ToList()) if (f && !f.DeCine) Destroy(f.gameObject); Recoger(); if (GetComponent<CentroPatasArriba>() is CentroPatasArriba cp) cp.Quitar(); Ciudad.Salir(); if (Ciudad.Instancia) Ciudad.Instancia.gameObject.SetActive(false); Huellas.Limpiar();
        }

        void Update()
        {
            var gp = GestorPartida.Instancia; if (!gp || !gp.EsReparto || gp.Fase == GestorPartida.Estado.Menu) { Quitar(); return; }
            if (semilla == 0) return; Preparar(); float dt = Time.deltaTime;
            // los coches van con el reloj de la partida, para que estén en el mismo sitio en todos los ordenadores
            float meta = gp.Fase == GestorPartida.Estado.CuentaAtras ? -gp.CuentaAtrasRestante : gp.Aguantado; if (gp.Fase == GestorPartida.Estado.Fin) Ciudad.Reloj += dt; else if (Mathf.Abs(meta - Ciudad.Reloj) > 1.5f) Ciudad.Reloj = meta; else Ciudad.Reloj += dt + (meta - Ciudad.Reloj) * Mathf.Min(1, dt * 2);
            if (gp.Fase == GestorPartida.Estado.Fin) { Cobrar(); Garajes(dt); VerCamiones(dt); VerCapsulas(); Gente(this); Zonas(null); foreach (var x in flechas.Values) if (x.r) x.r.enabled = false; return; }
            if (gp.Fase == GestorPartida.Estado.CuentaAtras) cobrado = false;
            if (Red.Simula) { if (gp.Jugando) { Llevar(gp, dt); PonerCapsulas(dt); MandarCamiones(gp, dt); } else if (gp.Fase == GestorPartida.Estado.CuentaAtras && Todos.Count == 0) Rellenar(true); }
            Garajes(dt); Contar(); VerCamiones(dt); VerCapsulas(); MisPropinas(gp, dt); Zonas(this); Gente(this); Huellas.Subir(); foreach (var x in flechas) if (x.Value.r && x.Value.r.enabled && CentroPatasArriba.EscenaDe(x.Key)) x.Value.r.enabled = false;
        }
        void Cobrar()
        {
            Huellas.Subir(); if (cobrado) return; cobrado = true; foreach (var f in Furgo.Todas) if (f) f.tLoco = f.tGigante = f.tEscudo = f.tIman = f.tOver = f.tDoble = 0; Progreso.Dinero += Paga(); foreach (var f in Furgo.Todas) if (f && f.Mia && !f.DeCine) { RepartoGaraje.Anotar(RepartoGaraje.R.Euros, CuentaDe(Id(f.j)).euros); RepartoGaraje.Anotar(RepartoGaraje.R.Tiempo, (int)GestorPartida.Instancia.Aguantado); } XpAntes = RepartoGaraje.Xp; XpGanado = Mathf.RoundToInt(Paga() * 0.5f) + 12 * Entregas / Cuantos; RepartoGaraje.SumarXp(XpGanado); RecordAntes = Record; if (Euros > Record && Cuentas.Count <= 2) { EsMejor = true; PlayerPrefs.SetInt("Taller.reparto.mejor", Euros); }
            if (Nota(Euros) == 4) Logros.Conseguir(Logros.Id.Repartidor); PlayerPrefs.Save();
        }

        // ================================================================ las reglas (anfitrión)
        void Anotar(Que q, int sitio, Encargo e, int euros = 0, float segundos = 0, int nota = 0, int de = Nadie, int tipo = 0)
        {
            sucesos.Add(new Suceso { n = siguienteSuceso, que = q, sitio = (byte)sitio, tipo = (byte)(e != null ? (int)e.tipo : tipo), nota = (byte)nota, persona = e != null ? e.persona : (byte)0, pieza = e != null ? e.pieza : (byte)0, de = de, euros = (ushort)Mathf.Clamp(euros, 0, 65535), segundos = (byte)Mathf.Clamp(Mathf.RoundToInt(segundos), 0, 255) });
            siguienteSuceso = (byte)(siguienteSuceso == 255 ? 1 : siguienteSuceso + 1); if (sucesos.Count > 10) sucesos.RemoveAt(0);
        }
        int Cuantos => Mathf.Max(1, Cuentas.Count);
        /// <summary>Los segundos que da algo: cada vez menos, y repartidos cuando se es más gente.</summary>
        float Da(float s) => s * Mathf.Max(0.42f, 1 - 0.034f * Entregas / Cuantos) / (0.25f + 0.75f * Cuantos);
        /// <summary>Con el doble dinero puesto, lo que cobra vale por dos.</summary>
        int Doble(int id, int e) => (CuentaDe(id).estado & 16) != 0 ? e * 2 : e;
        void Gana(int de, int euros, bool entrega) { Euros += euros; if (entrega) Entregas++; if (de == Nadie) return; var c = CuentaDe(de); c.euros = (ushort)Mathf.Min(65535, c.euros + euros); if (entrega && c.entregas < 255) c.entregas++; }

        void Llevar(GestorPartida gp, float dt)
        {
            for (int i = Cuentas.Count - 1; i >= 0; i--) if (!DeId(Cuentas[i].id)) Cuentas.RemoveAt(i); foreach (var f in Furgo.Todas) if (f && f.j) CuentaDe(Id(f.j));
            for (int i = Todos.Count - 1; i >= 0; i--)
            {
                var e = Todos[i]; e.tVida += dt; if (!e.Libre && !DeId(e.de)) e.de = Nadie; if (e.tipo == Tipo.Centro) continue; e.queda -= dt; if (e.queda > 0) continue;
                if (!e.Libre) { Perdidas++; Anotar(e.tipo == Tipo.Bomba ? Que.Explota : Que.Perdido, e.origen, e, de: e.de); } else if (e.tipo == Tipo.Averia && e.hecho > 0.05f) { e.queda = 6; continue; }
                Todos.RemoveAt(i);
            }
            foreach (var f in Furgo.Todas)
            {
                if (!f || !f.j || f.aire || f.Rapidez > Parado) continue; int id = Id(f.j); var lleva = De(f.j);
                if (lleva != null) { for (int k = 0; k < 3; k++) { byte s = lleva.Parada(k); if (s != NoHay && Junto(f, s)) { Entregar(gp, f, lleva, k); break; } } }
                for (int i = Todos.Count - 1; i >= 0; i--)
                {
                    var e = Todos[i]; if (!e.Libre || !Junto(f, e.origen)) continue;
                    if (e.tipo == Tipo.Averia) { e.hecho += dt * 0.075f; if (e.hecho >= 1) Arreglada(gp, e, id); }
                    else if (lleva == null && e.tVida > 0.4f) { Recoger(gp, e, id); lleva = e; }
                }
            }
            // el centro de datos se cae a los 38 segundos o a la tercera entrega, y luego cada seis
            proximaCaida -= dt; if (!CentroCaido && Furgo.Todas.Count > 0 && (proximaCaida <= 0 || caidas == 0 && Entregas >= 3)) SeCae();
            tRelleno -= dt; if (tRelleno <= 0) { tRelleno = 0.8f; Rellenar(false); }
        }
        static bool Junto(Furgo f, int s) { var c = S(s); float r = c.clase == Ciudad.Clase.Centro ? 6.5f : c.clase == Ciudad.Clase.Taller ? 6f : Cerca; return Mathf.Abs(f.pos.y - c.parada.y) < 1.6f && (new Vector2(c.parada.x, c.parada.z) - f.Plano).sqrMagnitude < r * r; }

        void Recoger(GestorPartida gp, Encargo e, int id)
        {
            e.de = id; float metros = Recorrido(e); e.total = e.queda = e.tipo == Tipo.Centro ? 0 : (9 + metros / 6.2f) * (e.tipo == Tipo.Vip ? 0.74f : e.tipo == Tipo.Bomba ? 0.6f : 1); float s = Da(3.5f + Mathf.Min(metros, 160) / 15); gp.DarTiempo(s); Anotar(Que.Recogido, e.origen, e, 0, s, 0, id);
        }
        /// <summary>Los metros por calles que hay que hacer para llevarlo todo.</summary>
        static float Recorrido(Encargo e) { float m = 0; int p = e.origen; for (int k = 0; k < 3; k++) { int q = e.Parada(k); if (q == NoHay) continue; m += Ciudad.Distancia(P(p), P(q)); p = q; } return m; }
        static Vector2 P(int s) { var c = S(s); return new Vector2(c.parada.x, c.parada.z); }

        void Entregar(GestorPartida gp, Furgo f, Encargo e, int k)
        {
            int s = e.Parada(k), id = e.de; float m = Ciudad.Distancia(P(e.origen), P(s));
            if (e.tipo == Tipo.Centro) { int eu = Doble(id, 90 + 15 * Mathf.Min(caidas, 6)); float g = Da(20) + CentroPatasArriba.Dura; Gana(id, eu, true); gp.DarTiempo(g); Todos.Remove(e); CentroCaido = false; proximaCaida = 75; Anotar(Que.Levantado, s, e, eu, g, 2, id); return; }
            int nota = e.Paciencia > 0.52f ? 2 : e.Paciencia > 0.24f ? 1 : 0; float extra = nota == 2 ? 1.6f : nota == 1 ? 1.3f : 1;
            if (e.tipo == Tipo.Triple)
            {
                int eu = Doble(id, Mathf.RoundToInt(13 * extra)); float g = Da(5); e.Hecha(k); bool fin = e.Quedan == 0; if (fin) { eu += Doble(id, 16); g += Da(4); Todos.Remove(e); }
                Gana(id, eu, fin); gp.DarTiempo(g); Anotar(fin ? Que.Entregado : Que.Parada, s, e, eu, g, nota, id); return;
            }
            // el frágil paga por llegar entero; la batería hinchada, por atreverse
            bool entero = e.tipo == Tipo.Fragil && e.hecho < 0.05f; float por = e.tipo == Tipo.Vip ? 2 : e.tipo == Tipo.Bomba ? 2.6f : e.tipo == Tipo.Fragil ? (entero ? 2.2f : e.hecho < 0.5f ? 1.4f : 1) : 1; if (entero) nota |= 8;
            int euros = Doble(id, Mathf.RoundToInt((11 + m * 0.12f) * extra * por)); float da = Da(8.5f + (nota & 3) * 2 + (e.tipo == Tipo.Bomba ? 3 : 0)); Todos.Remove(e); Gana(id, euros, true); gp.DarTiempo(da); Anotar(Que.Entregado, s, e, euros, da, nota, id);
        }
        void Arreglada(GestorPartida gp, Encargo e, int id) { int eu = Doble(id, 24 + 4 * Mathf.Min(4, e.cual % 5)); float g = Da(13); Todos.Remove(e); Gana(id, eu, true); gp.DarTiempo(g); Anotar(Que.Arreglado, e.origen, e, eu, g, 1, id); }

        void SeCae()
        {
            CentroCaido = true; caidas++; for (int i = Todos.Count - 1; i >= 0; i--) if (Todos[i].Libre && S(Todos[i].origen).clase == Ciudad.Clase.Taller) Todos.RemoveAt(i);
            var e = Nuevo(Tipo.Centro, Ciudad.Instancia.taller.indice); e.a = (byte)Ciudad.Instancia.centro.indice; e.persona = 0; Anotar(Que.SeCae, e.a, e);
        }
        Encargo Nuevo(Tipo t, int origen) { siguienteId++; var e = new Encargo { id = siguienteId, tipo = t, origen = (byte)origen, persona = (byte)Random.Range(0, Personajes.Cantidad), pieza = (byte)Random.Range(0, 250), cual = (byte)Random.Range(0, 250) }; Todos.Add(e); return e; }

        bool Ocupado(int s) { foreach (var e in Todos) if (e.origen == s || e.a == s || e.b == s || e.c == s) return true; return false; }
        /// <summary>Un sitio libre que no quede ni pegado ni en la otra punta.</summary>
        int Buscar(Vector2 cerca, float min, float max, bool taller = false)
        {
            int mejor = -1; float nota = 1e9f; var l = Ciudad.Instancia.sitios;
            for (int k = 0; k < 14; k++)
            {
                int i = Random.Range(0, l.Count); if (Ocupado(i) || l[i].clase == Ciudad.Clase.Centro || l[i].clase == Ciudad.Clase.Taller && (!taller || CentroCaido)) continue;
                float d = Ciudad.Distancia(cerca, P(i)), malo = d < min ? (min - d) * 3 : d > max ? d - max : 0; malo += Random.Range(0f, 12f); foreach (var e in Todos) if (e.Libre && Ciudad.Distancia(P(e.origen), P(i)) < 16) malo += 25; if (malo < nota) { nota = malo; mejor = i; }
            }
            return mejor;
        }
        void Rellenar(bool deGolpe)
        {
            if (!Ciudad.Instancia) return; int n = Mathf.Max(1, Furgo.Todas.Count), tope = Mathf.Min(9, 3 + n), libres = Todos.Count(e => e.Libre && e.tipo != Tipo.Centro); Vector2 yo = Furgo.Todas.Count > 0 ? Furgo.Todas[Random.Range(0, Furgo.Todas.Count)].Plano : new Vector2(-21, -9);
            while (libres < tope)
            {
                int averias = Todos.Count(e => e.tipo == Tipo.Averia), triples = Todos.Count(e => e.tipo == Tipo.Triple), vips = Todos.Count(e => e.tipo == Tipo.Vip), fragiles = Todos.Count(e => e.tipo == Tipo.Fragil), bombas = Todos.Count(e => e.tipo == Tipo.Bomba), van = Entregas / Mathf.Max(1, n);
                var t = averias == 0 || averias < tope / 3 && Random.value < 0.3f ? Tipo.Averia : vips == 0 && van >= 2 && Random.value < 0.22f ? Tipo.Vip : triples == 0 && van >= 1 && Random.value < 0.25f ? Tipo.Triple : bombas == 0 && van >= 1 && Random.value < 0.24f ? Tipo.Bomba : fragiles == 0 && van >= 1 && Random.value < 0.3f ? Tipo.Fragil : Tipo.Pieza;
                // siempre hay uno cerca de alguien
                int o = Buscar(yo, 12, libres == 0 ? 45 : 95); if (o < 0) break; var e = Nuevo(t, o); e.tVida = deGolpe ? 1 : 0; e.total = e.queda = Random.Range(45f, 75f);
                if (t != Tipo.Averia) { e.a = (byte)Dest(o, 45, 95 + 12 * Mathf.Min(6, van)); if (t == Tipo.Triple) { e.b = (byte)Dest(e.a, 25, 60); e.c = (byte)Dest(e.b, 25, 60); } if (e.a == NoHay || t == Tipo.Triple && (e.b == NoHay || e.c == NoHay)) { Todos.Remove(e); break; } }
                libres++; if (!deGolpe) break;
            }
            int Dest(int desde, float a, float b) { int s = Buscar(P(desde), a, b, true); return s < 0 ? NoHay : s; }
        }

        // ================================================================ lo que pide quien conduce
        /// <summary>El nivel de antes de cobrar y lo que se ha sumado, para la barra del final.</summary>
        public int XpAntes { get; private set; } public int XpGanado { get; private set; } public int RecordAntes { get; private set; }
        float tGaraje;
        /// <summary>Viste cada furgoneta con lo suyo. Las mejoras son las mejores del equipo; a las de los demás se les pone lo que lleven en marcha.</summary>
        void Garajes(float dt)
        {
            foreach (var c in Cuentas) { var j = DeId(c.id); var f = j ? Furgo.De(j) : null; if (!f || f.Mia) continue; if ((c.estado & 1) != 0) f.tLoco = 0.4f; if ((c.estado & 2) != 0) f.tGigante = 0.4f; if ((c.estado & 4) != 0) f.tEscudo = 0.4f; if ((c.estado & 8) != 0) f.tIman = 0.4f; if (f.paquete != c.garaje) { f.paquete = c.garaje; RepartoGaraje.Vestir(f, c.garaje); } }
            if (dt > 0 && (tGaraje -= dt) > 0) return; tGaraje = 0.6f; int mio = RepartoGaraje.Paquete(); int Mejor(int m) { int n = RepartoGaraje.NivelEn(mio, m); foreach (var c in Cuentas) n = Mathf.Max(n, RepartoGaraje.NivelEn(c.garaje, m)); return n; } int a = Mejor(0), b = Mejor(1), d = Mejor(2), e = Mejor(3);
            foreach (var f in Furgo.Todas.ToArray()) { if (!f || !f.Mia || f.DeCine) continue; RepartoGaraje.Trucar(f, a, b, d, e); if (f.paquete != mio) { f.paquete = mio; RepartoGaraje.Vestir(f, mio); } if (dt > 0 && CuentaDe(Id(f.j)).garaje != mio) Pide(f.j, Red.Accion.Garaje, mio); }
        }
        /// <summary>Lo de quien conduce va al anfitrión: propinas y golpes de llave.</summary>
        void Pide(Jugador j, Red.Accion a, int v) { if (j.red && j.red.IsOwner && Red.EsCliente) j.red.Pedir(a, v); else Ejecutar(j, a, v); }
        readonly Dictionary<int, float> ultimaPropina = new Dictionary<int, float>(), ultimoLoco = new Dictionary<int, float>();
        public void Ejecutar(Jugador j, Red.Accion a, int v)
        {
            var gp = GestorPartida.Instancia; if (!gp || !gp.EsReparto) return; int id = Id(j); if (a == Red.Accion.Garaje) { CuentaDe(id).garaje = v; return; } if (!gp.Jugando) return;
            if (a == Red.Accion.Propina) { if (ultimaPropina.TryGetValue(id, out float t) && Time.time - t < 0.3f) return; ultimaPropina[id] = Time.time; Gana(id, Mathf.Clamp(v, 0, TopePropina), false); }
            else if (a == Red.Accion.Llave) { var f = Furgo.De(j); if (f) foreach (var e in Todos) if (e.tipo == Tipo.Averia && Junto(f, e.origen)) { e.hecho = Mathf.Clamp01(e.hecho + (v > 0 ? 0.34f : -0.08f)); if (e.hecho >= 1) Arreglada(gp, e, id); break; } }
            else if (a == Red.Accion.Bocina) { var f = Furgo.De(j); GestorSonido.Instancia?.Tocar(f ? f.Claxon : GestorSonido.Sonido.Bocina, j.transform.position + Vector3.up); }
            else if (a == Red.Accion.Estado) CuentaDe(id).estado = (byte)v;
            else if (a == Red.Accion.Capsula) { for (int i = 0; i < Capsulas.Count; i++) if (Capsulas[i].id == v) { int t = Capsulas[i].tipo; Capsulas.RemoveAt(i); tCapsula = Mathf.Max(tCapsula, 2.5f); float s = 0; if ((Poder)t == Poder.Tiempo) { s = Da(10); gp.DarTiempo(s); } Anotar(Que.Potencia, 0, null, 0, s, 0, id, t); break; } }
            else if (a == Red.Accion.Loco) { if (ultimoLoco.TryGetValue(id, out float t) && Time.time - t < 7) return; ultimoLoco[id] = Time.time; float s = Da(6); gp.DarTiempo(s); Anotar(Que.Loco, 0, null, 0, s, 0, id); }
            else if (a == Red.Accion.Golpazo) { var e = De(j); if (e == null || e.tipo != Tipo.Fragil || Time.time - e.tGolpe < 0.9f) return; e.tGolpe = Time.time; e.hecho += 0.34f; if (e.hecho < 0.99f) { Anotar(Que.Rajado, e.origen, e, de: id); return; } Todos.Remove(e); Perdidas++; Anotar(Que.Roto, e.origen, e, de: id); }
            else if (a == Red.Accion.Embiste) Golpear(gp, id, v, (CuentaDe(id).estado & 7) != 0);
        }

        // ================================================================ red
        public override void EscribirRed(FastBufferWriter w)
        {
            w.WriteValueSafe(semilla); w.WriteValueSafe(Euros); w.WriteValueSafe((byte)Mathf.Min(255, Entregas)); w.WriteValueSafe((byte)Mathf.Min(255, Perdidas)); w.WriteValueSafe(CentroCaido); w.WriteValueSafe((byte)Todos.Count);
            foreach (var e in Todos) { w.WriteValueSafe(e.id); w.WriteValueSafe((byte)e.tipo); w.WriteValueSafe(e.origen); w.WriteValueSafe(e.a); w.WriteValueSafe(e.b); w.WriteValueSafe(e.c); w.WriteValueSafe(e.pieza); w.WriteValueSafe(e.persona); w.WriteValueSafe(e.cual); w.WriteValueSafe(e.de); w.WriteValueSafe((ushort)Mathf.Clamp(e.queda * 20, 0, 65535)); w.WriteValueSafe((ushort)Mathf.Clamp(e.total * 20, 0, 65535)); w.WriteValueSafe((byte)(e.hecho * 255)); }
            w.WriteValueSafe((byte)Cuentas.Count); foreach (var c in Cuentas) { w.WriteValueSafe(c.id); w.WriteValueSafe(c.euros); w.WriteValueSafe(c.entregas); w.WriteValueSafe(c.estado); w.WriteValueSafe(c.garaje); }
            w.WriteValueSafe((byte)Capsulas.Count); foreach (var c in Capsulas) { w.WriteValueSafe(c.id); w.WriteValueSafe(c.tipo); w.WriteValueSafe(c.punto); }
            w.WriteValueSafe((byte)Moviles.Count); foreach (var m in Moviles) { w.WriteValueSafe(m.id); w.WriteValueSafe(m.clase); w.WriteValueSafe(m.a); w.WriteValueSafe(m.b); w.WriteValueSafe(m.vida); w.WriteValueSafe(m.carga); w.WriteValueSafe(m.empieza); }
            w.WriteValueSafe(siguienteSuceso); w.WriteValueSafe((byte)sucesos.Count); foreach (var s in sucesos) { w.WriteValueSafe(s.n); w.WriteValueSafe((byte)s.que); w.WriteValueSafe(s.sitio); w.WriteValueSafe(s.tipo); w.WriteValueSafe(s.nota); w.WriteValueSafe(s.persona); w.WriteValueSafe(s.pieza); w.WriteValueSafe(s.de); w.WriteValueSafe(s.euros); w.WriteValueSafe(s.segundos); }
        }
        public override void LeerRed(FastBufferReader r)
        {
            r.ReadValueSafe(out ushort se); r.ReadValueSafe(out int eu); r.ReadValueSafe(out byte en); r.ReadValueSafe(out byte pe); r.ReadValueSafe(out bool ca); r.ReadValueSafe(out byte n);
            if (se != semilla) { semilla = se; cobrado = EsMejor = false; } Euros = eu; Entregas = en; Perdidas = pe; CentroCaido = ca;
            while (Todos.Count > n) Todos.RemoveAt(Todos.Count - 1); while (Todos.Count < n) Todos.Add(new Encargo());
            for (int i = 0; i < n; i++) { var e = Todos[i]; r.ReadValueSafe(out e.id); r.ReadValueSafe(out byte t); e.tipo = (Tipo)t; r.ReadValueSafe(out e.origen); r.ReadValueSafe(out e.a); r.ReadValueSafe(out e.b); r.ReadValueSafe(out e.c); r.ReadValueSafe(out e.pieza); r.ReadValueSafe(out e.persona); r.ReadValueSafe(out e.cual); r.ReadValueSafe(out e.de); r.ReadValueSafe(out ushort q); r.ReadValueSafe(out ushort to); r.ReadValueSafe(out byte h); e.queda = q / 20f; e.total = to / 20f; e.hecho = h / 255f; }
            r.ReadValueSafe(out byte m); while (Cuentas.Count > m) Cuentas.RemoveAt(Cuentas.Count - 1); while (Cuentas.Count < m) Cuentas.Add(new Cuenta()); for (int i = 0; i < m; i++) { var c = Cuentas[i]; r.ReadValueSafe(out c.id); r.ReadValueSafe(out c.euros); r.ReadValueSafe(out c.entregas); r.ReadValueSafe(out c.estado); r.ReadValueSafe(out c.garaje); }
            r.ReadValueSafe(out byte nc); while (Capsulas.Count > nc) Capsulas.RemoveAt(Capsulas.Count - 1); while (Capsulas.Count < nc) Capsulas.Add(new Capsula()); for (int i = 0; i < nc; i++) { var c = Capsulas[i]; r.ReadValueSafe(out c.id); r.ReadValueSafe(out c.tipo); r.ReadValueSafe(out c.punto); }
            r.ReadValueSafe(out byte nm); while (Moviles.Count > nm) Moviles.RemoveAt(Moviles.Count - 1); while (Moviles.Count < nm) Moviles.Add(new Movil()); for (int i = 0; i < nm; i++) { var x = Moviles[i]; r.ReadValueSafe(out x.id); r.ReadValueSafe(out x.clase); r.ReadValueSafe(out x.a); r.ReadValueSafe(out x.b); r.ReadValueSafe(out x.vida); r.ReadValueSafe(out x.carga); r.ReadValueSafe(out x.empieza); }
            r.ReadValueSafe(out siguienteSuceso); r.ReadValueSafe(out byte k); sucesos.Clear(); for (int i = 0; i < k; i++) { var s = new Suceso(); r.ReadValueSafe(out s.n); r.ReadValueSafe(out byte q); s.que = (Que)q; r.ReadValueSafe(out s.sitio); r.ReadValueSafe(out s.tipo); r.ReadValueSafe(out s.nota); r.ReadValueSafe(out s.persona); r.ReadValueSafe(out s.pieza); r.ReadValueSafe(out s.de); r.ReadValueSafe(out s.euros); r.ReadValueSafe(out s.segundos); sucesos.Add(s); }
        }
    }
}
