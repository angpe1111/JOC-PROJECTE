using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Azar = System.Random;

namespace TallerInformatico
{
    /// <summary>
    /// Lo que se puede romper en la ciudad (farolas, bancos, puestos, cajas...), las monedas y los coches aparcados.
    /// Cada ordenador lo simula por su cuenta para todas las furgonetas que ve: es solo dibujo, no viaja nada por la red.
    /// </summary>
    public partial class Ciudad
    {
        public class Tipo { public string nombre; public Mesh malla; public float radio, alto, frena; public GestorSonido.Sonido suena = GestorSonido.Sonido.Golpe; public Color trozos; public bool hojas, agua, papeles; }
        public class Cosa { public Tipo tipo; public Transform t; public Renderer r; public Vector3 pos, vel, giro; public Quaternion rot; public float hace = -1; public bool quieta; }
        public class Moneda { public Transform t; public Vector3 pos, casa; public float hasta; public bool gorda; /// <summary>Las que van marcando el camino a una furgoneta: solo se cogen una vez.</summary>
            public Furgo miga; }

        public readonly List<Cosa> cosas = new List<Cosa>(); readonly List<Cosa> rotas = new List<Cosa>(); public readonly List<Moneda> monedas = new List<Moneda>();
        readonly List<int>[] rejaCosas = new List<int>[Nx * Nz]; readonly List<Rect> libres = new List<Rect>(); Transform sueltas;
        Tipo farola, arbol, papelera, banco, buzon, riego, mesa, cono, cajas, fruta, puesto, valla, maceta, senal, semaforo, aseo, seto, bolardo;

        // ================================================================ las piezas
        Tipo T(string n, Malla m, float radio, float alto, float frena, Color trozos, GestorSonido.Sonido s) => new Tipo { nombre = n, malla = m.Hacer(n), radio = radio, alto = alto, frena = frena, trozos = trozos, suena = s };
        void HacerTipos()
        {
            var S1 = GestorSonido.Sonido.Clonc; var S2 = GestorSonido.Sonido.Madera; var S3 = GestorSonido.Sonido.Golpe; Malla m; Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            var hierro = C(0.15f, 0.25f, 0.27f); var luz = C(1.0f, 0.86f, 0.58f);
            m = new Malla().E(0).Cil(V(0, 0, 0), 0.16f, 0.12f, 0.5f, 8, hierro).Cil(V(0, 0.5f, 0), 0.065f, 0.05f, 3.7f, 7, hierro, null, false).Barra(V(0, 4.05f, 0), V(0, 4.35f, 0.75f), 0.06f, hierro).Caja(V(0, 4.36f, 0.85f), V(0.3f, 0.12f, 0.56f), hierro); m.E(9).Caja(V(0, 4.28f, 0.85f), V(0.24f, 0.05f, 0.48f), luz, null, true); farola = T("Farola", m, 0.18f, 4.3f, 0.05f, hierro, S1);
            Color ab = C(0.16f, 0.31f, 0.14f), ar = C(0.48f, 0.62f, 0.25f); m = new Malla().E(0).Piso(-0.55f, -0.55f, 0.55f, 0.55f, 0.01f, C(0.30f, 0.22f, 0.15f)).Cil(V(0, 0, 0), 0.10f, 0.07f, 1.9f, 6, Tronco, null, false).Bola(V(0, 2.65f, 0), V(1.05f, 1.15f, 1.05f), ab, ar, 9, 6, 0.32f, 3).Bola(V(0.45f, 2.2f, 0.2f), V(0.6f, 0.55f, 0.6f), ab, ar, 7, 5, 0.3f, 8); arbol = T("Árbol", m, 0.16f, 3.4f, 0.10f, ar, S2); arbol.hojas = true;
            m = new Malla().E(5).Cil(V(0, 0.05f, 0), 0.26f, 0.29f, 0.78f, 10, C(0.16f, 0.42f, 0.38f), null, false).E(0).Cil(V(0, 0.83f, 0), 0.31f, 0.31f, 0.06f, 10, Tinta); papelera = T("Papelera", m, 0.3f, 0.9f, 0.03f, C(0.16f, 0.42f, 0.38f), S1); papelera.papeles = true;
            m = new Malla().E(0); for (int i = 0; i < 3; i++) m.Caja(V(0, 0.46f, -0.16f + i * 0.16f), V(1.7f, 0.05f, 0.12f), Madera, null, true); for (int i = 0; i < 2; i++) m.Caja(V(0, 0.70f + i * 0.17f, -0.27f), V(1.7f, 0.12f, 0.05f), Madera); foreach (int s in new[] { -1, 1 }) m.Caja(V(s * 0.68f, 0.23f, 0), V(0.07f, 0.46f, 0.46f), hierro).Caja(V(s * 0.68f, 0.66f, -0.30f), V(0.07f, 0.5f, 0.05f), hierro); banco = T("Banco", m, 0.75f, 0.9f, 0.07f, Madera, S2);
            m = new Malla().E(0).Cil(V(0, 0, 0), 0.27f, 0.27f, 1.05f, 12, C(0.95f, 0.74f, 0.14f), null, false).Cil(V(0, 1.05f, 0), 0.31f, 0.16f, 0.2f, 12, C(0.95f, 0.74f, 0.14f)).Caja(V(0, 0.86f, 0.255f), V(0.34f, 0.05f, 0.05f), Tinta); buzon = T("Buzón", m, 0.3f, 1.25f, 0.06f, C(0.95f, 0.92f, 0.84f), S1); buzon.papeles = true;
            m = new Malla().E(0).Cil(V(0, 0, 0), 0.17f, 0.15f, 0.55f, 9, C(0.84f, 0.22f, 0.16f)).Cil(V(0, 0.55f, 0), 0.19f, 0.06f, 0.18f, 9, C(0.84f, 0.22f, 0.16f)).Caja(V(0, 0.42f, 0), V(0.46f, 0.12f, 0.12f), C(0.86f, 0.82f, 0.72f)); riego = T("Boca de riego", m, 0.2f, 0.7f, 0.05f, C(0.84f, 0.22f, 0.16f), S1); riego.agua = true;
            m = new Malla().E(0).Cil(V(0, 0, 0), 0.04f, 0.04f, 0.74f, 6, hierro, null, false).Cil(V(0, 0.72f, 0), 0.42f, 0.42f, 0.04f, 12, Crema); foreach (int s in new[] { -1, 1 }) { m.Caja(V(s * 0.72f, 0.44f, 0), V(0.38f, 0.05f, 0.38f), Naranja, null, true).Caja(V(s * 0.90f, 0.68f, 0), V(0.04f, 0.42f, 0.36f), Naranja); for (int i = 0; i < 4; i++) m.Caja(V(s * 0.72f + (i % 2 * 2 - 1) * 0.16f, 0.22f, (i / 2 * 2 - 1) * 0.16f), V(0.035f, 0.44f, 0.035f), hierro); }
            m.Cil(V(0, 0.7f, 0), 0.025f, 0.025f, 1.7f, 5, Crema, null, false); for (int j = 0; j < 8; j++) { float u = j * Mathf.PI / 4, w = (j + 1) * Mathf.PI / 4; Vector3 a = V(Mathf.Cos(u) * 1.15f, 2.1f, Mathf.Sin(u) * 1.15f), b = V(Mathf.Cos(w) * 1.15f, 2.1f, Mathf.Sin(w) * 1.15f), o = V(0, 2.5f, 0); var c = j % 2 == 0 ? Naranja : Crema; m.Tri(a, o, b, c).Tri(a, b, o, c * 0.55f); } mesa = T("Mesa", m, 0.8f, 1.2f, 0.05f, Naranja, S2);
            m = new Malla().E(0).Caja(V(0, 0.03f, 0), V(0.42f, 0.06f, 0.42f), C(0.90f, 0.36f, 0.12f)).Cil(V(0, 0.06f, 0), 0.16f, 0.10f, 0.26f, 9, C(0.93f, 0.38f, 0.12f), null, false).Cil(V(0, 0.32f, 0), 0.10f, 0.07f, 0.15f, 9, Crema, null, false).Cil(V(0, 0.47f, 0), 0.07f, 0.03f, 0.16f, 9, C(0.93f, 0.38f, 0.12f)); cono = T("Cono", m, 0.22f, 0.6f, 0.01f, C(0.93f, 0.38f, 0.12f), GestorSonido.Sonido.Pisada);
            Color ct = C(0.74f, 0.56f, 0.36f), cinta = C(0.88f, 0.78f, 0.56f); m = new Malla().E(0); void Cj(Vector3 p, float l, float g) { m.En(p, g).Caja(V(0, l / 2, 0), V(l, l, l), ct).Caja(V(0, l / 2, 0), V(l * 0.16f, l * 1.004f, l * 1.004f), cinta).En(Vector3.zero); } Cj(V(-0.36f, 0, 0), 0.66f, 6); Cj(V(0.36f, 0, 0.1f), 0.58f, -14); Cj(V(0, 0.64f, 0.02f), 0.5f, 24); cajas = T("Cajas", m, 0.65f, 1.1f, 0.03f, ct, S3); cajas.papeles = true;
            var fr = new[] { C(0.92f, 0.46f, 0.10f), C(0.84f, 0.18f, 0.14f), C(0.52f, 0.68f, 0.20f), C(0.96f, 0.80f, 0.22f) }; m = new Malla().E(0); for (int q = 0; q < 2; q++) { m.En(V(q * 0.84f - 0.42f, 0, 0), q * 8 - 4).E(5).Caja(V(0, 0.2f, 0), V(0.78f, 0.4f, 0.56f), Madera * 1.2f).E(0); for (int i = 0; i < 12; i++) m.Bola(V(-0.28f + i % 4 * 0.19f, 0.44f, -0.17f + i / 4 * 0.17f), Vector3.one * 0.1f, fr[(q * 2 + i % 2) % 4] * 0.8f, fr[(q * 2 + i % 2) % 4], 5, 3); } m.En(Vector3.zero); fruta = T("Fruta", m, 0.7f, 0.55f, 0.03f, C(0.92f, 0.46f, 0.10f), S2);
            m = new Malla().E(0); for (int i = 0; i < 4; i++) m.Caja(V((i % 2 * 2 - 1) * 1.35f, 1.15f, (i / 2 * 2 - 1) * 0.8f), V(0.07f, 2.3f, 0.07f), Madera); m.E(5).Caja(V(0, 0.45f, 0.35f), V(2.6f, 0.9f, 0.9f), Madera * 1.1f).E(0); for (int i = 0; i < 18; i++) m.Bola(V(-1.1f + i % 6 * 0.44f, 0.98f, 0.12f + i / 6 * 0.24f), Vector3.one * 0.16f, fr[i % 6 / 2] * 0.8f, fr[i % 6 / 2], 5, 3);
            for (int j = 0; j < 6; j++) { float x0 = -1.6f + j * 3.2f / 6, x1 = x0 + 3.2f / 6; var c = j % 2 == 0 ? C(0.16f, 0.52f, 0.41f) : Crema; m.Cuad(V(x0, 2.05f, 1.15f), V(x0, 2.6f, -0.9f), V(x1, 2.6f, -0.9f), V(x1, 2.05f, 1.15f), c).Cuad(V(x1, 2.05f, 1.15f), V(x1, 2.6f, -0.9f), V(x0, 2.6f, -0.9f), V(x0, 2.05f, 1.15f), c * 0.6f).Cuad(V(x1, 1.82f, 1.15f), V(x1, 2.05f, 1.15f), V(x0, 2.05f, 1.15f), V(x0, 1.82f, 1.15f), c); } puesto = T("Puesto", m, 1.35f, 2.4f, 0.10f, C(0.92f, 0.46f, 0.10f), S2);
            m = new Malla().E(0); foreach (int s in new[] { -1, 1 }) m.Caja(V(s * 0.75f, 0.5f, 0), V(0.08f, 1.0f, 0.08f), Metal).Caja(V(s * 0.75f, 0.03f, 0), V(0.1f, 0.06f, 0.6f), Metal); Imagen(m, V(0, 0.78f, 0.05f), Vector3.forward, 1.8f, 0.24f, CiudadLetras.Cartel("peligro"), Color.white); Imagen(m, V(0, 0.78f, -0.05f), Vector3.back, 1.8f, 0.24f, CiudadLetras.Cartel("peligro"), Color.white); m.Caja(V(0, 0.78f, 0), V(1.8f, 0.26f, 0.08f), Tinta).E(19).Bola(V(0.75f, 1.08f, 0), Vector3.one * 0.09f, C(1, 0.6f, 0.1f), C(1, 0.6f, 0.1f), 6, 4); valla = T("Valla", m, 0.8f, 1.1f, 0.05f, C(0.98f, 0.77f, 0.19f), S1);
            m = new Malla().E(0).Cil(V(0, 0, 0), 0.32f, 0.44f, 0.55f, 10, C(0.76f, 0.42f, 0.28f), null, false).Cil(V(0, 0.45f, 0), 0.41f, 0.41f, 0.04f, 10, C(0.28f, 0.20f, 0.14f)).Bola(V(0, 0.85f, 0), V(0.48f, 0.46f, 0.48f), ab, ar, 8, 5, 0.35f, 5); for (int i = 0; i < 6; i++) m.Bola(V(Mathf.Cos(i) * 0.36f, 0.95f + i % 3 * 0.1f, Mathf.Sin(i) * 0.36f), Vector3.one * 0.09f, fr[1], fr[i % 2 * 3], 4, 3); maceta = T("Maceta", m, 0.42f, 1.1f, 0.05f, C(0.76f, 0.42f, 0.28f), S3); maceta.hojas = true;
            m = new Malla().E(0).Cil(V(0, 0, 0), 0.045f, 0.045f, 2.5f, 6, Zinc, null, false).En(V(0, 2.25f, 0.05f), Quaternion.Euler(90, 0, 0)).Cil(Vector3.zero, 0.36f, 0.36f, 0.04f, 8, C(0.80f, 0.16f, 0.13f)).En(Vector3.zero); Imagen(m, V(0, 2.25f, 0.10f), Vector3.forward, 0.52f, 0.52f, CiudadLetras.Icono("stop"), C(0.80f, 0.16f, 0.13f), 17); m.Caja(V(0, 2.25f, 0.03f), V(0.5f, 0.5f, 0.03f), Zinc); senal = T("Señal", m, 0.14f, 2.6f, 0.03f, C(0.80f, 0.16f, 0.13f), S1);
            m = new Malla().E(0).Cil(V(0, 0, 0), 0.09f, 0.07f, 3.4f, 7, hierro, null, false).Caja(V(0, 3.1f, 0.12f), V(0.34f, 0.98f, 0.26f), Tinta); var lu = new[] { C(0.25f, 0.95f, 0.45f), C(0.98f, 0.70f, 0.14f), C(1f, 0.20f, 0.14f) }; for (int i = 0; i < 3; i++) m.En(V(0, 2.8f + i * 0.3f, 0.25f), Quaternion.Euler(90, 0, 0)).E(i == 0 ? 8 : 0).Cil(Vector3.zero, 0.11f, 0.11f, 0.03f, 9, i == 0 ? lu[i] : lu[i] * 0.35f).En(Vector3.zero); semaforo = T("Semáforo", m, 0.18f, 3.5f, 0.05f, Tinta, S1);
            m = new Malla().E(5).Caja(V(0, 1.1f, 0), V(1.1f, 2.2f, 1.1f), C(0.16f, 0.48f, 0.66f), C(0.92f, 0.92f, 0.90f)).E(0).Caja(V(0, 1.05f, 0.56f), V(0.72f, 1.8f, 0.04f), C(0.84f, 0.88f, 0.90f)).Caja(V(0, 2.3f, 0), V(0.9f, 0.2f, 0.9f), Crema); aseo = T("Aseo", m, 0.6f, 2.3f, 0.08f, C(0.16f, 0.48f, 0.66f), S3); aseo.papeles = true;
            m = new Malla().E(0).Bola(V(-0.55f, 0.45f, 0), V(0.62f, 0.55f, 0.42f), ab, ar, 8, 5, 0.25f, 11).Bola(V(0.55f, 0.45f, 0), V(0.62f, 0.55f, 0.42f), ab, ar, 8, 5, 0.25f, 14); seto = T("Seto", m, 0.8f, 0.9f, 0.04f, ar, GestorSonido.Sonido.Pisada); seto.hojas = true;
            m = new Malla().E(0).Cil(V(0, 0, 0), 0.11f, 0.10f, 0.8f, 8, hierro).Cil(V(0, 0.6f, 0), 0.115f, 0.115f, 0.1f, 8, Crema, null, false); bolardo = T("Bolardo", m, 0.12f, 0.85f, 0.04f, hierro, S1);
        }

        // ================================================================ lo que tapa a la furgoneta
        readonly Dictionary<Camera, List<Renderer>> tapan = new Dictionary<Camera, List<Renderer>>();
        /// <summary>Las copas de árbol, sombrillas y toldos que quedan entre la cámara y la furgoneta no se pintan en esa cámara (su sombra sí).</summary>
        public void Despejar(Camera c, Vector3 de, Vector3 a)
        {
            if (!tapan.TryGetValue(c, out var l)) tapan[c] = l = new List<Renderer>(); l.Clear(); de = ALocal(de); a = ALocal(a); var v = a - de; float vv = Mathf.Max(0.01f, v.sqrMagnitude);
            for (int z = Iz(Mathf.Min(de.z - 4.5f, a.z - 2)); z <= Iz(Mathf.Max(de.z + 4.5f, a.z + 2)); z++) for (int x = Ix(Mathf.Min(de.x - 4.5f, a.x - 2)); x <= Ix(Mathf.Max(de.x + 4.5f, a.x + 2)); x++)
            {
                var q = rejaCosas[z * Nx + x]; if (q == null) continue;
                foreach (int i in q) { var o = cosas[i]; bool ar = o.tipo == arbol, pu = o.tipo == puesto; if (!ar && !pu && o.tipo != mesa || !o.r) continue; var p = (o.hace < 0 ? o.pos : ALocal(o.t.position)) + new Vector3(0, ar ? 2.6f : 2.2f, 0); float k = Mathf.Clamp01(Vector3.Dot(p - de, v) / vv); if ((de + v * k - p).sqrMagnitude < (ar ? 1.7f : pu ? 4 : 1.9f) || ar && (p - de).sqrMagnitude < 18 && Vector3.Dot(p - de, v) > 0) l.Add(o.r); }
            }
        }
        static void Quita(Camera c) { if (Instancia && Instancia.tapan.TryGetValue(c, out var l)) foreach (var r in l) if (r) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; }
        static void Devuelve(Camera c) { if (Instancia && Instancia.tapan.TryGetValue(c, out var l)) foreach (var r in l) if (r) r.shadowCastingMode = ShadowCastingMode.On; }

        // ================================================================ dónde va cada una
        bool Cabe(float x, float z) { var p = new Vector2(x, z); for (int i = 0; i < libres.Count; i++) if (libres[i].Contains(p)) return false; return true; }
        void Deja(float x, float z, float ancho, float fondo) => libres.Add(new Rect(x - ancho / 2, z - fondo / 2, ancho, fondo));
        void Pon(Tipo t, float x, float z, float giro = 0, float y = -1, bool fuerza = false)
        {
            if (!fuerza && !Cabe(x, z)) return; if (y < 0) y = Suelo(x, z); var p = new Vector3(x, y, z); var q = Quaternion.Euler(0, giro, 0); var r = Malla.Copia(t.malla, sueltas, p, q); int i = cosas.Count;
            cosas.Add(new Cosa { tipo = t, t = r.transform, r = r, pos = p, rot = q }); (rejaCosas[Iz(z) * Nx + Ix(x)] ??= new List<int>()).Add(i);
        }
        void Cosas()
        {
            sueltas = new GameObject("Sueltas").transform; sueltas.SetParent(transform, false); HacerTipos(); var a = new Azar(2024);
            foreach (var s in sitios) Deja(s.cliente.x, s.cliente.z, 3.2f, 3.2f);
            Deja(-21, -14, 15, 4); Deja(27, 28, 12, 5); Deja(27, 56, 12, 5); Deja(63, 28.5f, 12, 7); Deja(63, -28, 11, 4); Deja(63, -56, 11, 4); foreach (var o in new[] { new Vector2(0, 14), new Vector2(0, -14), new Vector2(14, 0), new Vector2(-14, 0) }) Deja(21 + o.x, o.y, 5.2f, 5.2f); foreach (var o in new[] { new Vector2(-21, -28), new Vector2(-21, -56), new Vector2(-63, -14), new Vector2(-63, 14), new Vector2(-35, 42), new Vector2(-7, 42) }) Deja(o.x, o.y, 5.4f, 5.4f); Deja(-49, -34.6f, 5, 7);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    var o = Manzana(c, r);
                    for (int lado = 0; lado < 4; lado++)
                    {
                        float g = lado * 90; var f = Quaternion.Euler(0, g, 0) * Vector3.forward; var d = Quaternion.Euler(0, g, 0) * Vector3.right;   // f: hacia la calle
                        void S(Tipo t, float l, float dentro = 0.62f, float gira = 0) { var p = f * (Medio - dentro) + d * l; Pon(t, o.x + p.x, o.y + p.z, g + gira); }
                        S(farola, -9.6f); S(farola, 4.2f); S(arbol, -5.2f); S(arbol, 8.6f); S(semaforo, 13.7f, 0.7f, 180); int v = (r * 4 + c + lado) % 6;
                        if (v == 0) { S(banco, -1.6f, 0.75f, 180); S(papelera, 0.4f); } else if (v == 1) { S(buzon, 1.2f, 0.62f, 180); S(maceta, -2.2f); S(maceta, 11.2f); } else if (v == 2) { S(riego, 1.6f); S(papelera, -7.4f); S(banco, -2.4f, 0.75f, 180); }
                        else if (v == 3) { S(mesa, -2.6f, 1.2f, 20); S(mesa, 0.6f, 1.2f, 50); S(maceta, -12.0f); } else if (v == 4) { S(cajas, -2.0f, 0.8f, 15); S(papelera, 1.6f); S(senal, -13.4f, 0.6f); } else { S(riego, -12.2f); S(cajas, 11.0f, 0.8f, -20); S(papelera, 1.2f); }
                    }
                }
            // lo de cada manzana especial
            foreach (var o in new[] { new Vector2(-21, -42), new Vector2(-63, 0) }) for (int i = 0; i < 7; i++) Pon(i % 3 == 0 ? cajas : i % 3 == 1 ? papelera : fruta, o.x + (i % 2 * 2 - 1) * R(a, 1.2f, 2.0f), o.y - 10 + i * 3.3f, R(a, 0, 360)); for (int i = 0; i < 7; i++) Pon(i % 2 == 0 ? cajas : papelera, -31 + i * 3.3f, 42 + (i % 2 * 2 - 1) * R(a, 1.2f, 2.0f), R(a, 0, 360));
            for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) { float x = 54.2f + i * 7.6f, z = -51.5f + j * 5.6f; if (x > 68 && z > -37) continue; Pon(puesto, x, z, (i + j) % 2 * 180, -1, true); Pon(fruta, x + 2.2f, z + (j % 2 * 2 - 1) * 1.1f, 90 + R(a, -20, 20)); if (i < 2) Pon(cajas, x - 2.3f, z - 0.9f, R(a, 0, 90)); }
            for (int i = 0; i < 8; i++) Pon(mesa, 51.2f + i % 2 * 23.6f, -53 + i / 2 * 6.4f, R(a, 0, 90));
            foreach (var p in new[] { new Vector2(24.6f, 44), new Vector2(26.2f, 44), new Vector2(27.8f, 44), new Vector2(29.4f, 44) }) Pon(aseo, p.x, p.y, 180, -1, true); for (int i = 0; i < 10; i++) Pon(cono, 24.4f + i % 2 * 5.2f, 28 + i / 2 * 2.6f, 0, -1, true); foreach (float x in new[] { 22.4f, 32.0f }) { Pon(valla, x, 26.4f, 0, -1, true); Pon(valla, x, 57.6f, 0, -1, true); } for (int i = 0; i < 3; i++) Pon(cajas, 23.5f, 35 + i * 2.2f, R(a, 0, 90), -1, true);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 7; j++) { float l = -11.4f + j * 1.9f * 2; if (Mathf.Abs(l) < 3.2f) continue; float g = i * 90; var p = Quaternion.Euler(0, g, 0) * new Vector3(l, 0, 12.5f); Pon(seto, 21 + p.x, p.z, g); } for (int i = 0; i < 4; i++) { float g = 45 + i * 90; var p = Quaternion.Euler(0, g, 0) * new Vector3(0, 0, 5.4f); Pon(banco, 21 + p.x, p.z, g + 180); Pon(papelera, 21 + p.x * 1.25f, p.z * 0.95f); }
            for (int i = 0; i < 6; i++) Pon(bolardo, 53.5f + i % 3 * 1.6f + i / 3 * 16.0f, 28.8f); for (int i = 0; i < 4; i++) Pon(cajas, -30.4f + i % 2 * 1.6f, -9.6f + i / 2 * 1.6f, R(a, 0, 90)); for (int i = 0; i < 6; i++) Pon(cono, -12.4f, -10 + i * 1.5f);
            foreach (var p in new[] { new Vector2(-70.5f, -46), new Vector2(-66, -40.5f), new Vector2(-58, -52), new Vector2(-55, -41) }) Pon(cono, p.x, p.y);
            // aceras de fuera y paseo
            for (int i = 0; i < 13; i++) { float x = -84 + i * 14; Pon(farola, x, 70.6f, 180); Pon(i % 3 == 0 ? banco : arbol, x + 5, 70.9f, 180); if (i % 2 == 0) Pon(papelera, x + 8.4f, 70.8f); Pon(farola, x, Paseo + 0.8f, 0); Pon(banco, x + 4.4f, Paseo + 1.2f, 0); if (i % 2 == 1) Pon(papelera, x + 6.4f, Paseo + 0.9f); if (i % 3 == 2) Pon(mesa, x + 9.5f, Paseo + 1.8f, R(a, 0, 90)); if (i % 4 == 1) Pon(maceta, x + 2.0f, -LimZ - 1.0f); }
            for (int i = 0; i < 9; i++) foreach (int s in new[] { -1, 1 }) { float z = -60 + i * 15; Pon(farola, s * 91.6f, z, s < 0 ? 90 : -90); Pon(i % 2 == 0 ? arbol : cajas, s * 91.8f, z + 6); }
            Monedas(); Aparcados(a);
        }

        // ================================================================ monedas
        Mesh mallaMoneda;
        void Monedas()
        {
            var oro = C(0.98f, 0.76f, 0.18f); var m = new Malla(); for (int s = -1; s <= 1; s += 2) { m.En(Vector3.zero, Quaternion.Euler(s * 90, 0, 0)).E(14).Cil(Vector3.zero, 0.44f, 0.44f, 0.055f, 16, oro * 0.86f, oro).En(Vector3.zero); Imagen(m, new Vector3(0, 0, s * 0.06f), new Vector3(0, 0, s), 0.62f, 0.62f, CiudadLetras.Icono("moneda"), oro, 17); } mallaMoneda = m.Hacer("Moneda");
            void Una(float x, float y, float z) { var r = Malla.Copia(mallaMoneda, sueltas, new Vector3(x, y, z), Quaternion.identity, false); monedas.Add(new Moneda { t = r.transform, pos = r.transform.localPosition, casa = r.transform.localPosition }); }
            void Fila(Vector2 p, Vector2 d, int n, float sep, float alto = 0.95f) { for (int i = 0; i < n; i++) { var q = p + d * sep * i; Una(q.x, Suelo(q.x, q.y) + alto, q.y); } }
            // en el aire, siguiendo el salto de cada rampa
            foreach (var r in rampas) if (r.salto) for (int i = 0; i < 6; i++) { float t = 0.12f + i * 0.13f, l = r.largo + 16 * t; var q = r.p + r.d * l; float y = r.base0 + r.alto + 1.0f + 4.6f * t - 7 * t * t; Una(q.x, Mathf.Max(y, Suelo(q.x, q.y) + 0.95f), q.y); }
            Fila(new Vector2(-21, -52), Vector2.up, 7, 3.3f); Fila(new Vector2(-63, -10), Vector2.up, 7, 3.3f); Fila(new Vector2(-31, 42), Vector2.right, 7, 3.3f); Fila(new Vector2(12.5f, 0), Vector2.right, 2, 3); Fila(new Vector2(27.5f, 0), Vector2.right, 2, 3); Fila(new Vector2(21, 7.5f), Vector2.up, 2, 3); Fila(new Vector2(21, -7.5f), Vector2.down, 2, 3);
            Fila(new Vector2(60.4f, -52), Vector2.up, 6, 3.6f); Fila(new Vector2(-72, -46.5f), Vector2.right, 6, 3.2f, 0.95f); Fila(new Vector2(-84, -76), Vector2.right, 6, 3.4f); Fila(new Vector2(70, -76), Vector2.right, 5, 3.4f); Fila(new Vector2(8, -74), Vector2.right, 6, 3.2f);
        }

        // ================================================================ coches aparcados
        public class Aparcado { public Transform t; public Renderer r; public Vector3 pos; public Quaternion rot; public float golpe = 9, y1; public Vector3 eje; public int solido; public bool vuela; }
        public readonly List<Aparcado> aparcados = new List<Aparcado>();
        static readonly Color[] Pinturas = { C(0.86f, 0.85f, 0.81f), C(0.80f, 0.20f, 0.16f), C(0.14f, 0.36f, 0.56f), C(0.18f, 0.20f, 0.23f), C(0.60f, 0.63f, 0.65f), C(0.18f, 0.48f, 0.42f), C(0.93f, 0.68f, 0.20f), C(0.52f, 0.72f, 0.80f), C(0.88f, 0.42f, 0.20f), C(0.46f, 0.18f, 0.18f) };
        void Aparcados(Azar a)
        {
            const float D = 4.98f;   // pegados al bordillo
            // por aquí se entra y se sale: nadie aparca delante
            var vados = new[] { new Rect(56, 22, 14, 8), new Rect(-50, -41, 8, 13), new Rect(-35, -20, 28, 8), new Rect(21.5f, 22, 11, 8) };
            void Uno(float x, float z, float giro)
            {
                foreach (var v in vados) if (v.Contains(new Vector2(x, z))) return;
                foreach (var s in sitios) if (Mathf.Abs(s.parada.x - x) < 6.4f && Mathf.Abs(s.parada.z - z) < 6.4f) return; foreach (var r in rampas) if (r.base0 < 0.1f && ((new Vector2(x, z) - r.p - r.d * r.largo * 0.5f).magnitude < 3)) return; if (!Cara(a, 0.62f)) return;
                int m = a.Next(3); var malla = Coche(m); var rr = Malla.Copia(malla, sueltas, new Vector3(x, 0, z), Quaternion.Euler(0, giro, 0)); Malla.Pintar(rr, Pinturas[a.Next(Pinturas.Length)]); aparcados.Add(new Aparcado { t = rr.transform, r = rr, pos = rr.transform.localPosition, rot = rr.transform.localRotation, solido = solidos.Count }); Duro(x, z, 1.74f, Largos[m], 0, 1.5f, giro);
            }
            foreach (float x in CallesX) for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { float z = CallesZ[i] + 12.6f + j * 8.4f; if (x < 80) Uno(x + D, z, 0); if (x > -80) Uno(x - D, z, 180); }
            foreach (float z in CallesZ) for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) { float x = CallesX[i] + 12.6f + j * 8.4f; if (z > 0 && z < 60) Uno(x, z + D, -90); if (z > -60 && z < 60) Uno(x, z - D, 90); }
            // los del aparcamiento, abajo y arriba
            for (int i = 0; i < 8; i++) if (i % 3 != 1) { float x = -73.6f + i * 2.75f; var rr = Malla.Copia(Coche(i % 3), sueltas, new Vector3(x, Bordillo, -40.8f), Quaternion.Euler(0, i % 2 * 180, 0)); Malla.Pintar(rr, Pinturas[(i * 3) % 10]); Duro(x, -40.8f, 1.74f, 4, 0, 1.5f); aparcados.Add(new Aparcado { t = rr.transform, r = rr, pos = rr.transform.localPosition, rot = rr.transform.localRotation, solido = solidos.Count - 1 }); if (i % 2 == 0 && i > 3) { var r2 = Malla.Copia(Coche((i + 1) % 3), sueltas, new Vector3(x, 3.1f, -40.8f), Quaternion.Euler(0, 180, 0)); Malla.Pintar(r2, Pinturas[(i * 7 + 2) % 10]); Duro(x, -40.8f, 1.74f, 4, 2.9f, 4.6f); aparcados.Add(new Aparcado { t = r2.transform, r = r2, pos = r2.transform.localPosition, rot = r2.transform.localRotation, solido = solidos.Count - 1 }); } }
        }

        // ================================================================ romper
        static readonly List<Cosa> golpeadas = new List<Cosa>();
        /// <summary>Una furgoneta pasa por aquí: lo que pille sale volando. Devuelve lo que ha roto en este fotograma.</summary>
        public List<Cosa> Embestir(Vector2 p, Vector2 d, Vector2 m, float y, Vector3 vel)
        {
            golpeadas.Clear(); float r = m.magnitude + 1.4f; var l = new Vector2(-d.y, d.x);
            for (int a = Ix(p.x - r); a <= Ix(p.x + r); a++)
                for (int b = Iz(p.y - r); b <= Iz(p.y + r); b++)
                {
                    var c = rejaCosas[b * Nx + a]; if (c == null) continue;
                    for (int i = 0; i < c.Count; i++)
                    {
                        var o = cosas[c[i]]; if (o.hace >= 0) continue; float dx = o.pos.x - p.x, dz = o.pos.z - p.y, u = Mathf.Abs(dx * d.x + dz * d.y) - m.x, w = Mathf.Abs(dx * l.x + dz * l.y) - m.y;
                        if (u > o.tipo.radio || w > o.tipo.radio || y > o.pos.y + Mathf.Min(1.6f, o.tipo.alto) || y + 2 < o.pos.y) continue; Romper(o, vel); golpeadas.Add(o);
                    }
                }
            return golpeadas;
        }
        void Romper(Cosa o, Vector3 vel)
        {
            o.hace = 0; o.quieta = false; float v = vel.magnitude; var lado = Vector3.Cross(Vector3.up, vel.normalized) * Random.Range(-0.35f, 0.35f) * v; o.vel = vel * Random.Range(0.75f, 1.12f) + lado + Vector3.up * Mathf.Min(7.5f, 2.2f + v * Random.Range(0.18f, 0.32f)) * (o.tipo.alto > 3 ? 0.6f : 1); o.giro = Random.onUnitSphere * Mathf.Min(620, 120 + v * 26) * (o.tipo.alto > 3 ? 0.35f : 1); rotas.Add(o);
            var p = o.pos + Vector3.up * Mathf.Min(1, o.tipo.alto * 0.5f); Efectos.Trozos(AlMundo(p), vel * 0.6f, 7, o.tipo.trozos); if (o.tipo.hojas) Efectos.Hojas(AlMundo(p + Vector3.up), vel * 0.4f, 16); if (o.tipo.papeles) Efectos.Papeles(AlMundo(p), vel * 0.5f, 10); if (o.tipo.agua) Efectos.Chorro(AlMundo(o.pos), 9);
        }

        // ================================================================ cada fotograma
        float giraMonedas;
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            for (int i = rotas.Count - 1; i >= 0; i--)
            {
                var o = rotas[i]; o.hace += dt;
                if (!o.quieta)
                {
                    o.vel.y -= 16 * dt; var p = o.t.localPosition + o.vel * dt; float s = Suelo(p.x, p.z, p.y + 0.6f) + 0.06f;
                    if (p.y < s) { p.y = s; if (o.vel.y < -2.4f) { o.vel.y *= -0.34f; o.vel.x *= 0.62f; o.vel.z *= 0.62f; o.giro *= 0.5f; } else { o.vel = Vector3.MoveTowards(o.vel, Vector3.zero, 14 * dt); o.vel.y = 0; o.giro = Vector3.MoveTowards(o.giro, Vector3.zero, 900 * dt); if (o.vel.sqrMagnitude < 0.05f) o.quieta = true; } }
                    o.t.localPosition = p; if (o.giro.sqrMagnitude > 1) o.t.localRotation = Quaternion.AngleAxis(o.giro.magnitude * dt, o.giro) * o.t.localRotation;
                }
                if (o.hace > 9 && o.hace < 10) o.t.localScale = Vector3.one * (10 - o.hace); else if (o.hace >= 10 && o.r.enabled) o.r.enabled = false;
                if (o.hace > 26 && !Alguien(o.pos, 14)) { o.hace = -1; o.r.enabled = true; o.t.localPosition = o.pos; o.t.localRotation = o.rot; o.t.localScale = Vector3.one; rotas.RemoveAt(i); }
            }
            giraMonedas += dt * 170; var q = Quaternion.Euler(0, giraMonedas, 0); for (int i = 0; i < monedas.Count; i++) { var m = monedas[i]; if (m.hasta > 0) { if (Time.time < m.hasta) continue; m.hasta = 0; m.pos = m.t.localPosition = m.casa; m.t.gameObject.SetActive(true); } m.t.localRotation = q; }
            for (int i = 0; i < aparcados.Count; i++) { var c = aparcados[i]; if (c.golpe > 2 || c.vuela) continue; c.golpe += dt; float k = Mathf.Exp(-c.golpe * 3) * Mathf.Sin(c.golpe * 19); c.t.localRotation = Quaternion.AngleAxis(k * 7, c.eje) * c.rot; c.t.localPosition = c.pos + Vector3.up * Mathf.Abs(k) * 0.10f; if (c.golpe > 2) { c.t.localRotation = c.rot; c.t.localPosition = c.pos; } }
            MoverTrafico(dt); MoverVoladores(dt);
        }
        /// <summary>Alguna furgoneta cerca de este punto.</summary>
        static bool Alguien(Vector3 p, float r) { for (int i = 0; i < Jugador.Todos.Count; i++) { var j = Jugador.Todos[i]; if (j && (ALocal(j.transform.position) - p).sqrMagnitude < r * r) return true; } return false; }
        public void GolpeAparcado(int solido, Vector3 vel) { for (int i = 0; i < aparcados.Count; i++) if (aparcados[i].solido == solido) { aparcados[i].golpe = 0; aparcados[i].eje = Vector3.Cross(Vector3.up, vel).normalized; return; } }
        /// <summary>Todo como nuevo (al empezar otra partida).</summary>
        public void Recomponer()
        {
            foreach (var o in rotas) { o.hace = -1; o.r.enabled = true; o.t.localPosition = o.pos; o.t.localRotation = o.rot; o.t.localScale = Vector3.one; } rotas.Clear();
            BajarTodos(); foreach (var m in monedas) { if (m.miga) { m.miga = null; m.hasta = 1e9f; m.t.gameObject.SetActive(false); continue; } if (m.hasta > 1e8f) continue; m.hasta = 0; m.pos = m.t.localPosition = m.casa; m.t.gameObject.SetActive(true); }
        }
    }
}
