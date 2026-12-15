using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Crea (y reutiliza) materiales de color a partir de un material base del proyecto.</summary>
    public static class Paleta
    {
        public static Material Base;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        static Font fuente;

        /// <summary>
        /// Material de ese color. El color se redondea a pasos de 1/32: los colores que cambian poco a poco
        /// (barras que pasan de verde a rojo) reutilizan materiales en vez de crear uno nuevo en cada fotograma.
        /// </summary>
        public static Material De(Color c)
        {
            c = new Color(Paso(c.r), Paso(c.g), Paso(c.b), Paso(c.a));
            if (cache.TryGetValue(c, out var m) && m) return m;
            if (!Base)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (!sh) sh = Shader.Find("Standard");
                Base = new Material(sh);
            }
            m = new Material(Base) { color = c };
            // Evitar el brillo plástico uniforme por defecto (0.5): más natural y con reflejos sutiles en metálicos oscuros
            float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            float sat = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            bool metalOscuro = lum < 0.35f && sat < 0.08f;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", metalOscuro ? 0.48f : 0.32f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", metalOscuro ? 0.48f : 0.32f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metalOscuro ? 0.35f : 0.04f);
            cache[c] = m;
            return m;
        }

        /// <summary>Material con parámetros PBR explícitos (suavidad y metálico).</summary>
        public static Material De(Color c, float suavidad, float metalico = 0f)
        {
            var m = new Material(De(c));
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", Mathf.Clamp01(suavidad));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Clamp01(suavidad));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", Mathf.Clamp01(metalico));
            return m;
        }

        static readonly Dictionary<Color, Material> cacheLuz = new Dictionary<Color, Material>();
        /// <summary>Material que emite luz (LED, pantallas): con el efecto de cámara, brilla.</summary>
        public static Material Luz(Color c, float fuerza = 2.2f)
        {
            c = new Color(Paso(c.r), Paso(c.g), Paso(c.b), 1);
            if (cacheLuz.TryGetValue(c, out var m) && m) return m;
            m = new Material(De(c));
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * fuerza);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            cacheLuz[c] = m;
            return m;
        }

        static float Paso(float v) => Mathf.Round(Mathf.Clamp01(v) * 32f) / 32f;

        public static Font Fuente
        {
            get
            {
                if (!fuente) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return fuente;
            }
        }

        /// <summary>Texto 3D pequeño (etiquetas encima de objetos y estaciones).</summary>
        public static TextMesh Etiqueta(Transform padre, string texto, Vector3 posLocal, float tam = 0.06f, Color? color = null)
        {
            var go = new GameObject("Etiqueta");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            var tm = go.AddComponent<TextMesh>();
            tm.text = texto;
            tm.font = Fuente;
            tm.fontSize = 48;
            tm.characterSize = tam;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color ?? Color.white;
            go.GetComponent<MeshRenderer>().sharedMaterial = Fuente.material;
            go.AddComponent<MirarCamara>();
            if (Application.isPlaying) go.AddComponent<TextoLegible>();   // los que se crean jugando, ya legibles
            return tm;
        }

        /// <summary>Primitiva sin collider, con color.</summary>
        public static GameObject Forma(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Color color)
        {
            var go = GameObject.CreatePrimitive(tipo);
            if (Application.isPlaying) Object.Destroy(go.GetComponent<Collider>()); else Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = De(color);
            return go;
        }
    }
}
