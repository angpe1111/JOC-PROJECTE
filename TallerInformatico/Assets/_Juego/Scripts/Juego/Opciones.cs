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
        /// <summary>Con el portátil sin enchufar, 30 fotogramas: dura más y se calienta menos.</summary>
        public static bool AhorrarBateria { get => PlayerPrefs.GetInt("Taller.op.bateria", 1) == 1; set { PlayerPrefs.SetInt("Taller.op.bateria", value ? 1 : 0); AplicarFps(); } }
        static bool EnBateria { get; set; }
        /// <summary>Lo mira RitmoGrafica cada pocos segundos: enchufar o desenchufar cambia el tope.</summary>
        public static void MirarBateria()
        {
            bool b = SystemInfo.batteryStatus == BatteryStatus.Discharging;
            if (b != EnBateria) { EnBateria = b; if (AhorrarBateria) AplicarFps(); }
        }
        /// <summary>Alarmas y pitidos de avería, aparte del resto de efectos.</summary>
        public static float VolumenAlarmas { get => volAlarmas ??= PlayerPrefs.GetFloat("Taller.op.volalarmas", 1f); set { value = Mathf.Clamp01(value); if (volAlarmas == value) return; volAlarmas = value; PlayerPrefs.SetFloat("Taller.op.volalarmas", value); } }
        static float? volAlarmas;
        /// <summary>Escribe en pantalla los sonidos importantes, para quien no los oye.</summary>
        public static bool Subtitulos { get => PlayerPrefs.GetInt("Taller.op.subtitulos", 0) == 1; set => PlayerPrefs.SetInt("Taller.op.subtitulos", value ? 1 : 0); }
        /// <summary>Correr con una pulsación (otra para dejar de correr) en vez de mantener la tecla.</summary>
        public static bool CorrerFijo { get => PlayerPrefs.GetInt("Taller.op.correrfijo", 0) == 1; set => PlayerPrefs.SetInt("Taller.op.correrfijo", value ? 1 : 0); }
        /// <summary>Verde y rojo cambiados por azul y naranja.</summary>
        public static bool Daltonico { get => daltonico ??= PlayerPrefs.GetInt("Taller.op.daltonico", 0) == 1; set { daltonico = value; PlayerPrefs.SetInt("Taller.op.daltonico", value ? 1 : 0); } }
        static bool? daltonico;
        /// <summary>Tamaño de lo que se ve durante el turno (los menús no cambian).</summary>
        public static float TamHud { get => PlayerPrefs.GetFloat("Taller.op.tamhud", 1f); set => PlayerPrefs.SetFloat("Taller.op.tamhud", Mathf.Clamp(value, 0.8f, 1.2f)); }
        /// <summary>Accesibilidad: la cámara no tiembla y no hay fogonazos.</summary>
        public static bool SinSacudidas { get => PlayerPrefs.GetInt("Taller.op.sinsacudidas", 0) == 1; set => PlayerPrefs.SetInt("Taller.op.sinsacudidas", value ? 1 : 0); }
        public static float VolumenMusica
        {
            get => PlayerPrefs.GetFloat("Taller.op.musica", 0.5f);
            set => PlayerPrefs.SetFloat("Taller.op.musica", Mathf.Clamp01(value));
        }
        /// <summary>La de los bailes va aparte: se puede quitar la de fondo y seguir bailando con música.</summary>
        public static float VolumenBailes
        {
            get => PlayerPrefs.GetFloat("Taller.op.bailes", 0.7f);
            set => PlayerPrefs.SetFloat("Taller.op.bailes", Mathf.Clamp01(value));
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
        /// <summary>La primera vez: en gráficas integradas, "High" (en Ultra iba a la mitad de fotogramas); en las demás, la del proyecto.</summary>
        static int CalidadInicial => EsGraficaIntegrada ? Mathf.Min(3, QualitySettings.GetQualityLevel()) : QualitySettings.GetQualityLevel();
        public static int Calidad
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("Taller.op.calidad", CalidadInicial), 0, QualitySettings.names.Length - 1);
            set { int v = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1); PlayerPrefs.SetInt("Taller.op.calidad", v); QualitySettings.SetQualityLevel(v, true); AplicarPreferenciasGraficas(); }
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

        /// <summary>Resoluciones disponibles (incluye 720p, 1080p, 2K 2560x1440, 4K y las del monitor actual).</summary>
        public static Vector2Int[] Resoluciones()
        {
            var l = new System.Collections.Generic.List<Vector2Int>();
            void Anadir(int w, int h)
            {
                if (w < 800 || h < 600) return;
                var v = new Vector2Int(w, h);
                if (!l.Contains(v)) l.Add(v);
            }
            foreach (var r in Screen.resolutions) Anadir(r.width, r.height);
            foreach (var d in Display.displays) Anadir(d.systemWidth, d.systemHeight);
            Anadir(Screen.width, Screen.height);
            var info = Screen.mainWindowDisplayInfo;
            Anadir(info.width, info.height);
            // Estándares comunes (para que 2K/HD siempre aparezcan incluso en multi-monitor XWayland),
            // pero solo los que caben en la pantalla: una ventana de 4K en un monitor de 1080p se sale por los lados.
            int maxW = Mathf.Max(info.width, Screen.currentResolution.width), maxH = Mathf.Max(info.height, Screen.currentResolution.height);
            foreach (var (w, h) in new[] { (1280, 720), (1600, 900), (1920, 1080), (2560, 1440), (3840, 2160) })
                if (maxW <= 0 || (w <= maxW && h <= maxH)) Anadir(w, h);
            l.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
            return l.ToArray();
        }

        public static Vector2Int ResolucionActual
        {
            get
            {
                if (AnchoPantalla > 0 && AltoPantalla > 0) return new Vector2Int(AnchoPantalla, AltoPantalla);
                if (Screen.width >= 800 && Screen.height >= 600) return new Vector2Int(Screen.width, Screen.height);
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

        /// <summary>Límite de fotogramas por segundo (0 = automático: los hercios de la pantalla).</summary>
        public static int FpsMaximo
        {
            get => PlayerPrefs.GetInt("Taller.op.fps", 0);
            set { PlayerPrefs.SetInt("Taller.op.fps", value); AplicarFps(); }
        }
        public static bool VSync
        {
            // por defecto con sincronía vertical: sin límite la gráfica va al 100 % para nada (y el portátil se calienta)
            get => PlayerPrefs.GetInt("Taller.op.vsync", 1) == 1;
            set { PlayerPrefs.SetInt("Taller.op.vsync", value ? 1 : 0); AplicarFps(); }
        }
        /// <summary>Suavizado de bordes (MSAA): 0, 2, 4 u 8 muestras.</summary>
        public static int Suavizado
        {
            get => PlayerPrefs.GetInt("Taller.op.msaa", 2);
            set { PlayerPrefs.SetInt("Taller.op.msaa", value); AplicarPreferenciasGraficas(); }
        }

        /// <summary>Aplica resolución, modo, FPS, sincronía vertical y suavizado.</summary>
        /// <summary>Solo el límite de FPS y la sincronía vertical (sin tocar la resolución).</summary>
        public static void AplicarFps()
        {
            // Nunca sin freno: sin VSync ni límite, la CPU y la gráfica se ponían al 100 % hasta en el menú
            // para sacar fotogramas que la pantalla no puede enseñar.
            int tope = TopeFps;
            if (CuidarGrafica && TopeAuto > 0) tope = Mathf.Min(tope, TopeAuto);
            if (AhorrarBateria && EnBateria) tope = Mathf.Min(tope, 30);
            bool fondo = false;
#if !UNITY_EDITOR
            fondo = !Application.isBatchMode && !Application.isFocused;   // en segundo plano sigue (por la red), pero despacio
#endif
            bool sincro = VSync && !fondo && (!CuidarGrafica || HzPantalla <= tope + 1);   // con un tope por debajo de la pantalla, manda el tope
            QualitySettings.vSyncCount = sincro ? 1 : 0;
            Application.targetFrameRate = fondo ? Mathf.Min(tope, FpsEnFondo) : sincro ? -1 : tope;
        }
        /// <summary>El límite pedido, antes de lo que recorte RitmoGrafica (en una integrada, 60 si no se ha elegido otro).</summary>
        public static int TopeFps => FpsMaximo > 0 ? FpsMaximo : CuidarGrafica && EsGraficaIntegrada ? Mathf.Min(60, HzPantalla) : HzPantalla;
        /// <summary>Tope de fotogramas que pone RitmoGrafica cuando ni bajando la resolución interna queda margen (0 = ninguno).</summary>
        public static int TopeAuto { get; private set; }
        /// <summary>Parte de la resolución interna que decide RitmoGrafica (1 = entera).</summary>
        public static float EscalaAuto { get; private set; } = 1f;
        public static void PonerRitmo(float escala, int tope) { EscalaAuto = escala; if (TopeAuto != tope) { TopeAuto = tope; AplicarFps(); } }

        /// <summary>Que la gráfica no se quede clavada al 100 % jugando: baja sola la resolución interna y, si no basta, los fotogramas.</summary>
        public static bool CuidarGrafica
        {
            get => PlayerPrefs.GetInt("Taller.op.cuidar", 1) == 1;
            set
            {
                PlayerPrefs.SetInt("Taller.op.cuidar", value ? 1 : 0);
                EscalaAuto = 1f; TopeAuto = 0;
                QualitySettings.SetQualityLevel(Calidad, true); AplicarPreferenciasGraficas();
            }
        }
        const int FpsEnFondo = 30;
        static int HzPantalla
        {
            get { int hz = Mathf.CeilToInt((float)Screen.currentResolution.refreshRateRatio.value - 0.05f); return hz >= 30 && hz <= 500 ? hz : 60; }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void VigilarFoco()
        {
            Application.focusChanged -= AlCambiarFoco;
            Application.focusChanged += AlCambiarFoco;
            AplicarFps();   // también durante la intro
        }
        static void AlCambiarFoco(bool _) => AplicarFps();

        /// <summary>Escala interna de renderizado 3D (0.5 a 1.0). Permite jugar en HD dentro de un monitor 2K sin buguear la ventana.</summary>
        public static float Escala3D => Mathf.Clamp(escalaBase * (CuidarGrafica ? EscalaAuto : 1f), 0.5f, 1f);
        static float escalaBase = 1f;

        public static bool EsGraficaIntegrada =>
            SystemInfo.graphicsDeviceName != null &&
            (SystemInfo.graphicsDeviceName.IndexOf("Intel", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
             SystemInfo.graphicsDeviceName.IndexOf("Vega", System.StringComparison.OrdinalIgnoreCase) >= 0);

        // Cambiar de perfil en Unity también cambia VSync y MSAA. Restaurar las
        // preferencias después de SetQualityLevel sin renegociar la resolución.
        public static bool PermiteMSAA => QualitySettings.GetQualityLevel() > 0 &&
            !(EsGraficaIntegrada && (Screen.height > 1100 || CuidarGrafica));

        static void AplicarPreferenciasGraficas()
        {
            AplicarFps();
            // cada luz puntual "por píxel" vuelve a dibujar todo lo que toca: en una integrada, solo una; las demás iluminan por vértices
            if (EsGraficaIntegrada) QualitySettings.pixelLightCount = Mathf.Min(QualitySettings.pixelLightCount, 1);
            QualitySettings.antiAliasing = PermiteMSAA ? Suavizado : 0;
#if !UNITY_EDITOR
            // las sombras de Ultra (cuatro pasadas a máxima resolución) son demasiado para una integrada. En el editor no: se guardaría en el proyecto
            if (EsGraficaIntegrada && CuidarGrafica)
            {
                QualitySettings.shadowCascades = Mathf.Min(QualitySettings.shadowCascades, 2);
                QualitySettings.shadowDistance = Mathf.Min(QualitySettings.shadowDistance, 28f);
                if (QualitySettings.shadowResolution > ShadowResolution.Medium) QualitySettings.shadowResolution = ShadowResolution.Medium;
            }
#endif
        }

        public static void AplicarPantalla(bool forzar = true)
        {
            AplicarPreferenciasGraficas();
#if !UNITY_EDITOR
            var modo = Modo(ModoPantalla);
            if (modo == FullScreenMode.FullScreenWindow && Screen.width >= 800 && Screen.height >= 600)
            {
                if (Screen.fullScreenMode != modo)
                    Screen.SetResolution(Screen.width, Screen.height, modo);

                // Si el usuario elige una resolución menor (ej. 1080p o 720p) en un monitor 2K en Sin bordes,
                // NO cambiamos el tamaño de la ventana (que en Linux/Hyprland rompe el viewport): escalamos el 3D internamente.
                if (AnchoPantalla > 0 && AltoPantalla > 0 && AltoPantalla < Screen.height)
                    escalaBase = Mathf.Clamp((float)AltoPantalla / Screen.height, 0.5f, 1f);
                else if (AnchoPantalla <= 0 && EsGraficaIntegrada && Screen.height > 1100)
                    escalaBase = 0.67f;   // ~960p interno muy fluido con interfaz nativa 2K
                else
                    escalaBase = 1f;
                return;
            }
            escalaBase = 1f;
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
        public static readonly string[] NombresLocal = { "No", "Pantalla partida", "Cámara compartida" };
        /// <summary>Segundo jugador en este ordenador: 0 no, 1 pantalla partida, 2 una cámara para los dos.</summary>
        public static int ModoLocal
        {
            get => !DosJugadores ? 0 : PlayerPrefs.GetInt("Taller.op.camaracompartida", 0) == 1 ? 2 : 1;
            set { DosJugadores = value > 0; PlayerPrefs.SetInt("Taller.op.camaracompartida", value == 2 ? 1 : 0); }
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
        /// <summary>Color del jugador (índice en ColorJugador.Colores).</summary>
        public static int ColorJugador
        {
            get => PlayerPrefs.GetInt("Taller.op.color", 1);
            set => PlayerPrefs.SetInt("Taller.op.color", value);
        }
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
            Cosmeticos.Borrar();
            PlayerPrefs.Save();
        }
    }
}
