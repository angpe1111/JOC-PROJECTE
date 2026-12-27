using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Polvo, trozos, hojas, papeles, chispas, humo y fuego de la ciudad. Unos pocos emisores para todo: solo se les dice dónde y cuánto.</summary>
    public static class Efectos
    {
        static Transform raiz; static ParticleSystem polvo, trozos, hojas, papeles, chispas, agua, humo, fuego, destello; static Material cuadro, suma; static Texture2D brasa;
        static readonly List<(Vector3 p, float hasta)> chorros = new List<(Vector3, float)>();

        static Material Cuadro => cuadro ? cuadro : cuadro = new Material(Shader.Find("Sprites/Default")) { name = "Trozos", renderQueue = 2990 };
        /// <summary>Transparente y liso (cristales, huellas de goma): el color va en los vértices.</summary>
        public static Material Transparente => transparente ? transparente : transparente = new Material(Shader.Find("Sprites/Default")) { name = "Transparente", renderQueue = 2960 };
        static Material transparente;
        /// <summary>Material que suma luz (fuego y destellos).</summary>
        public static Material Suma
        {
            get
            {
                if (suma) return suma; const int N = 64; brasa = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Brasa" }; var px = new Color[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = (x - 31.5f) / 31.5f, v = (y - 31.5f) / 31.5f, a = Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v)); a = a * a * Mathf.Lerp(0.6f, 1.25f, Mathf.PerlinNoise(x * 0.09f + 3, y * 0.09f)); px[y * N + x] = new Color(a, a, a, a); }
                brasa.SetPixels(px); brasa.Apply(true, true); var sh = Shader.Find("Particles/Standard Unlit"); if (!sh) return suma = Ambiente.MaterialParticulas;
                suma = new Material(sh) { name = "Suma", mainTexture = brasa, renderQueue = 3100 }; suma.SetFloat("_SrcBlend", 1); suma.SetFloat("_DstBlend", 1); suma.SetFloat("_ZWrite", 0); suma.SetFloat("_Cull", 0); suma.SetOverrideTag("RenderType", "Transparent"); return suma;
            }
        }
        static ParticleSystem Uno(ref ParticleSystem ps, string nombre, Material mat, int max, float gravedad, float frena, float crece, bool gira, bool choca)
        {
            if (ps) return ps; if (!raiz) { raiz = new GameObject("Efectos de la ciudad").transform; raiz.gameObject.AddComponent<Vivo>(); }
            var g = new GameObject(nombre); g.transform.SetParent(raiz, false); ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.playOnAwake = false; m.loop = true; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravedad; m.startSpeed = 0; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; var e = ps.emission; e.enabled = false; var s = ps.shape; s.enabled = false;
            if (frena > 0) { var l = ps.limitVelocityOverLifetime; l.enabled = true; l.limit = 0.2f; l.dampen = frena; } if (crece != 1) { var t = ps.sizeOverLifetime; t.enabled = true; t.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, crece > 1 ? 0.45f : 1, 1, crece > 1 ? 1 : 0.1f)); }
            var c = ps.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(crece > 1 ? 0.2f : 1, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(crece > 1 ? 0.5f : 1, crece > 1 ? 0.5f : 0.75f), new GradientAlphaKey(0, 1) }); c.color = gr; if (gira) { var r = ps.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-6, 6); }
            if (choca) { var k = ps.collision; k.enabled = true; k.type = ParticleSystemCollisionType.Planes; k.AddPlane(Plano()); k.bounce = 0.35f; k.dampen = 0.35f; k.lifetimeLoss = 0; k.radiusScale = 0.4f; }
            var q = g.GetComponent<ParticleSystemRenderer>(); q.sharedMaterial = mat; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.receiveShadows = false; q.maxParticleSize = 2; ps.Play(); return ps;
        }
        static Transform plano; static Transform Plano() { if (!plano) { plano = new GameObject("Suelo").transform; plano.SetParent(raiz, false); plano.position = Ciudad.Centro + Vector3.up * 0.06f; } return plano; }
        static void Suelta(ParticleSystem ps, Vector3 p, Vector3 v, float vida, float tam, Color c, float giro = 0) => ps.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startLifetime = vida, startSize = tam, startColor = c, rotation = giro }, 1);
        static float A(float a, float b) => Random.Range(a, b);
        static Vector3 Bola(float r) => Random.insideUnitSphere * r;

        public static void Polvo(Vector3 p, Vector3 v, int n, Color c, float tam = 1, float vida = 0.8f) { var s = Uno(ref polvo, "Polvo", Ambiente.MaterialParticulas, 500, -0.03f, 0.10f, 2, false, false); for (int i = 0; i < n; i++) Suelta(s, p + Bola(0.25f * tam), v * A(0.3f, 1) + Bola(0.7f) + Vector3.up * A(0.2f, 0.9f), vida * A(0.7f, 1.4f), tam * A(0.6f, 1.4f), c, A(0, 360)); }
        public static void Trozos(Vector3 p, Vector3 v, int n, Color c) { var s = Uno(ref trozos, "Trozos", Cuadro, 400, 1.4f, 0, 0.5f, true, true); for (int i = 0; i < n; i++) Suelta(s, p + Bola(0.3f), v * A(0.4f, 1.2f) + Bola(3.4f) + Vector3.up * A(1.5f, 4.5f), A(0.8f, 1.7f), A(0.07f, 0.2f), c * A(0.75f, 1.15f) + Color.black, A(0, 360)); }
        public static void Hojas(Vector3 p, Vector3 v, int n) { var s = Uno(ref hojas, "Hojas", Cuadro, 260, 0.32f, 0.06f, 0.5f, true, true); for (int i = 0; i < n; i++) Suelta(s, p + Bola(0.8f), v * A(0.3f, 1) + Bola(2.6f) + Vector3.up * A(0.5f, 3), A(1.4f, 2.8f), A(0.09f, 0.17f), Color.Lerp(new Color(0.24f, 0.42f, 0.17f), new Color(0.58f, 0.68f, 0.28f), Random.value), A(0, 360)); }
        public static void Papeles(Vector3 p, Vector3 v, int n) { var s = Uno(ref papeles, "Papeles", Cuadro, 260, 0.18f, 0.08f, 1, true, true); for (int i = 0; i < n; i++) Suelta(s, p + Bola(0.5f), v * A(0.3f, 1) + Bola(2.2f) + Vector3.up * A(1.5f, 4), A(2f, 3.8f), A(0.16f, 0.30f), new Color(0.93f, 0.91f, 0.84f) * A(0.85f, 1) + Color.black, A(0, 360)); }
        public static void Chispas(Vector3 p, Vector3 v, int n, float fuerza = 1) { var s = Uno(ref chispas, "Chispas", Suma, 500, 1.1f, 0, 0.5f, false, false); var r = s.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1.4f; for (int i = 0; i < n; i++) Suelta(s, p + Bola(0.08f), v * A(0.3f, 1.1f) + Bola(4.2f * fuerza) + Vector3.up * A(0.5f, 3) * fuerza, A(0.25f, 0.8f), A(0.05f, 0.11f), Color.Lerp(new Color(1, 0.86f, 0.46f), new Color(1, 0.48f, 0.12f), Random.value)); }
        public static void Humo(Vector3 p, Vector3 v, int n, Color c, float tam = 1.4f, float vida = 1.8f) { var s = Uno(ref humo, "Humo", Ambiente.MaterialParticulas, 700, -0.05f, 0.03f, 2, false, false); for (int i = 0; i < n; i++) Suelta(s, p + Bola(0.3f * tam), v * A(0.6f, 1.2f) + Bola(0.5f), vida * A(0.8f, 1.3f), tam * A(0.7f, 1.4f), c, A(0, 360)); }
        public static void Fuego(Vector3 p, float ancho, int n, float alto = 1) { var s = Uno(ref fuego, "Fuego", Suma, 500, -0.12f, 0, 0.5f, false, false); for (int i = 0; i < n; i++) Suelta(s, p + new Vector3(A(-ancho, ancho), A(0, 0.2f), A(-ancho, ancho)), new Vector3(A(-0.3f, 0.3f), A(1.0f, 2.6f) * alto, A(-0.3f, 0.3f)), A(0.35f, 0.75f), A(0.5f, 1.1f) * Mathf.Lerp(0.8f, 1.3f, ancho), Color.Lerp(new Color(1f, 0.62f, 0.18f), new Color(0.9f, 0.24f, 0.05f), Random.value) * 0.8f + Color.black); }
        /// <summary>El fuego de los escapes con el turbo.</summary>
        public static void Llama(Vector3 p, Vector3 v, int n) { var s = Uno(ref fuego, "Fuego", Suma, 500, -0.12f, 0, 0.5f, false, false); for (int i = 0; i < n; i++) Suelta(s, p + Bola(0.05f), v + Bola(0.8f), A(0.10f, 0.24f), A(0.28f, 0.55f), Color.Lerp(new Color(0.35f, 0.62f, 1f), new Color(1f, 0.62f, 0.2f), Random.value) + Color.black); }
        public static void Destello(Vector3 p, float tam, Color c, float vida = 0.14f) { var s = Uno(ref destello, "Destello", Suma, 60, 0, 0, 0.5f, false, false); Suelta(s, p, Vector3.zero, vida, tam, c, A(0, 360)); }
        public static void Gotas(Vector3 p, Vector3 v, int n, float abre = 0.7f) { var s = Uno(ref agua, "Agua", Cuadro, 900, 1.3f, 0, 0.6f, false, false); var r = s.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.2f; for (int i = 0; i < n; i++) Suelta(s, p + Bola(0.08f), v * A(0.8f, 1.1f) + Bola(abre), A(0.6f, 1.3f), A(0.04f, 0.09f), new Color(0.72f, 0.88f, 0.94f, 0.8f)); }
        /// <summary>La boca de riego rota: agua hacia arriba unos segundos.</summary>
        public static void Chorro(Vector3 p, float segundos) => chorros.Add((p, Time.time + segundos));
        public static void Limpiar() { chorros.Clear(); if (raiz) foreach (var s in raiz.GetComponentsInChildren<ParticleSystem>()) s.Clear(); }

        class Vivo : MonoBehaviour
        {
            float t;
            void Update()
            {
                t += Time.deltaTime; if (t < 0.033f) return; t = 0;
                for (int i = chorros.Count - 1; i >= 0; i--) { var (p, h) = chorros[i]; float q = h - Time.time; if (q <= 0) { chorros.RemoveAt(i); continue; } Gotas(p + Vector3.up * 0.2f, Vector3.up * Mathf.Lerp(3, 9, Mathf.Clamp01(q / 2)), 7); }
            }
        }
    }
}
