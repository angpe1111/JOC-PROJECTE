using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Opciones del jugador, guardadas entre partidas (PlayerPrefs).</summary>
    public static class Opciones
    {
        public static float VolumenGeneral
        {
            get => PlayerPrefs.GetFloat("Taller.op.volumen", 0.8f);
            set { PlayerPrefs.SetFloat("Taller.op.volumen", Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
        }
        public static float VolumenMusica
        {
            get => PlayerPrefs.GetFloat("Taller.op.musica", 0.5f);
            set => PlayerPrefs.SetFloat("Taller.op.musica", Mathf.Clamp01(value));
        }
        public static float VolumenEfectos
        {
            get => PlayerPrefs.GetFloat("Taller.op.efectos", 0.8f);
            set => PlayerPrefs.SetFloat("Taller.op.efectos", Mathf.Clamp01(value));
        }
        /// <summary>Multiplicador de la sensibilidad del ratón (0.2 a 3).</summary>
        public static float Sensibilidad
        {
            get => PlayerPrefs.GetFloat("Taller.op.sensibilidad", 1f);
            set => PlayerPrefs.SetFloat("Taller.op.sensibilidad", Mathf.Clamp(value, 0.2f, 3f));
        }
        public static bool InvertirY
        {
            get => PlayerPrefs.GetInt("Taller.op.invertir", 0) == 1;
            set => PlayerPrefs.SetInt("Taller.op.invertir", value ? 1 : 0);
        }
        public static bool PantallaCompleta
        {
            get => PlayerPrefs.GetInt("Taller.op.completa", 1) == 1;
            set { PlayerPrefs.SetInt("Taller.op.completa", value ? 1 : 0); Screen.fullScreen = value; }
        }
        public static int Calidad
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("Taller.op.calidad", QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
            set { int v = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1); PlayerPrefs.SetInt("Taller.op.calidad", v); QualitySettings.SetQualityLevel(v, true); }
        }
        /// <summary>Modo de pantalla: 0 pantalla completa, 1 ventana sin bordes, 2 ventana.</summary>
        public static int ModoPantalla
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("Taller.op.modo", PlayerPrefs.GetInt("Taller.op.completa", 1) == 1 ? 1 : 2), 0, 2);
            set { PlayerPrefs.SetInt("Taller.op.modo", Mathf.Clamp(value, 0, 2)); AplicarPantalla(); }
        }
        public static FullScreenMode Modo(int m) => m == 0 ? FullScreenMode.ExclusiveFullScreen : m == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        public static readonly string[] NombresModo = { "Completa", "Sin bordes", "Ventana" };

        /// <summary>Resolución elegida (0 = la del monitor).</summary>
        public static int AnchoPantalla
        {
            get => PlayerPrefs.GetInt("Taller.op.ancho", 0);
            set { PlayerPrefs.SetInt("Taller.op.ancho", value); }
        }
        public static int AltoPantalla
        {
            get => PlayerPrefs.GetInt("Taller.op.alto", 0);
            set { PlayerPrefs.SetInt("Taller.op.alto", value); }
        }

        /// <summary>Resoluciones distintas del monitor, de menor a mayor (sin repetir por frecuencia).</summary>
        public static Vector2Int[] Resoluciones()
        {
            var l = new System.Collections.Generic.List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (v.y >= 600 && !l.Contains(v)) l.Add(v);
            }
            if (l.Count == 0) l.Add(new Vector2Int(Screen.width, Screen.height));
            l.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
            return l.ToArray();
        }

        public static Vector2Int ResolucionActual
        {
            get
            {
                if (AnchoPantalla > 0 && AltoPantalla > 0) return new Vector2Int(AnchoPantalla, AltoPantalla);
                var d = Screen.mainWindowDisplayInfo;
                if (d.width > 0 && d.height > 0) return new Vector2Int(d.width, d.height);
                var m = Screen.currentResolution; return new Vector2Int(m.width, m.height);
            }
        }

        public static void PonerResolucion(Vector2Int r) { AnchoPantalla = r.x; AltoPantalla = r.y; AplicarPantalla(); }

        /// <summary>¿Se ve el contador de FPS?</summary>
        public static bool MostrarFps
        {
            get => PlayerPrefs.GetInt("Taller.op.verfps", 1) == 1;
            set => PlayerPrefs.SetInt("Taller.op.verfps", value ? 1 : 0);
        }

        /// <summary>Límite de fotogramas por segundo (0 = sin límite).</summary>
        public static int FpsMaximo
        {
            get => PlayerPrefs.GetInt("Taller.op.fps", 60);
            set { PlayerPrefs.SetInt("Taller.op.fps", value); AplicarFps(); }
        }
        public static bool VSync
        {
            get => PlayerPrefs.GetInt("Taller.op.vsync", 1) == 1;
            set { PlayerPrefs.SetInt("Taller.op.vsync", value ? 1 : 0); AplicarFps(); }
        }
        /// <summary>Suavizado de bordes (MSAA): 0, 2, 4 u 8 muestras.</summary>
        public static int Suavizado
        {
            get => PlayerPrefs.GetInt("Taller.op.msaa", 4);
            set { PlayerPrefs.SetInt("Taller.op.msaa", value); AplicarPantalla(); }
        }

        /// <summary>Aplica resolución, modo, FPS, sincronía vertical y suavizado.</summary>
        /// <summary>Solo el límite de FPS y la sincronía vertical (sin tocar la resolución).</summary>
        public static void AplicarFps()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync || FpsMaximo <= 0 ? -1 : FpsMaximo;
        }

        public static void AplicarPantalla(bool forzar = true)
        {
            AplicarFps();
            QualitySettings.antiAliasing = Suavizado;
#if !UNITY_EDITOR
            var modo = Modo(ModoPantalla);
            // Si está en Auto (sin resolución fija) al arrancar en Linux/multi-monitor, respetar la ventana nativa
            // para no forzar la resolución de otro monitor (ej. portátil 1080p en pantalla 2K).
            if (!forzar && AnchoPantalla <= 0 && AltoPantalla <= 0 && Screen.fullScreenMode == modo)
                return;
            var r = ResolucionActual;
            if (r.x >= 640 && r.y >= 480)
                Screen.SetResolution(r.x, r.y, modo);
#endif
        }

        public static float CampoVision
        {
            get => PlayerPrefs.GetFloat("Taller.op.fov", 70f);
            set => PlayerPrefs.SetFloat("Taller.op.fov", Mathf.Clamp(value, 55f, 100f));
        }

        /// <summary>Dos jugadores en este ordenador (pantalla partida; el 2.º con flechas o mando).</summary>
        public static bool DosJugadores
        {
            get => PlayerPrefs.GetInt("Taller.op.dosjugadores", 0) == 1;
            set => PlayerPrefs.SetInt("Taller.op.dosjugadores", value ? 1 : 0);
        }
        /// <summary>¿Ha hecho ya el tutorial?</summary>
        public static bool TutorialHecho
        {
            get => PlayerPrefs.GetInt("Taller.op.tutorial", 0) == 1;
            set => PlayerPrefs.SetInt("Taller.op.tutorial", value ? 1 : 0);
        }

        /// <summary>Nombre que ven los demás en red.</summary>
        public static string Nombre
        {
            get => PlayerPrefs.GetString("Taller.op.nombre", "Técnico");
            set => PlayerPrefs.SetString("Taller.op.nombre", string.IsNullOrWhiteSpace(value) ? "Técnico" : value.Trim());
        }
        /// <summary>Personaje elegido (índice en Personajes.Nombres).</summary>
        public static int Personaje
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("Taller.op.personaje", 0), 0, Personajes.Cantidad - 1);
            set => PlayerPrefs.SetInt("Taller.op.personaje", Mathf.Clamp(value, 0, Personajes.Cantidad - 1));
        }
        /// <summary>Última IP a la que te uniste.</summary>
        public static string UltimaIP
        {
            get => PlayerPrefs.GetString("Taller.op.ip", "192.168.1.");
            set => PlayerPrefs.SetString("Taller.op.ip", value ?? "");
        }

        /// <summary>Aplica lo guardado (al arrancar).</summary>
        public static void Aplicar()
        {
            AudioListener.volume = VolumenGeneral;
            if (QualitySettings.GetQualityLevel() != Calidad) QualitySettings.SetQualityLevel(Calidad, true);
            AplicarPantalla(false);
        }

        public static void Guardar() => PlayerPrefs.Save();

        public static void BorrarProgreso()
        {
            foreach (var k in new[] { "Taller.dinero" }) PlayerPrefs.DeleteKey(k);
            foreach (Progreso.Mejora m in System.Enum.GetValues(typeof(Progreso.Mejora))) PlayerPrefs.DeleteKey("Taller.mejora." + m);
            PlayerPrefs.Save();
        }
    }
}
