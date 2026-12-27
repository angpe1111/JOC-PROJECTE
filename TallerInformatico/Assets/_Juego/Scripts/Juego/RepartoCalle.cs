using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Lo que aparece por la calle durante un reparto: los potenciadores (se cogen pasando por encima), la competencia, que va robando encargos,
    /// y el furgón de oro. El anfitrión decide qué sale y cuándo; por dónde van los camiones lo calcula cada ordenador con el reloj de la partida.
    /// </summary>
    public partial class Reparto
    {
        // ================================================================ potenciadores
        public enum Poder : byte { Overclock, Gigante, Iman, Tiempo, Doble, Escudo }
        public static readonly string[] Poderes = { "Overclock", "Modo 4K", "Imán", "Ctrl + Z", "Doble dinero", "Cortafuegos" };
        public static readonly string[] IconosPoder = { "turbo", "gigante", "iman", "reloj", "moneda", "escudo" };
        static readonly int[] coloresPoder = { 0x5BE08A, 0xB58CFF, 0xFF5A4C, 0x7FE7FF, 0xFFC83C, 0x4CA8FF };
        public static Color ColorPoder(int p) => Tema.Hex(coloresPoder[Mathf.Clamp(p, 0, 5)]);
        public static readonly float[] DuraPoder = { 5.5f, 9, 12, 0, 14, 11 };
        public class Capsula { public byte id, tipo, punto; internal float t; }
        public readonly List<Capsula> Capsulas = new List<Capsula>(); byte siguienteCapsula; float tCapsula;
        /// <summary>En mitad de cada tramo de calle.</summary>
        public const int Puntos = 31;
        public static Vector2 Punto(int i)
        {
            float[] X = Ciudad.CallesX, Z = Ciudad.CallesZ; if (i < 15) return new Vector2(X[i % 5], (Z[i / 5] + Z[i / 5 + 1]) / 2); i -= 15; return new Vector2((X[i / 4] + X[i / 4 + 1]) / 2, Z[i % 4]);
        }
        static float Alto(int punto) { var p = Punto(punto); return Ciudad.Instancia.Suelo(p.x, p.y); }

        void PonerCapsulas(float dt)
        {
            for (int i = Capsulas.Count - 1; i >= 0; i--) if ((Capsulas[i].t += dt) > 38) Capsulas.RemoveAt(i);
            if ((tCapsula -= dt) > 0) return; tCapsula = Capsulas.Count < 2 ? 1.5f : 4; int n = Mathf.Max(1, Furgo.Todas.Count); if (Capsulas.Count >= Mathf.Min(8, 3 + n)) return;
            for (int k = 0; k < 20; k++)
            {
                int p = Random.Range(0, Puntos); var q = Punto(p); bool vale = true; float cerca = 1e9f; foreach (var c in Capsulas) if (c.punto == p || (Punto(c.punto) - q).sqrMagnitude < 50 * 50) vale = false; foreach (var f in Furgo.Todas) if (f) cerca = Mathf.Min(cerca, (f.Plano - q).magnitude); if (!vale || cerca < 24 || cerca > 95) continue;
                int t = Random.Range(0, 6); foreach (var c in Capsulas) if (c.tipo == t) t = (t + Random.Range(1, 5)) % 6; siguienteCapsula++; Capsulas.Add(new Capsula { id = siguienteCapsula, tipo = (byte)t, punto = (byte)p }); return;
            }
        }
        /// <summary>Quien conduce pasa por encima: empieza a notarse ya, sin esperar al anfitrión.</summary>
        void Coge(Racha r, Capsula k)
        {
            idas.Add(k.id); var f = r.f; float s = DuraPoder[k.tipo]; switch ((Poder)k.tipo) { case Poder.Overclock: f.tOver = s; break; case Poder.Gigante: f.tGigante = s; break; case Poder.Iman: f.tIman = s; break; case Poder.Doble: f.tDoble = s; break; case Poder.Escudo: f.tEscudo = s; break; }
            var c = ColorPoder(k.tipo); var p = Punto(k.punto); var m = Ciudad.AlMundo(new Vector3(p.x, Alto(k.punto) + 1.6f, p.y)); Efectos.Destello(m, 4.5f, c); Efectos.Trozos(m, new Vector3(f.vel.x, 3, f.vel.y) * 0.6f, 14, c); Suena(GestorSonido.Sonido.PowerUp); f.Agita(0.25f); if (r.combo > 0) r.hasta = Time.time + DuraCombo; SumaLoco(r, 0.08f);
            if ((Poder)k.tipo != Poder.Tiempo) Avisos.Add(new Aviso { titulo = Poderes[k.tipo], icono = IconosPoder[k.tipo], color = c, dura = 1.1f, f = f }); RepartoGaraje.Anotar(RepartoGaraje.R.Poderes); Pide(f.j, Red.Accion.Capsula, k.id);
        }

        class VistaCapsula { public Transform t; public Renderer r, luz; public int id; public float nace; public bool usada; }
        readonly List<VistaCapsula> vistas = new List<VistaCapsula>(); static readonly Mesh[] mPoder = new Mesh[6];
        /// <summary>Una ficha gorda de color con su dibujo por las dos caras (la del imán, con un imán de verdad).</summary>
        static Mesh MPoder(int n)
        {
            if (mPoder[n]) return mPoder[n]; var m = new Malla(); var c = ColorPoder(n); var os = new Color(0.09f, 0.12f, 0.15f); foreach (int s in new[] { -1, 1 }) m.En(Vector3.zero, Quaternion.Euler(s * 90, 0, 0)).E(Malla.Brilla).P(0).Cil(Vector3.zero, 1.0f, 1.0f, 0.13f, 24, c * 0.9f, c, true).Cil(new Vector3(0, 0.13f, 0), 0.82f, 0.80f, 0.03f, 24, os, os); m.En(Vector3.zero);
            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; m.E(0).Caja(new Vector3(Mathf.Cos(a) * 1.02f, Mathf.Sin(a) * 1.02f, 0), new Vector3(0.13f, 0.13f, 0.2f), new Color(0.86f, 0.72f, 0.36f), null, true); }   // las patillas, como un chip
            string ic = n == 0 ? "rayo" : n == 1 ? "mover" : n == 3 ? "reloj" : n == 4 ? "moneda" : "escudo"; foreach (int s in new[] { -1, 1 }) if (n != 2) Ciudad.Imagen(m, new Vector3(0, 0, s * 0.175f), new Vector3(0, 0, s), 1.12f, 1.12f, CiudadLetras.Icono(ic), os, 17, 0);
                else for (int i = 0; i < 9; i++) { float a0 = Mathf.PI * i / 9, a1 = Mathf.PI * (i + 1.06f) / 9; m.E(Malla.Brilla).Barra(new Vector3(Mathf.Cos(a0) * 0.34f, Mathf.Sin(a0) * 0.34f + 0.08f, s * 0.2f), new Vector3(Mathf.Cos(a1) * 0.34f, Mathf.Sin(a1) * 0.34f + 0.08f, s * 0.2f), 0.2f, c); if (i < 2) m.Caja(new Vector3((i * 2 - 1) * 0.34f, -0.08f, s * 0.2f), new Vector3(0.2f, 0.32f, 0.2f), c, null, true).Caja(new Vector3((i * 2 - 1) * 0.34f, -0.32f, s * 0.2f), new Vector3(0.21f, 0.18f, 0.21f), Color.white, null, true); }
            return mPoder[n] = m.Hacer("Potenciador " + n);
        }
        void VerCapsulas()
        {
            foreach (var v in vistas) v.usada = false;
            foreach (var k in Capsulas)
            {
                if (idas.Contains(k.id)) continue; VistaCapsula v = null; foreach (var x in vistas) if (x.t && x.id == k.id) { v = x; break; }
                if (v == null)
                {
                    foreach (var x in vistas) if (x.id < 0) { v = x; break; } if (v == null) { v = new VistaCapsula(); vistas.Add(v); v.r = Malla.Copia(MPoder(k.tipo), Trastos, Vector3.zero, Quaternion.identity); v.t = v.r.transform; var g = new GameObject("Luz del potenciador"); g.transform.SetParent(Trastos, false); g.AddComponent<MeshFilter>().sharedMesh = MZona(); v.luz = g.AddComponent<MeshRenderer>(); v.luz.sharedMaterial = Efectos.Transparente; v.luz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; v.luz.receiveShadows = false; }
                    v.id = k.id; v.nace = Time.time; v.r.GetComponent<MeshFilter>().sharedMesh = MPoder(k.tipo); var p = Punto(k.punto); float y = Alto(k.punto); v.t.localPosition = new Vector3(p.x, y + 1.6f, p.y); v.luz.transform.localPosition = new Vector3(p.x, y + 0.12f, p.y); var c = ColorPoder(k.tipo); c.a = 0.85f; (mpb ??= new MaterialPropertyBlock()).SetColor("_Color", c); v.luz.SetPropertyBlock(mpb); v.r.enabled = v.luz.enabled = true;
                }
                v.usada = true; float s = Mathf.Clamp01((Time.time - v.nace) * 3), e = 1 - Mathf.Pow(1 - s, 3); v.t.localRotation = Quaternion.Euler(0, Time.time * 120, 0); v.t.localScale = Vector3.one * (e * (1 + 0.06f * Mathf.Sin(Time.time * 5 + k.id))); var q = v.t.localPosition; q.y = v.luz.transform.localPosition.y + 1.5f + 0.18f * Mathf.Sin(Time.time * 2.6f + k.id); v.t.localPosition = q; v.luz.transform.localScale = new Vector3(2.1f * e, 0.5f * e, 2.1f * e);
            }
            foreach (var v in vistas) if (!v.usada && v.id >= 0) { v.id = -1; v.r.enabled = v.luz.enabled = false; }
        }

        // ================================================================ la competencia y el furgón de oro
        public const int Rival = 0, Oro = 1, VidaRival = 3, VidaOro = 6; const float VelRival = 10.5f, VelOro = 12.5f;
        public class Movil { public byte id, clase, a, b, vida, carga; public float empieza; internal int hecha = -1; internal readonly List<Vector2> ruta = new List<Vector2>(); internal float largo, nace, tGolpe; public Vector2 pos; }
        public readonly List<Movil> Moviles = new List<Movil>(); byte siguienteMovil; float proximoRival, proximoOro; readonly Dictionary<int, Ciudad.Auto> camiones = new Dictionary<int, Ciudad.Auto>();
        static float Vel(Movil m) => m.clase == Rival ? VelRival : VelOro;
        Movil DeClase(int c) { foreach (var m in Moviles) if (m.clase == c) return m; return null; }
        void Trazar(Movil m) { int h = m.a * 256 + m.b; if (m.hecha == h) return; m.hecha = h; Ciudad.Ruta(P(m.a), P(m.b), null, m.ruta); m.largo = 0; for (int i = 1; i < m.ruta.Count; i++) m.largo += (m.ruta[i] - m.ruta[i - 1]).magnitude; }
        static Vector2 EnRuta(List<Vector2> r, float s) { for (int i = 1; i < r.Count; i++) { float d = (r[i] - r[i - 1]).magnitude; if (s <= d) return Vector2.Lerp(r[i - 1], r[i], d > 0.001f ? Mathf.Max(0, s) / d : 0); s -= d; } return r.Count > 0 ? r[r.Count - 1] : default; }

        /// <summary>Anfitrión: quién sale a la calle, adónde va y qué se lleva.</summary>
        void MandarCamiones(GestorPartida gp, float dt)
        {
            if (Furgo.Todas.Count == 0) return; proximoRival -= dt; proximoOro -= dt;
            if (proximoRival <= 0 && DeClase(Rival) == null) { proximoRival = 6; Sale(Rival); } if (proximoOro <= 0 && DeClase(Oro) == null) { proximoOro = 6; Sale(Oro); }
            for (int i = Moviles.Count - 1; i >= 0; i--)
            {
                var m = Moviles[i]; m.nace += dt; m.tGolpe -= dt; Trazar(m); if (Vel(m) * (Ciudad.Reloj - m.empieza) < m.largo) continue;
                if (m.clase == Rival) { Encargo e = null; foreach (var x in Todos) if (x.Libre && x.origen == m.b && Robable(x)) e = x; if (e != null) { Todos.Remove(e); m.carga++; Anotar(Que.Robado, m.b, e); } }
                int b = m.clase == Rival ? (m.carga >= 3 ? -1 : Presa(m.b)) : m.nace > 26 ? -1 : Lejano(m.b, 60, 150); if (b < 0) { if (m.clase == Rival) proximoRival = 26; else proximoOro = 48; Anotar(Que.SeVa, m.b, null, tipo: m.clase); Moviles.RemoveAt(i); continue; }
                m.a = m.b; m.b = (byte)b; m.empieza = Ciudad.Reloj + (m.clase == Rival ? 1.4f : 0.2f);
            }
        }
        static bool Robable(Encargo e) => e.tipo != Tipo.Averia && e.tipo != Tipo.Centro && S(e.origen).clase != Ciudad.Clase.Aparcamiento;
        void Sale(int clase)
        {
            var f = Furgo.Todas[Random.Range(0, Furgo.Todas.Count)]; if (!f) return; int a = -1; for (int k = 0; k < 20 && a < 0; k++) { int s = Random.Range(0, Ciudad.Instancia.sitios.Count); if (Valido(s) && Ciudad.Distancia(f.Plano, P(s)) is float d && d > (clase == Rival ? 55 : 45) && d < 130) a = s; } if (a < 0) return;
            int b = clase == Rival ? Presa(a) : Lejano(a, 60, 150); if (b < 0) return; siguienteMovil = (byte)(siguienteMovil % 250 + 1); Moviles.Add(new Movil { id = siguienteMovil, clase = (byte)clase, a = (byte)a, b = (byte)b, vida = (byte)(clase == Rival ? VidaRival : VidaOro), empieza = Ciudad.Reloj + 0.4f }); Anotar(Que.Aparece, a, null, tipo: clase);
        }
        static bool Valido(int s) { var c = S(s).clase; return c != Ciudad.Clase.Centro && c != Ciudad.Clase.Aparcamiento && c != Ciudad.Clase.Taller; }
        int Lejano(int desde, float min, float max) { for (int k = 0; k < 24; k++) { int s = Random.Range(0, Ciudad.Instancia.sitios.Count); if (!Valido(s) || s == desde) continue; float d = Ciudad.Distancia(P(desde), P(s)); if (d > min && d < max) return s; } return -1; }
        /// <summary>El encargo que va a robar: uno al que se pueda llegar antes que ella.</summary>
        int Presa(int desde) { int m = -1; float mejor = 1e9f; foreach (var e in Todos) { if (!e.Libre || !Robable(e) || e.origen == desde || e.tVida < 2) continue; float d = Mathf.Abs(Ciudad.Distancia(P(desde), P(e.origen)) - 90) + Random.Range(0f, 25f); if (d < mejor) { mejor = d; m = e.origen; } } return m; }

        static Mesh mPatata, mOro;
        static Mesh MPatata() { if (mPatata) return mPatata; var m = new Malla(); Furgo.Patata(m, Vector3.zero, 1.35f); return mPatata = m.Hacer("Patata de la competencia"); }
        /// <summary>El furgón de oro: blindado, con el portón abierto y las monedas asomando.</summary>
        static Mesh MOro()
        {
            if (mOro) return mOro; var m = new Malla(); Vector3 V(float x, float y, float z) => new Vector3(x, y, z); Color o = new Color(0.97f, 0.73f, 0.16f), os = new Color(0.70f, 0.47f, 0.08f), n = new Color(0.12f, 0.12f, 0.13f), vi = new Color(0.10f, 0.14f, 0.18f);
            m.E(Malla.Laca).P(0).Caja(V(0, 1.62f, -0.75f), V(2.2f, 2.1f, 3.9f), o, Color.Lerp(o, Color.white, 0.25f)).Perfil(new[] { new Vector2(1.2f, 0.55f), new Vector2(1.2f, 2.3f), new Vector2(2.1f, 2.3f), new Vector2(2.62f, 1.35f), new Vector2(2.85f, 1.2f), new Vector2(2.85f, 0.55f) }, -1.04f, 1.04f, o, o);
            foreach (float z in new[] { -2.6f, -1.4f, -0.2f, 1.1f }) m.E(0).Caja(V(0, 1.62f, z), V(2.26f, 2.14f, 0.1f), os); foreach (float y in new[] { 0.62f, 2.62f }) m.Caja(V(0, y, -0.75f), V(2.27f, 0.12f, 3.94f), os); m.Caja(V(0, 0.48f, 0.1f), V(1.9f, 0.3f, 5.2f), n).Caja(V(0, 0.62f, 2.95f), V(2.2f, 0.36f, 0.22f), n);
            foreach (int s in new[] { -1, 1 }) { Ciudad.Imagen(m, V(s * 1.115f, 1.66f, -0.8f), new Vector3(s, 0, 0), 1.7f, 1.7f, CiudadLetras.Icono("moneda"), os * 0.8f, 17, 0); m.E(Malla.Laca).Caja(V(s * 1.045f, 1.75f, 1.65f), V(0.02f, 0.5f, 0.7f), vi).E(Malla.DeNoche).Caja(V(s * 0.72f, 0.95f, 2.86f), V(0.34f, 0.18f, 0.05f), new Color(1, 0.96f, 0.84f)); }
            m.E(Malla.Laca).Cuad(V(0.94f, 1.40f, 2.61f), V(0.94f, 2.18f, 2.18f), V(-0.94f, 2.18f, 2.18f), V(-0.94f, 1.40f, 2.61f), vi); m.E(0).Caja(V(0, 1.6f, -2.72f), V(1.9f, 1.75f, 0.03f), n); for (int i = 0; i < 22; i++) { float a = i * 2.4f, r = 0.82f * Mathf.Sqrt((i % 11 + 1) / 11f); m.E(Malla.Brilla).Bola(V(Mathf.Cos(a) * r, 0.92f + Mathf.Abs(Mathf.Sin(a)) * r * 0.9f, -2.76f - i % 3 * 0.05f), V(0.17f, 0.17f, 0.06f), o * 0.85f, Color.Lerp(o, Color.white, 0.4f), 8, 5); }
            m.E(Malla.Mate); foreach (float z in new[] { -1.75f, 1.85f }) foreach (int s in new[] { -1, 1 }) m.Rueda(V(s * 0.98f, 0.45f, z), 0.45f, 0.26f, n, o); m.E(19).Bola(V(0, 2.52f, 1.55f), V(0.2f, 0.17f, 0.2f), new Color(1f, 0.55f, 0.1f), new Color(1f, 0.7f, 0.2f), 9, 6); return mOro = m.Hacer("Furgón de oro");
        }
        Ciudad.Auto Camion(Movil m)
        {
            if (camiones.TryGetValue(m.id, out var a) && a.t) return a; Renderer r;
            if (m.clase == Rival) { r = Malla.Copia(Ciudad.Coche(3), Trastos, Vector3.zero, Quaternion.identity); Malla.Pintar(r, new Color(0.80f, 0.13f, 0.10f)); Malla.Copia(MPatata(), r.transform, new Vector3(0, 3.95f, -0.9f), Quaternion.identity); } else r = Malla.Copia(MOro(), Trastos, Vector3.zero, Quaternion.identity);
            a = new Ciudad.Auto { t = r.transform, r = r, bucle = -1, modelo = 3, movil = m.id, v = Vel(m), medio = 1.1f, largo = m.clase == Rival ? Ciudad.Largos[3] / 2 : 2.85f, sombra = Ciudad.Mancha(r.transform, 2.8f, 6.8f), dir = Vector2.up }; camiones[m.id] = a; Ciudad.Instancia.trafico.Add(a); return a;
        }
        /// <summary>Los lleva por su camino. Lo que se cruza con ellos, a volar.</summary>
        void VerCamiones(float dt)
        {
            var c = Ciudad.Instancia;
            foreach (var m in Moviles)
            {
                Trazar(m); if (m.ruta.Count < 2) continue; var a = Camion(m); if (a.vuela) continue; float s = Mathf.Clamp(Vel(m) * (Ciudad.Reloj - m.empieza), 0, m.largo); bool va = s > 0 && s < m.largo; var p = (EnRuta(m.ruta, s - 2.4f) + EnRuta(m.ruta, s + 2.4f)) / 2; var d = EnRuta(m.ruta, s + 2.8f) - EnRuta(m.ruta, s - 2.8f); if (d.sqrMagnitude > 0.04f) { d.Normalize(); a.dir = Vector2.Lerp(a.dir, d, 1 - Mathf.Exp(-14 * dt)).normalized; } a.v = va ? Vel(m) : 0; m.pos = p;
                float k = a.golpe < 2.5f ? Mathf.Exp(-a.golpe * 2.2f) : 0; p += a.empuje * k * Mathf.Clamp01(a.golpe * 9); a.pos = new Vector3(p.x, c.Suelo(p.x, p.y), p.y); a.t.localPosition = a.pos + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 9)) * (va ? 0.05f : 0); a.t.localRotation = Quaternion.LookRotation(new Vector3(a.dir.x, 0, a.dir.y)) * Quaternion.Euler(0, 0, Mathf.Sin(a.golpe * 15) * 12 * k); if (va && Random.value < dt * 20) Efectos.Polvo(Ciudad.AlMundo(a.pos) - a.t.forward * 2.8f + Vector3.up * 0.3f, Vector3.zero, 1, new Color(0.7f, 0.7f, 0.7f, 0.4f), 0.9f);
                if (va) for (int i = 0; i < c.trafico.Count; i++) { var o = c.trafico[i]; if (o == a || o.vuela || o.movil != 0 || (o.pos - a.pos).sqrMagnitude > 64) continue; if (Ciudad.Chocan(p, a.dir, new Vector2(a.largo, a.medio), new Vector2(o.pos.x, o.pos.z), o.dir, new Vector2(o.largo, o.medio), out _)) c.LanzarAuto(o, new Vector3(a.dir.x, 0, a.dir.y) * 15, null); }
                foreach (var x in c.Embestir(p, a.dir, new Vector2(a.largo, a.medio), a.pos.y, new Vector3(a.dir.x, 0, a.dir.y) * a.v)) Suena(x.tipo.suena, Ciudad.AlMundo(x.pos));
            }
            // los que ya no están (sin haberlos tumbado): desaparecen con una nube
            quitar.Clear(); foreach (var x in camiones) { bool sigue = false; foreach (var m in Moviles) if (m.id == x.Key) sigue = true; if (!sigue) quitar.Add(x.Key); }
            foreach (int id in quitar) { var a = camiones[id]; camiones.Remove(id); if (a.vuela) { a.movil = -1; continue; } c.trafico.Remove(a); if (a.t) { Efectos.Polvo(a.t.position + Vector3.up, Vector3.up * 2, 26, new Color(0.9f, 0.9f, 0.88f, 0.5f), 2.2f); Destroy(a.t.gameObject); } }
        }
        readonly List<int> quitar = new List<int>();
        void QuitarCamiones() { foreach (var a in camiones.Values) { if (Ciudad.Instancia) Ciudad.Instancia.trafico.Remove(a); if (a.t) Destroy(a.t.gameObject); } camiones.Clear(); Moviles.Clear(); Capsulas.Clear(); vistas.Clear(); idas.Clear(); }
        /// <summary>Al empezar otra ronda en la misma ciudad: fuera lo que se veía, que lo del anfitrión ya es nuevo.</summary>
        void QuitarVistas() { foreach (var a in camiones.Values) { Ciudad.Instancia.trafico.Remove(a); if (a.t) Destroy(a.t.gameObject); } camiones.Clear(); idas.Clear(); foreach (var v in vistas) { v.id = -1; if (v.r) v.r.enabled = v.luz.enabled = false; } }

        /// <summary>Quien conduce le ha dado a uno de los camiones.</summary>
        void Embiste(Racha r, Ciudad.Auto o)
        {
            Movil m = null; foreach (var x in Moviles) if (x.id == o.movil) m = x; if (m == null) return; var f = r.f; var p = Ciudad.AlMundo(o.pos + Vector3.up * 1.5f); Da(r, m.clase == Rival ? "patata" : "moneda", m.clase == Rival ? "¡Toma patata!" : "¡Suelta la pasta!", 3, 0.3f, 0.08f); if (m.clase == Rival) RepartoGaraje.Anotar(RepartoGaraje.R.Rival);
            Efectos.Chispas(p, Vector3.up * 5, 24); if (m.clase == Oro) for (int i = 0; i < 7; i++) LanzarMoneda(p, f, i * 0.05f); else Efectos.Trozos(p, Vector3.up * 5, 14, new Color(0.82f, 0.64f, 0.38f)); Suena(GestorSonido.Sonido.Madera, p); Pide(f.j, Red.Accion.Embiste, o.movil);
        }
        void LanzarMoneda(Vector3 a, Furgo f, float espera)
        {
            Vector3 Hasta() => f ? f.transform.position + Vector3.up * 1.4f : a; Lanzar(a + Random.insideUnitSphere * 0.8f, Hasta, Tipo.Pieza, 0.6f, espera); var v = vuelos[vuelos.Count - 1]; v.t.GetComponent<MeshFilter>().sharedMesh = Ciudad.Instancia.MallaMoneda; v.escala = 1.1f; v.alto = 3.2f;
        }
        /// <summary>Anfitrión: el golpe cuenta.</summary>
        void Golpear(GestorPartida gp, int id, int movil, bool fuerte)
        {
            for (int i = 0; i < Moviles.Count; i++)
            {
                var m = Moviles[i]; if (m.id != movil || m.tGolpe > 0) continue; m.tGolpe = 0.45f; m.vida = (byte)Mathf.Max(0, m.vida - (fuerte ? 2 : 1)); int e = Doble(id, m.clase == Oro ? 9 : 4);
                if (m.vida > 0) { Gana(id, e, false); Anotar(Que.Golpeado, m.b, null, e, 0, m.vida, id, m.clase); return; }
                // al rival se le caen los paquetes robados; el de oro revienta
                e += Doble(id, m.clase == Oro ? 45 : 18 + 16 * m.carga); float s = Da(m.clase == Oro ? 7 : 6 + 2 * m.carga); Gana(id, e, false); gp.DarTiempo(s); Anotar(Que.Tumbado, m.b, null, e, s, m.id, id, m.clase); if (m.clase == Rival) proximoRival = 34; else proximoOro = 62; Moviles.RemoveAt(i); return;
            }
        }
    }
}
