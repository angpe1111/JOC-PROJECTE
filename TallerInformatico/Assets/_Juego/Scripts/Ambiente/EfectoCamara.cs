using UnityEngine;

namespace TallerInformatico
{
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

        void OnPreRender()
        {
            if (!cam) cam = GetComponent<Camera>();
            // Solo escalar la cámara principal a pantalla completa (no pantalla partida)
            bool puedeEscalar = cam && cam.rect.width > 0.95f && cam.rect.height > 0.95f;
            float esc = puedeEscalar ? Opciones.Escala3D : 1f;
            if (esc < 0.98f)
            {
                int rw = Mathf.Max(640, Mathf.RoundToInt(Screen.width * esc));
                int rh = Mathf.Max(360, Mathf.RoundToInt(Screen.height * esc));
                if (!rt3D || rt3D.width != rw || rt3D.height != rh)
                {
                    if (rt3D) rt3D.Release();
                    rt3D = new RenderTexture(rw, rh, 24, RenderTextureFormat.DefaultHDR)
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
            cam.allowHDR = true;
            // NO activar DepthTextureMode.Depth por defecto: en Built-in Forward obliga a renderizar toda la escena 2 veces
            cam.depthTextureMode = DepthTextureMode.None;

            // Ajustes optimizados para gráficas integradas (Iris Xe) y portátiles en 2K
            int q = QualitySettings.GetQualityLevel();
            bool integrada = Opciones.EsGraficaIntegrada;
            if (integrada)
            {
                QualitySettings.pixelLightCount = 2;
                QualitySettings.shadowCascades = 1;
                QualitySettings.shadowDistance = 22f;
                QualitySettings.shadowResolution = ShadowResolution.Low;
                QualitySettings.softParticles = false;
                QualitySettings.realtimeReflectionProbes = false;
                QualitySettings.antiAliasing = 0;
                QualitySettings.lodBias = 0.85f;
                // Evitar que el suelo, el techo o piezas diminutas se rendericen en el mapa de sombras
                foreach (var r in FindObjectsByType<MeshRenderer>())
                {
                    if (!r || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
                    string n = r.gameObject.name;
                    if (n.Contains("Suelo") || n.Contains("Techo") || r.bounds.size.sqrMagnitude < 0.20f)
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            else if (q >= 3)
            {
                QualitySettings.pixelLightCount = 6;
                QualitySettings.shadowCascades = 2;
                QualitySettings.shadowDistance = 30f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            }
            else
            {
                QualitySettings.pixelLightCount = 4;
                QualitySettings.shadowCascades = 1;
                QualitySettings.shadowDistance = 24f;
            }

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
            bool usarAO = q >= 3 && !Opciones.EsGraficaIntegrada && cam.rect.width > 0.95f;
            if (usarAO && (cam.depthTextureMode & DepthTextureMode.Depth) == 0)
                cam.depthTextureMode |= DepthTextureMode.Depth;

            // estado de la sala: apagón y uptime bajo
            var ge = GestorEnergia.Instancia; var gp = GestorPartida.Instancia;
            apagonSuave = Mathf.MoveTowards(apagonSuave, ge && ge.Apagon ? 1f : 0f, Time.unscaledDeltaTime * 1.5f);
            float peligro = gp && gp.Jugando ? Mathf.InverseLerp(45f, 15f, gp.Uptime) : 0f;
            pulso = peligro * (0.12f + 0.1f * Mathf.Sin(Time.unscaledTime * 5f));

            mat.SetFloat("_Umbral", umbral);
            mat.SetFloat("_Rodilla", Mathf.Max(0.05f, umbral * 0.5f));
            mat.SetFloat("_Intensidad", intensidad * (1f + apagonSuave * 0.65f));
            mat.SetFloat("_FuerzaAO", usarAO ? Mathf.Max(0.38f, fuerzaAO) : 0f);
            mat.SetFloat("_RadioAO", radioAO);
            mat.SetFloat("_Nitidez", q >= 2 ? Mathf.Max(0.22f, nitidez) : 0f);
            mat.SetFloat("_Aberracion", Mathf.Clamp01(pulso * 1.8f + apagonSuave * 0.25f));
            mat.SetFloat("_Exposicion", exposicion * Mathf.Lerp(1.19f, 0.84f, apagonSuave));
            mat.SetFloat("_Contraste", contraste);
            mat.SetFloat("_Saturacion", Mathf.Lerp(saturacion * 1.08f, 0.72f, apagonSuave));
            mat.SetColor("_Sombras", Color.Lerp(sombras, new Color(-0.08f, 0.0f, 0.18f), apagonSuave));
            mat.SetColor("_Luces", luces);
            mat.SetFloat("_Vineta", Mathf.Lerp(vineta * 0.73f, 0.68f, apagonSuave));
            mat.SetColor("_ColorVineta", colorVineta);
            mat.SetFloat("_Pulso", pulso);

            // 1) Cadena de Bloom ligera (2 pasos en gráfica integrada, 3 en dedicada)
            bool altaRes = src.height > 1100;
            int divBloom = altaRes ? 4 : 2;
            int w = Mathf.Max(src.width / divBloom, 32), h = Mathf.Max(src.height / divBloom, 32);
            var fmt = src.format;
            int maxPasos = Opciones.EsGraficaIntegrada ? 2 : 3;
            int n = 0;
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

            // 2) SSAO escalado según resolución (1/3 en 2K/4K, 1/2 en 1080p) con desenfoque bilateral
            RenderTexture aoRaw = null, aoBlur = null;
            if (usarAO)
            {
                int div = altaRes ? 3 : 2;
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

            // 3) Composición final (escala suavemente a la resolución nativa de pantalla si rt3D está activo)
            Graphics.Blit(src, destinoFinal, mat, 5);

            for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(cadena[i]); cadena[i] = null; }
            if (aoRaw) RenderTexture.ReleaseTemporary(aoRaw);
            if (aoBlur) RenderTexture.ReleaseTemporary(aoBlur);
        }
    }
}
