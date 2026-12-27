using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>Lo que se ve y se oye del reparto en cada ordenador: propinas de quien conduce, avisos, cajas que vuelan, zonas, flecha y clientes.</summary>
    public partial class Reparto
    {
        // ---------------------------------------------------------------- arreglar averías
        public const float MediaZona = 0.13f;
        /// <summary>La avería que tiene delante esta furgoneta, parada.</summary>
        public Encargo AveriaDe(Furgo f) { if (!f || f.aire || f.Rapidez > Parado * 1.3f) return null; for (int i = 0; i < Todos.Count; i++) if (Todos[i].tipo == Tipo.Averia && Junto(f, Todos[i].origen)) return Todos[i]; return null; }
        public static float Aguja(Racha r) => Mathf.PingPong(r.aguja, 1);
        /// <summary>Un golpe de llave: si la aguja está en lo verde, adelanta un tercio.</summary>
        public void Llave(Jugador j)
        {
            var f = Furgo.De(j); var r = RachaDe(f); var e = AveriaDe(f); if (r == null || e == null || r.fallo > 0) return; bool bien = Mathf.Abs(Aguja(r) - r.zona) <= MediaZona + 0.015f; var p = Ciudad.AlMundo(S(e.origen).cliente + Vector3.up);
            if (bien) { Suena(GestorSonido.Sonido.Clonc, p); Efectos.Chispas(p, Vector3.up * 2, 14); r.zona = Mathf.Repeat(r.zona + Random.Range(0.25f, 0.5f) - 0.2f, 0.62f) + 0.2f; } else { Suena(GestorSonido.Sonido.Chispa, p); Efectos.Chispas(p, Vector3.up * 3, 30, 1.4f); r.fallo = 0.55f; f.Agita(0.25f); }
            Pide(j, Red.Accion.Llave, bien ? 1 : 0);
        }
        public void Bocina(Jugador j) => Pide(j, Red.Accion.Bocina, 0);

        // ================================================================ lo que va contando el anfitrión
        public class Globo { public Vector3 p; public string texto, icono; public Color color; public float t; }
        /// <summary>El aviso de en medio: lo que se acaba de entregar, cómo de rápido y cuánto suma.</summary>
        public class Aviso { public string titulo, icono; public int euros, segundos; public Color color; public float t, dura = 1.7f; public Furgo f; }
        public readonly List<Globo> Globos = new List<Globo>(); public readonly List<Aviso> Avisos = new List<Aviso>();
        /// <summary>Segundos que se acaban de sumar al reloj, para el «+8» que salta a su lado.</summary>
        public int SumaReloj { get; private set; } public float TSuma { get; private set; } = 9;
        byte visto;
        static byte Sig(byte n) => (byte)(n == 255 ? 1 : n + 1);
        public static readonly string[] Prisas = { "Entregado", "¡Bien!", "¡Rapidísimo!" };

        void Contar()
        {
            float dt = Time.deltaTime; TSuma += dt; for (int i = Globos.Count - 1; i >= 0; i--) if ((Globos[i].t += dt) > 1.5f) Globos.RemoveAt(i); if (Avisos.Count > 0 && (Avisos[0].t += dt) > Avisos[0].dura * (Avisos.Count > 1 ? 0.6f : 1)) Avisos.RemoveAt(0);
            for (int i = 0; i < sucesos.Count; i++) if ((sbyte)(sucesos[i].n - visto) >= 0) { visto = Sig(sucesos[i].n); try { Cuenta1(sucesos[i]); } catch (System.Exception ex) { Debug.LogException(ex); } }
            Volar(dt);
        }
        void Cuenta1(Suceso s)
        {
            var si = S(s.sitio); var t = (Tipo)s.tipo; var j = s.de == Nadie ? null : DeId(s.de); var f = j ? Furgo.De(j) : null; bool mio = f && f.Mia; Vector3 cli = Ciudad.AlMundo(si.cliente + Vector3.up * 1.1f); var col = ColorDe(t); if (s.segundos > 0) { SumaReloj = s.segundos; TSuma = 0; }
            Vector3 Dentro() => f ? f.transform.position - f.transform.forward * 1.7f + Vector3.up * 1.3f : cli;
            void Avisa(string titulo, string icono, Color c, float dura = 1.7f) { if (mio) Avisos.Add(new Aviso { titulo = titulo, icono = icono, euros = s.euros, segundos = s.segundos, color = c, f = f, dura = dura }); else if (f && s.euros > 0) Globos.Add(new Globo { p = f.transform.position + Vector3.up * 3, icono = icono, texto = $"+{s.euros} €", color = c }); }
            switch (s.que)
            {
                case Que.Recogido:
                    if (mio) { Pista(f); Cargado(f, 0.1f); } if (f) f.AbrirPuertas(1.1f); int n = t == Tipo.Triple ? 3 : 1; for (int i = 0; i < n; i++) Lanzar(cli, Dentro, t, 0.55f, i * 0.16f); Suena(GestorSonido.Sonido.Coger, cli); Contento(s.sitio, 1.6f); if (mio) { Avisa(t == Tipo.Vip ? "¡Encargo VIP!" : t == Tipo.Triple ? "Tres paradas" : t == Tipo.Centro ? "¡Al centro de datos!" : t == Tipo.Fragil ? "¡Cuidado, es frágil!" : t == Tipo.Bomba ? "¡Batería a punto de explotar!" : "¡A repartir!", IconoDeTipo(t), col, 1.3f); if (t == Tipo.Centro) Suena(GestorSonido.Sonido.Tension); } break;
                case Que.Entregado: case Que.Parada:
                    int nota = s.nota & 3; if (mio) { Pista(s.que == Que.Parada ? f : null, f); Cargado(f, s.que == Que.Parada ? 0.1f : 0.17f); if (s.que == Que.Entregado) { RepartoGaraje.Anotar(RepartoGaraje.R.Entregas); if (nota == 2) RepartoGaraje.Anotar(RepartoGaraje.R.Rapidas); if (t == Tipo.Bomba) RepartoGaraje.Anotar(RepartoGaraje.R.Bombas); if ((s.nota & 8) != 0) RepartoGaraje.Anotar(RepartoGaraje.R.Fragiles); } }
                    if (f) { f.AbrirPuertas(0.9f); var de = Dentro(); Lanzar(de, () => cli, t, 0.5f, 0.05f); } Contento(s.sitio, 2.6f); Suena(GestorSonido.Sonido.Mision, cli); Efectos.Destello(cli + Vector3.up, 3, new Color(1f, 0.85f, 0.45f)); Avisa(s.que == Que.Parada ? "¡Otra más!" : (s.nota & 8) != 0 ? "¡Sin un rasguño!" : Prisas[Mathf.Clamp(nota, 0, 2)], nota == 2 ? "rayo" : "hecho", nota == 2 ? Tema.Ok : Tema.Acento); if (mio) LanzarBilletes(cli, f, Mathf.Clamp(s.euros / 6, 3, 12)); break;
                case Que.Arreglado:
                    Contento(s.sitio, 2.6f); Suena(GestorSonido.Sonido.Reparado, cli); Efectos.Chispas(cli, Vector3.up * 3, 24); Efectos.Destello(cli, 3.5f, new Color(0.5f, 1f, 0.7f)); Arregla(s.sitio); Avisa("¡Arreglado!", "llave", Tema.Ok); if (mio) { Cargado(f, 0.17f); RepartoGaraje.Anotar(RepartoGaraje.R.Averias); LanzarBilletes(cli, f, 5); } break;
                case Que.Perdido: if (mio) { Pista(null, f); Suena(GestorSonido.Sonido.Trombon); Avisa("Se ha cansado de esperar", "cruz", Tema.Peligro, 2); } break;
                case Que.SeCae: Suena(GestorSonido.Sonido.Bum); Suena(GestorSonido.Sonido.Tension); Avisos.Add(new Aviso { titulo = "¡Se ha caído el centro de datos!", icono = "servidor", color = Tema.Peligro, dura = 3 }); break;
                case Que.Levantado:
                    if (f) { f.AbrirPuertas(1.2f); Lanzar(Dentro(), () => cli, t, 0.6f, 0.05f); } Suena(GestorSonido.Sonido.Logro); Avisos.Add(new Aviso { titulo = "¡Centro de datos en marcha!", icono = "servidor", euros = s.euros, segundos = s.segundos, color = Tema.Ok, dura = 2.6f }); if (mio) { Pista(null, f); Cargado(f, 0.3f); RepartoGaraje.Anotar(RepartoGaraje.R.Centro); RepartoGaraje.Anotar(RepartoGaraje.R.Entregas); } if (GetComponent<CentroPatasArriba>() is CentroPatasArriba cp) cp.Arreglado(f); break;
                // ---- lo que pasa por la calle
                case Que.Aparece:
                    bool oro = s.tipo == Oro; Suena(GestorSonido.Sonido.Bocina); Suena(oro ? GestorSonido.Sonido.PowerCae : GestorSonido.Sonido.Tension); Avisos.Add(new Aviso { titulo = oro ? "¡Furgón de oro! ¡A por él!" : "¡Que viene la competencia!", icono = oro ? "moneda" : "patata", color = oro ? Tema.Hex(0xFFC83C) : Tema.Peligro, dura = 1.7f }); break;
                case Que.Robado: Efectos.Polvo(cli, Vector3.up * 2, 14, new Color(0.9f, 0.9f, 0.88f, 0.5f), 1.4f); Suena(GestorSonido.Sonido.Error); Globos.Add(new Globo { p = cli + Vector3.up * 2, icono = "patata", texto = Idioma.T("¡Robado!"), color = Tema.Peligro }); Avisos.Add(new Aviso { titulo = "¡Te han robado un encargo!", icono = "patata", color = Tema.Peligro, dura = 1.2f }); break;
                case Que.Golpeado: case Que.Tumbado:
                    bool tumbado = s.que == Que.Tumbado, deOro = s.tipo == Oro; Ciudad.Auto cam = null; foreach (var x in camiones) if (tumbado ? x.Key == s.nota : x.Value.t && x.Value.t.GetComponent<MeshFilter>().sharedMesh == mOro == deOro) cam = x.Value; if (cam == null || !cam.t) break; var pc = cam.t.position + Vector3.up * 2.4f; if (!tumbado) { if (s.euros > 0 && f) Globos.Add(new Globo { p = pc + Vector3.up, icono = "moneda", texto = $"+{s.euros} €", color = Tema.Acento }); break; }
                    Suena(GestorSonido.Sonido.Bum, pc); Efectos.Destello(pc, 6, new Color(1f, 0.75f, 0.3f)); Efectos.Fuego(pc, 1.2f, 20, 1.4f); Efectos.Humo(pc, Vector3.up * 3, 12, new Color(0.25f, 0.25f, 0.26f, 0.5f), 2.2f); var va = f ? new Vector3(f.vel.x, 0, f.vel.y) : cam.t.forward * 8; if (va.magnitude < 12) va = va.normalized * 12; Ciudad.Instancia.LanzarAuto(cam, va, f);
                    if (f) for (int i = 0; i < (deOro ? 22 : 8); i++) LanzarMoneda(pc, f, i * 0.035f); Avisa(deOro ? "¡Reventado!" : "¡Competencia fuera!", deOro ? "moneda" : "patata", deOro ? Tema.Hex(0xFFC83C) : Tema.Ok, 1.6f); if (mio) { Cargado(f, 0.25f); if (deOro) RepartoGaraje.Anotar(RepartoGaraje.R.Oro); } Suena(GestorSonido.Sonido.Logro); break;
                case Que.Potencia: if (mio && s.tipo == (int)Poder.Tiempo) Avisa("Ctrl + Z", "reloj", ColorPoder(s.tipo), 1.2f); else if (f && !mio) Globos.Add(new Globo { p = f.transform.position + Vector3.up * 3, icono = IconosPoder[Mathf.Clamp(s.tipo, 0, 5)], texto = Idioma.T(Poderes[Mathf.Clamp(s.tipo, 0, 5)]), color = ColorPoder(s.tipo) }); break;
                case Que.Loco: if (f && !mio) { Globos.Add(new Globo { p = f.transform.position + Vector3.up * 3, icono = "llama", texto = Idioma.T("¡MODO LOCO!"), color = Tema.Hex(0xFF6A2B) }); Suena(GestorSonido.Sonido.PowerUp, f.transform.position); } break;
                case Que.Rajado: if (f) { Efectos.Trozos(Dentro(), Vector3.up * 3, 10, new Color(0.7f, 0.88f, 0.95f)); Suena(GestorSonido.Sonido.Chispa, f.transform.position); if (mio) Avisa("¡Crac! Ve con cuidado", "fragil", Tema.Peligro, 1.1f); } break;
                case Que.Roto: if (f) { Efectos.Trozos(Dentro(), Vector3.up * 4, 26, new Color(0.7f, 0.88f, 0.95f)); if (mio) { Pista(null, f); Suena(GestorSonido.Sonido.Trombon); Avisa("Se ha hecho añicos", "fragil", Tema.Peligro, 1.8f); } } break;
                case Que.Explota:
                    if (f) { var b = Dentro(); Suena(GestorSonido.Sonido.Bum, b); Efectos.Destello(b, 7, new Color(1f, 0.6f, 0.25f)); Efectos.Fuego(b, 1.4f, 30, 1.7f); Efectos.Humo(b, Vector3.up * 3.4f, 16, new Color(0.14f, 0.14f, 0.15f, 0.6f), 2.6f, 2.4f); Efectos.Chispas(b, Vector3.up * 7, 40, 1.5f); f.AbrirPuertas(2.2f); if (mio) { Pista(null, f); f.Revienta(); Avisa("¡Ha explotado!", "bomba", Tema.Peligro, 1.8f); if (RachaDe(f) is Racha ra) Romper(ra); } } break;
            }
        }
        readonly List<Vector2> pista = new List<Vector2>();
        /// <summary>Monedas por el camino hasta la siguiente parada (sin furgoneta, se quitan las que hubiera).</summary>
        void Pista(Furgo f, Furgo quita = null) { var c = Ciudad.Instancia; if (!f) { if (quita) c.QuitarMigas(quita); return; } int d = Destino(f, out bool lleva); if (!lleva || d < 0) { c.QuitarMigas(f); return; } Ciudad.Ruta(f.Plano, P(d), S(d).clase == Ciudad.Clase.Aparcamiento ? new Vector2(-44, -34.6f) : (Vector2?)null, pista); c.Migas(f, pista); }
        /// <summary>Cargar y entregar no corta la cadena, y suma turbo y locura.</summary>
        void Cargado(Furgo f, float locura) { var r = RachaDe(f); if (r == null) return; if (r.combo > 0) r.hasta = Mathf.Max(r.hasta, Time.time + DuraCombo + 1.5f); f.Llena(0.5f); SumaLoco(r, locura); }
        /// <summary>El cliente paga: las monedas vuelan a la furgoneta.</summary>
        void LanzarBilletes(Vector3 de, Furgo f, int n) { for (int i = 0; i < n; i++) LanzarMoneda(de + Vector3.up * 0.4f, f, 0.15f + i * 0.045f); }
        public static Color ColorDe(Tipo t) => t == Tipo.Pieza ? Tema.Hex(0xF2B134) : t == Tipo.Averia ? Tema.Hex(0xF0673A) : t == Tipo.Triple ? Tema.Hex(0x5CC1EE) : t == Tipo.Vip ? Tema.Hex(0xF27FA6) : t == Tipo.Fragil ? Tema.Hex(0xA6E9F2) : t == Tipo.Bomba ? Tema.Hex(0xFF5A2B) : Tema.Hex(0xE8412F);
        public static string IconoDeTipo(Tipo t) => t == Tipo.Pieza ? "caja" : t == Tipo.Averia ? "llave" : t == Tipo.Triple ? "clon" : t == Tipo.Vip ? "corona" : t == Tipo.Fragil ? "fragil" : t == Tipo.Bomba ? "bomba" : "servidor";
        /// <summary>La pieza que se lleva, de las de verdad del juego (sale su foto en la tarjeta).</summary>
        public static ObjetoDef Pieza(Encargo e)
        {
            if (piezas == null) { var gp = GestorPartida.Instancia; piezas = new List<ObjetoDef>(); foreach (var n in new[] { "RAM", "SSD con SO", "Fuente", "Ventilador", "Cable RJ45", "Batería", "Bobina de cable", "Portátil de diagnóstico", "Filtro", "Servidor nuevo", "Patata PC" }) for (int i = 0; i < 300; i++) { var d = gp.ObjetoPorIndice(i); if (!d) break; if (d.nombre == n) { piezas.Add(d); break; } } }
            if (piezas.Count == 0) return null; if (e.tipo == Tipo.Centro) return piezas.FirstOrDefault(d => d.nombre == "Servidor nuevo") ?? piezas[0]; return piezas[e.pieza % piezas.Count];
        }
        static List<ObjetoDef> piezas;

        // ---------------------------------------------------------------- cajas por el aire
        class Vuelo { public Transform t; public Vector3 a; public System.Func<Vector3> b; public float s, dura, escala = 1.25f, alto = 1.9f; public Vector3 giro; }
        readonly List<Vuelo> vuelos = new List<Vuelo>(); readonly List<Transform> cajas = new List<Transform>(); static Mesh mCaja, mServidor; Transform trastos;
        Transform Trastos { get { if (!trastos) { trastos = new GameObject("Reparto").transform; trastos.position = Ciudad.Centro; } return trastos; } }
        /// <summary>Caja de cartón con su precinto y su icono; la del centro de datos, un servidor con lucecitas.</summary>
        public static Mesh Caja(bool servidor)
        {
            if (servidor)
            {
                if (mServidor) return mServidor; var s = new Malla(); s.E(0).P(0).Caja(Vector3.zero, new Vector3(0.95f, 0.42f, 0.8f), new Color(0.15f, 0.17f, 0.20f), new Color(0.22f, 0.24f, 0.28f), true); for (int i = 0; i < 3; i++) s.E(0).Caja(new Vector3(-0.12f, -0.12f + i * 0.12f, 0.405f), new Vector3(0.6f, 0.08f, 0.02f), new Color(0.32f, 0.35f, 0.40f)).E(Malla.Brilla).Caja(new Vector3(0.36f, -0.12f + i * 0.12f, 0.41f), new Vector3(0.05f, 0.05f, 0.02f), new Color(0.3f, 1f, 0.5f));
                s.E(0).Caja(new Vector3(0, 0, 0), new Vector3(1.0f, 0.10f, 0.12f), new Color(0.86f, 0.55f, 0.16f)); return mServidor = s.Hacer("Servidor para llevar");
            }
            if (mCaja) return mCaja; var m = new Malla(); Color c = new Color(0.74f, 0.55f, 0.34f), t = new Color(0.90f, 0.82f, 0.62f); m.E(0).P(0).Caja(Vector3.zero, new Vector3(0.62f, 0.46f, 0.5f), c, c * 1.08f, true).Caja(new Vector3(0, 0, 0), new Vector3(0.14f, 0.468f, 0.508f), t, t, true); Ciudad.Imagen(m, new Vector3(-0.17f, 0, 0.256f), Vector3.forward, 0.2f, 0.2f, CiudadLetras.Icono("caja"), new Color(0.20f, 0.16f, 0.12f), 17, 0); return mCaja = m.Hacer("Caja de reparto");
        }
        void Lanzar(Vector3 a, System.Func<Vector3> b, Tipo t, float dura, float espera)
        {
            Transform c = null; foreach (var x in cajas) if (!x.gameObject.activeSelf) { c = x; break; } if (!c) { c = Malla.Copia(Caja(false), Trastos, Vector3.zero, Quaternion.identity).transform; cajas.Add(c); } c.GetComponent<MeshFilter>().sharedMesh = Caja(t == Tipo.Centro); c.gameObject.SetActive(true); c.position = a; c.localScale = Vector3.zero;
            vuelos.Add(new Vuelo { t = c, a = a, b = b, s = -espera, dura = dura, giro = new Vector3(Random.Range(200, 420), Random.Range(-200, 200), 0) });
        }
        void Volar(float dt)
        {
            for (int i = vuelos.Count - 1; i >= 0; i--)
            {
                var v = vuelos[i]; v.s += dt; if (v.s < 0) continue; float k = v.s / v.dura; if (k >= 1) { v.t.gameObject.SetActive(false); vuelos.RemoveAt(i); continue; } var p = Vector3.Lerp(v.a, v.b(), k); p.y += Mathf.Sin(k * Mathf.PI) * v.alto; v.t.position = p; v.t.rotation = Quaternion.Euler(v.giro * v.s); v.t.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(k * 8, (1 - k) * 5 + 0.35f)) * v.escala;
            }
        }

        // ================================================================ zonas de luz en el suelo
        class Zona { public GameObject go; public Renderer r; public int sitio; public Color color; public bool usada, meta; public float t; }
        readonly List<Zona> zonas = new List<Zona>(); static Mesh mZona; static MaterialPropertyBlock mpb;
        /// <summary>Un aro en el suelo, una pared baja de luz y una columna que se ve desde lejos. Blanco: el color lo pone cada una.</summary>
        static Mesh MZona()
        {
            if (mZona) return mZona; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); const int N = 40;
            void Tira(float r0, float y0, float a0, float r1, float y1, float a1) { int b = v.Count; for (int i = 0; i <= N; i++) { float g = i * Mathf.PI * 2 / N; var d = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); v.Add(d * r0 + Vector3.up * y0); v.Add(d * r1 + Vector3.up * y1); c.Add(new Color(1, 1, 1, a0)); c.Add(new Color(1, 1, 1, a1)); if (i < N) { int k = b + i * 2; t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); } } }
            Tira(1, 0, 0.95f, 0.90f, 0, 0.95f); Tira(0.90f, 0, 0.30f, 0.0f, 0, 0.04f); Tira(1, 0, 0.55f, 1, 1.5f, 0); Tira(0.23f, 0, 0.34f, 0.23f, 13, 0.20f); Tira(0.23f, 13, 0.20f, 0.23f, 34, 0);
            mZona = new Mesh { name = "Zona" }; mZona.SetVertices(v); mZona.SetColors(c); mZona.SetTriangles(t, 0); mZona.RecalculateBounds(); return mZona;
        }
        Zona LaZona(int sitio)
        {
            Zona libre = null; foreach (var z in zonas) { if (z.usada && z.sitio == sitio) return z; if (!z.usada) libre ??= z; }
            if (libre == null) { var g = new GameObject("Zona"); g.transform.SetParent(Trastos, false); g.AddComponent<MeshFilter>().sharedMesh = MZona(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Efectos.Transparente; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; libre = new Zona { go = g, r = r }; zonas.Add(libre); }
            libre.sitio = sitio; libre.usada = true; libre.t = 0; libre.color = Color.clear; var s = S(sitio); libre.go.transform.localPosition = new Vector3(s.parada.x, s.parada.y < 1 ? 0.18f : s.parada.y + 0.07f, s.parada.z); libre.go.SetActive(true); return libre;
        }
        readonly HashSet<int> toca = new HashSet<int>();
        void Zonas(Reparto con)
        {
            toca.Clear();
            if (con)
            {
                bool todosLlenos = true, alguno = false; foreach (var f in Furgo.Todas) if (f && f.Mia) { alguno = true; if (De(f.j) == null) todosLlenos = false; }
                void Marca(int s, Color c, bool meta) { toca.Add(s); var z = LaZona(s); z.meta |= meta; if (z.color == c) return; z.color = c; (mpb ??= new MaterialPropertyBlock()).SetColor("_Color", c); z.r.SetPropertyBlock(mpb); }
                foreach (var z in zonas) z.meta = false;
                foreach (var e in Todos)
                {
                    if (e.Libre) { if (!alguno || !todosLlenos || e.tipo == Tipo.Averia || e.tipo == Tipo.Centro) Marca(e.origen, ColorDe(e.tipo), false); }
                    else { var j = DeId(e.de); if (j && j.EsPropio) for (int k = 0; k < 3; k++) if (e.Parada(k) != NoHay) Marca(e.Parada(k), Tema.Hex(0x5BE08A, S(e.Parada(k)).clase == Ciudad.Clase.Centro ? 0.42f : 1), true); }
                }
            }
            foreach (var z in zonas)
            {
                if (!z.usada) continue; bool sigue = toca.Contains(z.sitio); z.t = Mathf.MoveTowards(z.t, sigue ? 1 : 0, Time.deltaTime * 4); if (!sigue && z.t <= 0) { z.usada = false; z.go.SetActive(false); continue; }
                var s = S(z.sitio); float r = (s.clase == Ciudad.Clase.Centro ? 6f : s.clase == Ciudad.Clase.Taller ? 5.5f : Cerca) * (1 + 0.035f * Mathf.Sin(Time.time * 5)) * Mathf.SmoothStep(0, 1, z.t); z.go.transform.localScale = new Vector3(r, 0.8f + 0.2f * z.t, r);
            }
        }

        // ================================================================ la flecha
        readonly Dictionary<Furgo, (Renderer r, List<Vector2> ruta, float t, int meta, float giro)> flechas = new Dictionary<Furgo, (Renderer, List<Vector2>, float, int, float)>(); static Mesh mFlecha;
        static Mesh MFlecha()
        {
            if (mFlecha) return mFlecha; var m = new Malla(); Color a = Color.white, l = new Color(0.62f, 0.62f, 0.62f), b = new Color(0.36f, 0.36f, 0.36f); float g = 0.17f; m.E(Malla.Brilla).P(1);
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z); var pts = new[] { new Vector2(0, 1.15f), new Vector2(0.88f, 0.16f), new Vector2(0.38f, 0.16f), new Vector2(0.38f, -0.95f), new Vector2(-0.38f, -0.95f), new Vector2(-0.38f, 0.16f), new Vector2(-0.88f, 0.16f) };
            void Tapa(float y, Color c, float k) { m.Tri(P(-0.88f * k, y, 0.16f), P(0, y, 1.15f * k), P(0.88f * k, y, 0.16f), c); m.Cuad(P(-0.38f * k, y, -0.95f * k), P(-0.38f * k, y, 0.16f), P(0.38f * k, y, 0.16f), P(0.38f * k, y, -0.95f * k), c); }
            Tapa(g, a, 0.86f); m.E(Malla.Brilla).P(1);
            for (int i = 0; i < 7; i++) { var p = pts[i]; var q = pts[(i + 1) % 7]; Vector3 p0 = P(p.x, -g, p.y), q0 = P(q.x, -g, q.y), p1 = P(p.x * 0.86f, g, Mathf.Abs(p.y - 0.16f) < 0.01f ? 0.16f : p.y * 0.86f), q1 = P(q.x * 0.86f, g, Mathf.Abs(q.y - 0.16f) < 0.01f ? 0.16f : q.y * 0.86f); m.Cuad(q0, q1, p1, p0, Color.Lerp(l, b, 0.5f + 0.5f * Mathf.Sin(i * 1.9f))); m.Cuad(p0, p1, q1, q0, Color.Lerp(l, b, 0.5f + 0.5f * Mathf.Sin(i * 1.9f))); }
            return mFlecha = m.Hacer("Flecha");
        }
        /// <summary>Adónde le toca ir: lo que lleva (la parada más cercana), o el encargo libre más cercano. -1, a ninguna parte.</summary>
        public int Destino(Furgo f, out bool llevando)
        {
            var e = De(f.j); llevando = e != null; int m = -1; float d = 1e9f; if (e != null) { for (int k = 0; k < 3; k++) if (e.Parada(k) != NoHay) { float q = Ciudad.Distancia(f.Plano, P(e.Parada(k))); if (q < d) { d = q; m = e.Parada(k); } } return m; }
            foreach (var x in Todos) if (x.Libre) { float q = Ciudad.Distancia(f.Plano, P(x.origen)) - (x.tipo == Tipo.Centro ? 60 : x.tipo == Tipo.Vip ? 20 : 0); if (q < d) { d = q; m = x.origen; } } return m;
        }
        /// <summary>El camino por las calles hasta donde le toca (lo pinta el mapa). Vacío si no hay adónde ir.</summary>
        public List<Vector2> RutaDe(Furgo f) => flechas.TryGetValue(f, out var x) && x.meta >= 0 ? x.ruta : null;
        /// <summary>Se llama con la cámara ya en su sitio: la flecha va delante de ella, tumbada hacia quien mira.</summary>
        public void Flecha(Furgo f, Camera cam, bool cenital)
        {
            if (!flechas.TryGetValue(f, out var x)) { var r = Malla.Copia(MFlecha(), Trastos, Vector3.zero, Quaternion.identity, false); x = (r, new List<Vector2>(), 0, -1, 0); }
            x.t -= Time.deltaTime; bool lleva = De(f.j) != null; if (x.t <= 0) { x.t = 0.2f; x.meta = Destino(f, out lleva); if (x.meta >= 0) Ciudad.Ruta(f.Plano, P(x.meta), S(x.meta).clase == Ciudad.Clase.Aparcamiento ? new Vector2(-44, -34.6f) : (Vector2?)null, x.ruta); }
            bool ver = x.meta >= 0 && GestorPartida.Instancia.Jugando && !CentroPatasArriba.EscenaDe(f); if (x.r.enabled != ver) x.r.enabled = ver;
            if (ver)
            {
                // el punto del camino que queda unos metros por delante
                var a = f.Plano; float falta = 15; var meta = P(x.meta); for (int i = 1; i < x.ruta.Count; i++) { var q = x.ruta[i]; float d = (q - a).magnitude; if (d >= falta) { meta = Vector2.Lerp(a, q, falta / Mathf.Max(0.01f, d)); break; } falta -= d; a = q; meta = q; } float total = (P(x.meta) - f.Plano).magnitude; if (total < 17) meta = P(x.meta);
                var v = meta - f.Plano; float g = v.sqrMagnitude > 0.5f ? Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg : x.giro; x.giro = Mathf.LerpAngle(x.giro, g, 1 - Mathf.Exp(-9 * Time.deltaTime)); var t = x.r.transform; float bote = Mathf.Sin(Time.time * 6); var c = lleva ? Tema.Hex(0x5BE08A) : ColorDe(TipoEn(x.meta)); if (total < 40) c = Color.Lerp(c, Color.white, 0.25f + 0.25f * bote); Malla.Pintar(x.r, c);
                if (cenital) { t.SetPositionAndRotation(f.transform.position + Quaternion.Euler(0, x.giro, 0) * Vector3.forward * (5.4f + 0.3f * bote) + Vector3.up * 2.4f, Quaternion.Euler(0, x.giro, 0)); t.localScale = Vector3.one * 1.9f; }
                else { var ct = cam.transform; float alto = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 6; t.position = ct.position + ct.forward * 6 + ct.up * (alto * 0.62f + 0.05f * bote); float rel = Mathf.DeltaAngle(ct.eulerAngles.y, x.giro); t.rotation = ct.rotation * Quaternion.Euler(-64, 0, 0) * Quaternion.Euler(0, rel, 0); t.localScale = Vector3.one * (lleva ? 0.70f : 0.62f) * (alto / 3.4f); }
            }
            flechas[f] = x;
        }
        Tipo TipoEn(int sitio) { foreach (var e in Todos) if (e.Libre && e.origen == sitio) return e.tipo; return Tipo.Pieza; }

        // ================================================================ los clientes y las averías
        class Persona { public Actor a; public int sitio, persona; public float adios, t, giro; public bool usado, roto; public Transform cosa; public Renderer rCosa; public int cual; public float humo; }
        readonly List<Persona> gente = new List<Persona>(); readonly List<Actor> banquillo = new List<Actor>(); const int MaxGente = 6; float tGente;
        static readonly Mesh[] averiados = new Mesh[3];
        /// <summary>Lo que se estropea en la calle: el armario de la fibra, un cajero y una pantalla de anuncios, los dos con pantallazo azul.</summary>
        static Mesh Averiado(int n)
        {
            if (averiados[n]) return averiados[n]; var m = new Malla(); Color v = new Color(0.36f, 0.46f, 0.40f), o = new Color(0.10f, 0.12f, 0.13f); m.P(0);
            if (n == 0)
            {
                m.E(0).Caja(new Vector3(0, 0.75f, -0.1f), new Vector3(1.3f, 1.4f, 0.5f), v, v * 1.15f).Caja(new Vector3(0, 0.05f, -0.1f), new Vector3(1.4f, 0.1f, 0.6f), new Color(0.6f, 0.6f, 0.58f)).Caja(new Vector3(0, 0.78f, 0.152f), new Vector3(1.12f, 1.14f, 0.02f), o); m.En(new Vector3(0.62f, 0.78f, 0.17f), 118).Caja(new Vector3(-0.31f, 0, 0), new Vector3(0.62f, 1.24f, 0.05f), v * 1.05f).En(new Vector3(-0.62f, 0.78f, 0.17f), -128).Caja(new Vector3(0.31f, 0, 0), new Vector3(0.62f, 1.24f, 0.05f), v * 1.05f).En(Vector3.zero, 0);
                for (int i = 0; i < 4; i++) { m.E(0).Caja(new Vector3(0, 0.40f + i * 0.25f, 0.18f), new Vector3(0.98f, 0.13f, 0.05f), new Color(0.30f, 0.33f, 0.36f)); for (int k = 0; k < 7; k++) m.E(k % 3 == i % 3 ? 19 : Malla.Brilla).Caja(new Vector3(-0.42f + k * 0.14f, 0.40f + i * 0.25f, 0.21f), new Vector3(0.05f, 0.05f, 0.02f), k % 3 == i % 3 ? new Color(1f, 0.2f, 0.12f) : new Color(0.3f, 0.3f, 0.32f)); }
                var ca = new[] { new Color(0.9f, 0.7f, 0.15f), new Color(0.2f, 0.5f, 0.8f), new Color(0.8f, 0.2f, 0.2f) }; for (int i = 0; i < 6; i++) { float x = -0.4f + i * 0.16f; m.E(0).Barra(new Vector3(x, 0.55f, 0.2f), new Vector3(x + 0.1f, 0.24f, 0.36f + i % 2 * 0.1f), 0.028f, ca[i % 3]).Barra(new Vector3(x + 0.1f, 0.24f, 0.36f + i % 2 * 0.1f), new Vector3(x + 0.2f, 0.03f, 0.62f), 0.028f, ca[i % 3]); }
            }
            else if (n == 1)
            {
                var az = new Color(0.14f, 0.36f, 0.42f); m.E(0).Caja(new Vector3(0, 1.0f, -0.15f), new Vector3(1.1f, 2.0f, 0.7f), az, az * 1.2f).Caja(new Vector3(0, 0.92f, 0.28f), new Vector3(0.96f, 0.12f, 0.3f), new Color(0.75f, 0.76f, 0.76f)).Caja(new Vector3(0, 1.92f, 0.24f), new Vector3(1.1f, 0.16f, 0.24f), az * 0.8f); Ciudad.Imagen(m, new Vector3(0, 1.42f, 0.206f), Vector3.forward, 0.86f, 0.56f, CiudadLetras.Cartel("bsod"), Color.white); Ciudad.Imagen(m, new Vector3(0, 0.45f, 0.206f), Vector3.forward, 0.42f, 0.42f, CiudadLetras.Icono("moneda"), az, 17, 0); for (int i = 0; i < 9; i++) m.E(0).Caja(new Vector3(-0.12f + i % 3 * 0.12f, 0.995f, 0.22f + i / 3 * 0.07f), new Vector3(0.08f, 0.03f, 0.05f), o);
            }
            else
            {
                m.E(0).Caja(new Vector3(0, 0.14f, 0), new Vector3(1.2f, 0.28f, 0.5f), new Color(0.5f, 0.5f, 0.5f)).Caja(new Vector3(0, 1.6f, 0), new Vector3(1.36f, 2.5f, 0.26f), o, new Color(0.3f, 0.32f, 0.34f)); foreach (int s in new[] { 1, -1 }) Ciudad.Imagen(m, new Vector3(0, 1.62f, 0.136f * s), Vector3.forward * s, 1.2f, 2.1f, CiudadLetras.Cartel("bsod"), Color.white);
            }
            return averiados[n] = m.Hacer("Avería " + n);
        }
        Persona EnSitio(int s) { foreach (var p in gente) if (p.usado && p.sitio == s) return p; return null; }
        void Contento(int sitio, float segundos) { var p = EnSitio(sitio); if (p == null || p.a == null) return; p.adios = segundos; p.a.Gesto("Celebrar", 0.12f); }
        void Arregla(int sitio) { var p = EnSitio(sitio); if (p != null) p.roto = false; }
        void Suelta(Persona p) { if (p.a != null) { p.a.Visible = false; banquillo.Add(p.a); p.a = null; } if (p.cosa) { Destroy(p.cosa.gameObject); p.cosa = null; } p.usado = false; }
        Persona Pon(int sitio, int persona, bool averia, int cual)
        {
            Persona p = null; foreach (var x in gente) if (!x.usado) { p = x; break; } if (p == null) { p = new Persona(); gente.Add(p); }
            var s = S(sitio); var frente = s.parada - s.cliente; frente.y = 0; float yaw = Quaternion.LookRotation(frente).eulerAngles.y; p.usado = true; p.sitio = sitio; p.persona = persona; p.adios = 0; p.t = 0; p.giro = yaw; p.roto = averia; p.cual = cual % 3;
            var a = banquillo.FirstOrDefault(x => x.quien == persona); if (a != null) banquillo.Remove(a); else a = new Actor(persona, Trastos, Color.white); a.Visible = true; a.Vestir(ColorJugador.Colores[(sitio * 3 + persona) % ColorJugador.Colores.Length]); var pos = s.cliente; if (averia) pos += Quaternion.Euler(0, yaw, 0) * new Vector3(1.35f, 0, 0.35f); a.t.localPosition = pos; a.t.localRotation = Quaternion.Euler(0, yaw, 0); a.Anda(0); p.a = a;
            if (averia) { p.rCosa = Malla.Copia(Averiado(p.cual), Trastos, s.cliente, Quaternion.Euler(0, yaw, 0)); p.cosa = p.rCosa.transform; } Efectos.Polvo(Ciudad.AlMundo(pos + Vector3.up * 0.5f), Vector3.up, 6, new Color(0.9f, 0.9f, 0.88f, 0.4f), 0.9f); return p;
        }
        static float Lejos(int s) { float d = 1e9f; foreach (var f in Furgo.Todas) if (f && f.Mia) d = Mathf.Min(d, (f.Plano - P(s)).sqrMagnitude); return d; }
        readonly List<(int s, Encargo e, float d)> quieren = new List<(int, Encargo, float)>();
        void Gente(Reparto con)
        {
            float dt = Time.deltaTime; if (!con) { foreach (var p in gente) if (p.usado) Suelta(p); return; } tGente -= dt;
            if (tGente <= 0)
            {
                tGente = 0.25f; quieren.Clear();
                foreach (var e in Todos)
                {
                    if (e.tipo == Tipo.Centro) continue; if (e.Libre) quieren.Add((e.origen, e, Lejos(e.origen))); else { var j = DeId(e.de); if (j && j.EsPropio) for (int k = 0; k < 3; k++) if (e.Parada(k) != NoHay && S(e.Parada(k)).clase != Ciudad.Clase.Centro) quieren.Add((e.Parada(k), e, Lejos(e.Parada(k)) * 0.4f)); }
                }
                quieren.Sort((a, b) => a.d.CompareTo(b.d));
                foreach (var p in gente) { if (!p.usado || p.adios > 0) continue; bool sigue = false; for (int i = 0; i < quieren.Count && i < MaxGente; i++) if (quieren[i].s == p.sitio && quieren[i].d < 78 * 78) sigue = true; if (!sigue) { Efectos.Polvo(p.a.t.position + Vector3.up * 0.6f, Vector3.up, 6, new Color(0.9f, 0.9f, 0.88f, 0.4f), 0.9f); Suelta(p); } }
                int hay = gente.Count(p => p.usado); for (int i = 0; i < quieren.Count && i < MaxGente && hay < MaxGente; i++) { var (s, e, d) = quieren[i]; if (d > 70 * 70 || EnSitio(s) != null) continue; Pon(s, (e.persona + (e.Libre ? 0 : s)) % Personajes.Cantidad, e.tipo == Tipo.Averia, e.cual); hay++; break; }   // de uno en uno: crear a alguien cuesta
            }
            foreach (var p in gente)
            {
                if (!p.usado) continue; p.t += dt; Furgo f = null; float d = 1e9f; foreach (var x in Furgo.Todas) if (x) { float q = (x.transform.position - p.a.t.position).sqrMagnitude; if (q < d) { d = q; f = x; } }
                if (p.adios > 0) { p.adios -= dt; if (p.adios <= 0) { Efectos.Polvo(p.a.t.position + Vector3.up * 0.6f, Vector3.up, 8, new Color(0.9f, 0.9f, 0.88f, 0.45f), 1); Suelta(p); continue; } }
                else if (d < 34 * 34) p.a.Gesto(p.roto && d < 9 * 9 ? "Moverse" : Bailes.Estado(7), 0.25f); else p.a.Anda(0);
                if (f && d < 40 * 40) { var v = f.transform.position - p.a.t.position; p.giro = Mathf.LerpAngle(p.giro, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-5 * dt)); p.a.t.localRotation = Quaternion.Euler(0, p.giro, 0); }
                if (p.cosa && p.roto && d < 60 * 60 && (p.humo -= dt) <= 0) { p.humo = 0.09f; var q = p.cosa.position + Vector3.up * (p.cual == 0 ? 1.45f : p.cual == 1 ? 2.0f : 2.85f); Efectos.Humo(q, Vector3.up * 1.6f, 1, new Color(0.16f, 0.16f, 0.17f, 0.5f), 0.9f, 1.5f); if (Random.value < 0.16f) Efectos.Chispas(p.cosa.position + p.cosa.forward * 0.3f + Vector3.up * Random.Range(0.5f, 1.4f), p.cosa.forward * 2 + Vector3.up * 1.5f, 9); }
            }
        }
        /// <summary>Al desmontar la ciudad: fuera los que quedan en el banquillo.</summary>
        void Recoger()
        {
            foreach (var p in gente) if (p.usado) Suelta(p); foreach (var a in banquillo) a.Quitar(); banquillo.Clear(); gente.Clear(); QuitarCamiones(); zonas.Clear(); flechas.Clear(); vuelos.Clear(); cajas.Clear(); propinas.Clear(); Globos.Clear(); Avisos.Clear(); if (trastos) Destroy(trastos.gameObject); trastos = null;
        }
    }
}
