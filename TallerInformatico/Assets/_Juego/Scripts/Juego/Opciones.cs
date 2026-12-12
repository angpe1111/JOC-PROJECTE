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
        public static float CampoVision
        {
            get => PlayerPrefs.GetFloat("Taller.op.fov", 70f);
            set => PlayerPrefs.SetFloat("Taller.op.fov", Mathf.Clamp(value, 55f, 100f));
        }

        /// <summary>Nombre que ven los demás en red.</summary>
        public static string Nombre
        {
            get => PlayerPrefs.GetString("Taller.op.nombre", "Técnico");
            set => PlayerPrefs.SetString("Taller.op.nombre", string.IsNullOrWhiteSpace(value) ? "Técnico" : value.Trim());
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
#if !UNITY_EDITOR
            Screen.fullScreen = PantallaCompleta;
#endif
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
