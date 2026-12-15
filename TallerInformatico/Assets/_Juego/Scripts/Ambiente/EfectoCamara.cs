using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Postproceso propio (Built-in): brillo en lo luminoso (LED, pantallas, fuego), color cálido-frío,
    /// curva de tono y viñeta. En un apagón todo se enfría; si la sala va mal, la viñeta late en rojo.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class EfectoCamara : MonoBehaviour
    {
        public Shader shader;
        [Header("Brillo")]
        [Range(0, 2)] public float umbral = 0.95f;
        [Range(0, 3)] public float intensidad = 0.55f;
        [Range(1, 6)] public int pasos = 5;
        [Header("Color")]
        public float exposicion = 0.78f;
        public float contraste = 1.12f;
        public float saturacion = 1.12f;
        public Color sombras = new Color(-0.05f, 0.02f, 0.12f);
        public Color luces = new Color(0.12f, 0.05f, -0.06f);
        [Range(0, 1)] public float vineta = 0.55f;
        public Color colorVineta = new Color(0.05f, 0.07f, 0.12f);

        Material mat;
        readonly RenderTexture[] cadena = new RenderTexture[8];
        float pulso, apagonSuave;

        void Awake()
        {
            var cam = GetComponent<Camera>();
            cam.allowHDR = true;
            QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 6);
            QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 45f);
        }

        void OnDestroy() { if (mat) Destroy(mat); }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!shader) shader = Shader.Find("Hidden/Taller/EfectoCamara");
            if (!shader || !shader.isSupported) { Graphics.Blit(src, dst); return; }
            if (!mat) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            // estado de la sala: apagón y uptime bajo
            var ge = GestorEnergia.Instancia; var gp = GestorPartida.Instancia;
            apagonSuave = Mathf.MoveTowards(apagonSuave, ge && ge.Apagon ? 1f : 0f, Time.unscaledDeltaTime * 1.5f);
            float peligro = gp && gp.Jugando ? Mathf.InverseLerp(45f, 15f, gp.Uptime) : 0f;
            pulso = peligro * (0.12f + 0.1f * Mathf.Sin(Time.unscaledTime * 5f));

            mat.SetFloat("_Umbral", umbral);
            mat.SetFloat("_Rodilla", Mathf.Max(0.05f, umbral * 0.5f));
            mat.SetFloat("_Intensidad", intensidad * (1f + apagonSuave * 0.6f));
            mat.SetFloat("_Exposicion", exposicion * Mathf.Lerp(1f, 0.85f, apagonSuave));
            mat.SetFloat("_Contraste", contraste);
            mat.SetFloat("_Saturacion", Mathf.Lerp(saturacion, 0.7f, apagonSuave));
            mat.SetColor("_Sombras", Color.Lerp(sombras, new Color(-0.08f, 0.0f, 0.18f), apagonSuave));
            mat.SetColor("_Luces", luces);
            mat.SetFloat("_Vineta", Mathf.Lerp(vineta, 0.75f, apagonSuave));
            mat.SetColor("_ColorVineta", colorVineta);
            mat.SetFloat("_Pulso", pulso);

            int w = src.width / 2, h = src.height / 2;
            var fmt = src.format;
            int n = 0;
            cadena[0] = RenderTexture.GetTemporary(w, h, 0, fmt);
            Graphics.Blit(src, cadena[0], mat, 0);
            for (n = 1; n < pasos && n < cadena.Length; n++)
            {
                w /= 2; h /= 2;
                if (w < 4 || h < 4) break;
                cadena[n] = RenderTexture.GetTemporary(w, h, 0, fmt);
                Graphics.Blit(cadena[n - 1], cadena[n], mat, 1);
            }
            for (int i = n - 1; i > 0; i--) Graphics.Blit(cadena[i], cadena[i - 1], mat, 2);
            mat.SetTexture("_Brillo", cadena[0]);
            Graphics.Blit(src, dst, mat, 3);
            for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(cadena[i]); cadena[i] = null; }
        }
    }
}
