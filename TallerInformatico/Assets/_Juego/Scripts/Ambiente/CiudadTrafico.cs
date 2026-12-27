using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Azar = System.Random;

namespace TallerInformatico
{
    /// <summary>
    /// Los coches de la ciudad. Cada uno da vueltas a una o varias manzanas por su carril, en función del reloj de la partida: así está
    /// en el mismo sitio en todos los ordenadores sin mandar nada por la red, y como los recorridos nunca se cruzan, no se chocan entre ellos.
    /// </summary>
    public partial class Ciudad
    {
        public class Auto { public Transform t; public Renderer r; public int bucle, modelo; public float s0, v, medio, largo; public Vector3 pos; public Vector2 dir; public float golpe = 9, pitido; public Vector2 empuje; public Renderer sombra; /// <summary>Va por los aires.</summary>
            public bool vuela; /// <summary>Los que no van en bucle (la competencia y el furgón de oro) llevan aquí su número y los mueve el reparto.</summary>
            public int movil; }
        struct Bucle { public Vector2 c, m; public bool horario; public int coches; public float vel; }
        static readonly Bucle[] bucles =
        {
            B(0, 0, 0, 0, 2), B(1, 0, 2, 0, 3), B(3, 0, 3, 0, 2), B(0, 1, 0, 2, 3), B(1, 1, 1, 1, 1), B(2, 1, 2, 1, 2), B(3, 1, 3, 2, 3), B(1, 2, 2, 2, 3),
            new Bucle { c = Vector2.zero, m = new Vector2(86.7f, 65.7f), horario = false, coches = 6, vel = 9.5f },
        };
        static Bucle B(int c0, int r0, int c1, int r1, int n) { var a = Manzana(c0, r0); var b = Manzana(c1, r1); return new Bucle { c = (a + b) / 2, m = (b - a) / 2 + Vector2.one * 18.3f, horario = true, coches = n, vel = 7.6f }; }
        const float Curva = 4.4f;
        public readonly List<Auto> trafico = new List<Auto>();
        /// <summary>Reloj del tráfico: lo pone el modo de juego (el de la partida, igual para todos).</summary>
        public static float Reloj;

        // ================================================================ los modelos
        public static readonly float[] Largos = { 3.7f, 4.4f, 4.2f, 6.3f, 9.6f, 4.4f }, Anchos = { 1.68f, 1.74f, 1.82f, 2.2f, 2.5f, 1.74f };
        static readonly Mesh[] coches = new Mesh[6];
        /// <summary>0 utilitario, 1 berlina, 2 todoterreno, 3 camión de reparto, 4 autobús, 5 taxi. La pintura la pone cada uno.</summary>
        public static Mesh Coche(int n)
        {
            if (coches[n]) return coches[n]; var m = new Malla(); float L = Largos[n], W = Anchos[n], l = L / 2, w = W / 2; Color b = Color.white, vid = C(0.10f, 0.14f, 0.18f), goma = C(0.09f, 0.09f, 0.10f), llanta = C(0.62f, 0.64f, 0.66f), bajo = C(0.13f, 0.14f, 0.15f); Vector2 Q(float z, float y) => new Vector2(z, y); Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            void Ruedas(float r, float z0, float z1) { m.E(Malla.Mate).P(0); foreach (float z in new[] { z0, z1 }) foreach (int s in new[] { -1, 1 }) m.Rueda(V(s * (w - 0.10f), r, z), r, 0.24f, goma, llanta); }
            // un cristal pegado sobre una cara (abajo izq., arriba izq., arriba der., abajo der.), dejando marco de chapa
            void Luna(Vector3 A, Vector3 B2, Vector3 D, Vector3 E, float u0, float v0, float u1, float v1) { var nn = Vector3.Cross(B2 - A, D - A).normalized * 0.012f; Vector3 P2(float u, float v) => Vector3.Lerp(Vector3.Lerp(A, E, u), Vector3.Lerp(B2, D, u), v) + nn; m.E(Malla.Laca).P(0).Cuad(P2(u0, v0), P2(u0, v1), P2(u1, v1), P2(u1, v0), vid); }
            // cabina: tronco con lunas. zb = atrás y delante abajo; zt = arriba
            void Cabina(float y0, float y1, float zb0, float zb1, float zt0, float zt1, float wb, float wt, Color techo, int ventanas)
            {
                Vector3 a0 = V(-wb, y0, zb0), a1 = V(wb, y0, zb0), a2 = V(wb, y0, zb1), a3 = V(-wb, y0, zb1), t0 = V(-wt, y1, zt0), t1 = V(wt, y1, zt0), t2 = V(wt, y1, zt1), t3 = V(-wt, y1, zt1);
                m.E(Malla.Laca).P(1).Cuad(a0, t0, t1, a1, b).Cuad(a2, t2, t3, a3, b).Cuad(a1, t1, t2, a2, b).Cuad(a3, t3, t0, a0, b).P(techo == b ? 1 : 0).Cuad(t0, t3, t2, t1, techo); Luna(a0, t0, t1, a1, 0.08f, 0.14f, 0.92f, 0.90f); Luna(a2, t2, t3, a3, 0.06f, 0.08f, 0.94f, 0.92f);
                for (int i = 0; i < ventanas; i++) { float u0 = (i + 0.09f) / ventanas, u1 = (i + 0.93f) / ventanas; Luna(a1, t1, t2, a2, u0, 0.12f, u1, 0.88f); Luna(a3, t3, t0, a0, u0, 0.12f, u1, 0.88f); }
            }
            void Luces(float zf, float zr, float y, float x) { foreach (int s in new[] { -1, 1 }) { m.E(Malla.DeNoche).P(0).Caja(V(s * x, y, zf), V(0.34f, 0.16f, 0.05f), C(1, 0.96f, 0.84f)).Caja(V(s * x, y + 0.06f, zr), V(0.26f, 0.16f, 0.05f), C(0.90f, 0.12f, 0.09f)); } m.E(0); Imagen(m, V(0, y - 0.24f, zr - 0.035f), Vector3.back, 0.5f, 0.125f, CiudadLetras.Cartel("matricula"), Color.white); Imagen(m, V(0, y - 0.24f, zf + 0.035f), Vector3.forward, 0.5f, 0.125f, CiudadLetras.Cartel("matricula"), Color.white); }
            if (n == 0 || n == 1 || n == 2 || n == 5)
            {
                float h = n == 2 ? 1.02f : n == 0 ? 0.88f : 0.84f, s = n == 2 ? 0.34f : 0.26f, morro = n == 0 ? 0.62f : 0.68f, r = n == 2 ? 0.38f : 0.32f; m.E(Malla.Laca).P(1);
                m.Perfil(new[] { Q(-l, s + 0.06f), Q(-l + 0.02f, h - 0.14f), Q(-l + 0.16f, h), Q(l - 1.12f, h), Q(l - 0.12f, h * morro / 0.72f), Q(l, h * 0.62f), Q(l, s + 0.06f) }, -w, w, b, b); m.E(Malla.Mate).P(0).Caja(V(0, s, 0), V(W * 0.98f, 0.16f, L * 0.985f), bajo).Caja(V(0, s + 0.16f, l - 0.02f), V(W * 0.7f, 0.14f, 0.08f), bajo);
                if (n == 0) Cabina(h - 0.01f, 1.48f, -l + 0.12f, l - 0.92f, -l + 0.42f, l - 1.66f, w * 0.94f, w * 0.76f, b, 2); else if (n == 2) Cabina(h - 0.01f, 1.74f, -l + 0.10f, l - 1.15f, -l + 0.26f, l - 1.72f, w * 0.95f, w * 0.82f, C(0.16f, 0.17f, 0.18f), 3); else Cabina(h - 0.01f, 1.42f, -l + 0.62f, l - 1.10f, -l + 1.18f, l - 1.94f, w * 0.93f, w * 0.74f, b, 2);
                foreach (int q in new[] { -1, 1 }) m.E(Malla.Laca).P(1).Caja(V(q * (w + 0.07f), h + 0.08f, l - 1.32f), V(0.16f, 0.12f, 0.12f), b); Luces(l, -l, h * 0.70f, w - 0.30f); Ruedas(r, -l * 0.62f, l * 0.62f);
                if (n == 2) { foreach (int q in new[] { -1, 1 }) m.E(0).P(0).Barra(V(q * 0.62f, 1.82f, -1.5f), V(q * 0.62f, 1.82f, 0.3f), 0.05f, llanta); }
                if (n == 5) { var am = C(0.97f, 0.76f, 0.12f); foreach (int q in new[] { -1, 1 }) m.E(Malla.Laca).P(0).Caja(V(q * (w + 0.004f), h * 0.66f, -0.28f), V(0.012f, h * 0.52f, 1.9f), am); m.E(0).Caja(V(0, 1.53f, -0.35f), V(0.62f, 0.22f, 0.2f), am); Imagen(m, V(0, 1.53f, -0.245f), Vector3.forward, 0.56f, 0.2f, CiudadLetras.Icono("taxi"), Tinta, 17); Imagen(m, V(0, 1.53f, -0.455f), Vector3.back, 0.56f, 0.2f, CiudadLetras.Icono("taxi"), Tinta, 17); }
            }
            else if (n == 3)   // camión de reparto
            {
                m.E(Malla.Laca).P(1).Perfil(new[] { Q(l - 1.75f, 0.55f), Q(l - 1.75f, 2.15f), Q(l - 0.62f, 2.15f), Q(l - 0.10f, 1.25f), Q(l, 1.15f), Q(l, 0.55f) }, -w * 0.94f, w * 0.94f, b, b); Luna(V(w * 0.94f, 1.25f, l - 0.10f), V(w * 0.94f, 2.15f, l - 0.62f), V(-w * 0.94f, 2.15f, l - 0.62f), V(-w * 0.94f, 1.25f, l - 0.10f), 0.06f, 0.06f, 0.94f, 0.92f);
                foreach (int s in new[] { -1, 1 }) { m.E(Malla.Laca).P(0).Cuad(V(s * (w * 0.94f + 0.012f), 1.28f, s > 0 ? l - 1.5f : l - 0.42f), V(s * (w * 0.94f + 0.012f), 1.98f, s > 0 ? l - 1.5f : l - 0.68f), V(s * (w * 0.94f + 0.012f), 1.98f, s > 0 ? l - 0.68f : l - 1.5f), V(s * (w * 0.94f + 0.012f), 1.28f, s > 0 ? l - 0.42f : l - 1.5f), vid); }
                m.E(0).P(0).Caja(V(0, 1.95f, -0.95f), V(W, 2.5f, L - 2.0f), C(0.92f, 0.90f, 0.85f)).Caja(V(0, 0.52f, -0.2f), V(W * 0.8f, 0.3f, L - 0.6f), bajo); Imagen(m, V(w + 0.01f, 2.0f, -0.95f), Vector3.right, 3.9f, 1.95f, CiudadLetras.Cartel("v_patata"), Color.white); Imagen(m, V(-w - 0.01f, 2.0f, -0.95f), Vector3.left, 3.9f, 1.95f, CiudadLetras.Cartel("v_patata"), Color.white); m.E(5).Cuad(V(-w * 0.9f, 0.8f, -l + 0.03f), V(-w * 0.9f, 3.1f, -l + 0.03f), V(w * 0.9f, 3.1f, -l + 0.03f), V(w * 0.9f, 0.8f, -l + 0.03f), C(0.80f, 0.79f, 0.75f), 2, 9);
                Luces(l, -l + 0.02f, 0.82f, w - 0.32f); Ruedas(0.44f, -l * 0.55f, l * 0.66f);
            }
            else   // autobús
            {
                var az = C(0.15f, 0.40f, 0.46f); m.E(Malla.Laca).P(0).Perfil(new[] { Q(-l, 0.42f), Q(-l, 2.85f), Q(-l + 0.2f, 3.05f), Q(l - 0.35f, 3.05f), Q(l - 0.02f, 2.5f), Q(l, 0.42f) }, -w, w, C(0.92f, 0.90f, 0.84f), C(0.92f, 0.90f, 0.84f)); foreach (int s in new[] { -1, 1 }) { m.E(Malla.Laca).Caja(V(s * (w + 0.004f), 0.86f, 0), V(0.014f, 0.86f, L * 0.985f), az); for (int i = 0; i < 6; i++) m.E(Malla.Laca).Caja(V(s * (w + 0.006f), 1.98f, -l + 1.0f + i * 1.48f), V(0.02f, 1.0f, 1.32f), vid); Imagen(m, V(s * (w + 0.02f), 0.88f, -1.2f), new Vector3(s, 0, 0), 1.62f, 0.81f, CiudadLetras.Cartel(s > 0 ? "v_rumanos" : "v_joan"), Color.white); }
                Luna(V(w, 1.05f, l - 0.004f), V(w, 2.5f, l - 0.02f), V(-w, 2.5f, l - 0.02f), V(-w, 1.05f, l - 0.004f), 0.05f, 0.02f, 0.95f, 0.98f); m.E(0).Caja(V(0, 2.74f, l - 0.1f), V(1.5f, 0.3f, 0.12f), Tinta); Imagen(m, V(0, 2.74f, l - 0.03f), Vector3.forward, 0.42f, 0.3f, CiudadLetras.Icono("bus"), Tinta, 17); m.Caja(V(0, 0.4f, 0), V(W * 0.96f, 0.2f, L * 0.98f), bajo).Caja(V(0, 3.12f, -1), V(1.6f, 0.18f, 2.4f), Zinc); Luces(l, -l, 0.72f, w - 0.36f); Ruedas(0.48f, -l * 0.52f, l * 0.62f);
            }
            return coches[n] = m.Hacer("Coche " + n);
        }

        // ================================================================ el recorrido
        static float Vuelta(in Bucle b) => 4 * (b.m.x + b.m.y - 2 * Curva) + 2 * Mathf.PI * Curva;
        static Vector2 Punto(in Bucle b, float s, out Vector2 dir)
        {
            float A = 2 * (b.m.x - Curva), B = 2 * (b.m.y - Curva), g = Mathf.PI / 2 * Curva; s = Mathf.Repeat(s, Vuelta(b)); Vector2 h = b.m - Vector2.one * Curva;
            for (int i = 0; i < 4; i++)
            {
                var d = i == 0 ? Vector2.right : i == 1 ? Vector2.down : i == 2 ? Vector2.left : Vector2.up; var fuera = new Vector2(-d.y, d.x); float l = i % 2 == 0 ? A : B; var esquina = new Vector2((d.x + fuera.x) * h.x, (d.y + fuera.y) * h.y);
                if (s < l) { dir = d; return b.c + esquina - d * (l - s) + fuera * Curva; } s -= l;
                if (s < g) { float a = s / Curva; dir = d * Mathf.Cos(a) - fuera * Mathf.Sin(a); return b.c + esquina + (fuera * Mathf.Cos(a) + d * Mathf.Sin(a)) * Curva; } s -= g;
            }
            dir = Vector2.right; return b.c;
        }

        void Trafico()
        {
            var a = new Azar(88);
            for (int i = 0; i < bucles.Length; i++)
            {
                float v = Vuelta(bucles[i]); int n = bucles[i].coches;
                for (int j = 0; j < n; j++)
                {
                    int m = i == 8 ? (j == 0 ? 4 : j == 2 ? 3 : j == 1 ? 5 : 1) : i == 4 ? 5 : a.Next(5) == 0 ? 3 : a.Next(3); var r = Malla.Copia(Coche(m), sueltas, Vector3.zero, Quaternion.identity); Malla.Pintar(r, m == 5 ? C(0.10f, 0.10f, 0.11f) : m == 3 ? Pinturas[1 + a.Next(3)] : Pinturas[a.Next(Pinturas.Length)]);
                    trafico.Add(new Auto { t = r.transform, r = r, bucle = i, modelo = m, s0 = v * (j + 0.15f * (float)a.NextDouble()) / n + i * 13, v = bucles[i].vel, medio = Anchos[m] / 2, largo = Largos[m] / 2, sombra = Mancha(r.transform, Anchos[m] * 1.25f, Largos[m] * 1.12f) });
                }
            }
        }
        /// <summary>Sombra de contacto: una mancha suave debajo del coche.</summary>
        public static Renderer Mancha(Transform padre, float ancho, float largo)
        {
            var g = new GameObject("Mancha"); g.transform.SetParent(padre, false); g.transform.localPosition = new Vector3(0, 0.03f, 0); if (!mancha) { mancha = new Mesh { name = "Mancha", vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; var c = new Color(0, 0, 0, 0.55f); mancha.colors = new[] { c, c, c, c }; }
            g.transform.localScale = new Vector3(ancho, 1, largo); g.AddComponent<MeshFilter>().sharedMesh = mancha; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Ambiente.MaterialParticulas; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        static Mesh mancha;

        void MoverTrafico(float dt)
        {
            for (int i = 0; i < trafico.Count; i++)
            {
                var c = trafico[i]; if (c.vuela || c.movil > 0) { c.golpe += dt; continue; } var b = bucles[c.bucle]; float s = c.s0 + c.v * Reloj; if (!b.horario) s = -s; var p = Punto(b, s, out var d); if (!b.horario) d = -d;
                c.golpe += dt; if (c.golpe < 2.5f) { float k = Mathf.Exp(-c.golpe * 2.2f); p += c.empuje * k * Mathf.Clamp01(c.golpe * 9); d = (d + new Vector2(-d.y, d.x) * (Mathf.Sin(c.golpe * 11) * 0.22f * k)).normalized; }
                c.pos = new Vector3(p.x, 0, p.y); c.dir = d; c.t.localPosition = c.pos; var q = Quaternion.LookRotation(new Vector3(d.x, 0, d.y)); if (c.golpe < 2.5f) q *= Quaternion.Euler(0, 0, Mathf.Sin(c.golpe * 15) * 8 * Mathf.Exp(-c.golpe * 2.6f)); c.t.localRotation = q;
            }
        }
        /// <summary>¿Choca con un coche en marcha? Lo empuja y dice por dónde.</summary>
        public Auto ChocaTrafico(Vector2 p, Vector2 d, Vector2 m, float y, out Vector2 fuera)
        {
            fuera = default; if (y > 1.4f) return null;
            for (int i = 0; i < trafico.Count; i++) { var c = trafico[i]; if (c.vuela) continue; float dx = c.pos.x - p.x, dz = c.pos.z - p.y, r = c.largo + m.magnitude; if (dx * dx + dz * dz > r * r) continue; if (Chocan(p, d, m, new Vector2(c.pos.x, c.pos.z), c.dir, new Vector2(c.largo, c.medio), out fuera)) return c; }
            return null;
        }
    }
}
