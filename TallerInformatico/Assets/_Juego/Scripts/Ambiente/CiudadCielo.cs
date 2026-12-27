using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Azar = System.Random;

namespace TallerInformatico
{
    /// <summary>El cielo y la hora: mañana, tarde, noche o lluvia. Cambia la luz de verdad mientras se está en la ciudad y al salir la deja como estaba.</summary>
    public partial class Ciudad
    {
        public enum Hora { Manana, Tarde, Noche, Lluvia }
        struct Tiempo { public Color cenit, medio, borde, luz, arriba, lados, abajo, nube; public float fuerza, alto, lado, noche, mojado, cerca, lejos; }
        static readonly Tiempo[] tiempos =
        {
            new Tiempo { cenit = C(0.13f, 0.38f, 0.66f), medio = C(0.36f, 0.62f, 0.80f), borde = C(0.70f, 0.82f, 0.85f), luz = C(1f, 0.94f, 0.80f), fuerza = 0.98f, alto = 46, lado = 32, arriba = C(0.44f, 0.54f, 0.64f), lados = C(0.42f, 0.43f, 0.42f), abajo = C(0.27f, 0.24f, 0.20f), nube = C(0.96f, 0.96f, 0.94f), noche = 0, cerca = 90, lejos = 360 },
            new Tiempo { cenit = C(0.14f, 0.24f, 0.42f), medio = C(0.62f, 0.44f, 0.40f), borde = C(0.98f, 0.62f, 0.32f), luz = C(1f, 0.64f, 0.34f), fuerza = 1.05f, alto = 17, lado = 58, arriba = C(0.36f, 0.35f, 0.44f), lados = C(0.42f, 0.33f, 0.29f), abajo = C(0.22f, 0.17f, 0.15f), nube = C(1f, 0.66f, 0.46f), noche = 0.42f, cerca = 70, lejos = 330 },
            new Tiempo { cenit = C(0.012f, 0.028f, 0.075f), medio = C(0.035f, 0.075f, 0.15f), borde = C(0.12f, 0.18f, 0.27f), luz = C(0.56f, 0.70f, 1f), fuerza = 0.36f, alto = 52, lado = -36, arriba = C(0.17f, 0.22f, 0.34f), lados = C(0.17f, 0.18f, 0.24f), abajo = C(0.11f, 0.10f, 0.12f), nube = C(0.10f, 0.15f, 0.24f), noche = 1, cerca = 60, lejos = 300 },
            new Tiempo { cenit = C(0.24f, 0.30f, 0.35f), medio = C(0.36f, 0.42f, 0.46f), borde = C(0.52f, 0.57f, 0.59f), luz = C(0.80f, 0.87f, 0.94f), fuerza = 0.44f, alto = 60, lado = 20, arriba = C(0.38f, 0.43f, 0.48f), lados = C(0.35f, 0.37f, 0.39f), abajo = C(0.21f, 0.21f, 0.21f), nube = C(0.42f, 0.47f, 0.50f), noche = 0.5f, mojado = 1, cerca = 30, lejos = 230 },
        };
        /// <summary>¿Se está en la ciudad? Mientras sea así, la luz y el cielo son suyos.</summary>
        public static bool Dentro { get; private set; }
        public static Hora Ahora { get; private set; }
        public static bool Llueve => Dentro && Ahora == Hora.Lluvia;
        public static float Noche => Dentro ? tiempos[(int)Ahora].noche : 0;

        Transform boveda, sol, nubes, estrellas; Mesh mallaCielo; Color32[] coloresCielo; Vector3[] puntosCielo; Material matCielo, matNubes; GameObject charcosDeLuz;

        void Cielo()
        {
            boveda = new GameObject("Cielo").transform; boveda.SetParent(transform, false); const int A = 28, B = 12; var v = new List<Vector3>(); var t = new List<int>();
            for (int y = 0; y <= B; y++) for (int x = 0; x <= A; x++) { float e = Mathf.Lerp(-14, 90, Mathf.Pow(y / (float)B, 1.35f)) * Mathf.Deg2Rad, a = x * Mathf.PI * 2 / A; v.Add(new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Sin(a))); if (y < B && x < A) { int q = y * (A + 1) + x; t.AddRange(new[] { q, q + 1, q + A + 1, q + 1, q + A + 2, q + A + 1 }); } }
            puntosCielo = v.ToArray(); coloresCielo = new Color32[v.Count]; mallaCielo = new Mesh { name = "Cielo", vertices = puntosCielo, triangles = t.ToArray() }; mallaCielo.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
            matCielo = new Material(Shader.Find("Sprites/Default")) { name = "Cielo", renderQueue = 1000 }; matNubes = new Material(Ambiente.MaterialParticulas) { name = "Nubes", renderQueue = 1002 };
            MeshRenderer Capa(string n, Mesh m, Material mat, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return r; }
            Capa("Bóveda", mallaCielo, matCielo, boveda);
            Mesh Tarjetas(List<(Vector3 p, float w, float h, Color c)> l) { var vs = new List<Vector3>(); var uv = new List<Vector2>(); var cs = new List<Color>(); var tr = new List<int>(); foreach (var q in l) { var n = q.p.normalized; var d = Vector3.Cross(Vector3.up, n).normalized * q.w / 2; var u = Vector3.Cross(n, d).normalized * q.h / 2; int i = vs.Count; vs.AddRange(new[] { q.p - d - u, q.p - d + u, q.p + d + u, q.p + d - u }); uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }); for (int j = 0; j < 4; j++) cs.Add(q.c); tr.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); } var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetColors(cs); m.SetTriangles(tr, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4); return m; }
            var l1 = new List<(Vector3, float, float, Color)> { (new Vector3(0, 0, 0.97f), 0.62f, 0.62f, new Color(1, 1, 1, 0.20f)), (new Vector3(0, 0, 0.965f), 0.24f, 0.24f, new Color(1, 1, 1, 0.42f)), (new Vector3(0, 0, 0.96f), 0.10f, 0.10f, Color.white), (new Vector3(0, 0, 0.955f), 0.085f, 0.085f, Color.white) }; sol = Capa("Sol", Tarjetas(l1), new Material(matNubes) { renderQueue = 1001 }, boveda).transform;
            var a1 = new Azar(12); var l2 = new List<(Vector3, float, float, Color)>(); for (int i = 0; i < 17; i++) { float g = i * 21.2f + R(a1, -7, 7), e = R(a1, 7, 34), w = R(a1, 0.22f, 0.5f); for (int j = 0; j < 9; j++) { float u = (j / 8f - 0.5f), x = g + u * w * 62, y = e + R(a1, 0, 2.6f) * (1 - Mathf.Abs(u) * 1.6f); var p = Quaternion.Euler(-y, x, 0) * Vector3.forward * 0.94f; float s = w * R(a1, 0.34f, 0.52f) * (1.15f - Mathf.Abs(u)); l2.Add((p, s * 1.5f, s * 0.52f, new Color(1, 1, 1, R(a1, 0.35f, 0.72f)))); } } nubes = Capa("Nubes", Tarjetas(l2), matNubes, boveda).transform;
            var l3 = new List<(Vector3, float, float, Color)>(); for (int i = 0; i < 260; i++) { var p = Quaternion.Euler(-R(a1, 6, 88), R(a1, 0, 360), 0) * Vector3.forward * 0.96f; float s = R(a1, 0.004f, 0.011f); l3.Add((p, s, s, new Color(1, 0.97f, 0.9f, R(a1, 0.4f, 1)))); } estrellas = Capa("Estrellas", Tarjetas(l3), new Material(matNubes) { renderQueue = 1001 }, boveda).transform;
            // de noche: un charco de luz debajo de cada farola
            var lz = new Malla(); var vs2 = new List<Vector3>(); var uv2 = new List<Vector2>(); var tr2 = new List<int>(); foreach (var c in cosas) if (c.tipo == farola) { var p = c.pos + c.rot * new Vector3(0, 0, 0.9f); p.y = 0.16f; int i = vs2.Count; const float r = 4.6f; vs2.AddRange(new[] { p + new Vector3(-r, 0, -r), p + new Vector3(-r, 0, r), p + new Vector3(r, 0, r), p + new Vector3(r, 0, -r) }); uv2.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }); tr2.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            var ml = new Mesh { name = "Charcos de luz" }; ml.SetVertices(vs2); ml.SetUVs(0, uv2); ml.SetTriangles(tr2, 0); var cc = new Color[vs2.Count]; for (int i = 0; i < cc.Length; i++) cc[i] = new Color(1f, 0.74f, 0.40f, 0.20f); ml.colors = cc; ml.RecalculateBounds(); charcosDeLuz = Capa("Charcos de luz", ml, Ambiente.MaterialParticulas, fijo).gameObject; Trafico();
        }

        // ================================================================ entrar y salir
        static Color a0, a1b, a2b, niebla0, luz0; static float n0, n1, fuerza0; static Quaternion giro0; static AmbientMode modo0; static FogMode mn0; static bool fog0, guardado; static readonly Dictionary<Camera, (float lejos, float cerca, Color fondo)> camaras = new Dictionary<Camera, (float, float, Color)>();
        static readonly int idNoche = Shader.PropertyToID("_CiudadNoche"), idMojado = Shader.PropertyToID("_CiudadMojado"), idSuelo = Shader.PropertyToID("_CiudadSuelo"), idCielo = Shader.PropertyToID("_CiudadCielo"), idCaos = Shader.PropertyToID("_CiudadCaos");
        const float Lejos = 520;

        /// <summary>Pone el cielo, la luz y la niebla de esa hora. Se puede llamar las veces que haga falta.</summary>
        public void Entrar(Hora h)
        {
            var luz = GestorEnergia.Instancia ? GestorEnergia.Instancia.luzPrincipal : null;
            if (!guardado) { guardado = true; modo0 = RenderSettings.ambientMode; a0 = RenderSettings.ambientSkyColor; a1b = RenderSettings.ambientEquatorColor; a2b = RenderSettings.ambientGroundColor; fog0 = RenderSettings.fog; mn0 = RenderSettings.fogMode; niebla0 = RenderSettings.fogColor; n0 = RenderSettings.fogStartDistance; n1 = RenderSettings.fogEndDistance; if (luz) { luz0 = luz.color; fuerza0 = luz.intensity; giro0 = luz.transform.rotation; } }
            Dentro = true; Ahora = h; var t = tiempos[(int)h]; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = t.arriba; RenderSettings.ambientEquatorColor = t.lados; RenderSettings.ambientGroundColor = t.abajo; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = t.borde; RenderSettings.fogStartDistance = t.cerca; RenderSettings.fogEndDistance = t.lejos;
            if (luz) { luz.color = t.luz; luz.intensity = t.fuerza; luz.transform.rotation = Quaternion.Euler(t.alto, t.lado, 0); }
            Shader.SetGlobalFloat(idNoche, t.noche); Shader.SetGlobalFloat(idMojado, t.mojado); Shader.SetGlobalFloat(idSuelo, Centro.y); Shader.SetGlobalColor(idCielo, Color.Lerp(t.medio, t.borde, 0.45f));
            for (int i = 0; i < puntosCielo.Length; i++) { float y = puntosCielo[i].y; coloresCielo[i] = y < 0.02f ? t.borde : y < 0.30f ? Color.Lerp(t.borde, t.medio, Mathf.Pow((y - 0.02f) / 0.28f, 0.75f)) : Color.Lerp(t.medio, t.cenit, Mathf.Pow((y - 0.30f) / 0.70f, 0.8f)); } mallaCielo.colors32 = coloresCielo;
            var d = Quaternion.Euler(t.alto, t.lado, 0) * Vector3.back; if (h == Hora.Tarde) d = Quaternion.Euler(-9, t.lado + 180, 0) * Vector3.forward; sol.localRotation = Quaternion.LookRotation(d); sol.GetComponent<Renderer>().sharedMaterial.color = h == Hora.Noche ? C(0.86f, 0.92f, 1f) : h == Hora.Tarde ? C(1f, 0.80f, 0.50f) : C(1f, 0.97f, 0.86f); sol.gameObject.SetActive(h != Hora.Lluvia); matNubes.color = t.nube; estrellas.gameObject.SetActive(h == Hora.Noche); charcosDeLuz.SetActive(t.noche > 0.4f);
            Camera.onPreCull -= Mirar; Camera.onPreCull += Mirar; Camera.onPostRender -= Devuelve; Camera.onPostRender += Devuelve;
        }
        /// <summary>Deja la luz, la niebla y las cámaras como estaban en el taller.</summary>
        public static void Salir()
        {
            Camera.onPreCull -= Mirar; Camera.onPostRender -= Devuelve; Dentro = false; if (!guardado) return; guardado = false; var luz = GestorEnergia.Instancia ? GestorEnergia.Instancia.luzPrincipal : null;
            RenderSettings.ambientMode = modo0; RenderSettings.ambientSkyColor = a0; RenderSettings.ambientEquatorColor = a1b; RenderSettings.ambientGroundColor = a2b; RenderSettings.fog = fog0; RenderSettings.fogMode = mn0; RenderSettings.fogColor = niebla0; RenderSettings.fogStartDistance = n0; RenderSettings.fogEndDistance = n1; if (luz) { luz.color = luz0; luz.intensity = fuerza0; luz.transform.rotation = giro0; }
            foreach (var c in camaras) if (c.Key) { c.Key.farClipPlane = c.Value.lejos; c.Key.nearClipPlane = c.Value.cerca; c.Key.backgroundColor = c.Value.fondo; } camaras.Clear();
        }
        /// <summary>El cielo va siempre con la cámara: así nunca se llega al borde.</summary>
        static void Mirar(Camera c)
        {
            if (!Instancia || !Dentro) return; var p = c.transform.position; if ((p - Centro).sqrMagnitude > 700 * 700) return;
            if (!camaras.ContainsKey(c)) { camaras[c] = (c.farClipPlane, c.nearClipPlane, c.backgroundColor); } c.farClipPlane = Lejos; c.backgroundColor = tiempos[(int)Ahora].borde; Quita(c); Instancia.boveda.position = p; Instancia.boveda.localScale = Vector3.one * (Lejos * 0.97f);
        }
        /// <summary>Dentro del centro de datos hay otra luz: los ojos se acostumbran al entrar (k, de 0 a 1). Con la alarma puesta, roja y a pulsos.</summary>
        public static void Interior(float k, float orden)
        {
            if (!Dentro) return; var t = tiempos[(int)Ahora]; var a = Color.Lerp(C(0.64f, 0.46f, 0.44f) * (0.92f + 0.13f * Mathf.Sin(Time.time * 5)), C(0.60f, 0.65f, 0.68f), orden); a.a = 1;
            RenderSettings.ambientSkyColor = Color.Lerp(t.arriba, a, k); RenderSettings.ambientEquatorColor = Color.Lerp(t.lados, a * 0.92f, k); RenderSettings.ambientGroundColor = Color.Lerp(t.abajo, a * 0.70f, k);
        }
        /// <summary>Cuánto agarra el suelo: con lluvia se patina más.</summary>
        public static float Agarre => Llueve ? 0.72f : 1f;
        /// <summary>El centro de datos: 0 en marcha, 1 patas arriba (cambia las luces de sus racks).</summary>
        public static void Caos(float k) => Shader.SetGlobalFloat(idCaos, k);
    }
}
