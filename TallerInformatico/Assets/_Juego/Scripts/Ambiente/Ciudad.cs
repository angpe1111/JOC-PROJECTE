using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Azar = System.Random;

namespace TallerInformatico
{
    /// <summary>
    /// La ciudad del reparto: 4 × 3 manzanas junto al mar, hecha entera por código la primera vez que hace falta (no está en la escena).
    /// Aquí va lo que no se mueve: el plano, la altura del suelo, con qué se choca, las rampas y los sitios de los encargos.
    /// Está lejos del taller (<see cref="Centro"/>) para que no se mezclen; todas las cuentas se hacen en coordenadas de la ciudad.
    /// Es igual en todos los ordenadores, así que nada de esto viaja por la red.
    /// </summary>
    public partial class Ciudad : MonoBehaviour
    {
        public static readonly Vector3 Centro = new Vector3(1200, 0, 0);
        public static Ciudad Instancia { get; private set; }

        // ---- el plano ----
        public const float Paso = 42, Media = 6, Medio = 15, Bordillo = 0.14f, Acera = 2.2f, LimX = 90, LimZ = 69, Paseo = -79;
        public static readonly float[] CallesX = { -84, -42, 0, 42, 84 }, CallesZ = { -63, -21, 21, 63 };
        public static Vector2 Manzana(int c, int r) => new Vector2(-63 + Paso * c, -42 + Paso * r);
        public static Vector3 AlMundo(Vector3 p) => p + Centro;
        public static Vector3 ALocal(Vector3 p) => p - Centro;

        /// <summary>Con esto se choca: una caja girada, de y0 a y1.</summary>
        public struct Solido { public Vector2 c, m, d; public float y0, y1; }
        /// <summary>Cuesta que sube 'alto' en 'largo' metros hacia 'd' y acaba de golpe: por ahí se salta.</summary>
        public struct Rampa { public Vector2 p, d; public float medio, largo, alto, base0; public bool salto; }
        struct Llano { public Rect r; public float alto; public bool hueco; }
        struct Monte { public Vector2 c; public float r, alto; }
        /// <summary>Un sitio de encargo: dónde para la furgoneta, dónde espera el cliente y qué hay allí.</summary>
        public class Sitio { public Vector3 parada, cliente; public float giro; public string icono, nombre; public Color color; public Clase clase; public int indice; }
        public enum Clase { Tienda, Taller, Centro, Mercado, Parque, Obra, Aparcamiento, Playa }

        public readonly List<Solido> solidos = new List<Solido>();
        public readonly List<Rampa> rampas = new List<Rampa>();
        /// <summary>Lo macizo que cambia de sitio (los armarios caídos del centro de datos): se mira aparte de la rejilla.</summary>
        public readonly List<Solido> sueltos = new List<Solido>();
        readonly List<Llano> llanos = new List<Llano>(); readonly List<Monte> montes = new List<Monte>();
        public readonly List<Sitio> sitios = new List<Sitio>();
        public Sitio taller, centro;
        Malla k, det; Transform fijo;

        /// <summary>La levanta si aún no está. Tarda un momento la primera vez; luego solo se enciende y se apaga.</summary>
        public static Ciudad Levantar()
        {
            if (Instancia) { Instancia.gameObject.SetActive(true); return Instancia; }
            var g = new GameObject("Ciudad"); g.transform.position = Centro; Instancia = g.AddComponent<Ciudad>(); Instancia.Construir(); return Instancia;
        }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        // ================================================================ suelo y choques
        /// <summary>Altura del suelo en un punto (coordenadas de la ciudad) para alguien que está a la altura 'y': por debajo del aparcamiento se pasa.</summary>
        public float Suelo(float x, float z, float y = 99)
        {
            float h = EnManzana(x, z) || z < -LimZ || z > LimZ || x < -LimX || x > LimX ? Bordillo : 0;
            for (int i = 0; i < llanos.Count; i++) { var l = llanos[i]; if (l.alto > h && l.r.Contains(new Vector2(x, z)) && (!l.hueco || y > l.alto - 0.7f)) h = l.alto; }
            for (int i = 0; i < rampas.Count; i++)
            {
                var r = rampas[i]; float dx = x - r.p.x, dz = z - r.p.y, a = dx * r.d.x + dz * r.d.y; if (a < 0 || a > r.largo) continue;
                float b = dx * r.d.y - dz * r.d.x; if (b > r.medio || b < -r.medio) continue;
                h = Mathf.Max(h, r.base0 + r.alto * Perfil(a / r.largo, r.salto));
            }
            for (int i = 0; i < montes.Count; i++) { var m = montes[i]; float d = ((x - m.c.x) * (x - m.c.x) + (z - m.c.y) * (z - m.c.y)) / (m.r * m.r); if (d < 1) h = Mathf.Max(h, Bordillo + m.alto * (1 - d) * (1 - d)); }
            return h;
        }
        /// <summary>Las de saltar empiezan suaves y acaban empinadas.</summary>
        static float Perfil(float t, bool salto) => salto ? t * (0.55f + 0.45f * t) : t;
        /// <summary>Cuánto sube el suelo por cada metro hacia 'd'. Un bordillo no cuenta: solo las cuestas de verdad.</summary>
        public float Pendiente(float x, float z, Vector2 d, float y)
        {
            const float e = 0.16f; float a = Suelo(x, z, y + 0.4f), b = Suelo(x - d.x * e, z - d.y * e, y + 0.4f), g = Suelo(x - d.x * e * 2, z - d.y * e * 2, y + 0.4f), q = (a - b) / e, w = (b - g) / e;
            return q > 0 && w > 0 ? Mathf.Min(q, w) : q < 0 && w < 0 ? Mathf.Max(q, w) : 0;
        }
        /// <summary>¿Hay un escalón que no se puede subir justo delante de este punto?</summary>
        public bool Escalon(Vector2 p, Vector2 d, float y) { float a = Suelo(p.x, p.y, y), b = Suelo(p.x - d.x * 0.35f, p.y - d.y * 0.35f, y); return a - b > 0.5f && a > y + 0.45f; }
        public static bool EnManzana(float x, float z)
        {
            float a = Mathf.Repeat(x + 84, Paso), b = Mathf.Repeat(z + 63, Paso);
            return x > -84 && x < 84 && z > -63 && z < 63 && a > Media && a < Paso - Media && b > Media && b < Paso - Media;
        }
        /// <summary>¿Está en la calzada? (ni acera, ni manzana, ni paseo)</summary>
        public static bool EnCalle(float x, float z) => x > -LimX && x < LimX && z > -LimZ && z < LimZ && !EnManzana(x, z);

        const float Celda = 8; const int Nx = 26, Nz = 22; readonly List<int>[] rejilla = new List<int>[Nx * Nz];
        static int Ix(float x) => Mathf.Clamp((int)((x + 104) / Celda), 0, Nx - 1); static int Iz(float z) => Mathf.Clamp((int)((z + 92) / Celda), 0, Nz - 1);
        void HacerRejilla()
        {
            for (int i = 0; i < solidos.Count; i++)
            {
                var s = solidos[i]; float ex = Mathf.Abs(s.d.x) * s.m.x + Mathf.Abs(s.d.y) * s.m.y, ez = Mathf.Abs(s.d.y) * s.m.x + Mathf.Abs(s.d.x) * s.m.y;
                for (int a = Ix(s.c.x - ex); a <= Ix(s.c.x + ex); a++) for (int b = Iz(s.c.y - ez); b <= Iz(s.c.y + ez); b++) (rejilla[b * Nx + a] ??= new List<int>()).Add(i);
            }
        }
        /// <summary>Bloque sólido: centro, medidas enteras y giro. Se choca entre y0 e y1.</summary>
        void Duro(float x, float z, float ancho, float fondo, float y0 = 0, float y1 = 30, float giro = 0)
        {
            float a = giro * Mathf.Deg2Rad; solidos.Add(new Solido { c = new Vector2(x, z), m = new Vector2(ancho / 2, fondo / 2), d = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)), y0 = y0, y1 = y1 });
        }
        static float Radio(Vector2 eje, Vector2 d, Vector2 m) => Mathf.Abs(eje.x * d.x + eje.y * d.y) * m.x + Mathf.Abs(eje.y * d.x - eje.x * d.y) * m.y;
        /// <summary>¿Se tocan dos cajas? 'fuera' es lo mínimo que hay que mover la primera para que no.</summary>
        public static bool Chocan(Vector2 c1, Vector2 d1, Vector2 m1, Vector2 c2, Vector2 d2, Vector2 m2, out Vector2 fuera)
        {
            fuera = default; float mejor = 1e9f; var e = c1 - c2;
            for (int i = 0; i < 4; i++)
            {
                var d = i < 2 ? d1 : d2; var eje = (i & 1) == 0 ? d : new Vector2(-d.y, d.x); float s = e.x * eje.x + e.y * eje.y, k = Radio(eje, d1, m1) + Radio(eje, d2, m2) - Mathf.Abs(s);
                if (k <= 0) return false;
                if (k < mejor) { mejor = k; fuera = eje * (s < 0 ? -k : k); }
            }
            return true;
        }
        /// <summary>Saca una caja de las paredes. Devuelve verdad si ha chocado y hacia dónde la empujan.</summary>
        public bool Sacar(ref Vector2 p, Vector2 d, Vector2 m, float y, out Vector2 normal, out int cual)
        {
            normal = default; cual = -1; bool toca = false;
            for (int vuelta = 0; vuelta < 3; vuelta++)
            {
                Vector2 mayor = default; float r = m.magnitude; bool hay = false;
                for (int a = Ix(p.x - r); a <= Ix(p.x + r); a++)
                    for (int b = Iz(p.y - r); b <= Iz(p.y + r); b++)
                    {
                        var l = rejilla[b * Nx + a]; if (l == null) continue;
                        for (int i = 0; i < l.Count; i++) { var s = solidos[l[i]]; if (y > s.y1 - 0.25f || y + 1.6f < s.y0) continue; if (Chocan(p, d, m, s.c, s.d, s.m, out var f) && f.sqrMagnitude > mayor.sqrMagnitude) { mayor = f; hay = true; cual = l[i]; } }
                    }
                for (int i = 0; i < sueltos.Count; i++) { var s = sueltos[i]; if (y > s.y1 - 0.25f || y + 1.6f < s.y0 || (s.c - p).sqrMagnitude > 36) continue; if (Chocan(p, d, m, s.c, s.d, s.m, out var f) && f.sqrMagnitude > mayor.sqrMagnitude) { mayor = f; hay = true; cual = -1; } }
                if (!hay) break; toca = true; p += mayor * 1.01f; normal += mayor;
            }
            // los bordes: el mar por el sur y las casas del fondo por los otros tres lados
            float ex = Mathf.Abs(d.x) * m.x + Mathf.Abs(d.y) * m.y, ez = Mathf.Abs(d.y) * m.x + Mathf.Abs(d.x) * m.y;
            if (p.x > 92.2f - ex) { normal.x -= 1; p.x = 92.2f - ex; toca = true; } if (p.x < -92.2f + ex) { normal.x += 1; p.x = -92.2f + ex; toca = true; }
            if (p.y > 71.2f - ez) { normal.y -= 1; p.y = 71.2f - ez; toca = true; } if (p.y < Paseo + 0.5f + ez) { normal.y += 1; p.y = Paseo + 0.5f + ez; toca = true; }
            if (toca) normal.Normalize(); return toca;
        }
        /// <summary>¿Hay algo macizo en este punto? (para que la cámara no se meta en las casas)</summary>
        public bool Tapa(Vector3 p, float margen = 0.3f)
        {
            var l = rejilla[Iz(p.z) * Nx + Ix(p.x)]; if (l != null)
                for (int i = 0; i < l.Count; i++) { var s = solidos[l[i]]; if (p.y > s.y1 + margen || p.y < s.y0 - margen) continue; float dx = p.x - s.c.x, dz = p.z - s.c.y; if (Mathf.Abs(dx * s.d.x + dz * s.d.y) < s.m.x + margen && Mathf.Abs(dz * s.d.x - dx * s.d.y) < s.m.y + margen) return true; }
            return Mathf.Abs(p.x) > 92.2f || p.z > 71.2f;
        }

        // ================================================================ obra
        static Color C(float r, float g, float b) => new Color(r, g, b, 1);
        static readonly Color Asfalto = C(0.235f, 0.245f, 0.265f), Losa = C(0.70f, 0.675f, 0.62f), Canto = C(0.80f, 0.785f, 0.74f), Cesped = C(0.36f, 0.50f, 0.24f), Arena = C(0.90f, 0.79f, 0.58f), Hormigon = C(0.62f, 0.61f, 0.58f),
            Metal = C(0.22f, 0.24f, 0.27f), Zinc = C(0.66f, 0.69f, 0.71f), Crema = C(0.95f, 0.91f, 0.82f), Tinta = C(0.12f, 0.14f, 0.18f), Naranja = C(0.93f, 0.46f, 0.15f), Madera = C(0.56f, 0.37f, 0.22f), Tejado = C(0.76f, 0.40f, 0.26f), Tronco = C(0.42f, 0.30f, 0.20f);
        static readonly Color[] Casas = { C(0.93f, 0.83f, 0.63f), C(0.89f, 0.66f, 0.41f), C(0.85f, 0.51f, 0.38f), C(0.94f, 0.90f, 0.81f), C(0.70f, 0.77f, 0.63f), C(0.63f, 0.77f, 0.83f), C(0.92f, 0.76f, 0.38f), C(0.78f, 0.42f, 0.34f), C(0.87f, 0.74f, 0.62f), C(0.55f, 0.67f, 0.64f) };
        static float R(Azar a, float x, float y) => x + (float)a.NextDouble() * (y - x);
        static bool Cara(Azar a, float p) => a.NextDouble() < p;

        void Construir()
        {
            fijo = new GameObject("Fijo").transform; fijo.SetParent(transform, false);
            Calles(); int t = 0;
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    var o = Manzana(c, r); k = new Malla(); det = new Malla(); var a = new Azar(100 + r * 10 + c); Pisar(o, c == 2 && r == 1 || c == 2 && r == 2 || c == 1 && r == 1);
                    if (c == 0 && r == 0) Aparcamiento(o); else if (c == 3 && r == 0) Mercado(o, a); else if (c == 1 && r == 1) ElTaller(o); else if (c == 2 && r == 1) Parque(o, a);
                    else if (c == 2 && r == 2) Obra(o, a); else if (c == 3 && r == 2) CentroDeDatos(o); else ManzanaDeCasas(o, a, ref t, c == 1 && r == 0 ? 1 : c == 1 && r == 2 ? 2 : c == 0 && r == 1 ? 1 : 0);
                    k.Poner($"Manzana {c},{r}", fijo); det.Poner($"Detalles {c},{r}", fijo, false);
                }
            Playa(); Fondo(); Vallas(); Cosas(); Cielo(); HacerRejilla();
            for (int i = 0; i < sitios.Count; i++) sitios[i].indice = i;
        }

        // ---------------------------------------------------------------- calles
        void Calles()
        {
            var s = new Malla(); var raya = C(0.88f, 0.87f, 0.82f);
            void Tramo(bool vertical, float centro, float a, float b)
            {
                void T(float u, float v, float sem)
                {
                    s.E(Malla.Calzada, sem);
                    if (vertical) s.Cuad(new Vector3(centro - Media, 0, u), new Vector3(centro - Media, 0, v), new Vector3(centro + Media, 0, v), new Vector3(centro + Media, 0, u), Asfalto, -Media, u, Media, v);
                    else s.Cuad(new Vector3(u, 0, centro + Media), new Vector3(v, 0, centro + Media), new Vector3(v, 0, centro - Media), new Vector3(u, 0, centro - Media), Asfalto, -Media, u, Media, v);
                }
                T(a, a + 0.9f, 1); T(a + 0.9f, a + 3.3f, 2); T(a + 3.3f, a + 4.6f, 1); T(a + 4.6f, b - 4.6f, 0); T(b - 4.6f, b - 3.3f, 1); T(b - 3.3f, b - 0.9f, 2); T(b - 0.9f, b, 1);
                // rayas de alto: cada carril para antes del paso de cebra (se circula por la derecha)
                s.E(0); float y = 0.012f;
                if (vertical) { s.Piso(centro + 0.3f, b - 4.3f, centro + 5.6f, b - 3.9f, y, raya); s.Piso(centro - 5.6f, a + 3.9f, centro - 0.3f, a + 4.3f, y, raya); }
                else { s.Piso(b - 4.3f, centro - 5.6f, b - 3.9f, centro - 0.3f, y, raya); s.Piso(a + 3.9f, centro + 0.3f, a + 4.3f, centro + 5.6f, y, raya); }
            }
            foreach (float x in CallesX) for (int i = 0; i < 3; i++) Tramo(true, x, CallesZ[i] + Media, CallesZ[i + 1] - Media);
            foreach (float z in CallesZ) for (int i = 0; i < 4; i++) Tramo(false, z, CallesX[i] + Media, CallesX[i + 1] - Media);
            s.E(Malla.Calzada, 1);
            foreach (float x in CallesX) foreach (float z in CallesZ) s.Cuad(new Vector3(x - 6, 0, z - 6), new Vector3(x - 6, 0, z + 6), new Vector3(x + 6, 0, z + 6), new Vector3(x + 6, 0, z - 6), Asfalto, 20, z - 6, 32, z + 6);
            // tapas de alcantarilla y remiendos
            var az = new Azar(5); s.E(Malla.Suelo);
            for (int i = 0; i < 34; i++)
            {
                bool ver = Cara(az, 0.5f); float a = ver ? CallesX[az.Next(5)] + R(az, -3.5f, 3.5f) : R(az, -80, 80), b = ver ? R(az, -58, 58) : CallesZ[az.Next(4)] + R(az, -3.5f, 3.5f);
                if (EnManzana(a, b)) continue; if (i % 3 > 0) s.Cil(new Vector3(a, 0.004f, b), 0.42f, 0.40f, 0.012f, 12, C(0.17f, 0.17f, 0.18f)); else s.Piso(a - R(az, 0.6f, 1.3f), b - R(az, 0.6f, 1.6f), a + 0.9f, b + 1.1f, 0.006f, Asfalto * R(az, 0.80f, 0.9f));
            }
            // aceras de fuera (norte, este y oeste) y su bordillo
            s.E(Malla.Baldosa); float X = LimX, Z = LimZ, w = 3.2f;
            s.Piso(-X - w, Z + 0.25f, X + w, Z + w, Bordillo, Losa, 0.6f); s.Piso(-X - w, -Z, -X - 0.25f, Z + 0.25f, Bordillo, Losa, 0.6f); s.Piso(X + 0.25f, -Z, X + w, Z + 0.25f, Bordillo, Losa, 0.6f); s.E(0);
            s.Muro(new Vector3(-X, 0, Z), new Vector3(X, 0, Z), Bordillo, Canto); s.Muro(new Vector3(-X, 0, -Z), new Vector3(-X, 0, Z), Bordillo, Canto); s.Muro(new Vector3(X, 0, Z), new Vector3(X, 0, -Z), Bordillo, Canto);
            s.Piso(-X, Z, X, Z + 0.25f, Bordillo, Canto); s.Piso(-X - 0.25f, -Z, -X, Z + 0.25f, Bordillo, Canto); s.Piso(X, -Z, X + 0.25f, Z + 0.25f, Bordillo, Canto);
            s.Poner("Calles", fijo, false);
        }

        /// <summary>El bordillo y la acera de una manzana. Con 'libre', el centro lo pone cada cual.</summary>
        void Pisar(Vector2 o, bool libre)
        {
            float x0 = o.x - Medio, x1 = o.x + Medio, z0 = o.y - Medio, z1 = o.y + Medio, b = 0.25f, a = Acera, y = Bordillo; var s = det; s.E(0);
            s.Muro(new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), y, Canto); s.Muro(new Vector3(x1, 0, z1), new Vector3(x0, 0, z1), y, Canto); s.Muro(new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), y, Canto); s.Muro(new Vector3(x0, 0, z1), new Vector3(x0, 0, z0), y, Canto);
            void Anillo(float d0, float d1, Color c, float m) { s.Piso(x0 + d0, z0 + d0, x1 - d0, z0 + d1, y, c, m); s.Piso(x0 + d0, z1 - d1, x1 - d0, z1 - d0, y, c, m); s.Piso(x0 + d0, z0 + d1, x0 + d1, z1 - d1, y, c, m); s.Piso(x1 - d1, z0 + d1, x1 - d0, z1 - d1, y, c, m); }
            Anillo(0, b, Canto, 1); s.E(Malla.Baldosa); Anillo(b, a, Losa, 0.6f); if (!libre) s.Piso(x0 + a, z0 + a, x1 - a, z1 - a, y, Losa * 0.92f, 0.6f);
        }

        // ---------------------------------------------------------------- casas
        struct Comercio { public string icono, nombre; public Color color; public Comercio(string i, string n, Color c) { icono = i; nombre = n; color = c; } }
        static readonly Comercio[] Comercios =
        {
            new Comercio("cafe", "la cafetería", C(0.45f, 0.24f, 0.15f)), new Comercio("libro", "la librería", C(0.14f, 0.36f, 0.50f)), new Comercio("farmacia", "la farmacia", C(0.10f, 0.52f, 0.32f)), new Comercio("zapatilla", "la zapatería", C(0.84f, 0.36f, 0.20f)),
            new Comercio("moneda", "el banco", C(0.12f, 0.24f, 0.36f)), new Comercio("pan", "la panadería", C(0.80f, 0.54f, 0.20f)), new Comercio("telefono", "la tienda de móviles", C(0.10f, 0.50f, 0.52f)), new Comercio("reloj", "la relojería", C(0.32f, 0.22f, 0.17f)),
            new Comercio("tienda", "el supermercado", C(0.22f, 0.50f, 0.22f)), new Comercio("nota", "la tienda de música", C(0.72f, 0.20f, 0.18f)), new Comercio("candado", "la cerrajería", C(0.34f, 0.37f, 0.41f)), new Comercio("impresora", "la copistería", C(0.12f, 0.44f, 0.62f)),
            new Comercio("escudo", "la aseguradora", C(0.16f, 0.32f, 0.46f)), new Comercio("sistema", "la academia", C(0.86f, 0.52f, 0.14f)), new Comercio("trofeo", "el gimnasio", C(0.15f, 0.15f, 0.17f)), new Comercio("mapa", "la agencia de viajes", C(0.10f, 0.56f, 0.56f)),
            new Comercio("corona", "la joyería", C(0.44f, 0.13f, 0.15f)), new Comercio("rayo", "la electricidad", C(0.88f, 0.66f, 0.12f)), new Comercio("gota", "la fontanería", C(0.15f, 0.45f, 0.66f)), new Comercio("pulso", "la clínica", C(0.20f, 0.60f, 0.56f)),
            new Comercio("casa", "la inmobiliaria", C(0.74f, 0.28f, 0.18f)), new Comercio("caja", "la mensajería", C(0.64f, 0.44f, 0.24f)), new Comercio("mando", "el cíber", C(0.13f, 0.20f, 0.28f)), new Comercio("ventilador", "la de los aires", C(0.24f, 0.54f, 0.68f)),
        };

        void ManzanaDeCasas(Vector2 o, Azar a, ref int t, int callejon)
        {
            const float B = 12.8f; float h = callejon > 0 ? 2.6f : 0;   // medio callejón de 5,2 m
            for (int i = 0; i < 4; i++)
            {
                bool este = (i & 1) == 1, norte = i > 1; float cx = callejon == 1 ? h : 0, cz = callejon == 2 ? h : 0;
                float x0 = o.x + (este ? cx : -B), x1 = o.x + (este ? B : -cx), z0 = o.y + (norte ? cz : -B), z1 = o.y + (norte ? B : -cz); var com = Comercios[t % Comercios.Length];
                int tipo = t % 6 == 4 ? 1 : t % 12 == 9 ? 2 : 0;   // casa, oficinas o torre de cristal
                Edificio(a, x0, z0, x1, z1, tipo == 0 ? 2 + a.Next(3) : tipo == 1 ? 4 + a.Next(2) : 7, tipo, com, este, norte, callejon, t);
                // el encargo, en la calle de delante: la mitad mira al norte o al sur y la otra mitad, al este o al oeste
                bool porX = t % 2 == 0; float s = porX ? (este ? 1 : -1) : (norte ? 1 : -1), l = porX ? (z0 + z1) / 2 : (x0 + x1) / 2;
                var par = porX ? new Vector3(o.x + s * 17.5f, 0, l) : new Vector3(l, 0, o.y + s * 17.5f); var cli = porX ? new Vector3(o.x + s * 14.1f, Bordillo, l) : new Vector3(l, Bordillo, o.y + s * 14.1f);
                Apunta(par, cli, porX ? (s > 0 ? 90 : -90) : (s > 0 ? 0 : 180), com.icono, com.nombre, com.color, Clase.Tienda); t++;
            }
            if (callejon == 1) Callejon(o, a, true); else if (callejon == 2) Callejon(o, a, false);
        }
        Sitio Apunta(Vector3 parada, Vector3 cliente, float giro, string icono, string nombre, Color c, Clase clase) { var s = new Sitio { parada = parada, cliente = cliente, giro = giro, icono = icono, nombre = nombre, color = c, clase = clase }; sitios.Add(s); return s; }

        /// <summary>Un callejón que cruza la manzana: suelo de adoquín, ropa tendida, escaleras de incendios y cajas que romper.</summary>
        void Callejon(Vector2 o, Azar a, bool norteSur)
        {
            det.E(Malla.Baldosa); const float y = Bordillo + 0.006f; if (norteSur) det.Piso(o.x - 2.6f, o.y - 12.8f, o.x + 2.6f, o.y + 12.8f, y, C(0.50f, 0.47f, 0.43f), 0.42f); else det.Piso(o.x - 12.8f, o.y - 2.6f, o.x + 12.8f, o.y + 2.6f, y, C(0.50f, 0.47f, 0.43f), 0.42f);
            var ropa = new[] { C(0.88f, 0.30f, 0.24f), C(0.95f, 0.92f, 0.85f), C(0.24f, 0.50f, 0.66f), C(0.94f, 0.72f, 0.24f), C(0.32f, 0.58f, 0.44f) };
            for (int i = 0; i < 4; i++)
            {
                float l = -9 + i * 6 + R(a, -0.7f, 0.7f), h = 5.6f + i % 2 * 1.4f; det.En(new Vector3(o.x, 0, o.y), norteSur ? 0 : 90).E(0); det.Barra(new Vector3(-2.6f, h, l), new Vector3(2.6f, h, l), 0.025f, Tinta);
                for (int j = 0; j < 5; j++) { if (Cara(a, 0.25f)) continue; float x = -1.9f + j * 0.9f, w = R(a, 0.45f, 0.75f), al = R(a, 0.6f, 1.05f); var c = ropa[a.Next(ropa.Length)]; det.Caja(new Vector3(x, h - al / 2, l), new Vector3(w, al, 0.02f), c); }
            }
            det.En(Vector3.zero);
        }

        /// <summary>Una casa: comercio abajo, pisos con balcones encima y su azotea o su tejado.</summary>
        void Edificio(Azar a, float x0, float z0, float x1, float z1, int pisos, int tipo, Comercio com, bool este, bool norte, int callejon, int t)
        {
            float y0 = Bordillo, bajo = 3.9f, piso = tipo == 0 ? 3.05f : 3.3f, w = x1 - x0, f = z1 - z0, alto = bajo + pisos * piso, y1 = y0 + bajo; var pared = tipo == 0 ? Casas[(t * 7 + t / 4) % Casas.Length] : tipo == 1 ? (t % 4 == 0 ? C(0.80f, 0.79f, 0.75f) : C(0.60f, 0.47f, 0.40f)) : C(0.20f, 0.25f, 0.29f);
            float est = tipo == 0 ? Malla.Casa : tipo == 1 ? Malla.Oficina : Malla.Cristal, sem = R(a, 0.02f, 0.98f), ancho = tipo == 0 ? 2.6f : tipo == 1 ? 3.2f : 1.6f; var zoc = Color.Lerp(pared, C(0.55f, 0.53f, 0.50f), 0.55f);
            Duro((x0 + x1) / 2, (z0 + z1) / 2, w, f, 0, alto);
            for (int lado = 0; lado < 4; lado++)   // 0 sur, 1 este, 2 norte, 3 oeste
            {
                Vector3 p = lado == 0 ? new Vector3(x0, y0, z0) : lado == 1 ? new Vector3(x1, y0, z0) : lado == 2 ? new Vector3(x1, y0, z1) : new Vector3(x0, y0, z1), d = lado == 0 ? Vector3.right : lado == 1 ? Vector3.forward : lado == 2 ? Vector3.left : Vector3.back, n = Vector3.Cross(Vector3.up, d);
                float l = lado % 2 == 0 ? w : f; bool calle = lado == 0 ? !norte : lado == 2 ? norte : lado == 1 ? este : !este, paso = callejon == 1 && lado % 2 == 1 || callejon == 2 && lado % 2 == 0; int hu = Mathf.Max(1, Mathf.RoundToInt(l / ancho));
                k.E(est, sem).Muro(p + Vector3.up * bajo, p + Vector3.up * bajo + d * l, pisos * piso, pared, calle || paso || tipo > 0 ? hu : hu, tipo == 2 ? pisos * 2 : pisos);
                if (calle) Bajos(p, d, n, l, com, tipo, t, lado, a); else { k.E(paso ? Malla.Ladrillo : 0).Muro(p, p + d * l, bajo, paso ? zoc * 0.85f : zoc, l / 0.42f, bajo / 0.14f); }
                if (!calle && !paso) continue;
                // cornisas
                k.E(0); void Franja(float y, float al, float sal, Color c) => k.En(p + d * (l / 2) + Vector3.up * y, Quaternion.LookRotation(n)).Caja(new Vector3(0, 0, sal / 2), new Vector3(l + (calle ? sal * 2 : 0), al, sal), c, null, true).En(Vector3.zero);
                Franja(bajo + 0.02f, 0.18f, 0.16f, Color.Lerp(pared, Crema, 0.5f)); if (tipo == 0) { Franja(alto - 0.05f, 0.34f, 0.32f, Color.Lerp(pared, Crema, 0.65f)); for (int i = 1; i < pisos; i++) if (t % 3 == 0) Franja(bajo + i * piso, 0.08f, 0.07f, Color.Lerp(pared, Crema, 0.35f)); }
                else if (tipo == 1) Franja(alto - 0.05f, 0.5f, 0.12f, pared * 0.8f);
                if (tipo != 0) continue;
                // balcones: cada casa con su orden
                float paso1 = l / hu; int regla = t % 4;
                for (int i = 0; i < pisos; i++)
                    for (int j = 0; j < hu; j++)
                    {
                        bool si = regla == 0 ? (i + j) % 2 == 0 : regla == 1 ? j == hu / 2 || i == 0 && j % 2 == 0 : regla == 2 ? j > 0 && j < hu - 1 && i < pisos - 1 : Cara(a, 0.4f); if (!si) continue;
                        float sal = paso ? 0.5f : 0.85f, an = Mathf.Min(paso1 * 0.82f, 2.1f); var b = p + d * ((j + 0.5f) * paso1) + Vector3.up * (bajo + i * piso + 0.16f * piso);
                        k.En(b, Quaternion.LookRotation(n)).E(0).Caja(new Vector3(0, -0.10f, sal / 2), new Vector3(an, 0.12f, sal), Color.Lerp(pared, Crema, 0.55f), null, true);
                        det.En(b, Quaternion.LookRotation(n)).E(0); var hierro = t % 5 == 3 ? Crema : C(0.19f, 0.23f, 0.26f);
                        for (int q = 0; q < 4; q++) { float yb = 0.10f + q * 0.24f, g = q == 3 ? 0.075f : 0.04f; det.Cuad(new Vector3(an / 2, yb, sal), new Vector3(an / 2, yb + g, sal), new Vector3(-an / 2, yb + g, sal), new Vector3(-an / 2, yb, sal), hierro).Cuad(new Vector3(-an / 2, yb, sal), new Vector3(-an / 2, yb + g, sal), new Vector3(-an / 2, yb + g, 0), new Vector3(-an / 2, yb, 0), hierro).Cuad(new Vector3(an / 2, yb, 0), new Vector3(an / 2, yb + g, 0), new Vector3(an / 2, yb + g, sal), new Vector3(an / 2, yb, sal), hierro); }
                        for (int q = 0; q < 5; q++) { float xb = Mathf.Lerp(-an / 2, an / 2, q / 4f); det.Cuad(new Vector3(xb + 0.02f, 0, sal), new Vector3(xb + 0.02f, 0.85f, sal), new Vector3(xb - 0.02f, 0.85f, sal), new Vector3(xb - 0.02f, 0, sal), hierro); }
                        if (Cara(a, 0.45f)) { det.E(0); for (int q = 0; q < 3; q++) if (Cara(a, 0.75f)) { float x = -an / 2 + 0.3f + q * (an - 0.6f) / 2; det.Caja(new Vector3(x, 0.10f, sal - 0.16f), new Vector3(0.24f, 0.2f, 0.2f), Tejado).Bola(new Vector3(x, 0.34f, sal - 0.16f), new Vector3(0.22f, 0.2f, 0.2f), C(0.2f, 0.36f, 0.16f), Cara(a, 0.4f) ? C(0.86f, 0.32f, 0.26f) : C(0.42f, 0.60f, 0.26f), 5, 3); } }
                    }
                k.En(Vector3.zero); det.En(Vector3.zero);
                // aparatos de aire en el callejón
                if (paso) for (int i = 0; i < pisos; i++) { float q = R(a, 1.5f, l - 1.5f); det.En(p + d * q + Vector3.up * (bajo + i * piso + 0.4f), Quaternion.LookRotation(n)).E(Malla.Lamas).Caja(new Vector3(0, 0, 0.18f), new Vector3(0.85f, 0.6f, 0.36f), Zinc, null, true).En(Vector3.zero); }
            }
            Azotea(a, x0, z0, x1, z1, y0 + alto, pared, tipo, t);
        }

        /// <summary>El comercio de la planta baja: escaparates, toldo, rótulo con su icono y bandera para verlo desde lejos.</summary>
        void Bajos(Vector3 p, Vector3 d, Vector3 n, float l, Comercio com, int tipo, int t, int lado, Azar a)
        {
            int m = Mathf.Max(1, Mathf.RoundToInt(l / 3.2f)); var gira = Quaternion.LookRotation(n);
            k.E(Malla.Tienda, t * 0.037f).Muro(p, p + d * l, 3.15f, Color.white, m, 1); k.E(0).Muro(p + Vector3.up * 3.15f, p + Vector3.up * 3.15f + d * l, 0.8f, com.color);
            for (int i = 0; i <= m; i++) k.En(p + d * (l * i / m), gira).Caja(new Vector3(0, 1.57f, 0.06f), new Vector3(0.34f, 3.15f, 0.14f), Color.Lerp(com.color, Tinta, 0.35f)).En(Vector3.zero);
            // rótulo: una tabla con el icono en cada escaparate del centro
            k.En(p + d * (l / 2) + Vector3.up * 3.52f, gira).Caja(new Vector3(0, 0, 0.09f), new Vector3(l * 0.94f, 0.72f, 0.18f), com.color, null, true).En(Vector3.zero);
            for (int i = 0; i < m; i++) if (m < 3 || i != m / 2 || m % 2 == 1) Letrero(p + d * (l * (i + 0.5f) / m) + Vector3.up * 3.52f + n * 0.20f, n, 0.62f, com.icono, com.color, 0);
            // toldo a rayas
            if (tipo == 0 || t % 2 == 0)
                for (int i = 0; i < m; i++)
                {
                    if (t % 3 == 1 && i % 2 == 1) continue; float w = l / m * 0.88f, s = l * (i + 0.5f) / m; const int R2 = 6; det.En(p + d * s + Vector3.up * 3.08f, gira).E(0);
                    for (int j = 0; j < R2; j++)
                    {
                        float x0 = w / 2 - w * j / R2, x1 = w / 2 - w * (j + 1) / R2; var c = j % 2 == 0 ? com.color : Crema;
                        det.Cuad(new Vector3(x0, -0.55f, 1.15f), new Vector3(x0, 0, 0.1f), new Vector3(x1, 0, 0.1f), new Vector3(x1, -0.55f, 1.15f), c); det.Cuad(new Vector3(x0, -0.76f, 1.15f), new Vector3(x0, -0.55f, 1.15f), new Vector3(x1, -0.55f, 1.15f), new Vector3(x1, -0.76f, 1.15f), c * 0.94f);
                        det.Cuad(new Vector3(x1, -0.55f, 1.15f), new Vector3(x1, 0, 0.1f), new Vector3(x0, 0, 0.1f), new Vector3(x0, -0.55f, 1.15f), c * 0.55f);
                    }
                    det.En(Vector3.zero);
                }
            // bandera perpendicular
            var q = p + d * (l * (lado % 2 == 0 ? 0.82f : 0.18f)) + Vector3.up * 5.0f; k.En(q, gira).E(0).Caja(new Vector3(0, 0, 0.62f), new Vector3(0.12f, 0.98f, 0.98f), com.color, null, true).Caja(new Vector3(0, 0, 0.08f), new Vector3(0.06f, 0.06f, 0.2f), Metal).En(Vector3.zero);
            Letrero(q + n * 0.62f + d * 0.07f, d, 0.84f, com.icono, com.color, 1); Letrero(q + n * 0.62f - d * 0.07f, -d, 0.84f, com.icono, com.color, 1);
        }

        /// <summary>Un icono pintado: 'modo' 0 = claro sobre el color, 1 = del color sobre claro.</summary>
        void Letrero(Vector3 p, Vector3 n, float lado, string icono, Color c, float modo) => Imagen(det, p, n, lado, lado, CiudadLetras.Icono(icono), c, 17, modo);
        public static void Imagen(Malla m, Vector3 p, Vector3 n, float ancho, float alto, Rect r, Color c, float estilo = 18, float modo = 0)
        {
            var d = Vector3.Cross(n, Vector3.up).normalized * (ancho / 2); var h = Vector3.Cross(d, n).normalized * (alto / 2); if (h.y < 0) h = -h;   // 'd': la derecha de quien lo mira
            m.E(estilo, modo).Cuad(p - d - h, p - d + h, p + d + h, p + d - h, c, r.xMin, r.yMin, r.xMax, r.yMax).E(0);
        }
        void Cartel(Vector3 p, Vector3 n, float ancho, float alto, string que) => Imagen(det, p, n, ancho, alto, CiudadLetras.Cartel(que), Color.white);

        void Azotea(Azar a, float x0, float z0, float x1, float z1, float y, Color pared, int tipo, int t)
        {
            float w = x1 - x0, f = z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            if (tipo == 0 && t % 5 < 2)   // tejado a cuatro aguas
            {
                float s = 0.45f, h = 2.1f, r = Mathf.Min(w, f) / 2 - 0.1f; Vector3 A = new Vector3(x0 - s, y, z0 - s), B = new Vector3(x0 - s, y, z1 + s), D = new Vector3(x1 + s, y, z1 + s), E = new Vector3(x1 + s, y, z0 - s); var c = Color.Lerp(Tejado, C(0.62f, 0.30f, 0.20f), R(a, 0, 0.8f));
                Vector3 p = w > f ? new Vector3(x0 + r, y + h, cz) : new Vector3(cx, y + h, z0 + r), q = w > f ? new Vector3(x1 - r, y + h, cz) : new Vector3(cx, y + h, z1 - r); k.E(Malla.Teja);
                if (w > f) { k.Cuad(A, p, q, E, c, w / 0.42f, 12); k.Cuad(D, q, p, B, c, w / 0.42f, 12); k.Cuad(B, p, p, A, c, f / 0.42f, 12); k.Cuad(E, q, q, D, c, f / 0.42f, 12); }
                else { k.Cuad(A, p, p, E, c, w / 0.42f, 12); k.Cuad(D, q, q, B, c, w / 0.42f, 12); k.Cuad(B, q, p, A, c, f / 0.42f, 12); k.Cuad(E, p, q, D, c, f / 0.42f, 12); }
                k.E(Malla.Ladrillo).Caja(new Vector3(cx + w * 0.22f, y + 1.5f, cz + f * 0.14f), new Vector3(0.8f, 1.7f, 0.8f), Tejado, Hormigon); return;
            }
            var suelo = tipo == 0 ? (t % 2 == 0 ? C(0.72f, 0.46f, 0.34f) : C(0.80f, 0.77f, 0.70f)) : C(0.56f, 0.57f, 0.57f); k.E(tipo == 0 ? Malla.Baldosa : Malla.Suelo).Piso(x0, z0, x1, z1, y, suelo, 0.5f); k.E(0);
            float g = 0.24f, hp = tipo == 2 ? 0.9f : 0.62f; var borde = Color.Lerp(pared, Crema, tipo == 0 ? 0.4f : 0.1f);
            k.Caja(new Vector3(cx, y + hp / 2, z0 + g / 2), new Vector3(w, hp, g), borde).Caja(new Vector3(cx, y + hp / 2, z1 - g / 2), new Vector3(w, hp, g), borde).Caja(new Vector3(x0 + g / 2, y + hp / 2, cz), new Vector3(g, hp, f), borde).Caja(new Vector3(x1 - g / 2, y + hp / 2, cz), new Vector3(g, hp, f), borde);
            // la caseta de la escalera y trastos
            float ex = R(a, x0 + 2.2f, x1 - 2.2f), ez = R(a, z0 + 2.2f, z1 - 2.2f); k.Caja(new Vector3(ex, y + 1.15f, ez), new Vector3(2.4f, 2.3f, 2.4f), pared * 0.92f, suelo * 0.8f); det.E(0).Caja(new Vector3(ex, y + 0.95f, ez - 1.21f), new Vector3(0.85f, 1.8f, 0.05f), C(0.25f, 0.36f, 0.38f));
            for (int i = 0; i < (tipo == 0 ? 2 : 4); i++) { float px = R(a, x0 + 1.4f, x1 - 1.4f), pz = R(a, z0 + 1.4f, z1 - 1.4f); if (Mathf.Abs(px - ex) < 2.1f && Mathf.Abs(pz - ez) < 2.1f) continue; k.E(Malla.Lamas).Caja(new Vector3(px, y + 0.45f, pz), new Vector3(1.3f, 0.9f, 0.9f), Zinc); k.E(0).Cil(new Vector3(px, y + 0.9f, pz), 0.34f, 0.34f, 0.06f, 10, Metal); }
            if (tipo == 0)
            {
                if (t % 2 == 0) { float px = x0 + 1.8f, pz = z1 - 1.8f; for (int i = 0; i < 4; i++) k.Barra(new Vector3(px + (i % 2 * 2 - 1) * 0.5f, y, pz + (i / 2 * 2 - 1) * 0.5f), new Vector3(px + (i % 2 * 2 - 1) * 0.4f, y + 1.2f, pz + (i / 2 * 2 - 1) * 0.4f), 0.07f, Metal); k.Cil(new Vector3(px, y + 1.2f, pz), 0.75f, 0.75f, 1.3f, 12, C(0.52f, 0.38f, 0.26f)).Cil(new Vector3(px, y + 2.5f, pz), 0.82f, 0, 0.45f, 12, Metal); }
                else for (int i = 0; i < 2; i++) { k.En(new Vector3(x1 - 3.2f, y + 0.6f, z0 + 2.2f + i * 1.8f), Quaternion.Euler(-28, 0, 0)).E(Malla.Cristal).Caja(Vector3.zero, new Vector3(2.8f, 0.07f, 1.4f), C(0.10f, 0.16f, 0.26f), C(0.08f, 0.15f, 0.30f), true).En(Vector3.zero).E(0); }
                det.Barra(new Vector3(ex + 0.9f, y + 2.3f, ez), new Vector3(ex + 0.9f, y + 4.4f, ez), 0.04f, Metal); for (int i = 0; i < 4; i++) det.Barra(new Vector3(ex + 0.4f + i * 0.06f, y + 3.5f + i * 0.25f, ez), new Vector3(ex + 1.4f - i * 0.06f, y + 3.5f + i * 0.25f, ez), 0.025f, Metal);
            }
            else if (tipo == 2) { k.Barra(new Vector3(cx, y, cz), new Vector3(cx, y + 7, cz), 0.16f, C(0.86f, 0.30f, 0.20f)); det.E(19).Bola(new Vector3(cx, y + 7.1f, cz), Vector3.one * 0.22f, C(1, 0.15f, 0.1f), C(1, 0.15f, 0.1f), 6, 4).E(0); }
        }
    }
}
