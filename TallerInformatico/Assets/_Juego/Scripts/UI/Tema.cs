using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Sistema visual de la interfaz: una paleta, una tipografía, un radio y un estilo de botón para todo.
    /// Fondo grafito, acento ámbar (el de la cinta de aviso de una sala técnica) y tres colores de estado.
    /// </summary>
    public static class Tema
    {
        // ---- paleta ----
        public static readonly Color Fondo = Hex(0x0D1117);
        public static readonly Color Panel = Hex(0x161B22, 0.92f);
        public static readonly Color PanelAlto = Hex(0x202833);
        public static readonly Color Linea = Hex(0x303A46);
        public static readonly Color Tinta = Hex(0xE6EDF3);
        public static readonly Color Apagado = Hex(0x8B96A3);
        public static readonly Color Acento = Hex(0xF0B232);
        public static readonly Color AcentoOscuro = Hex(0x3A2E12, 0.95f);
        public static readonly Color Peligro = Hex(0xF2554A);
        public static readonly Color PeligroOscuro = Hex(0x3D1414, 0.92f);
        public static readonly Color Ok = Hex(0x3DD68C);
        public static readonly Color Info = Hex(0x4CB3F0);
        public static readonly Color InfoOscuro = Hex(0x112638, 0.92f);

        // ---- escala de texto (una sola) ----
        public const int TPequeno = 16, TNormal = 20, TTitulo = 28, TGrande = 48, TPortada = 92;
        public const float Radio = 8f;

        static Font fuente;
        static readonly string[] FuentesPreferidas = {
            "Bahnschrift", "Segoe UI", "Tahoma", "Arial",
            "Liberation Sans", "Noto Sans", "DejaVu Sans", "Nimbus Sans", "Ubuntu", "Cantarell", "Roboto", "FreeSans"
        };
        /// <summary>Fuente de interfaz multiplataforma (Windows + Linux + fallback integrado).</summary>
        public static Font Fuente
        {
            get
            {
                if (fuente == null)
                {
                    try
                    {
                        var instaladas = new System.Collections.Generic.HashSet<string>(
                            Font.GetOSInstalledFontNames(), System.StringComparer.OrdinalIgnoreCase);
                        var encontradas = new System.Collections.Generic.List<string>();
                        foreach (var f in FuentesPreferidas)
                            if (instaladas.Contains(f)) encontradas.Add(f);
                        if (encontradas.Count > 0)
                            fuente = Font.CreateDynamicFontFromOSFont(encontradas.ToArray(), TNormal);
                    }
                    catch { fuente = null; }
                    if (fuente == null)
                        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return fuente;
            }
        }

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static Color ConAlfa(Color c, float a) { c.a = a; return c; }

        /// <summary>Panel redondeado (los que ocupan toda la pantalla, rectos).</summary>
        public static void Caja(Rect r, Color c, float radio = Radio)
        {
            if (c.a <= 0) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radio);
        }

        /// <summary>Panel con borde fino.</summary>
        public static void Marco(Rect r, Color fondo, Color borde, float radio = Radio)
        {
            Caja(r, fondo, radio);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, borde, 1.5f, radio);
        }

        /// <summary>Barra de progreso redondeada.</summary>
        public static void Barra(Rect r, float f, Color c)
        {
            float rad = Mathf.Min(r.height / 2f, Radio);
            Caja(r, Linea, rad);
            f = Mathf.Clamp01(f);
            if (f > 0.001f) Caja(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * f), r.height), c, rad);
        }

        // ---- botones: un relleno por estado (reposo, encima, pulsado) con esquinas redondeadas ----
        static Texture2D Relleno(Color fondo, Color borde)
        {
            const int n = 32; const float rad = 9f;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // distancia a la esquina redondeada más cercana
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - 0.5f, x + 0.5f - (n - rad)));
                    float dy = Mathf.Max(0, Mathf.Max(rad - y - 0.5f, y + 0.5f - (n - rad)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float dentro = Mathf.Clamp01(rad - d + 0.5f);
                    float bordeF = Mathf.Clamp01(d - (rad - 1.6f));   // anillo de 1,5 px
                    bool enLado = x < 1.5f || y < 1.5f || x > n - 2.5f || y > n - 2.5f;
                    var c = Color.Lerp(fondo, borde, Mathf.Max(bordeF, enLado && d <= 0.01f ? 1f : 0f));
                    c.a *= dentro;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }

        /// <summary>Estilo de botón del sistema. Primario = ámbar con texto oscuro; secundario = gris con borde.</summary>
        public static GUIStyle Boton(int tam, bool primario = false)
        {
            var s = new GUIStyle(GUI.skin.button) { fontSize = tam, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            if (Fuente) s.font = Fuente;
            s.border = new RectOffset(11, 11, 11, 11);
            s.padding = new RectOffset(18, 18, 6, 6);
            Color reposo = primario ? Acento : PanelAlto, encima = primario ? Color.Lerp(Acento, Color.white, 0.18f) : Hex(0x2A3442),
                  pulsado = primario ? Color.Lerp(Acento, Color.black, 0.18f) : Hex(0x182029);
            Color borde = primario ? Color.Lerp(Acento, Color.white, 0.3f) : Linea, bordeEncima = primario ? Color.white : Acento;
            s.normal.background = Relleno(reposo, borde);
            s.hover.background = Relleno(encima, bordeEncima);
            s.active.background = Relleno(pulsado, bordeEncima);
            s.focused.background = s.normal.background;
            var tinta = primario ? Hex(0x14110A) : Tinta;
            s.normal.textColor = tinta; s.hover.textColor = primario ? tinta : Color.white; s.active.textColor = tinta; s.focused.textColor = tinta;
            // "paso" al pasar por encima y "hundido" al pulsar
            s.contentOffset = Vector2.zero;
            return s;
        }

        /// <summary>Gira lo que se dibuje después alrededor de un punto (coordenadas del HUD).
        /// GUIUtility.RotateAroundPivot se descoloca cuando GUI.matrix ya tiene escala; esto no.</summary>
        public static void Girar(float grados, Vector2 pivote)
        {
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(pivote, Quaternion.Euler(0, 0, grados), Vector3.one) * Matrix4x4.TRS(-pivote, Quaternion.identity, Vector3.one);
        }

        /// <summary>Etiqueta del sistema con la fuente del tema.</summary>
        public static GUIStyle Texto(int tam, Color c, bool negrita = false, TextAnchor alin = TextAnchor.UpperLeft, bool ajustar = false)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = tam, fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal, alignment = alin, wordWrap = ajustar };
            if (Fuente) s.font = Fuente;
            s.normal.textColor = c;
            return s;
        }
    }
}
