using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Le pone a un personaje lo que se compra en la tienda: skin (shader Taller/SkinJugador), accesorios y estela.
    /// Los accesorios se cuelgan de las «anclas» que trae cada prefab de personaje en la cabeza y en la espalda (CreadorEscena.Anclas):
    /// ya vienen ajustadas a su talla, así que aquí basta con meterlos dentro.
    /// </summary>
    [RequireComponent(typeof(Jugador))]
    public class Vestidor : MonoBehaviour
    {
        Aspecto puesto;
        readonly List<GameObject> piezas = new List<GameObject>();
        ParticleSystem estela;
        int estelaPuesta;
        Jugador jugador;

        void Awake() { jugador = GetComponent<Jugador>(); }

        void Start()
        {
            // en red lo pone JugadorRed cuando sabe lo que lleva el dueño; el 2.º jugador del mismo PC va sin nada
            if (!GetComponent<JugadorRed>()) Poner(jugador.numeroLocal == 1 ? new Aspecto() : Cosmeticos.Puesto);
        }

        public void Poner(Aspecto a) { puesto = a; Vestir(); }

        /// <summary>Vuelve a vestir el modelo que lleve ahora (al cambiar de personaje).</summary>
        public void Vestir()
        {
            if (!jugador || !jugador.animator) return;
            Vestir(jugador.animator.gameObject, puesto, piezas);
            if (estelaPuesta == puesto.estela && estela == (puesto.estela > 0)) return;
            if (estela) Destroy(estela.gameObject);
            estela = Estelas.Crear(transform, puesto.estela); estelaPuesta = puesto.estela;
        }

        void OnDisable() { if (estela) estela.Clear(); }

        // ================= para cualquier modelo (jugadores, tienda, selector de personaje) =================
        /// <summary>Viste un modelo suelto. Las piezas puestas se apuntan en la lista, para quitarlas la próxima vez.</summary>
        public static void Vestir(GameObject modelo, Aspecto a, List<GameObject> piezas)
        {
            foreach (var p in piezas) Quitar(p);
            piezas.Clear();
            if (!modelo) return;
            foreach (var p in modelo.GetComponentsInChildren<PiezaViva>(true)) Quitar(p.gameObject);   // una copia de un modelo ya vestido
            Colgar(modelo, "Ancla_cabeza", Cosmeticos.Pieza(Cosmeticos.Tipo.Cabeza, a.cabeza), piezas);
            string cara = Cosmeticos.Pieza(Cosmeticos.Tipo.Cara, a.cara);
            Colgar(modelo, "Ancla_cara", cara, piezas);
            Colgar(modelo, "Ancla_espalda", Cosmeticos.Pieza(Cosmeticos.Tipo.Espalda, a.espalda), piezas);
            PonerSkin(modelo, a.skin, cara != null && cara != "bigote");
        }

        static void Quitar(GameObject p)
        {
            if (!p) return;
            p.SetActive(false); p.transform.SetParent(null, false);
            if (Application.isPlaying) Destroy(p); else DestroyImmediate(p);
        }

        static GameObject almacen;
        static Material material;
        static void Colgar(GameObject modelo, string ancla, string pieza, List<GameObject> piezas)
        {
            if (pieza == null) return;
            if (!almacen) almacen = Resources.Load<GameObject>("Cosmeticos/Accesorios");
            var original = almacen ? almacen.transform.Find(pieza) : null;
            Transform sitio = null;
            foreach (var t in modelo.GetComponentsInChildren<Transform>(true)) if (t.name == ancla) { sitio = t; break; }
            if (!sitio) return;
            if (!original)
            {   // no viene en el modelo de accesorios: es una careta con foto
                var careta = Caretas.Crear(pieza, sitio);
                if (!careta) return;
                careta.layer = modelo.layer; careta.AddComponent<PiezaViva>(); piezas.Add(careta);
                return;
            }
            if (!material) material = new Material(Shader.Find("Taller/Accesorio")) { name = "Accesorios de la tienda" };
            var copia = Instantiate(original.gameObject, sitio, false);
            copia.name = pieza;
            foreach (var r in copia.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = material; r.gameObject.layer = modelo.layer; }
            copia.AddComponent<PiezaViva>();
            piezas.Add(copia);
        }

        // ---- skins ----
        const int Camisa = 0, Pantalon = 1, Zapatos = 2, Otros = 3, Pelo = 4, Piel = 5, Ojos = 6;
        static int Zona(string material) =>
            material.Contains("Camiseta") || material.Contains("Mangas") || material.Contains("Sudadera") ? Camisa : material.Contains("Pantalon") ? Pantalon : material.Contains("Zapatos") ? Zapatos
            : material.Contains("Pelo") ? Pelo : material.Contains("Piel") ? Piel : material.Contains("Ojos") ? Ojos : Otros;

        /// <summary>De esta a esta cubren el cuerpo entero (glitch, cromo, holograma y oro); las demás, solo la ropa.</summary>
        const int PrimeraEntera = 10, UltimaEntera = 13, Skins = 28;
        static Shader deColor, deSkin;

        /// <summary>Cambia los materiales de color de un modelo por los de la skin (0 = los normales). sinGafas: esconde las suyas a Clemente, que ya lleva otras.</summary>
        static void PonerSkin(GameObject modelo, int skin, bool sinGafas)
        {
            if (!deColor) { deColor = Shader.Find("Taller/ColorJugador"); deSkin = Shader.Find("Taller/SkinJugador"); }
            if (!deSkin) return;
            foreach (var r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || m.shader != deColor && m.shader != deSkin) continue;
                    int zona = Zona(m.name);
                    bool corta = sinGafas && m.name.StartsWith("Clement") && zona == Otros, lleva = skin >= PrimeraEntera && skin <= UltimaEntera || skin > 0 && skin <= Skins && zona <= Zapatos;
                    if (!corta && !lleva) { m.shader = deColor; continue; }
                    m.shader = deSkin;
                    m.SetFloat("_Skin", lleva ? skin : 0); m.SetFloat("_Zona", zona); m.SetFloat("_Corte", corta ? 1.487f : 99f);
                    for (int k = 0; k <= Skins; k++) if (k == (lleva ? skin : 0)) m.EnableKeyword("_S" + k); else m.DisableKeyword("_S" + k);   // cada skin es una variante del shader
                }
        }
        /// <summary>¿Es un material de skin? (los lleva la copia del 2.º jugador del mismo PC)</summary>
        public static bool EsDeSkin(Material m) => m && m.shader && m.shader.name == "Taller/SkinJugador";
    }

    /// <summary>Un accesorio puesto: gira lo que tenga que girar, mueve la capa con la marcha y suelta CO2 del propulsor.</summary>
    public class PiezaViva : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 eje, float v)> giros = new List<(Transform, Vector3, float)>();
        Renderer tela;
        MaterialPropertyBlock datos;
        ParticleSystem gas;
        Vector3 antes;
        float marcha;
        static readonly int Empuje = Shader.PropertyToID("_Empuje");

        void Awake()
        {
            foreach (Transform t in transform)
                if (t.name.Contains("_giro")) giros.Add((t, name.StartsWith("helice") ? Vector3.forward : Vector3.up, name.StartsWith("helice") ? 260f : 520f));
            if (name.StartsWith("capa")) { tela = GetComponent<Renderer>(); datos = new MaterialPropertyBlock(); }
            if (name.StartsWith("cohete") && Application.isPlaying) gas = Estelas.Gas(transform);
            antes = transform.position;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            var v = (transform.position - antes) / dt; antes = transform.position; v.y = 0;
            float objetivo = v.sqrMagnitude > 400f ? 0 : Mathf.Clamp01(v.magnitude / 7.5f);
            marcha = Mathf.Lerp(marcha, objetivo, 1f - Mathf.Exp(-6f * dt));
            foreach (var (t, eje, vel) in giros) t.Rotate(eje, vel * (1f + 2.5f * marcha) * dt, Space.Self);
            if (tela) { datos.SetFloat(Empuje, marcha); tela.SetPropertyBlock(datos); }
            if (gas) { var em = gas.emission; em.rateOverTime = marcha > 0.72f ? 42f : 0f; }
        }
    }

    /// <summary>Rastro que deja el jugador al moverse.</summary>
    public static class Estelas
    {
        static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();

        /// <summary>Dibuja una textura de 64 px con una función (alfa por punto, de -1 a 1).</summary>
        static Material Mat(string nombre, int columnas, System.Func<int, float, float, float> alfa)
        {
            if (materiales.TryGetValue(nombre, out var m) && m) return m;
            const int N = 64;
            var tex = new Texture2D(N * columnas, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = nombre };
            var px = new Color[N * columnas * N];
            for (int c = 0; c < columnas; c++)
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++) px[y * N * columnas + c * N + x] = new Color(1, 1, 1, Mathf.Clamp01(alfa(c, x * 2f / (N - 1) - 1f, y * 2f / (N - 1) - 1f)));
            tex.SetPixels(px); tex.Apply(true, true);
            m = new Material(Shader.Find("Sprites/Default")) { name = nombre, mainTexture = tex, renderQueue = 3000 };
            materiales[nombre] = m;
            return m;
        }
        static float Caja(float x, float y, float cx, float cy, float ax, float ay) => Mathf.Min(1, 24f * Mathf.Min(ax - Mathf.Abs(x - cx), ay - Mathf.Abs(y - cy)));

        static Material Cifras => Mat("Unos y ceros", 2, (c, x, y) => c == 0
            ? Mathf.Clamp01(Caja(x, y, 0, 0, 0.46f, 0.72f)) - Mathf.Clamp01(Caja(x, y, 0, 0, 0.22f, 0.48f))
            : Mathf.Max(Mathf.Max(Caja(x, y, 0.02f, 0, 0.13f, 0.72f), Caja(x, y, 0, -0.62f, 0.38f, 0.12f)), Caja(x, y, -0.16f, 0.5f, 0.2f, 0.12f)));
        static Material Papel => Mat("Confeti", 1, (c, x, y) => Caja(x, y, 0, 0, 0.8f, 0.5f));
        static Material Burbuja => Mat("Burbuja", 1, (c, x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), borde = Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) * 9f), brillo = Mathf.Clamp01(1f - ((x + 0.35f) * (x + 0.35f) + (y - 0.38f) * (y - 0.38f)) * 28f);
            return r > 0.96f ? 0 : borde * 0.8f + brillo * 0.9f + r * r * 0.18f;
        });
        static Material Copo => Mat("Copo", 1, (c, x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), k = Mathf.Abs(Mathf.Sin(a * 3f)) * r, rama = Mathf.Abs(Mathf.Sin(a * 3f + (r - 0.6f) * 4f)) * r;
            return r > 0.92f ? 0 : Mathf.Clamp01(1.2f - k * 14f) + (r > 0.42f ? Mathf.Clamp01(1f - rama * 14f) * 0.8f : 0);
        });

        static ParticleSystem Sistema(Transform padre, string nombre, Material m, float alto)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = new Vector3(0, alto, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 160; main.loop = true;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.42f, 0.5f, 0.3f);
            var em = ps.emission; em.rateOverTime = 0; em.rateOverDistance = 7f;
            return ps;
        }
        static ParticleSystem.MinMaxCurve Entre(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
        static ParticleSystem.MinMaxGradient Entre(Color a, Color b) => new ParticleSystem.MinMaxGradient(a, b);
        static void Desvanecer(ParticleSystem ps, float entra, float aguanta, params Color[] colores)
        {
            var g = new Gradient(); var k = new GradientColorKey[Mathf.Max(2, colores.Length)];
            for (int i = 0; i < k.Length; i++) k[i] = new GradientColorKey(colores.Length == 0 ? Color.white : colores[Mathf.Min(i, colores.Length - 1)], i / (k.Length - 1f));
            g.SetKeys(k, new[] { new GradientAlphaKey(entra > 0 ? 0 : 1, 0), new GradientAlphaKey(1, entra), new GradientAlphaKey(1, aguanta), new GradientAlphaKey(0, 1) });
            var c = ps.colorOverLifetime; c.enabled = true; c.color = g;
        }
        static void Azar(ParticleSystem ps, float fuerza, float frecuencia) { var n = ps.noise; n.enabled = true; n.strength = fuerza; n.frequency = frecuencia; n.scrollSpeed = 0.3f; }

        /// <summary>La estela n (el orden es el del catálogo; 0 = ninguna). En el probador no se anda: con parado = true suelta igual.</summary>
        public static ParticleSystem Crear(Transform padre, int n, bool parado = false)
        {
            ParticleSystem ps; ParticleSystem.MainModule main;
            switch (n)
            {
                case 1:   // unos y ceros que suben
                    ps = Sistema(padre, "Estela de bits", Cifras, 0.35f); main = ps.main;
                    main.startLifetime = Entre(0.9f, 1.6f); main.startSpeed = 0; main.startSize = Entre(0.09f, 0.17f); main.startRotation = 0; main.gravityModifier = -0.05f;
                    main.startColor = Entre(new Color(0.35f, 1f, 0.55f), new Color(0.15f, 0.75f, 0.45f));
                    var hoja = ps.textureSheetAnimation; hoja.enabled = true; hoja.numTilesX = 2; hoja.numTilesY = 1; hoja.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f); hoja.startFrame = Entre(0f, 0.999f); hoja.cycleCount = 1;
                    Desvanecer(ps, 0, 0.55f);
                    break;
                case 2:   // chispas que saltan de los pies
                    ps = Sistema(padre, "Estela de chispas", Ambiente.MaterialParticulas, 0.08f); main = ps.main;
                    main.startLifetime = Entre(0.25f, 0.6f); main.startSpeed = Entre(1f, 2.6f); main.startSize = Entre(0.02f, 0.045f); main.gravityModifier = 0.9f;
                    main.startColor = Entre(new Color(1f, 0.95f, 0.55f), new Color(1f, 0.6f, 0.15f));
                    var s2 = ps.shape; s2.shapeType = ParticleSystemShapeType.Cone; s2.angle = 50; s2.radius = 0.12f; s2.rotation = new Vector3(-90, 0, 0);
                    var r2 = ps.GetComponent<ParticleSystemRenderer>(); r2.renderMode = ParticleSystemRenderMode.Stretch; r2.velocityScale = 0.06f; r2.lengthScale = 1.6f;
                    var e2 = ps.emission; e2.rateOverDistance = 13f; Desvanecer(ps, 0, 0.6f);
                    break;
                case 3:   // confeti
                    ps = Sistema(padre, "Estela de confeti", Papel, 0.9f); main = ps.main;
                    main.startLifetime = Entre(1.1f, 1.9f); main.startSpeed = Entre(0.2f, 0.9f); main.startSize = Entre(0.05f, 0.09f); main.gravityModifier = 0.16f;
                    var arco = new Gradient { mode = GradientMode.Fixed };
                    arco.SetKeys(new[] { new GradientColorKey(new Color(0.95f, 0.35f, 0.3f), 0.2f), new GradientColorKey(new Color(1f, 0.78f, 0.2f), 0.4f), new GradientColorKey(new Color(0.35f, 0.82f, 0.5f), 0.6f), new GradientColorKey(new Color(0.3f, 0.65f, 1f), 0.8f), new GradientColorKey(new Color(1f, 0.55f, 0.8f), 1f) },
                                 new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
                    main.startColor = new ParticleSystem.MinMaxGradient(arco) { mode = ParticleSystemGradientMode.RandomColor };
                    var g3 = ps.rotationOverLifetime; g3.enabled = true; g3.z = Entre(-5f, 5f); Azar(ps, 0.35f, 0.8f); Desvanecer(ps, 0, 0.8f);
                    break;
                case 4:   // burbujas
                    ps = Sistema(padre, "Estela de burbujas", Burbuja, 0.3f); main = ps.main;
                    main.startLifetime = Entre(1.2f, 2.2f); main.startSpeed = Entre(0.05f, 0.25f); main.startSize = Entre(0.06f, 0.2f); main.gravityModifier = -0.07f; main.startRotation = 0;
                    main.startColor = Entre(new Color(0.75f, 0.95f, 1f, 0.9f), new Color(0.6f, 0.85f, 1f, 0.7f));
                    var e4 = ps.emission; e4.rateOverDistance = 5f; Azar(ps, 0.3f, 0.6f); Desvanecer(ps, 0.12f, 0.9f);
                    break;
                case 5:   // nieve
                    ps = Sistema(padre, "Estela de nieve", Copo, 1.35f); main = ps.main;
                    main.startLifetime = Entre(1.4f, 2.2f); main.startSpeed = 0; main.startSize = Entre(0.05f, 0.12f); main.gravityModifier = 0.05f; main.startColor = Entre(Color.white, new Color(0.8f, 0.93f, 1f));
                    var g5 = ps.rotationOverLifetime; g5.enabled = true; g5.z = Entre(-1.4f, 1.4f); Azar(ps, 0.25f, 0.5f); Desvanecer(ps, 0.15f, 0.75f);
                    break;
                case 6:   // fuego
                    ps = Sistema(padre, "Estela de fuego", Ambiente.MaterialParticulas, 0.1f); main = ps.main;
                    main.startLifetime = Entre(0.4f, 0.85f); main.startSpeed = Entre(0.1f, 0.4f); main.startSize = Entre(0.16f, 0.34f); main.gravityModifier = -0.22f;
                    main.startColor = new Color(1f, 1f, 1f, 0.75f);
                    var e6 = ps.emission; e6.rateOverDistance = 16f; var s6 = ps.shape; s6.scale = new Vector3(0.3f, 0.12f, 0.25f);
                    var t6 = ps.sizeOverLifetime; t6.enabled = true; t6.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.15f));
                    Desvanecer(ps, 0, 0.3f, new Color(1f, 0.92f, 0.45f), new Color(1f, 0.55f, 0.12f), new Color(0.75f, 0.15f, 0.05f));
                    break;
                default: return null;
            }
            if (parado) { var em = ps.emission; em.rateOverTime = em.rateOverDistance.constant * 2.6f; em.rateOverDistance = 0; }
            ps.Play();
            return ps;
        }

        /// <summary>Los dos chorritos del propulsor de extintores.</summary>
        public static ParticleSystem Gas(Transform padre)
        {
            var ps = Sistema(padre, "CO2 del propulsor", Ambiente.MaterialParticulas, 0);
            ps.transform.localPosition = new Vector3(0, 0.15f, 0.66f);   // con los ejes del accesorio: Y hacia atrás y Z hacia arriba
            var main = ps.main; main.startLifetime = Entre(0.35f, 0.7f); main.startSpeed = 0; main.startSize = Entre(0.12f, 0.22f); main.startColor = new Color(0.92f, 0.97f, 1f, 0.5f); main.gravityModifier = 0.35f;
            var sh = ps.shape; sh.scale = new Vector3(0.24f, 0.04f, 0.04f);
            var em = ps.emission; em.rateOverDistance = 0; em.rateOverTime = 0;
            var tam = ps.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.5f, 1, 2f));
            Desvanecer(ps, 0, 0.2f); ps.Play();
            return ps;
        }
    }
}
