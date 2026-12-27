using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El dibujo de la furgoneta de reparto: la misma del taller (blanca, cuadrada, con su franja) preparada para la calle. La franja, el techo y
    /// las insignias llevan el color de cada jugador, la cabina está abierta para que se vea quién conduce y detrás cabe la carga.
    /// </summary>
    public partial class Furgo
    {
        static Mesh mCuerpo, mFreno, mPuertaI, mPuertaD, mRueda, mCristal, mHaz;
        static Color C(float r, float g, float b) => new Color(r, g, b, 1);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Mallas()
        {
            if (mCuerpo) return; const float w = 0.98f, y0 = 0.46f, y1 = 2.42f, zr = -2.04f, zc = 0.62f; Color bl = C(0.93f, 0.92f, 0.88f), osc = C(0.15f, 0.16f, 0.18f), gris = C(0.34f, 0.37f, 0.40f), den = C(0.30f, 0.32f, 0.35f), tabla = C(0.58f, 0.44f, 0.30f), crema = C(0.95f, 0.91f, 0.82f), naranja = C(0.93f, 0.46f, 0.15f);
            var m = new Malla();
            void Dos(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color f, Color dd) { m.E(Malla.Laca).P(0).Cuad(a, b, c, d, f); m.E(0).Cuad(d, c, b, a, dd); }
            // un panel del costado 's' entre za (detrás) y zb (delante), con las alturas de cada extremo
            void Panel(int s, float za, float a0, float a1, float zb, float b0, float b1, Color f, float x = w) { Vector3 A = V(s * x, a0, za), B = V(s * x, a1, za), D = V(s * x, b1, zb), E = V(s * x, b0, zb); if (s > 0) Dos(A, B, D, E, f, den); else Dos(E, D, B, A, f, den); }
            void Franja(int s, float za, float a0, float a1, float zb, float b0, float b1) { float x = w + 0.008f; Vector3 A = V(s * x, a0, za), B = V(s * x, a1, za), D = V(s * x, b1, zb), E = V(s * x, b0, zb); m.E(Malla.Laca).P(1); if (s > 0) m.Cuad(A, B, D, E, Color.white); else m.Cuad(E, D, B, A, Color.white); m.P(0); }
            foreach (int s in new[] { -1, 1 })
            {
                Panel(s, zr, y0, y1, zc, y0, y1, bl); Panel(s, zc, y0, y1, 0.74f, y0, y1, bl); Panel(s, 0.74f, y0, 1.58f, 1.46f, y0, 1.58f, bl); Panel(s, 1.46f, y0, 1.58f, 2.06f, y0, 1.34f, bl); Panel(s, 2.06f, y0, 1.34f, 2.14f, y0, 1.02f, bl); Panel(s, 0.74f, 2.26f, y1, 0.97f, 2.24f, 2.38f, bl);
                { Vector3 A = V(s * w, 1.58f, 1.36f), B = V(s * w, 2.26f, 0.92f), D = V(s * w, 2.34f, 1.00f), E = V(s * w, 1.58f, 1.46f); if (s > 0) Dos(A, B, D, E, bl, den); else Dos(E, D, B, A, bl, den); }
                Franja(s, zr + 0.03f, 0.98f, 1.24f, zc, 0.98f, 1.24f); Franja(s, zc, 0.98f, 1.24f, 1.46f, 0.98f, 1.24f); Franja(s, 1.46f, 0.98f, 1.24f, 2.06f, 0.98f, 1.16f); Franja(s, zr + 0.03f, 1.30f, 1.345f, 1.46f, 1.30f, 1.345f);
                // juntas de la puerta, tirador, retrovisor y aletas
                m.E(0).Caja(V(s * w, 1.02f, zc + 0.02f), V(0.015f, 1.1f, 0.022f), osc).Caja(V(s * w, 1.02f, 1.44f), V(0.015f, 1.1f, 0.022f), osc).Caja(V(s * (w + 0.012f), 1.42f, 0.80f), V(0.03f, 0.05f, 0.18f), osc).Barra(V(s * w, 1.62f, 1.34f), V(s * 1.14f, 1.74f, 1.36f), 0.035f, osc).Caja(V(s * 1.16f, 1.80f, 1.36f), V(0.07f, 0.34f, 0.20f), osc, null, true);
                foreach (float z in new[] { 1.30f, -1.28f }) for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 9, b = Mathf.PI * (i + 1) / 9, x = s * (w + 0.014f); Vector3 O = V(x, 0.42f, z), A = V(x, 0.42f + Mathf.Sin(a) * 0.54f, z + Mathf.Cos(a) * 0.54f), B = V(x, 0.42f + Mathf.Sin(b) * 0.54f, z + Mathf.Cos(b) * 0.54f); if (s > 0) m.Tri(O, B, A, osc); else m.Tri(O, A, B, osc); }
                m.Caja(V(s * (w - 0.02f), 0.47f, 0), V(0.08f, 0.14f, 1.5f), gris);
                // el cartel del taller en el costado
                m.P(0); Ciudad.Imagen(m, V(s * (w + 0.012f), 1.86f, -0.86f), V(s, 0, 0), 1.92f, 0.96f, CiudadLetras.Cartel("furgo"), Color.white); m.E(0);
            }
            // techo con su franja y una flecha, para reconocerla desde arriba
            Dos(V(-w, y1, zr), V(-w, y1, 0.92f), V(w, y1, 0.92f), V(w, y1, zr), bl, den); Dos(V(-w, y1, 0.92f), V(-w, 2.34f, 1.00f), V(w, 2.34f, 1.00f), V(w, y1, 0.92f), bl, den); m.E(Malla.Laca).P(1).Piso(-0.52f, zr + 0.05f, 0.52f, 0.16f, y1 + 0.008f, Color.white);
            { var r = CiudadLetras.Icono("caja"); m.E(17, 0).P(1); float q = 0.44f; m.Cuad(V(-q, y1 + 0.014f, -1.0f - q), V(-q, y1 + 0.014f, -1.0f + q), V(q, y1 + 0.014f, -1.0f + q), V(q, y1 + 0.014f, -1.0f - q), Color.white, r.xMin, r.yMin, r.xMax, r.yMax); m.E(0).P(0); }
            // parabrisas (hueco), capó, morro y faros
            foreach (int s in new[] { -1, 1 }) { Vector3 A = V(s * w, 1.58f, 1.46f), B = V(s * w, 2.34f, 1.00f), D = V(s * (w - 0.10f), 2.34f, 1.00f), E = V(s * (w - 0.10f), 1.58f, 1.46f); if (s > 0) Dos(A, B, D, E, bl, den); else Dos(E, D, B, A, bl, den); }
            Dos(V(w, 1.34f, 2.06f), V(w, 1.58f, 1.46f), V(-w, 1.58f, 1.46f), V(-w, 1.34f, 2.06f), bl, osc); Dos(V(w, 1.02f, 2.14f), V(w, 1.34f, 2.06f), V(-w, 1.34f, 2.06f), V(-w, 1.02f, 2.14f), bl, osc); Dos(V(w, y0, 2.14f), V(w, 1.02f, 2.14f), V(-w, 1.02f, 2.14f), V(-w, y0, 2.14f), bl, osc);
            m.E(Malla.Laca).P(1); foreach (int s in new[] { -1, 1 }) { float a = s > 0 ? 0.12f : -0.44f, b = s > 0 ? 0.44f : -0.12f; m.Cuad(V(b, 1.348f, 2.06f), V(b, 1.588f, 1.46f), V(a, 1.588f, 1.46f), V(a, 1.348f, 2.06f), Color.white).Cuad(V(b, 1.02f, 2.150f), V(b, 1.34f, 2.070f), V(a, 1.34f, 2.070f), V(a, 1.02f, 2.150f), Color.white); } m.P(0);
            m.E(0).Caja(V(0, 0.84f, 2.145f), V(0.92f, 0.24f, 0.03f), osc); for (int i = 0; i < 3; i++) m.Caja(V(0, 0.77f + i * 0.07f, 2.165f), V(0.86f, 0.022f, 0.02f), gris); foreach (int s in new[] { -1, 1 }) { m.E(Malla.DeNoche).Caja(V(s * 0.72f, 0.94f, 2.15f), V(0.38f, 0.20f, 0.05f), C(1f, 0.96f, 0.84f)).Caja(V(s * 0.955f, 0.94f, 2.12f), V(0.08f, 0.20f, 0.10f), naranja); m.E(0); }
            m.Caja(V(0, 0.50f, 2.18f), V(2.02f, 0.22f, 0.20f), gris, null, true); Ciudad.Imagen(m, V(0, 0.52f, 2.29f), Vector3.forward, 0.62f, 0.155f, CiudadLetras.Cartel("matricula"), Color.white); m.E(0).Caja(V(0, 0.42f, 0), V(1.7f, 0.16f, 4.1f), osc, null, true);
            // la cabina por dentro: suelo, mampara, asientos, salpicadero y volante
            m.Piso(-w, zc, w, 2.0f, 0.62f, osc); Dos(V(w, 0.5f, zc), V(w, y1, zc), V(-w, y1, zc), V(-w, 0.5f, zc), den, C(0.46f, 0.47f, 0.47f)); foreach (int s in new[] { -1, 1 }) m.Caja(V(s * 0.46f, 0.88f, 0.92f), V(0.66f, 0.46f, 0.5f), C(0.22f, 0.25f, 0.29f)).Caja(V(s * 0.46f, 1.44f, 0.70f), V(0.62f, 0.8f, 0.13f), C(0.22f, 0.25f, 0.29f));
            m.Caja(V(0, 1.30f, 1.56f), V(1.88f, 0.44f, 0.34f), C(0.20f, 0.21f, 0.23f)).E(Malla.Brilla).Caja(V(0.05f, 1.42f, 1.385f), V(0.34f, 0.18f, 0.02f), C(0.35f, 0.85f, 0.75f)).E(0); m.En(V(-0.44f, 1.46f, 1.33f), Quaternion.Euler(-62, 0, 0)).Cil(Vector3.zero, 0.21f, 0.21f, 0.035f, 14, osc, gris).En(Vector3.zero).Barra(V(-0.44f, 1.46f, 1.33f), V(-0.44f, 1.3f, 1.5f), 0.05f, osc);
            // la caja: suelo de tablas y marco de la puerta de atrás
            for (int i = 0; i < 7; i++) m.Piso(-w + i * 0.28f, zr, -w + i * 0.28f + 0.268f, zc, 0.54f, tabla * (i % 2 == 0 ? 1 : 0.92f)); m.Piso(-w, zr, w, zc, 0.535f, osc);
            m.E(Malla.Laca).Caja(V(0, 2.36f, zr - 0.005f), V(1.96f, 0.12f, 0.05f), bl, null, true).Caja(V(0, 0.50f, zr - 0.005f), V(1.96f, 0.09f, 0.05f), bl); foreach (int s in new[] { -1, 1 }) m.Caja(V(s * 0.955f, 1.42f, zr - 0.005f), V(0.05f, 1.9f, 0.05f), bl); m.E(0).Caja(V(0, 0.43f, -2.16f), V(2.0f, 0.18f, 0.22f), gris, null, true); Ciudad.Imagen(m, V(0, 0.43f, -2.285f), Vector3.back, 1.36f, 0.17f, CiudadLetras.Cartel("peligro"), Color.white);
            m.E(0); foreach (int s in new[] { -1, 1 }) { m.En(V(s * 0.5f, 0.30f, -2.30f), Quaternion.Euler(90, 0, 0)).Cil(Vector3.zero, 0.07f, 0.07f, 0.3f, 8, C(0.7f, 0.7f, 0.7f), osc).En(Vector3.zero); m.E(Malla.DeNoche).Caja(V(s * 0.965f, 0.80f, zr - 0.04f), V(0.09f, 0.34f, 0.05f), C(0.90f, 0.14f, 0.10f)).Caja(V(s * 0.965f, 1.06f, zr - 0.04f), V(0.09f, 0.14f, 0.05f), naranja).E(0); }
            // el cartel del techo y el avisador
            m.E(Malla.Laca).P(1).Caja(V(0, 2.66f, 0.42f), V(1.86f, 0.44f, 0.24f), Color.white, null, true).P(0).E(0); foreach (int s in new[] { -1, 1 }) m.Caja(V(s * 0.6f, 2.45f, 0.42f), V(0.08f, 0.1f, 0.2f), osc); Ciudad.Imagen(m, V(0, 2.665f, 0.297f), Vector3.back, 1.76f, 0.33f, CiudadLetras.Cartel("reparto"), Color.white); Ciudad.Imagen(m, V(0, 2.665f, 0.543f), Vector3.forward, 1.76f, 0.33f, CiudadLetras.Cartel("reparto"), Color.white);
            m.E(Malla.DeNoche).Caja(V(0, 2.95f, 0.42f), V(0.34f, 0.13f, 0.16f), naranja, null, true).E(0); mCuerpo = m.Hacer("Furgoneta de reparto");

            m = new Malla(); foreach (int s in new[] { -1, 1 }) m.E(Malla.Brilla).Caja(V(s * 0.965f, 0.80f, zr - 0.05f), V(0.11f, 0.36f, 0.06f), C(1f, 0.20f, 0.12f)); mFreno = m.Hacer("Luces de freno");
            Mesh Puerta(int s)
            {
                m = new Malla(); float a = s < 0 ? 0 : -0.925f, b = s < 0 ? 0.925f : 0; m.E(Malla.Laca).P(0).Cuad(V(a, 0.55f, 0), V(a, 2.30f, 0), V(b, 2.30f, 0), V(b, 0.55f, 0), bl).E(0).Cuad(V(b, 0.55f, 0.04f), V(b, 2.30f, 0.04f), V(a, 2.30f, 0.04f), V(a, 0.55f, 0.04f), den).Caja(V((a + b) / 2, 2.30f, 0.02f), V(0.925f, 0.01f, 0.04f), gris); float c = s < 0 ? 0.925f : -0.925f; m.Caja(V(c, 1.42f, 0.02f), V(0.012f, 1.75f, 0.045f), osc);
                m.E(Malla.Laca).P(1).Cuad(V(a, 0.98f, -0.008f), V(a, 1.24f, -0.008f), V(b, 1.24f, -0.008f), V(b, 0.98f, -0.008f), Color.white).Cuad(V(a, 1.30f, -0.008f), V(a, 1.345f, -0.008f), V(b, 1.345f, -0.008f), V(b, 1.30f, -0.008f), Color.white);
                // media insignia en cada puerta: cerradas, forman la caja entera
                var r = CiudadLetras.Icono("caja"); float q = 0.42f, x0 = s < 0 ? c - q : c, x1 = s < 0 ? c : c + q, u0 = s < 0 ? r.xMin : r.center.x, u1 = s < 0 ? r.center.x : r.xMax; m.E(17, 0).Cuad(V(x0, 1.40f, -0.010f), V(x0, 1.40f + q * 2, -0.010f), V(x1, 1.40f + q * 2, -0.010f), V(x1, 1.40f, -0.010f), Color.white, u0, r.yMin, u1, r.yMax).P(0).E(0);
                m.Caja(V(c - Mathf.Sign(c) * 0.10f, 1.12f, -0.03f), V(0.05f, 0.24f, 0.04f), osc); if (s > 0) Ciudad.Imagen(m, V(-0.46f, 0.76f, -0.012f), Vector3.back, 0.56f, 0.14f, CiudadLetras.Cartel("matricula"), Color.white); else Ciudad.Imagen(m, V(0.46f, 0.78f, -0.012f), Vector3.back, 0.56f, 0.28f, CiudadLetras.Cartel("v_9life"), Color.white); return m.Hacer("Puerta");
            }
            mPuertaI = Puerta(-1); mPuertaD = Puerta(1);
            m = new Malla().E(Malla.Mate).P(0).Rueda(Vector3.zero, 0.42f, 0.27f, C(0.09f, 0.09f, 0.10f), C(0.80f, 0.80f, 0.78f)); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5; foreach (int s in new[] { -1, 1 }) m.E(0).Caja(V(s * 0.128f, Mathf.Sin(a) * 0.13f, Mathf.Cos(a) * 0.13f), V(0.02f, 0.07f, 0.07f), osc); } mRueda = m.Hacer("Rueda");

            // cristales (casi nada, solo un brillo) y la luz de los faros en el suelo
            Mesh Plana(Vector3[] v, Color[] c, Vector2[] uv, int[] t) { var x = new Mesh { vertices = v, colors = c, uv = uv, triangles = t }; x.RecalculateBounds(); return x; }
            var g0 = new Color(0.55f, 0.75f, 0.85f, 0.16f); var g1 = new Color(1, 1, 1, 0.30f); Vector3 P(float x, float k) => new Vector3(x, Mathf.Lerp(1.58f, 2.34f, k), Mathf.Lerp(1.465f, 1.005f, k));
            mCristal = Plana(new[] { P(0.88f, 0), P(0.88f, 1), P(-0.88f, 1), P(-0.88f, 0), P(0.42f, 0), P(0.05f, 1), P(-0.22f, 1), P(0.15f, 0), P(0.02f, 0), P(-0.35f, 1), P(-0.43f, 1), P(-0.06f, 0), V(w, 1.58f, 0.74f), V(w, 2.26f, 0.74f), V(w, 2.26f, 0.92f), V(w, 1.58f, 1.36f), V(-w, 1.58f, 1.36f), V(-w, 2.26f, 0.92f), V(-w, 2.26f, 0.74f), V(-w, 1.58f, 0.74f) }, new[] { g0, g0, g0, g0, g1, g1, g1, g1, g1, g1, g1, g1, g0, g0, g0, g0, g0, g0, g0, g0 }, new Vector2[20], new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 9, 10, 8, 10, 11, 12, 13, 14, 12, 14, 15, 16, 17, 18, 16, 18, 19 });
            var lu = new Color(0.55f, 0.47f, 0.30f, 1); mHaz = Plana(new[] { V(-3.6f, 0.10f, 1.6f), V(-3.6f, 0.10f, 15), V(3.6f, 0.10f, 15), V(3.6f, 0.10f, 1.6f) }, new[] { lu, lu, lu, lu }, new[] { new Vector2(0, 0.05f), Vector2.up, Vector2.one, new Vector2(1, 0.05f) }, new[] { 0, 1, 2, 0, 2, 3 });
        }
    }
}
