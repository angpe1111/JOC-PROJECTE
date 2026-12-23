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
        /// <summary>Colores de los materiales de los muebles del aula (Arte/scripts/exportar_props.py los saca del .blend):
        /// color, metálico, brillo y si emite luz.</summary>
        public static readonly Dictionary<string, (Color color, float metal, float brillo, bool emite)> ColoresProps =
            new Dictionary<string, (Color, float, float, bool)>
        {
            { "Prop_amarillo", (new Color(0.95f, 0.72f, 0.05f), 0f, 0.6f, false) },
            { "Prop_azul", (new Color(0.04f, 0.2f, 0.65f), 0f, 0.6f, false) },
            { "Prop_blanco", (new Color(0.85f, 0.85f, 0.83f), 0f, 0.5f, false) },
            { "Prop_carton", (new Color(0.55f, 0.37f, 0.18f), 0f, 0.15f, false) },
            { "Prop_chasis", (new Color(0.06f, 0.06f, 0.07f), 0.5f, 0.55f, false) },
            { "Prop_cinta", (new Color(0.72f, 0.58f, 0.32f), 0f, 0.7f, false) },
            { "Prop_goma", (new Color(0.03f, 0.03f, 0.03f), 0f, 0.1f, false) },
            { "Prop_gris", (new Color(0.32f, 0.33f, 0.35f), 0.2f, 0.5f, false) },
            { "Prop_gris_claro", (new Color(0.7f, 0.71f, 0.72f), 0.1f, 0.5f, false) },
            { "Prop_led_rojo", (new Color(1f, 0.05f, 0.03f), 0f, 0.5f, true) },
            { "Prop_led_verde", (new Color(0.1f, 1f, 0.25f), 0f, 0.5f, true) },
            { "Prop_madera", (new Color(0.5f, 0.34f, 0.17f), 0f, 0.3f, false) },
            { "Prop_madera_clara", (new Color(0.72f, 0.56f, 0.36f), 0f, 0.25f, false) },
            { "Prop_metal", (new Color(0.62f, 0.63f, 0.65f), 0.9f, 0.7f, false) },
            { "Prop_negro", (new Color(0.03f, 0.03f, 0.035f), 0f, 0.5f, false) },
            { "Prop_pantalla", (new Color(0.05f, 0.25f, 0.6f), 0f, 0.8f, true) },
            { "Prop_pantalla_lcd", (new Color(0.05f, 0.25f, 0.6f), 0f, 0.8f, true) },
            { "Prop_pcb", (new Color(0.02f, 0.22f, 0.07f), 0f, 0.55f, false) },
            { "Prop_rojo", (new Color(0.7f, 0.03f, 0.02f), 0.1f, 0.65f, false) },
            { "Prop_verde", (new Color(0.05f, 0.45f, 0.15f), 0f, 0.5f, false) },
            // mesas del taller y mostradores de piezas (mesas.py)
            { "Mesa_estructura", (new Color(0.09f, 0.1f, 0.12f), 0.4f, 0.45f, false) },
            { "Mesa_madera", (new Color(0.62f, 0.43f, 0.24f), 0f, 0.3f, false) },
            { "Mesa_canto", (new Color(0.42f, 0.27f, 0.14f), 0f, 0.2f, false) },
            { "Mesa_chapa", (new Color(0.3f, 0.33f, 0.37f), 0.3f, 0.4f, false) },
            { "Mesa_acento", (new Color(0.1f, 0.4f, 0.8f), 0f, 0.45f, false) },
            { "Mesa_tirador", (new Color(0.75f, 0.76f, 0.78f), 0.7f, 0.6f, false) },
            { "Mesa_goma", (new Color(0.03f, 0.03f, 0.035f), 0f, 0.1f, false) },
            { "Mesa_tapete", (new Color(0.07f, 0.13f, 0.14f), 0f, 0.15f, false) },
            { "Mesa_hueco", (new Color(0.05f, 0.055f, 0.065f), 0f, 0.2f, false) },
            { "Mesa_cafe", (new Color(0.12f, 0.08f, 0.06f), 0f, 0.5f, false) },
            { "Mesa_blanco", (new Color(0.86f, 0.87f, 0.88f), 0f, 0.5f, false) },
            { "Mesa_rojo", (new Color(0.75f, 0.08f, 0.07f), 0f, 0.6f, false) },
            { "Mesa_led", (new Color(0.1f, 1f, 0.3f), 0f, 0.5f, true) },
            { "Mesa_cristal", (new Color(0.2f, 0.12f, 0.08f), 0f, 0.8f, false) },
            { "Mesa_caja", (new Color(0.75f, 0.3f, 0.06f), 0f, 0.5f, false) },
            { "Mesa_carton", (new Color(0.6f, 0.42f, 0.23f), 0f, 0.12f, false) },
            { "Mesa_papel", (new Color(0.9f, 0.9f, 0.87f), 0f, 0.2f, false) },
            // equipos de la sala de servidores (equipos.py)
            { "Eq_led", (new Color(0.25f, 1f, 0.45f), 0f, 0.5f, true) },
            { "Eq_led2", (new Color(0.3f, 0.65f, 1f), 0f, 0.5f, true) },
            // power-ups (powerups.py)
            { "Power_oro", (new Color(1f, 0.74f, 0.14f), 0.15f, 0.7f, false) },
            { "Power_oro2", (new Color(0.5f, 0.26f, 0.02f), 0.1f, 0.6f, false) },
            { "Power_rojo", (new Color(0.88f, 0.06f, 0.05f), 0f, 0.7f, false) },
            { "Power_metal", (new Color(0.75f, 0.77f, 0.8f), 0.4f, 0.7f, false) },
            { "Power_negro", (new Color(0.06f, 0.07f, 0.09f), 0f, 0.5f, false) },
            { "Power_gris", (new Color(0.3f, 0.32f, 0.36f), 0.1f, 0.5f, false) },
            { "Power_blanco", (new Color(0.96f, 0.97f, 1f), 0f, 0.4f, false) },
            { "Power_azul", (new Color(0.12f, 0.3f, 0.85f), 0f, 0.6f, false) },
            { "Power_pantalla", (new Color(0.05f, 0.38f, 0.95f), 0f, 0.8f, true) },
            { "Power_placa", (new Color(0.06f, 0.42f, 0.22f), 0f, 0.5f, false) },
            { "Power_rayo", (new Color(1f, 0.82f, 0.1f), 0f, 0.6f, true) },
            { "Power_naranja", (new Color(1f, 0.45f, 0.1f), 0f, 0.5f, false) },
            // muebles del laboratorio, almacén y muelle (exportar_props.py)
            { "Prop_Blanco", (new Color(0.85f, 0.85f, 0.83f), 0f, 0.5f, false) },
            { "Prop_Carton", (new Color(0.55f, 0.37f, 0.18f), 0f, 0.15f, false) },
            { "Prop_Cinta", (new Color(0.72f, 0.58f, 0.32f), 0f, 0.7f, false) },
            { "Prop_Negro", (new Color(0.015f, 0.015f, 0.015f), 0f, 0.5f, false) },
            { "Prop_Rojo", (new Color(0.7f, 0.03f, 0.02f), 0.1f, 0.65f, false) },
            { "Prop_agua", (new Color(0.3f, 0.55f, 0.9f), 0f, 0.95f, false) },
            { "Prop_aluminio", (new Color(0.78f, 0.79f, 0.8f), 0.9f, 0.65f, false) },
            { "Prop_blanco_mueble", (new Color(0.86f, 0.86f, 0.84f), 0f, 0.5f, false) },
            { "Prop_canto", (new Color(0.36f, 0.37f, 0.39f), 0.2f, 0.5f, false) },
            { "Prop_hoja", (new Color(0.08f, 0.38f, 0.1f), 0f, 0.4f, false) },
            { "Prop_led_azul", (new Color(0.1f, 0.4f, 1f), 0f, 0.5f, true) },
            { "Prop_naranja", (new Color(0.95f, 0.35f, 0.03f), 0f, 0.55f, false) },
            { "Prop_pantalla_off", (new Color(0.01f, 0.012f, 0.015f), 0f, 0.9f, false) },
            { "Prop_pantalla_verde", (new Color(0.05f, 0.6f, 0.2f), 0f, 0.8f, true) },
            { "Prop_plastico_negro", (new Color(0.025f, 0.025f, 0.028f), 0f, 0.45f, false) },
            { "Prop_tablero", (new Color(0.78f, 0.79f, 0.8f), 0f, 0.55f, false) },
            { "Prop_tela", (new Color(0.08f, 0.09f, 0.12f), 0f, 0.1f, false) },
            { "Prop_terracota", (new Color(0.6f, 0.25f, 0.12f), 0f, 0.2f, false) },
            { "Prop_tierra", (new Color(0.18f, 0.11f, 0.06f), 0f, 0.05f, false) },
            { "Prop_transp", (new Color(0.8f, 0.85f, 0.9f), 0f, 0.9f, false) },
        };

        /// <summary>Nombre del material sin " (Instance)" ni el ".001" de Blender.</summary>
        public static string NombreBase(string nombre)
        {
            nombre = nombre.Replace(" (Instance)", "");
            int punto = nombre.IndexOf('.');
            return punto > 0 ? nombre.Substring(0, punto) : nombre;
        }

        static readonly Dictionary<string, Material> matsProps = new Dictionary<string, Material>();
        /// <summary>Material de los cajones de las mesas: MuebleMesa lo cambia por el color de cada una.</summary>
        public static Material AcentoMesa => matsProps.TryGetValue("Mesa_acento", out var m) ? m : null;

        /// <summary>Mueble del aula exportado a Resources/ModelosEscenario (papelera, teléfono, mostrador, carrito, caja).
        /// Sin colisiones y con los colores del juego. alto &gt; 0 lo escala para que mida eso. Devuelve null si no está.</summary>
        public static GameObject Prop(string nombre, Transform padre, Vector3 pos, float rotY = 0, float alto = 0)
        {
            var asset = Resources.Load<GameObject>("ModelosEscenario/" + nombre);
            if (!asset) return null;
            // dentro de un contenedor: el modelo conserva el giro que le pone Unity al importar el FBX
            // (si se pisaba con rotY, el carrito y las papeleras salían tumbados)
            var go = new GameObject("Modelo " + nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            Object.Instantiate(asset, go.transform, false).name = nombre;
            foreach (var c in go.GetComponentsInChildren<Collider>())
                if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c);
            if (alto > 0)
            {
                float h = 0;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) h = Mathf.Max(h, r.bounds.max.y - go.transform.position.y);
                float escalaPadre = padre ? padre.lossyScale.y : 1f;
                if (h > 0.01f) go.transform.localScale = Vector3.one * (alto * escalaPadre / h);
            }
            if (Application.isPlaying)
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string n = NombreBase(mats[i] ? mats[i].name : "");
                        if (!ColoresProps.TryGetValue(n, out var d)) continue;
                        if (!matsProps.TryGetValue(n, out var m) || !m)
                        {
                            m = d.emite ? Luz(d.color, 2.2f) : De(d.color, d.brillo, d.metal);
                            matsProps[n] = m;
                        }
                        mats[i] = m;
                    }
                    r.sharedMaterials = mats;
                }
            return go;
        }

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
