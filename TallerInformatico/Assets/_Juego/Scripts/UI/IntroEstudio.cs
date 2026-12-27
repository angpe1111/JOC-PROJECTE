using System;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Intro de 9life Studio: nueve vidas en fila se juntan en una carta, cae el 9 como un sello, sale el nombre y
    /// el corazón late y se abre sobre el menú. Sale una vez al abrir el juego y se salta con cualquier tecla o clic.
    /// Va al compás de la música del menú, que empieza justo cuando acaba.
    /// Todo se dibuja a partir del tiempo (<see cref="Pintar"/>), en las medidas del logo original (1536 x 1024).
    /// </summary>
    public class IntroEstudio : MonoBehaviour
    {
        // ---- tiempos: en negras de la música del menú (112 por minuto). El sonido (Resources/Intro/Intro) está hecho con estos ----
        const float Negra = 60f / 112f;
        public const float TVidas = 0.3f, TJunta = TVidas + 2.25f * Negra, TCarta = TVidas + 2.75f * Negra, TCae = TVidas + 4f * Negra,
            TSello = TVidas + 4.5f * Negra, TNombre = TVidas + 5f * Negra, TStudio = TVidas + 6.25f * Negra, TLate = TVidas + 7f * Negra,
            TSale = TVidas + 9f * Negra, TAbre = TVidas + 9.5f * Negra, TFin = TVidas + 10f * Negra, TTotal = TFin + 0.25f;

        static readonly Color Crema = new Color32(253, 248, 238, 255), Tinta = new Color32(33, 25, 17, 255), Naranja = new Color32(209, 88, 36, 255);

        const float MedioY = 494f;   // altura del logo que cae en mitad de la pantalla (lo deja centrado)

        static IntroEstudio actual;
        /// <summary>Tapa toda la pantalla: el HUD no se dibuja debajo (salvo un momento, para que el menú ya esté listo al abrirse).</summary>
        public static bool Tapa => actual && actual.t < TAbre && actual.cuadros != 3;

        float t, inicio = -1f, espera;
        int cuadros, tranquilos;
        bool saltar;
        AudioSource fuente;
        Material mat;
        Texture2D cara, dorso;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Arrancar()
        {
            actual = null;
            if (Application.isBatchMode || !FindAnyObjectByType<HUD>()) return;
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "-sinintro" || a.StartsWith("-prueba")) return;
            var go = new GameObject("Intro 9life Studio");
            DontDestroyOnLoad(go);
            actual = go.AddComponent<IntroEstudio>();
        }

        /// <summary>Otra vez, desde el modo cine.</summary>
        public static void Otra()
        {
            if (actual) return;
            var go = new GameObject("Intro 9life Studio");
            DontDestroyOnLoad(go);
            actual = go.AddComponent<IntroEstudio>();
        }

        void Awake()
        {
            useGUILayout = false;
            if (!Cargar()) { Destroy(gameObject); return; }   // sin sus archivos no hay intro, pero el juego arranca igual
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.clip = Resources.Load<AudioClip>("Intro/Intro");
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0;
            fuente.ignoreListenerVolume = fuente.ignoreListenerPause = true;   // el resto del juego se calla mientras sale (ver LateUpdate)
        }

        public bool Cargar()
        {
            cara = Resources.Load<Texture2D>("Intro/Carta");
            dorso = Resources.Load<Texture2D>("Intro/CartaDorso");
            var sh = Resources.Load<Shader>("Shaders/Intro");
            if (!cara || !dorso || !sh) return false;
            mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        void Update()
        {
            // si ya se está jugando (una prueba, una partida en red), sobra
            if (GestorPartida.Instancia && GestorPartida.Instancia.Fase != GestorPartida.Estado.Menu) { Destroy(gameObject); return; }
            cuadros++;
            if (cuadros > 1 && t < TSale && Input.anyKeyDown) saltar = true;
            if (inicio < 0)
            {
                // espera a que la carga deje de dar tirones (segundo y medio como mucho)
                espera += Time.unscaledDeltaTime;
                tranquilos = Time.unscaledDeltaTime < 0.05f ? tranquilos + 1 : 0;
                if (cuadros < 6 || tranquilos < 3 && espera < 1.5f) return;
                Desde(0);
            }
            if (saltar) { saltar = false; Desde(TSale); }
            t = Mathf.Max(t, Time.unscaledTime - inicio);
            if (t >= TTotal) Destroy(gameObject);
        }

        /// <summary>Pone en marcha el dibujo, el sonido y la música del menú desde ese momento de la intro.</summary>
        void Desde(float en)
        {
            const float margen = 0.04f;
            double ya = AudioSettings.dspTime + margen;
            inicio = Time.unscaledTime + margen - en;
            t = en;
            if (fuente.clip)
            {
                fuente.Stop();
                fuente.volume = Opciones.VolumenGeneral * Opciones.VolumenEfectos * 0.5f;
                fuente.time = en;
                fuente.PlayScheduled(ya);
            }
            if (GestorSonido.Instancia) GestorSonido.Instancia.MusicaDesde(ya + TFin - en);
        }

        void LateUpdate()
        {
            AudioListener.volume = Opciones.VolumenGeneral * Mathf.InverseLerp(TAbre, TFin, t);
            Cursor.visible = t >= TAbre;
        }

        void OnDestroy()
        {
            if (actual == this) actual = null;
            AudioListener.volume = Opciones.VolumenGeneral;
            if (mat) DestroyImmediate(mat);
            if (cara) Resources.UnloadAsset(cara);
            if (dorso) Resources.UnloadAsset(dorso);
        }

        void OnGUI()
        {
            GUI.depth = -1000;   // por encima de todo
            var e = Event.current;
            if (e.type == EventType.Repaint) { if (mat) Pintar(t, Screen.width, Screen.height); }
            else if (t < TFin && e.type != EventType.Layout && e.type != EventType.Used && e.type != EventType.Ignore) e.Use();   // lo que se pulse aquí no le llega al menú
        }

        // ------------------------------------------------------------------ dibujo
        float esc;        // píxeles por unidad del logo
        Vector2 centro;   // dónde cae el centro del logo (con las sacudidas)
        bool abierto;

        public void Pintar(float t, float W, float H)
        {
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, W, H, 0);
            esc = Mathf.Min(H / 1080f, W / 1200f);
            float a = t - TCae, b = t - TSello;
            var golpe = Vector2.zero;
            if (a > 0) golpe += new Vector2(Mathf.Sin(a * 70f) * 2f, Mathf.Cos(a * 62f) * 4f) * Mathf.Exp(-a * 16f);
            if (b > 0) golpe += new Vector2(Mathf.Sin(b * 64f) * 5f, Mathf.Cos(b * 55f) * 12f) * Mathf.Exp(-b * 12f);
            centro = new Vector2(Mathf.Round(W / 2 + golpe.x * esc), Mathf.Round(H / 2 + golpe.y * esc));
            Con(Texture2D.whiteTexture);
            if (t < TAbre)
            {
                Banda(0, 0, W, H, Color.Lerp(Tinta, Crema, Suave(t / 0.28f)));
                Vidas(t);
                Carta(t);
                Nombre(t);
            }
            if (t >= TSale) Salida(t, W, H);
            GL.End(); abierto = false;
            GL.PopMatrix();
        }

        /// <summary>Nueve corazones, uno a uno, como las vidas de un juego antiguo; luego saltan todos al del centro.</summary>
        void Vidas(float t)
        {
            if (t > TCarta + 0.04f) return;
            float ancho = 1f, medio = 0;   // el del centro crece con cada uno que se traga
            for (int i = 0; i < 9; i++) if (i != 4) medio += Suave((Llegada(t, i) - 0.85f) / 0.15f);
            if (t > TCarta - 0.05f) ancho = Mathf.Clamp01((TCarta + 0.04f - t) / 0.09f);   // y se pone de canto: es la carta
            for (int n = 0; n < 9; n++)
            {
                int i = n < 4 ? n : n < 8 ? n + 1 : 4;   // el del centro, el último: queda encima
                float u = t - TVidas - i * Negra / 4f;
                if (u <= 0) continue;
                float k = i == 4 ? 0 : Llegada(t, i);
                if (k >= 1) continue;
                float x = Mathf.Lerp((i - 4) * 128f, 0, k), y = -46f * Mathf.Exp(-u * 20f) - Mathf.Sin(k * Mathf.PI) * 64f * (i % 2 == 0 ? 1 : -1);
                // el que llega empuja un poco a los que ya estaban
                float v = t - TVidas - (i + 1) * Negra / 4f;
                if (v > 0 && i < 8 && k <= 0) y -= 13f * Mathf.Exp(-v * 16f) * Mathf.Sin(Mathf.Min(1, v * 14f) * Mathf.PI);
                float s = 0.92f * Salto(u / 0.16f) * (i == 4 ? 1f + 0.055f * medio : 1f - 0.35f * k);
                Forma(Corazon, Naranja, s * (i == 4 ? ancho : 1f), s, 768f - Corazon.o.x + x, MedioY - Corazon.o.y + y);
            }
        }
        static float Llegada(float t, int i) { float k = Mathf.Clamp01((t - TJunta - (4 - Mathf.Abs(i - 4)) * 0.022f) / 0.17f); return k * k; }

        // la carta del logo: dónde cae su recuadro, su centro y su eje largo (está inclinada)
        const float CX = 490, CY = 82, CAn = 512, CAl = 544;
        static readonly Vector2 CCentro = new Vector2(743.5f, 359.9f), CLargo = new Vector2(0.1982f, 0.9802f), CCorto = new Vector2(0.9802f, -0.1982f);

        void Carta(float t)
        {
            float u = (t - TCarta) / (TCae - TCarta);
            if (u <= 0) return;
            if (u < 1)
            {
                // sale de canto, enseña el dorso, se da la vuelta y cae
                float ang = -270f * Mathf.Pow(1f - u, 1.6f), giro = 24f * (1f - u) * (1f - u);
                float s = u < 0.55f ? Mathf.Lerp(0.3f, 1.24f, Mathf.Sin(u / 0.55f * Mathf.PI / 2)) : Mathf.Lerp(1.24f, 1f, (u - 0.55f) / 0.45f * (u - 0.55f) / 0.45f);
                var d = Vector2.Lerp(new Vector2(768, MedioY) - CCentro, Vector2.zero, Suave(u * 1.25f)) + new Vector2(0, -26f * Mathf.Sin(u * Mathf.PI));
                float alto = Mathf.Clamp01((s - 1f) / 0.24f), c = Mathf.Cos(ang * Mathf.Deg2Rad);
                if (alto > 0) Naipe(cara, ang, s, giro, d + new Vector2(18, 30) * alto, new Color(0, 0, 0, 0.16f * alto));
                var luz = Color.Lerp(new Color(0.88f, 0.80f, 0.70f), Color.white, Mathf.Abs(c));
                Naipe(c < 0 ? dorso : cara, ang, s, giro, d, luz);
                Con(Texture2D.whiteTexture);
                return;
            }
            float a = t - TCae, b = t - TSello, q = 1f + 0.035f * Rebote(a) - 0.03f * Rebote(b);
            Con(Texture2D.whiteTexture);
            Trozos(a, CCentro, 205, 262, 70, 16, 3);
            Naipe(cara, 0, Mathf.Abs(q - 1f) < 0.0015f ? 1f : q, 0, Vector2.zero, Color.white);
            Con(Texture2D.whiteTexture);
            // los corazones pequeños laten con el grande
            float l = Latido(t - 0.03f);
            if (l > 0.02f)
            {
                Corazoncito(729.5f, 178, 0); Corazoncito(582.5f, 362.5f, 0); Corazoncito(906, 362, 0); Corazoncito(767.5f, 558, 0);
                Corazoncito(567.5f, 244, -10); Corazoncito(922, 474, 172);
                void Corazoncito(float x, float y, float giro) => Forma(Mini, Naranja, 1f + l * 1.2f, 1f + l * 1.2f, x - Mini.o.x, y - Mini.o.y, giro);
            }
        }

        void Naipe(Texture tex, float ang, float s, float giro, Vector2 d, Color c)
        {
            Con(tex);
            if (ang == 0 && s == 1f && giro == 0)   // quieta: a píxel exacto
            {
                Vector2 p = P(CX + d.x, CY + d.y), q = P(CX + CAn + d.x, CY + CAl + d.y);
                Cuadro(p, new Vector2(q.x, p.y), q, new Vector2(p.x, q.y), c, 0, 0, 1, 1);
                return;
            }
            float co = Mathf.Cos(ang * Mathf.Deg2Rad), se = Mathf.Sin(ang * Mathf.Deg2Rad), gc = Mathf.Cos(giro * Mathf.Deg2Rad), gs = Mathf.Sin(giro * Mathf.Deg2Rad);
            const int N = 16, M = 6;
            Vector2 V(int i, int j)
            {
                var p = new Vector2(CX + CAn * i / N, CY + CAl * j / M) - CCentro;
                float an = Vector2.Dot(p, CCorto), al = Vector2.Dot(p, CLargo), f = s / (1f + an * se / 1300f);   // un poco de perspectiva
                p = (CCorto * an * co + CLargo * al) * f;
                return P(CCentro.x + d.x + p.x * gc - p.y * gs, CCentro.y + d.y + p.x * gs + p.y * gc);
            }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < M; j++)
                    Cuadro(V(i, j), V(i + 1, j), V(i + 1, j + 1), V(i, j + 1), c, i / (float)N, j / (float)M, (i + 1) / (float)N, (j + 1) / (float)M);
        }

        void Nombre(float t)
        {
            // el 9 cae como un sello, y en su hueco salta el corazón
            float b = t - TSello, k = b / 0.13f + 1f, c = b - Negra / 8f;
            if (k > 0)
            {
                Trozos(b, new Vector2(745, 370), 150, 165, 130, 14, 7);
                float s = k < 1 ? Mathf.Lerp(2.1f, 1f, k * k) : 1f - 0.08f * Rebote(b);
                if (Mathf.Abs(s - 1f) < 0.002f) s = 1f;
                Forma(Nueve, new Color(Tinta.r, Tinta.g, Tinta.b, Mathf.Clamp01(k * 4f)), s, s);
            }
            if (c > 0 && t < TSale) { float s = Salto(c / 0.2f) * (1f + Latido(t)); Forma(Corazon, Naranja, s, s); }
            for (int i = 0; i < Letras.Length; i++) Bloques(Letras[i], Tinta, t - TNombre - i * Negra / 4f);
            for (int i = 0; i < Studio.Length; i++)
            {
                float u = t - TStudio - i * Negra / 8f;
                if (u < 0) { Cursor(Studio[i].o.x, u > -Negra / 8f || i == 0 && u > -0.3f); continue; }
                float r = Mathf.Exp(-u * 24f);
                Forma(Studio[i], Naranja, 1f + 0.4f * r, 1f + 0.4f * r, 0, -12f * r);
            }
            void Cursor(float x, bool ve) { if (ve) { var m = P(x, 826); Banda(m.x - 17 * esc, m.y - 22 * esc, m.x + 17 * esc, m.y + 22 * esc, Naranja); } }   // el cursor de escribir va delante
        }

        /// <summary>El corazón crece hasta llenar la pantalla y se abre, con su forma, sobre el menú.</summary>
        void Salida(float t, float W, float H)
        {
            var nucleo = new Vector2(750.5f, 329f);                      // su parte más ancha: es la que acaba tapándolo todo
            float lleno = Mathf.Max(W / 72f, H / 28f) * 1.08f;           // píxeles por unidad para taparla entera
            var medio = new Vector2(W / 2, H / 2);
            if (t < TAbre)
            {
                float u = (t - TSale) / (TAbre - TSale), s = u < 0.2f ? Mathf.Lerp(1f, 0.82f, u / 0.2f) * esc : 0.82f * esc * Mathf.Pow(lleno / (0.82f * esc), Mathf.Pow((u - 0.2f) / 0.8f, 1.2f));
                var c = Vector2.Lerp(P(nucleo.x, nucleo.y), medio, Suave((u - 0.2f) / 0.6f));
                var r = Corazon.r;
                for (int i = 0; i < r.Length; i += 4) Banda(c.x + (r[i] - nucleo.x) * s, c.y + (r[i + 1] - nucleo.y) * s, c.x + (r[i + 2] - nucleo.x) * s, c.y + (r[i + 3] - nucleo.y) * s, Naranja);
            }
            else
            {
                float u = Mathf.Clamp01((t - TAbre) / (TTotal - TAbre)), s = 1.1f * esc * Mathf.Pow(lleno * 1.1f / (1.1f * esc), Mathf.Pow(u, 1.15f)) * Salto(u / 0.16f);
                Marco(s, Crema);
                Marco(s * 1.22f, Naranja);
            }
            // todo menos el corazón, tramo a tramo
            void Marco(float s, Color c)
            {
                var r = Corazon.r; int n = r.Length;
                float Y(int y) => Mathf.Clamp(medio.y + (y - nucleo.y) * s, 0, H);
                float X(int x) => Mathf.Clamp(medio.x + (x - nucleo.x) * s, 0, W);
                Banda(0, 0, W, Y(r[1]), c);
                Banda(0, Y(r[n - 1]), W, H, c);
                for (int i = 0; i < n;)
                {
                    float y0 = Y(r[i + 1]), y1 = Y(r[i + 3]), x = 0;
                    int fila = r[i + 1];
                    for (; i < n && r[i + 1] == fila; i += 4) { Banda(x, y0, X(r[i]), y1, c); x = X(r[i + 2]); }
                    Banda(x, y0, W, y1, c);
                }
            }
        }

        // ------------------------------------------------------------------ piezas y curvas
        /// <summary>Una letra o un corazón del logo, hecho de rectángulos (x0, y0, x1, y1): nítido a cualquier resolución.</summary>
        class Pieza
        {
            public readonly short[] r; public readonly Vector2 o; public readonly float izquierda, arriba, abajo;
            public Pieza(params short[] v)
            {
                r = v; float x0 = 9999, y0 = 9999, x1 = 0, y1 = 0;
                for (int i = 0; i < v.Length; i += 4) { x0 = Mathf.Min(x0, v[i]); y0 = Mathf.Min(y0, v[i + 1]); x1 = Mathf.Max(x1, v[i + 2]); y1 = Mathf.Max(y1, v[i + 3]); }
                o = new Vector2((x0 + x1) / 2, (y0 + y1) / 2); izquierda = x0; arriba = y0; abajo = y1;
            }
        }

        // medidas del logo, pieza a pieza
        static readonly Pieza Nueve = new Pieza(650, 216, 861, 239, 630, 239, 880, 261, 610, 261, 880, 273, 610, 273, 697, 289, 803, 273, 880, 289, 610, 289, 682, 366, 818, 289, 880, 366, 610, 366, 700, 386, 801, 366, 880, 386, 634, 386, 880, 407, 653, 407, 880, 427, 800, 427, 880, 461, 630, 461, 880, 466, 630, 466, 861, 486, 630, 486, 843, 505, 630, 505, 823, 524);
        static readonly Pieza Corazon = new Pieza(714, 290, 737, 303, 763, 290, 786, 303, 702, 303, 748, 315, 752, 303, 798, 315, 702, 315, 799, 330, 714, 330, 786, 343, 728, 343, 772, 356, 742, 356, 759, 370);
        static readonly Pieza Mini = new Pieza(718, 164, 726, 168, 734, 164, 741, 168, 714, 168, 729, 171, 731, 168, 745, 171, 714, 171, 745, 178, 718, 178, 741, 183, 724, 183, 736, 188, 727, 188, 733, 192);
        static readonly Pieza[] Letras =
        {
            new Pieza(458, 626, 563, 646, 440, 646, 582, 654, 440, 654, 478, 692, 544, 654, 582, 692, 440, 692, 582, 701, 458, 701, 582, 719, 544, 719, 582, 744, 452, 744, 582, 754, 452, 754, 563, 773),
            new Pieza(616, 634, 672, 660, 635, 660, 672, 744, 616, 744, 702, 773),
            new Pieza(761, 626, 798, 652, 742, 669, 798, 696, 761, 696, 798, 744, 742, 744, 820, 773),
            new Pieza(886, 626, 949, 646, 867, 646, 949, 654, 867, 654, 904, 674, 849, 674, 939, 700, 867, 700, 904, 744, 849, 744, 926, 773),
            new Pieza(989, 666, 1077, 683, 971, 683, 1096, 691, 971, 691, 1008, 707, 1058, 691, 1096, 707, 971, 707, 1096, 730, 971, 730, 1008, 747, 971, 747, 1084, 755, 989, 755, 1084, 773),
        };
        static readonly Pieza[] Studio =
        {
            new Pieza(532, 804, 564, 810, 527, 810, 564, 815, 527, 815, 539, 820, 527, 820, 559, 826, 532, 826, 564, 831, 552, 831, 564, 837, 527, 837, 564, 842, 527, 842, 559, 848),
            new Pieza(615, 804, 651, 815, 627, 815, 638, 848),
            new Pieza(700, 804, 713, 837, 728, 804, 740, 837, 701, 837, 740, 842, 707, 842, 734, 848),
            new Pieza(792, 804, 826, 810, 792, 810, 832, 815, 792, 815, 804, 837, 820, 815, 832, 837, 792, 837, 832, 842, 792, 842, 826, 848),
            new Pieza(887, 804, 912, 815, 894, 815, 905, 837, 887, 837, 912, 848),
            new Pieza(972, 804, 1003, 810, 967, 810, 1008, 815, 967, 815, 979, 837, 997, 815, 1008, 837, 967, 837, 1008, 842, 973, 842, 1003, 848),
        };

        Vector2 P(float x, float y) => new Vector2(centro.x + (x - 768f) * esc, centro.y + (y - MedioY) * esc);

        void Forma(Pieza f, Color c, float sx = 1f, float sy = 1f, float dx = 0, float dy = 0, float giro = 0)
        {
            if (sx <= 0 || sy <= 0 || c.a <= 0) return;
            var m = P(f.o.x + dx, f.o.y + dy);
            float ex = sx * esc, ey = sy * esc, co = Mathf.Cos(giro * Mathf.Deg2Rad), se = Mathf.Sin(giro * Mathf.Deg2Rad);
            for (int i = 0; i < f.r.Length; i += 4)
            {
                float x0 = (f.r[i] - f.o.x) * ex, y0 = (f.r[i + 1] - f.o.y) * ey, x1 = (f.r[i + 2] - f.o.x) * ex, y1 = (f.r[i + 3] - f.o.y) * ey;
                if (giro == 0) { Banda(m.x + x0, m.y + y0, m.x + x1, m.y + y1, c); continue; }
                Vector2 G(float x, float y) => new Vector2(m.x + x * co - y * se, m.y + x * se + y * co);
                Cuadro(G(x0, y0), G(x1, y0), G(x1, y1), G(x0, y1), c, 0, 0, 1, 1);
            }
        }

        /// <summary>La letra se monta con bloques, que caen de abajo arriba.</summary>
        void Bloques(Pieza f, Color c, float u)
        {
            if (u < 0) return;
            if (u > 0.32f) { Forma(f, c); return; }
            const float L = 19f;   // lado de un bloque, el mismo de las letras del logo
            for (int i = 0; i < f.r.Length; i += 4)
                for (int a = Mathf.FloorToInt((f.r[i] - f.izquierda) / L); f.izquierda + a * L < f.r[i + 2]; a++)
                    for (int b = Mathf.FloorToInt((f.r[i + 1] - f.arriba) / L); f.arriba + b * L < f.r[i + 3]; b++)
                    {
                        float x0 = f.izquierda + a * L, y0 = f.arriba + b * L, mx = x0 + L / 2, my = y0 + L / 2;
                        float v = u - (f.abajo - my) / 150f * 0.11f - Azar(a * 7 + b * 13) * 0.05f;
                        if (v <= 0) continue;
                        float s = Salto(v / 0.13f) * esc;
                        var m = P(mx, my - 48f * Mathf.Max(0, 1f - v / 0.08f));
                        Banda(m.x + (Mathf.Max(x0, f.r[i]) - mx) * s, m.y + (Mathf.Max(y0, f.r[i + 1]) - my) * s, m.x + (Mathf.Min(x0 + L, f.r[i + 2]) - mx) * s, m.y + (Mathf.Min(y0 + L, f.r[i + 3]) - my) * s, c);
                    }
        }

        /// <summary>Cuadraditos que saltan alrededor de un golpe.</summary>
        void Trozos(float u, Vector2 en, float rx, float ry, float lejos, int n, int semilla)
        {
            if (u <= 0 || u > 0.55f) return;
            float r = 1f - Mathf.Exp(-u * 8f), vida = 1f - u / 0.55f;
            for (int i = 0; i < n; i++)
            {
                float a = (i + Azar(i + semilla * 31) * 0.8f) / n * 2f * Mathf.PI, f = lejos * (0.5f + 0.8f * Azar(i * 3 + semilla)), l = (13f + 13f * Azar(i * 7 + semilla)) * vida * Mathf.Sqrt(vida) * 0.5f * esc;
                var m = P(en.x + Mathf.Cos(a) * (rx + f * r), en.y + Mathf.Sin(a) * (ry + f * r));
                Banda(m.x - l, m.y - l, m.x + l, m.y + l, i % 3 == 0 ? Tinta : Naranja);
            }
        }

        static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        /// <summary>De 0 a 1 pasándose un poco, como si diera un saltito.</summary>
        static float Salto(float u) { if (u <= 0) return 0; if (u >= 1) return 1; u -= 1f; return 1f + 3.2f * u * u * u + 2.2f * u * u; }
        static float Rebote(float u) => u <= 0 ? 0 : Mathf.Exp(-u * 15f) * Mathf.Cos(u * 38f);
        static float Azar(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + 4.1f) * 43758.547f, 1f);
        /// <summary>Dos latidos dobles (pum-pum), al compás.</summary>
        static float Latido(float t)
        {
            float Uno(float u) => u <= 0 ? 0 : Mathf.Exp(-u * 11f) * (1f - Mathf.Exp(-u * 70f)) * 1.35f;
            return 0.36f * Uno(t - TLate) + 0.24f * Uno(t - TLate - 0.19f) + 0.32f * Uno(t - TLate - Negra) + 0.2f * Uno(t - TLate - Negra - 0.19f);
        }

        void Con(Texture tex)
        {
            if (abierto) GL.End();
            mat.mainTexture = tex; mat.SetPass(0);
            GL.Begin(GL.QUADS); abierto = true;
        }

        static void Banda(float x0, float y0, float x1, float y1, Color c)
        {
            x0 = Mathf.Round(x0); y0 = Mathf.Round(y0); x1 = Mathf.Round(x1); y1 = Mathf.Round(y1);
            if (x1 <= x0 || y1 <= y0) return;
            Cuadro(new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), c, 0, 0, 1, 1);
        }

        /// <summary>Un cuadrilátero; las coordenadas de textura van de arriba abajo, como la pantalla.</summary>
        static void Cuadro(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col, float u0, float v0, float u1, float v1)
        {
            GL.Color(col);
            GL.TexCoord2(u0, 1f - v0); GL.Vertex3(a.x, a.y, 0);
            GL.TexCoord2(u1, 1f - v0); GL.Vertex3(b.x, b.y, 0);
            GL.TexCoord2(u1, 1f - v1); GL.Vertex3(c.x, c.y, 0);
            GL.TexCoord2(u0, 1f - v1); GL.Vertex3(d.x, d.y, 0);
        }
    }
}
