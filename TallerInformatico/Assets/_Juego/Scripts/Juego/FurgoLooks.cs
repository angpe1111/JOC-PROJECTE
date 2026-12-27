using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>Lo que se le nota a la furgoneta: se hace gigante, cambia de color en el modo loco, lleva escudo o imán, y lo que se le pone en el garaje.</summary>
    public partial class Furgo
    {
        /// <summary>El humo de derrapar (se cambia en el garaje).</summary>
        public Color ColorHumo { get => HumoDeColores ? Color.HSVToRGB(Mathf.Repeat(Time.time * 0.7f, 1), 0.65f, 1) * new Color(1, 1, 1, 0.55f) : colorHumo; set => colorHumo = value; } Color colorHumo = new Color(0.88f, 0.88f, 0.87f, 0.42f); public bool HumoDeColores;
        /// <summary>El claxon (se cambia en el garaje).</summary>
        public GestorSonido.Sonido Claxon = GestorSonido.Sonido.Bocina;
        bool eraLoco, eraGigante; float tTinte, tHalo; Renderer burbuja, iman;

        void Aspecto(float dt)
        {
            bool loco = tLoco > 0, grande = tGigante > 0;
            if (loco) { if ((tTinte -= dt) <= 0) { tTinte = 0.06f; Tintar(Color.HSVToRGB(Mathf.Repeat(Time.time * 0.9f, 1), 0.72f, 1f)); } } else if (eraLoco) Tintar(color); eraLoco = loco;
            if (grande != eraGigante) { eraGigante = grande; if (!DeCine) { Suena(grande ? GestorSonido.Sonido.PowerUp : GestorSonido.Sonido.PowerFin); Efectos.Polvo(transform.position + Vector3.up, Vector3.up, 16, new Color(0.9f, 0.9f, 0.9f, 0.5f), 1.6f); } }
            // crece y encoge con un rebote
            float meta = grande ? Gigante : 1; if (Mathf.Abs(escala - meta) > 0.001f || Mathf.Abs(velEscala) > 0.01f) { Muelle(ref escala, ref velEscala, meta, 90, 9, dt); escala = Mathf.Clamp(escala, 0.8f, Gigante * 1.2f); transform.localScale = Vector3.one * escala; }
            Pon(ref burbuja, tEscudo > 0, MBurbuja, Efectos.Transparente); if (burbuja && burbuja.enabled) { float k = tEscudo < 2 ? 0.5f + 0.5f * Mathf.Sin(Time.time * 18) : 1; Tine(burbuja, new Color(0.45f, 0.85f, 1f, 0.55f * k)); burbuja.transform.localScale = new Vector3(1.75f, 1.75f, 2.75f) * (1 + 0.02f * Mathf.Sin(Time.time * 6)); burbuja.transform.localRotation = Quaternion.Euler(0, Time.time * 40, 0); }
            Pon(ref iman, tIman > 0, MIman, null); if (iman && iman.enabled) { iman.transform.localPosition = new Vector3(0, 3.1f + 0.08f * Mathf.Sin(Time.time * 7), -0.4f); iman.transform.localRotation = Quaternion.Euler(0, Time.time * 160, 0); }
        }
        void Pon(ref Renderer r, bool ver, System.Func<Mesh> malla, Material mat)
        {
            if (!ver) { if (r && r.enabled) r.enabled = false; return; } if (!r) { r = Malla.Copia(malla(), cuerpo, Vector3.up * 1.1f, Quaternion.identity, false); if (mat) r.sharedMaterial = mat; } if (!r.enabled) r.enabled = true;
        }
        static MaterialPropertyBlock bloque; static void Tine(Renderer r, Color c) { (bloque ??= new MaterialPropertyBlock()).SetColor("_Color", c); r.SetPropertyBlock(bloque); }

        // ---------------------------------------------------------------- lo del techo
        internal int paquete = -1; Renderer techo; int queTecho; static readonly Mesh[] techos = new Mesh[8];
        public void PonTecho(int n)
        {
            n = Mathf.Clamp(n, 0, 7); if (n == queTecho) return; queTecho = n; if (techo) Destroy(techo.gameObject); techo = null; if (n > 0) techo = Malla.Copia(MTecho(n), cuerpo, new Vector3(0, 2.42f, n == 4 ? 0.95f : -0.75f), Quaternion.identity);
        }
        /// <summary>1 sirena, 2 patito, 3 tabla de surf, 4 cuernos, 5 cohete, 6 patata, 7 corona. Apoyados en el techo (y = 0).</summary>
        public static Mesh MTecho(int n)
        {
            if (techos[n]) return techos[n]; var m = new Malla(); m.E(Malla.Laca).P(0); Vector3 V(float x, float y, float z) => new Vector3(x, y, z); Color C(float r, float g, float b) => new Color(r, g, b);
            if (n == 1)
            {
                m.E(0).Caja(V(0, 0.06f, 0), V(1.5f, 0.12f, 0.36f), C(0.14f, 0.15f, 0.17f)); foreach (int s in new[] { -1, 1 }) m.E(19).Caja(V(s * 0.46f, 0.24f, 0), V(0.5f, 0.24f, 0.3f), s < 0 ? C(1f, 0.22f, 0.14f) : C(0.25f, 0.5f, 1f)); m.E(0).Caja(V(0, 0.2f, 0), V(0.3f, 0.2f, 0.26f), C(0.92f, 0.92f, 0.9f));
            }
            else if (n == 2)
            {
                Color a = C(0.98f, 0.76f, 0.12f), b = C(1f, 0.88f, 0.35f); m.Bola(V(0, 0.48f, -0.1f), V(0.62f, 0.48f, 0.8f), a, b, 14, 9).Bola(V(0, 1.12f, 0.36f), V(0.42f, 0.42f, 0.42f), a, b, 14, 9).Bola(V(0, 0.72f, -0.86f), V(0.24f, 0.2f, 0.3f), a, b, 9, 6); foreach (int s in new[] { -1, 1 }) m.Bola(V(s * 0.56f, 0.56f, -0.14f), V(0.14f, 0.28f, 0.44f), a, b, 9, 6).Bola(V(s * 0.19f, 1.24f, 0.70f), V(0.07f, 0.09f, 0.05f), C(0.05f, 0.05f, 0.06f), C(0.05f, 0.05f, 0.06f), 7, 5);
                m.Bola(V(0, 1.04f, 0.82f), V(0.2f, 0.07f, 0.2f), C(0.93f, 0.40f, 0.08f), C(0.98f, 0.5f, 0.12f), 9, 5);
            }
            else if (n == 3)
            {
                Color t = C(0.95f, 0.92f, 0.84f), f = C(0.12f, 0.55f, 0.70f); foreach (float z in new[] { -0.6f, 0.6f }) m.E(0).Caja(V(0, 0.09f, z), V(1.5f, 0.07f, 0.1f), C(0.2f, 0.2f, 0.22f)); m.E(Malla.Laca).Bola(V(0.1f, 0.2f, 0.1f), V(0.36f, 0.07f, 1.75f), f, t, 14, 6).Caja(V(0.1f, 0.262f, 0.1f), V(0.09f, 0.02f, 2.7f), C(0.92f, 0.42f, 0.16f)); foreach (int s in new[] { -1, 1 }) m.Caja(V(0.1f + s * 0.16f, 0.36f, -1.25f), V(0.03f, 0.24f, 0.22f), f);
            }
            else if (n == 4)
            {
                Color h = C(0.93f, 0.88f, 0.76f), p = C(0.42f, 0.30f, 0.20f); m.E(0); foreach (int s in new[] { -1, 1 }) { var pts = new[] { V(s * 0.35f, 0.05f, 0), V(s * 0.85f, 0.10f, 0.05f), V(s * 1.22f, 0.42f, 0.14f), V(s * 1.28f, 0.88f, 0.26f) }; for (int i = 0; i < 3; i++) m.Barra(pts[i], pts[i + 1] + (pts[i + 1] - pts[i]) * 0.08f, 0.26f - i * 0.075f, Color.Lerp(h, p, i / 2.4f)); } m.Bola(V(0, 0.08f, 0), V(0.46f, 0.16f, 0.24f), p, p * 1.4f, 10, 6);
            }
            else if (n == 5)
            {
                Color b = C(0.94f, 0.94f, 0.92f), r = C(0.88f, 0.22f, 0.14f); foreach (float z in new[] { -0.55f, 0.55f }) m.E(0).Caja(V(0, 0.14f, z), V(0.5f, 0.28f, 0.12f), C(0.2f, 0.2f, 0.22f)); m.En(V(0, 0.52f, -1.0f), Quaternion.Euler(90, 0, 0)).E(Malla.Laca).Cil(Vector3.zero, 0.27f, 0.32f, 1.7f, 14, b, null, false).Cil(V(0, 1.7f, 0), 0.32f, 0.02f, 0.62f, 14, r).Cil(V(0, 0.55f, 0), 0.325f, 0.325f, 0.16f, 14, r, null, false).E(0).Cil(V(0, -0.2f, 0), 0.32f, 0.2f, 0.2f, 12, C(0.2f, 0.21f, 0.23f), null, false).En(Vector3.zero);
                for (int i = 0; i < 4; i++) { float a = (45 + i * 90) * Mathf.Deg2Rad; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); m.E(Malla.Laca).Barra(V(0, 0.52f, -0.95f) + d * 0.3f, V(0, 0.52f, -1.15f) + d * 0.66f, 0.12f, r); } m.E(Malla.Brilla).Bola(V(0, 0.80f, 0.35f), V(0.13f, 0.08f, 0.13f), C(0.4f, 0.85f, 1f), C(0.7f, 0.95f, 1f), 9, 5);
            }
            else if (n == 6) Patata(m, V(0, 0.72f, -0.1f), 1);
            else if (n == 7)
            {
                Color o = C(0.98f, 0.76f, 0.18f); m.Cil(V(0, 0, 0), 0.62f, 0.66f, 0.3f, 16, o, null, false); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var l = V(-d.z, 0, d.x); m.Tri(d * 0.64f + l * 0.24f + Vector3.up * 0.28f, d * 0.72f + Vector3.up * 0.82f, d * 0.64f - l * 0.24f + Vector3.up * 0.28f, o).Tri(d * 0.62f - l * 0.24f + Vector3.up * 0.28f, d * 0.70f + Vector3.up * 0.82f, d * 0.62f + l * 0.24f + Vector3.up * 0.28f, o * 0.7f).Bola(d * 0.72f + Vector3.up * 0.86f, Vector3.one * 0.08f, C(0.9f, 0.2f, 0.2f), C(1f, 0.5f, 0.4f), 7, 5); } m.Bola(V(0, 0.22f, 0), V(0.56f, 0.34f, 0.56f), C(0.55f, 0.10f, 0.16f), C(0.78f, 0.16f, 0.22f), 12, 7);
            }
            return techos[n] = m.Hacer("Techo " + n);
        }
        /// <summary>La patata de la competencia: abollada, con sus ojos y sus brotes.</summary>
        public static void Patata(Malla m, Vector3 p, float k)
        {
            Color a = new Color(0.55f, 0.38f, 0.20f), b = new Color(0.82f, 0.64f, 0.38f), o = new Color(0.34f, 0.22f, 0.12f), v = new Color(0.45f, 0.62f, 0.26f), bl = new Color(0.97f, 0.97f, 0.95f), ne = new Color(0.06f, 0.05f, 0.05f); m.E(0).Bola(p, new Vector3(0.80f, 0.66f, 1.16f) * k, a, b, 16, 10, 0.16f, 5);
            for (int i = 0; i < 9; i++) { float g = i * 2.4f, h = -0.4f + i % 4 * 0.33f; var d = new Vector3(Mathf.Cos(g) * Mathf.Sqrt(1 - h * h), h, Mathf.Sin(g) * Mathf.Sqrt(1 - h * h)); m.Bola(p + Vector3.Scale(d, new Vector3(0.78f, 0.64f, 1.13f) * k), Vector3.one * 0.07f * k, o, o, 6, 4); }
            for (int i = 0; i < 3; i++) m.Barra(p + new Vector3(-0.12f + i * 0.13f, 0.60f, -0.2f + i * 0.1f) * k, p + new Vector3(-0.22f + i * 0.2f, 0.92f, -0.24f + i * 0.12f) * k, 0.055f * k, v);
            // la cara, de enfadada
            foreach (int s in new[] { -1, 1 }) m.E(Malla.Brilla).Bola(p + new Vector3(s * 0.27f, 0.20f, 1.0f) * k, new Vector3(0.19f, 0.21f, 0.12f) * k, bl, bl, 10, 7).E(0).Bola(p + new Vector3(s * 0.23f, 0.17f, 1.10f) * k, new Vector3(0.08f, 0.10f, 0.06f) * k, ne, ne, 7, 5).Barra(p + new Vector3(s * 0.10f, 0.36f, 1.08f) * k, p + new Vector3(s * 0.46f, 0.50f, 0.96f) * k, 0.075f * k, ne);
            m.E(0).Barra(p + new Vector3(-0.26f, -0.20f, 1.05f) * k, p + new Vector3(0, -0.12f, 1.12f) * k, 0.06f * k, ne).Barra(p + new Vector3(0, -0.12f, 1.12f) * k, p + new Vector3(0.26f, -0.20f, 1.05f) * k, 0.06f * k, ne);
        }
        /// <summary>Para enseñarla en el garaje sin nadie dentro.</summary>
        public int QueTecho => queTecho;

        static Mesh mBurbuja, mIman;
        /// <summary>El escudo: una jaula de luz alrededor, más fuerte por abajo.</summary>
        static Mesh MBurbuja()
        {
            if (mBurbuja) return mBurbuja; var v = new System.Collections.Generic.List<Vector3>(); var c = new System.Collections.Generic.List<Color>(); var t = new System.Collections.Generic.List<int>(); const int N = 12, L = 5;
            for (int y = 0; y < L; y++) for (int x = 0; x < N; x++)
                {
                    Vector3 P(float a, float b) { a *= Mathf.PI * 2 / N; b = -0.35f + b * 1.75f / L; return new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a)); } int i = v.Count; float o = y % 2 * 0.5f; Vector3 q0 = P(x + o + 0.05f, y + 0.05f), q1 = P(x + o + 0.05f, y + 0.95f), q2 = P(x + o + 0.95f, y + 0.95f), q3 = P(x + o + 0.95f, y + 0.05f); float al = Mathf.Lerp(0.5f, 0.16f, y / (L - 1f));
                    v.Add(q0); v.Add(q1); v.Add(q2); v.Add(q3); c.Add(new Color(1, 1, 1, al)); c.Add(new Color(1, 1, 1, al * 0.35f)); c.Add(new Color(1, 1, 1, al * 0.35f)); c.Add(new Color(1, 1, 1, al)); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i, i + 2, i + 1, i, i + 3, i + 2 });
                }
            mBurbuja = new Mesh { name = "Escudo" }; mBurbuja.SetVertices(v); mBurbuja.SetColors(c); mBurbuja.SetTriangles(t, 0); mBurbuja.RecalculateBounds(); return mBurbuja;
        }
        /// <summary>Un imán de los de dibujos: herradura roja con las puntas claras.</summary>
        public static Mesh MIman()
        {
            if (mIman) return mIman; var m = new Malla(); Color ro = new Color(0.88f, 0.16f, 0.14f), cl = new Color(0.90f, 0.91f, 0.92f); m.E(Malla.Laca).P(0); const int N = 9; for (int i = 0; i < N; i++) { float a0 = Mathf.PI * i / N, a1 = Mathf.PI * (i + 1.06f) / N; m.Barra(new Vector3(Mathf.Cos(a0) * 0.42f, Mathf.Sin(a0) * 0.42f, 0), new Vector3(Mathf.Cos(a1) * 0.42f, Mathf.Sin(a1) * 0.42f, 0), 0.25f, ro); }
            foreach (int s in new[] { -1, 1 }) m.Caja(new Vector3(s * 0.42f, -0.16f, 0), new Vector3(0.25f, 0.34f, 0.25f), ro, null, true).Caja(new Vector3(s * 0.42f, -0.43f, 0), new Vector3(0.26f, 0.22f, 0.26f), cl, null, true); return mIman = m.Hacer("Imán");
        }
    }
}
