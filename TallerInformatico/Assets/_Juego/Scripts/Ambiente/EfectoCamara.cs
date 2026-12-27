using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Lo que las cinemáticas le piden a la cámara: foco, rayos de luz, golpe, grano y color. Con Activa a falso no cuesta nada.
    /// El desenfoque necesita la profundidad, así que solo va en calidad alta (donde ya se calcula) y nunca en gráficas integradas.
    /// </summary>
    public static class Lente
    {
        public static bool Activa;
        /// <summary>Distancia nítida (m) y cuánto se desenfoca lo demás (0 = nada, 0,03 = mucho).</summary>
        public static float Enfoque, Apertura;
        /// <summary>De dónde salen los rayos (punto del mundo), con qué fuerza y de qué color.</summary>
        public static Vector3 Sol; public static float Rayos; public static Color ColorRayos;
        public static float Radial, Grano, Exposicion, Saturacion, Vineta;
        public static Color Sombras, Luces;

        public static void Quitar()
        {
            Activa = false; Enfoque = 3; Apertura = Rayos = Radial = Grano = Vineta = 0; Exposicion = Saturacion = 1;
            ColorRayos = Color.white; Sombras = Luces = Color.clear;
        }
        static Lente() => Quitar();
    }

    /// <summary>
    /// Postproceso propio (Built-in): SSAO (sombras de contacto), brillo suavizado en lo luminoso
    /// (LED, pantallas, fuego), nitidez adaptativa, color cálido-frío, curva de tono ACES y viñeta.
    /// En un apagón todo se enfría; si la sala va mal, la viñeta late en rojo.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class EfectoCamara : MonoBehaviour
    {
        public Shader shader;
        [Header("Brillo (Bloom)")]
        [Range(0, 2)] public float umbral = 0.90f;
        [Range(0, 3)] public float intensidad = 0.62f;
        [Range(1, 6)] public int pasos = 5;
        [Header("Oclusión ambiental (SSAO)")]
        [Range(0, 1.5f)] public float fuerzaAO = 0.0f;   // desactivado por defecto: en Built-in Forward duplica todos los draw calls
        [Range(0.1f, 2f)] public float radioAO = 0.65f;
        [Header("Nitidez y detalle")]
        [Range(0, 1)] public float nitidez = 0.0f;
        [Header("Color")]
        public float exposicion = 0.92f;
        public float contraste = 1.10f;
        public float saturacion = 1.14f;
        public Color sombras = new Color(-0.04f, 0.02f, 0.10f);
        public Color luces = new Color(0.11f, 0.05f, -0.05f);
        [Range(0, 1)] public float vineta = 0.42f;
        public Color colorVineta = new Color(0.05f, 0.07f, 0.12f);

        Material mat;
        Camera cam;
        readonly RenderTexture[] cadena = new RenderTexture[8];
        RenderTexture rt3D;
        RenderTextureFormat rt3DFormato;
        float pulso, apagonSuave;
        int ultimoAncho, ultimoAlto;

        void Update()
        {
            if (cam && (Screen.width != ultimoAncho || Screen.height != ultimoAlto))
            {
                ultimoAncho = Screen.width;
                ultimoAlto = Screen.height;
                cam.ResetAspect();
            }
        }

        int perfil = -1;
        bool usarAO;

        // Solo al cambiar de perfil. Una captura de la sala, nunca una por fotograma.
        void LateUpdate()
        {
            int q = QualitySettings.GetQualityLevel();
            if (perfil == q) return;
            perfil = q;
            foreach (var luz in FindObjectsByType<Light>())
                if (luz.type == LightType.Directional && luz.shadows != LightShadows.None)
                    luz.shadowResolution = UnityEngine.Rendering.LightShadowResolution.FromQualitySettings;

            if (q < 3 || Opciones.EsGraficaIntegrada) return;
            foreach (var sonda in FindObjectsByType<ReflectionProbe>())
            {
                if (sonda.mode != UnityEngine.Rendering.ReflectionProbeMode.Realtime) continue;
                sonda.resolution = q == 5 ? 512 : q == 4 ? 256 : 128;
                sonda.intensity = q == 5 ? 1.12f : q == 4 ? 0.90f : 0.72f;
                sonda.RenderProbe();
            }
        }
        void OnPreCull()
        {
            int nivel = QualitySettings.GetQualityLevel();
            cam.allowHDR = nivel > 0;
            usarAO = nivel >= 3 && !Opciones.EsGraficaIntegrada && cam.rect.width > 0.95f;
            if (usarAO) cam.depthTextureMode |= DepthTextureMode.Depth;
            else cam.depthTextureMode &= ~DepthTextureMode.Depth;
        }

        void OnPreRender()
        {
            if (!cam) cam = GetComponent<Camera>();
            // Solo escalar la cámara principal a pantalla completa (no pantalla partida)
            bool puedeEscalar = cam && cam.rect.width > 0.95f && cam.rect.height > 0.95f;
            float esc = puedeEscalar ? Opciones.Escala3D : 1f;
            if (puedeEscalar && !cam.allowHDR) esc *= 0.70f;
            var formato = cam.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
            if (esc < 0.98f)
            {
                int rw = Mathf.Max(640, Mathf.RoundToInt(Screen.width * esc));
                int rh = Mathf.Max(360, Mathf.RoundToInt(Screen.height * esc));
                if (!rt3D || rt3D.width != rw || rt3D.height != rh || rt3DFormato != formato)
                {
                    if (rt3D) { rt3D.Release(); Destroy(rt3D); }
                    rt3DFormato = formato;
                    rt3D = new RenderTexture(rw, rh, 24, formato)
                    {
                        filterMode = FilterMode.Bilinear,
                        antiAliasing = 1
                    };
                    rt3D.Create();
                }
                cam.targetTexture = rt3D;
            }
            else if (rt3D)
            {
                cam.targetTexture = null;
                rt3D.Release();
                Destroy(rt3D);
                rt3D = null;
            }
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            // Profundidad atmosférica sutil si la escena aún no la tiene activa
            if (!RenderSettings.fog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.08f, 0.10f, 0.15f);
                RenderSettings.fogStartDistance = 18f;
                RenderSettings.fogEndDistance = 58f;
            }
        }

        void OnDestroy()
        {
            if (cam && cam.targetTexture == rt3D) cam.targetTexture = null;
            if (rt3D) { rt3D.Release(); Destroy(rt3D); rt3D = null; }
            if (mat) Destroy(mat);
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            // Si renderizamos en rt3D escalado, devolver el resultado final directo a la pantalla nativa (dst = null)
            RenderTexture destinoFinal = dst;
            if (cam && rt3D && cam.targetTexture == rt3D)
            {
                cam.targetTexture = null;
                destinoFinal = null;
            }
            if (!shader) shader = Shader.Find("Hidden/Taller/EfectoCamara");
            if (!shader || !shader.isSupported) { Graphics.Blit(src, destinoFinal); return; }
            if (!mat) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (!cam) cam = GetComponent<Camera>();

            // Escalar postproceso según nivel de calidad (Low/Very Low sin SSAO)
            int q = QualitySettings.GetQualityLevel();
            // estado de la sala: apagón y uptime bajo
            var ge = GestorEnergia.Instancia; var gp = GestorPartida.Instancia;
            bool cine = Lente.Activa;
            apagonSuave = Mathf.MoveTowards(apagonSuave, ge && ge.Apagon && !cine ? 1f : 0f, Time.unscaledDeltaTime * (cine ? 8f : 1.5f));
            float peligro = gp && gp.Jugando ? Mathf.InverseLerp(45f, 15f, gp.Uptime) : 0f;
            pulso = peligro * (0.12f + 0.1f * Mathf.Sin(Time.unscaledTime * 5f));

            mat.SetFloat("_Umbral", umbral);
            mat.SetFloat("_Suavizar", Opciones.Suavizado > 0 ? (q == 5 ? 0.78f : q == 4 ? 0.38f : 0f) : 0f);
            mat.SetFloat("_DetalleAO", q == 5 ? 1f : 0f);
            mat.SetFloat("_Rodilla", Mathf.Max(0.05f, umbral * 0.5f));
            mat.SetFloat("_Intensidad", intensidad * (q == 1 ? 0.45f : q == 2 ? 0.65f : q == 3 ? 0.8f : q == 4 ? 0.92f : 1f) * (1f + apagonSuave * 0.65f));
            mat.SetFloat("_FuerzaAO", usarAO ? Mathf.Max(q == 5 ? 1.10f : q == 4 ? 0.72f : 0.40f, fuerzaAO) : 0f);
            mat.SetFloat("_RadioAO", radioAO * (q == 5 ? 1.25f : 1f));
            mat.SetFloat("_Nitidez", q >= 2 ? Mathf.Max(0.12f + (q - 2) * 0.08f, nitidez) : 0f);
            mat.SetFloat("_Aberracion", Mathf.Clamp01(pulso * 1.8f + apagonSuave * 0.25f));
            mat.SetFloat("_Exposicion", exposicion * Mathf.Lerp(1.19f, 0.84f, apagonSuave) * (cine ? Lente.Exposicion : 1f));
            mat.SetFloat("_Contraste", contraste);
            mat.SetFloat("_Saturacion", Mathf.Lerp(saturacion * 1.08f, 0.72f, apagonSuave) * (cine ? Lente.Saturacion : 1f));
            mat.SetColor("_Sombras", Color.Lerp(sombras, new Color(-0.08f, 0.0f, 0.18f), apagonSuave) + (cine ? Lente.Sombras : Color.clear));
            mat.SetColor("_Luces", luces + (cine ? Lente.Luces : Color.clear));
            mat.SetFloat("_Vineta", Mathf.Lerp(vineta * 0.73f, 0.68f, apagonSuave) + (cine ? Lente.Vineta : 0f));
            mat.SetColor("_ColorVineta", colorVineta);
            mat.SetFloat("_Pulso", pulso);

            // 1) Bloom progresivo, hasta dos pasos en integrada
            bool altaRes = src.height > 1100;
            int divBloom = altaRes || q == 1 ? 4 : 2;
            int w = Mathf.Max(src.width / divBloom, 32), h = Mathf.Max(src.height / divBloom, 32);
            var fmt = src.format;
            int maxPasos = Mathf.Min(pasos, Opciones.EsGraficaIntegrada ? 2 : q);
            int n = 0;
            if (q == 0) mat.SetTexture("_Brillo", Texture2D.blackTexture);
            else
            {
                if (q == 1) maxPasos = 1;
                cadena[0] = RenderTexture.GetTemporary(w, h, 0, fmt);
                Graphics.Blit(src, cadena[0], mat, 0);
                for (n = 1; n < maxPasos && n < cadena.Length; n++)
                {
                    w /= 2; h /= 2;
                    if (w < 4 || h < 4) break;
                    cadena[n] = RenderTexture.GetTemporary(w, h, 0, fmt);
                    Graphics.Blit(cadena[n - 1], cadena[n], mat, 1);
                }
                for (int i = n - 1; i > 0; i--) Graphics.Blit(cadena[i], cadena[i - 1], mat, 2);
                mat.SetTexture("_Brillo", cadena[0]);
            }

            // 2) SSAO progresivo según calidad y resolución con desenfoque bilateral
            RenderTexture aoRaw = null, aoBlur = null;
            if (usarAO)
            {
                int div = (q == 5 ? 1 : q == 4 ? 2 : 3) + (altaRes ? 1 : 0);
                int aw = Mathf.Max(src.width / div, 64), ah = Mathf.Max(src.height / div, 64);
                var aoFmt = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf)
                    ? RenderTextureFormat.RHalf
                    : RenderTextureFormat.ARGB32;
                aoRaw = RenderTexture.GetTemporary(aw, ah, 0, aoFmt);
                aoBlur = RenderTexture.GetTemporary(aw, ah, 0, aoFmt);
                Graphics.Blit(src, aoRaw, mat, 3);
                Graphics.Blit(aoRaw, aoBlur, mat, 4);
                mat.SetTexture("_AO", aoBlur);
            }

            // 2 bis) lo de las cinemáticas
            RenderTexture foco1 = null, foco2 = null;
            float apertura = cine && usarAO ? Lente.Apertura : 0f, rayos = cine && q > 0 ? Lente.Rayos : 0f;
            mat.SetFloat("_Apertura", apertura);
            mat.SetFloat("_Radial", cine ? Lente.Radial : 0f);
            mat.SetFloat("_Grano", cine ? Lente.Grano : 0f);
            if (cine)
            {
                mat.SetFloat("_Enfoque", Mathf.Max(0.15f, Lente.Enfoque));
                mat.SetFloat("_Reloj", Mathf.Floor(Time.unscaledTime * 24f) % 97f * 13f);
                mat.SetVector("_Golpe", new Vector4(0.5f, 0.52f));
                var sol = cam.WorldToViewportPoint(Lente.Sol);
                if (sol.z <= 0.05f) rayos = 0;   // detrás de la cámara no hay rayos
                mat.SetVector("_Sol", new Vector4(sol.x, src.texelSize.y < 0 ? 1 - sol.y : sol.y));
                mat.SetColor("_SolColor", Lente.ColorRayos);
            }
            mat.SetFloat("_Rayos", rayos);
            if (apertura > 0)
            {
                var ff = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : src.format;
                int fw = Mathf.Max(src.width / (altaRes ? 3 : 2), 64), fh = Mathf.Max(src.height / (altaRes ? 3 : 2), 64);
                foco1 = RenderTexture.GetTemporary(fw, fh, 0, ff); foco2 = RenderTexture.GetTemporary(fw, fh, 0, ff);
                foco1.filterMode = foco2.filterMode = FilterMode.Bilinear;
                Graphics.Blit(src, foco1, mat, 6);
                Graphics.Blit(foco1, foco2, mat, 7);
                Graphics.Blit(foco2, foco1, mat, 8);
                mat.SetTexture("_Desenfoque", foco1);
            }

            // 3) Composición final (escala suavemente a la resolución nativa de pantalla si rt3D está activo)
            Graphics.Blit(src, destinoFinal, mat, 5);

            for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(cadena[i]); cadena[i] = null; }
            if (aoRaw) RenderTexture.ReleaseTemporary(aoRaw);
            if (aoBlur) RenderTexture.ReleaseTemporary(aoBlur);
            if (foco1) RenderTexture.ReleaseTemporary(foco1);
            if (foco2) RenderTexture.ReleaseTemporary(foco2);
        }
    }
}
