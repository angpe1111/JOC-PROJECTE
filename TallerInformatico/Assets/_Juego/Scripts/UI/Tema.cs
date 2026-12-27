using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Sistema visual de la interfaz: chapas de rack atornilladas, teclas con canto y barras de leds, con los colores
    /// de las paredes del taller (azul petróleo, crema y mostaza). Todo se dibuja por código: no hay imágenes de fondo.
    /// </summary>
    public static class Tema
    {
        // ---- paleta ----
        public static readonly Color Fondo = Hex(0x0B1A21);
        public static readonly Color Panel = Hex(0x16323E, 0.95f);
        public static readonly Color PanelAlto = Hex(0x20475A);
        public static readonly Color Linea = Hex(0x3C6272);
        public static readonly Color Tinta = Hex(0xF4EFE3);
        public static readonly Color Apagado = Hex(0xA9BEC4);
        public static readonly Color Acento = Hex(0xF2B134);
        public static readonly Color AcentoOscuro = Hex(0x57431A, 0.96f);
        static readonly Color rojo = Hex(0xF25C45), verde = Hex(0x5AD28F), naranja = Hex(0xE8710A), azul = Hex(0x4C9BFF);
        public static Color Peligro => Opciones.Daltonico ? naranja : rojo;
        public static readonly Color PeligroOscuro = Hex(0x5A1F1B, 0.95f);
        public static Color Ok => Opciones.Daltonico ? azul : verde;
        public static readonly Color Info = Hex(0x5CC1EE);
        public static readonly Color InfoOscuro = Hex(0x14435E, 0.95f);
        public static readonly Color Crema = Hex(0xEEE7D7);
        public static readonly Color TintaOscura = Hex(0x13262F);

        // ---- escala de texto (una sola) ----
        public const int TPequeno = 16, TNormal = 20, TTitulo = 28, TGrande = 48, TPortada = 92;
        public const float Radio = 5f;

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

        /// <summary>Panel con borde fino. Los que tienen fondo son una chapa (ver Placa).</summary>
        public static void Marco(Rect r, Color fondo, Color borde, float radio = Radio)
        {
            if (fondo.a > 0) Placa(r, fondo);
            if (fondo.a <= 0 || borde != Linea) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, borde, 2f, radio);
        }

        // ------------------------------------------------------------------ piezas dibujadas (se crean una vez)
        static GUIStyle placa, ranura, tecla, teclaApagada, tira;
        static Texture2D tornillo, celdas, muro, railes;
        const int Sombra = 10;

        delegate Color Pixel(float x, float y);
        static Texture2D Pintar(int an, int al, Pixel f, TextureWrapMode modo = TextureWrapMode.Clamp)
        {
            var t = new Texture2D(an, al, TextureFormat.RGBA32, false) { wrapMode = modo, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color[an * al];
            for (int y = 0; y < al; y++)
                for (int x = 0; x < an; x++) px[(al - 1 - y) * an + x] = f(x + 0.5f, y + 0.5f);   // y hacia abajo, como en la pantalla
            t.SetPixels(px); t.Apply();
            return t;
        }

        /// <summary>Distancia al borde de un rectángulo redondeado (negativa dentro).</summary>
        static float Borde(float x, float y, float x0, float y0, float x1, float y1, float rad)
        {
            float dx = Mathf.Max(x0 + rad - x, x - (x1 - rad)), dy = Mathf.Max(y0 + rad - y, y - (y1 - rad));
            return new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) - rad;
        }

        static Color Sobre(Color abajo, Color arriba, float a)
        {
            a *= arriba.a;
            float t = a + abajo.a * (1 - a);
            if (t <= 0.001f) return new Color(arriba.r, arriba.g, arriba.b, 0);
            var c = (arriba * a + abajo * (abajo.a * (1 - a))) / t; c.a = t;
            return c;
        }

        static GUIStyle Estirable(Texture2D t, int borde, int fuera) => new GUIStyle
            { normal = { background = t }, border = new RectOffset(borde, borde, borde, borde), overflow = new RectOffset(fuera, fuera, fuera, fuera) };

        static void Preparar()
        {
            if (tornillo) return;
            const int n = 64, m = Sombra;
            // chapa: sombra, cara con un poco de luz arriba y canto claro por arriba y oscuro por abajo
            placa = Estirable(Pintar(n, n, (x, y) =>
            {
                float d = Borde(x, y, m, m, n - m, n - m, 5), so = Borde(x, y - 3, m, m, n - m, n - m, 6);
                var c = new Color(0, 0, 0, 0.42f * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Max(so, 0) / 7f), 2));
                float luz = Mathf.Lerp(0.86f, 0.74f, Mathf.InverseLerp(m, n - m, y));
                if (d > -2f) luz = y < m + 3 ? 1f : y > n - m - 3 ? 0.5f : 0.88f;
                return Sobre(c, new Color(luz, luz, luz), Mathf.Clamp01(0.5f - d));
            }), m + 8, m);
            // ranura: hueco hundido (barras, campos de texto, casillas de las piezas)
            ranura = Estirable(Pintar(32, 32, (x, y) =>
            {
                float d = Borde(x, y, 0, 0, 32, 32, 4), luz = y < 4 ? 0.45f : y > 30 ? 1f : 0.7f;
                return new Color(luz, luz, luz, Mathf.Clamp01(0.5f - d));
            }), 8, 0);
            tecla = Estirable(Boton(Acento, false, false), 14, 4);
            teclaApagada = Estirable(Boton(Apagado, false, false), 14, 4);
            // tira de etiquetadora: plástico claro con los extremos cortados
            tira = Estirable(Pintar(40, 40, (x, y) =>
            {
                float d = Borde(x, y, 4, 4, 36, 36, 2), so = Borde(x, y - 2, 4, 4, 36, 36, 3);
                float luz = y < 6 ? 1f : y > 33 ? 0.78f : 0.94f;
                return Sobre(new Color(0, 0, 0, 0.4f * Mathf.Clamp01(1 - Mathf.Max(so, 0) / 3f)), new Color(luz, luz, luz), Mathf.Clamp01(0.5f - d));
            }), 12, 4);
            celdas = Pintar(10, 4, (x, y) => new Color(1, 1, 1, x < 8 ? 1 : 0), TextureWrapMode.Repeat);
            celdas.filterMode = FilterMode.Point;
            // panel de pared: junta oscura con filo claro y un tornillo en cada esquina
            muro = Pintar(256, 256, (x, y) =>
            {
                float e = Mathf.Min(Mathf.Min(x, 256 - x), Mathf.Min(y, 256 - y));
                if (e < 2.5f) return new Color(0, 0, 0, 0.5f);
                if ((x < 4.5f || y < 4.5f) && e < 4.5f) return new Color(1, 1, 1, 0.13f);
                float px = Mathf.Min(x, 256 - x) - 17, py = Mathf.Min(y, 256 - y) - 17, r = Mathf.Sqrt(px * px + py * py);
                if (r < 5.5f) return Mathf.Abs(px + py) < 1.4f ? new Color(0, 0, 0, 0.45f) : new Color(1, 1, 1, 0.12f);
                if (r < 7f) return new Color(0, 0, 0, 0.3f);
                return new Color(1, 1, 1, 0.035f * (1 - y / 256f));
            }, TextureWrapMode.Repeat);
            // carril de rack: agujeros cuadrados
            railes = Pintar(32, 32, (x, y) =>
            {
                float d = Borde(x, y, 9, 9, 23, 23, 2);
                if (d < 0) return new Color(0.02f, 0.05f, 0.07f, 1);
                float luz = x < 2 ? 0.95f : x > 30 ? 0.45f : d < 1.6f && y > 16 ? 0.95f : 0.74f;
                return new Color(luz, luz, luz, 1);
            }, TextureWrapMode.Repeat);
            tornillo = Pintar(16, 16, (x, y) =>
            {
                float dx = x - 8, dy = y - 8, r = Mathf.Sqrt(dx * dx + dy * dy);
                float luz = Mathf.Abs(dx * 0.8f + dy * 0.6f) < 1.1f && r < 5 ? 0.16f : 0.62f - dy * 0.035f;
                if (r > 5.6f) luz = 0.1f;
                return new Color(luz, luz * 1.03f, luz * 1.06f, Mathf.Clamp01(7.4f - r));
            });
        }

        static void Dibujar(GUIStyle s, Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            var antes = GUI.color; GUI.color = antes * c;
            s.Draw(r, false, false, false, false);
            GUI.color = antes;
        }

        /// <summary>Chapa de metal pintada, con sombra; las grandes pueden llevar tornillos en las esquinas.</summary>
        public static void Placa(Rect r, Color c, bool tornillos = false)
        {
            if (c.a <= 0) return;
            Preparar();
            Dibujar(placa, r, new Color(c.r / 0.8f, c.g / 0.8f, c.b / 0.8f, c.a));
            if (!tornillos) return;
            foreach (var p in new[] { new Vector2(r.x + 8, r.y + 8), new Vector2(r.xMax - 22, r.y + 8), new Vector2(r.x + 8, r.yMax - 22), new Vector2(r.xMax - 22, r.yMax - 22) })
                GUI.DrawTexture(new Rect(p.x, p.y, 14, 14), tornillo);
        }

        /// <summary>Hueco hundido en la chapa.</summary>
        public static void Ranura(Rect r, Color c) { Preparar(); Dibujar(ranura, r, new Color(c.r / 0.7f, c.g / 0.7f, c.b / 0.7f, c.a)); }
        public static void Ranura(Rect r) => Ranura(r, Hex(0x0A1B23, 0.9f));

        /// <summary>Tecla con canto (mostaza, o gris si ahora no se puede).</summary>
        public static void Tecla(Rect r, bool apagada) { Preparar(); Dibujar(apagada ? teclaApagada : tecla, r, Color.white); }

        /// <summary>Tira de etiquetadora con texto oscuro (el texto ya traducido).</summary>
        public static void Etiqueta(Rect r, string texto, GUIStyle s, Color c) { Preparar(); Dibujar(tira, r, c); GUI.Label(r, texto, s); }

        /// <summary>Pared de paneles atornillados para el fondo de los menús.</summary>
        public static void Muro(Rect r, Color c)
        {
            Preparar();
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 0);
            GUI.DrawTextureWithTexCoords(r, muro, new Rect(0, 1 - r.height / 256f, r.width / 256f, r.height / 256f));
        }

        /// <summary>Carril vertical de armario rack.</summary>
        public static void Carril(Rect r)
        {
            Preparar();
            var antes = GUI.color; GUI.color = antes * Hex(0x8FA3AB);
            GUI.DrawTextureWithTexCoords(r, railes, new Rect(0, 1 - r.height / r.width, 1, r.height / r.width));
            GUI.color = antes;
        }

        /// <summary>Barra de leds: celdas encendidas del color que toque sobre una ranura.</summary>
        public static void Barra(Rect r, float f, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Ranura(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4));
            float n = Mathf.Max(1, Mathf.Floor(r.width / 10f)), an = n * 10f - 2f, llenas = Mathf.Ceil(Mathf.Clamp01(f) * n - 0.001f);
            var antes = GUI.color; float x = r.x + (r.width - an) / 2;
            GUI.color = antes * ConAlfa(c, 0.16f);
            GUI.DrawTextureWithTexCoords(new Rect(x, r.y, an, r.height), celdas, new Rect(0, 0, an / 10f, 1));
            if (llenas > 0)
            {
                GUI.color = antes * c;
                GUI.DrawTextureWithTexCoords(new Rect(x, r.y, llenas * 10f - 2f, r.height), celdas, new Rect(0, 0, (llenas * 10f - 2f) / 10f, 1));
            }
            GUI.color = antes;
        }

        // ---- iconos (Resources/UI, blancos: se tiñen aquí) ----
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> iconos = new System.Collections.Generic.Dictionary<string, Texture2D>();
        public static Texture2D Dibujo(string nombre)
        {
            if (nombre == null) return null;
            if (!iconos.TryGetValue(nombre, out var t) || !t) iconos[nombre] = t = Resources.Load<Texture2D>("UI/ico_" + nombre);
            return t;
        }

        public static void Icono(Rect r, string nombre, Color c)
        {
            var t = Dibujo(nombre);
            if (!t) return;
            var antes = GUI.color; GUI.color = antes * c;
            GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);
            GUI.color = antes;
        }

        /// <summary>Lo que distingue a las piezas que comparten forma: el USB ya grabado, el SSD con sistema y lo que está roto.</summary>
        public static (string icono, Color color) InsigniaDe(ObjetoDef d)
        {
            if (!d || d.nombre == null) return (null, default);
            if (d.contenidoCaja) return ("caja", Hex(0xD9A25C));
            if (d.esRoto) return ("cruz", Peligro);
            if (d.nombre == "SSD con SO") return ("sistema", Info);
            if (d.nombre == "USB de seguridad") return ("escudo", Ok);
            return (null, default);
        }

        /// <summary>Foto de una pieza sin casilla, con su insignia en la esquina.</summary>
        public static void Foto(Rect r, ObjetoDef d, float alfa = 1f)
        {
            if (!d) return;
            var foto = FotosPiezas.De(d);
            var antes = GUI.color; GUI.color = new Color(antes.r, antes.g, antes.b, antes.a * alfa);
            if (foto) GUI.DrawTexture(r, foto, ScaleMode.ScaleToFit, true);
            else Caja(new Rect(r.x + r.width * 0.25f, r.y + r.height * 0.25f, r.width * 0.5f, r.height * 0.5f), d.color, 4);
            var (ins, c) = InsigniaDe(d);
            if (ins != null)
            {
                float l = Mathf.Min(r.width, r.height) * 0.46f;
                var q = new Rect(r.xMax - l * 0.92f, r.yMax - l * 0.92f, l, l);
                Caja(q, Fondo, l / 2); Caja(new Rect(q.x + 1.5f, q.y + 1.5f, l - 3, l - 3), c, l / 2);
                Icono(new Rect(q.x + l * 0.2f, q.y + l * 0.2f, l * 0.6f, l * 0.6f), ins, Fondo);
            }
            GUI.color = antes;
        }

        /// <summary>Disco con un aro y, dentro, la foto de una pieza o un dibujo: igual que los carteles del taller.</summary>
        public static void Disco(Vector2 c, float lado, IconoDe.Cosa q, Color aro, float filo = 3f, float alfa = 1f)
        {
            if (Event.current.type != EventType.Repaint || alfa <= 0) return;
            var r = new Rect(c.x - lado / 2, c.y - lado / 2, lado, lado);
            Caja(new Rect(r.x - 1.5f, r.y - 1.5f, lado + 3, lado + 3), Hex(0x05090B, 0.55f * alfa), lado / 2 + 1.5f);
            Caja(r, ConAlfa(aro, aro.a * alfa), lado / 2);
            float d = lado - filo * 2, l = q.pieza ? d * 0.96f : d * 0.62f;
            Caja(new Rect(r.x + filo, r.y + filo, d, d), Hex(0x12303C, alfa), d / 2);
            var dentro = new Rect(c.x - l / 2, c.y - l / 2, l, l);
            if (q.pieza) Foto(dentro, q.pieza, alfa); else if (q.icono != null) Icono(dentro, q.icono, ConAlfa(q.color, q.color.a * alfa));
        }

        /// <summary>Disco pequeño y macizo para una esquina: hacen falta dos, una escalera, hay fuego...</summary>
        public static void Insignia(Vector2 c, float lado, string icono, Color color)
        {
            Caja(new Rect(c.x - lado / 2, c.y - lado / 2, lado, lado), Fondo, lado / 2);
            Caja(new Rect(c.x - lado / 2 + 2, c.y - lado / 2 + 2, lado - 4, lado - 4), color, lado / 2 - 2);
            Icono(new Rect(c.x - lado * 0.3f, c.y - lado * 0.3f, lado * 0.6f, lado * 0.6f), icono, Fondo);
        }

        /// <summary>Casilla con la foto de una pieza y el filo de su color; sin foto, el color solo.</summary>
        public static void Pieza(Rect r, ObjetoDef d, Color c)
        {
            Ranura(r, Hex(0x0E2630));
            if (d) Foto(new Rect(r.x + 2, r.y + 1, r.width - 4, r.height - 5), d);
            else Caja(new Rect(r.x + r.width * 0.25f, r.y + r.height * 0.2f, r.width * 0.5f, r.height * 0.5f), c, 4);
            Caja(new Rect(r.x + 3, r.yMax - 5, r.width - 6, 3), c, 1);
        }

        // ---- botones ----
        /// <summary>Tecla de plástico: cara con luz arriba, canto debajo y sombra. Pulsada, se hunde.</summary>
        static Texture2D Boton(Color cara, bool encima, bool pulsado)
        {
            const int n = 48, m = 4;
            Color canto = Color.Lerp(cara, Color.black, 0.48f), filo = encima ? Color.Lerp(cara, Color.white, 0.75f) : Color.Lerp(cara, Color.white, 0.28f);
            canto.a = filo.a = cara.a;
            float baja = pulsado ? 3 : 0, alto = pulsado ? 1.5f : 4.5f;
            return Pintar(n, n, (x, y) =>
            {
                float so = Borde(x, y - 2, m, m + baja, n - m, n - m, 6), cuerpo = Borde(x, y, m, m + baja, n - m, n - m, 5), c = Borde(x, y, m, m + baja, n - m, n - m - alto, 5);
                var r = new Color(0, 0, 0, 0.4f * Mathf.Clamp01(1 - Mathf.Max(so, 0) / 3f));
                r = Sobre(r, canto, Mathf.Clamp01(0.5f - cuerpo));
                var luz = Color.Lerp(Color.Lerp(cara, Color.white, 0.09f), Color.Lerp(cara, Color.black, 0.08f), Mathf.InverseLerp(m, n - m, y));
                if (c > -1.6f && (encima || y < m + baja + 3)) luz = filo;
                luz.a = cara.a;
                return Sobre(r, luz, Mathf.Clamp01(0.5f - c));
            });
        }

        /// <summary>Estilo de botón del sistema. Primario = mostaza con texto oscuro; secundario = azul petróleo.</summary>
        public static GUIStyle Boton(int tam, bool primario = false)
        {
            var s = new GUIStyle(GUI.skin.button) { fontSize = tam, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            if (Fuente) s.font = Fuente;
            s.border = new RectOffset(14, 14, 14, 14);
            s.overflow = new RectOffset(4, 4, 4, 4);
            s.padding = new RectOffset(18, 18, 3, 8);
            Color c = primario ? Acento : Hex(0x2A5567);
            s.normal.background = Boton(c, false, false);
            s.hover.background = Boton(Color.Lerp(c, Color.white, primario ? 0.2f : 0.1f), true, false);
            s.active.background = Boton(Color.Lerp(c, Color.black, 0.12f), true, true);
            s.focused.background = s.normal.background;
            var tinta = primario ? TintaOscura : Tinta;
            s.normal.textColor = tinta; s.hover.textColor = primario ? tinta : Color.white; s.active.textColor = tinta; s.focused.textColor = tinta;
            s.contentOffset = Vector2.zero;
            return s;
        }

        /// <summary>Campo de texto: una ranura con el filo mostaza al escribir.</summary>
        public static GUIStyle Campo(int tam)
        {
            Preparar();
            var s = new GUIStyle(GUI.skin.textField) { fontSize = tam, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 14, 4, 4), border = new RectOffset(8, 8, 8, 8) };
            if (Fuente) s.font = Fuente;
            Texture2D Fondo(Color filo) => Pintar(32, 32, (x, y) =>
            {
                float d = Borde(x, y, 0, 0, 32, 32, 4);
                var c = d > -2f ? filo : Hex(y < 5 ? 0x071319 : 0x0C1F28); c.a = Mathf.Clamp01(0.5f - d);
                return c;
            });
            s.normal.background = Fondo(Hex(0x3C6272)); s.hover.background = Fondo(Hex(0x7E9DA8)); s.focused.background = s.active.background = Fondo(Acento);
            s.normal.textColor = s.focused.textColor = s.hover.textColor = s.active.textColor = Tinta;
            return s;
        }

        static GUIStyle pistaSt, pomoSt;
        /// <summary>Deslizador del sistema: ranura con el tramo recorrido encendido y un mando mostaza.</summary>
        public static float Deslizador(Rect r, float v, float min, float max)
        {
            if (pistaSt == null || !pomoSt.normal.background)
            {
                pistaSt = new GUIStyle { fixedHeight = 26 };
                pomoSt = new GUIStyle(Boton(TPequeno, true)) { fixedWidth = 20, fixedHeight = 28, padding = new RectOffset(), margin = new RectOffset() };
            }
            float k = Mathf.InverseLerp(min, max, v);
            Barra(new Rect(r.x, r.y + 8, r.width, 10), k, GUI.enabled ? Acento : Apagado);
            return GUI.HorizontalSlider(new Rect(r.x, r.y - 1, r.width, 28), v, min, max, pistaSt, pomoSt);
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
