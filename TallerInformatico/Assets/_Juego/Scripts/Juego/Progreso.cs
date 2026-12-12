using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Lo que se guarda entre partidas (PlayerPrefs): dinero para la tienda, mejoras compradas y récords.
    /// </summary>
    public static class Progreso
    {
        public enum Mejora { Ventiladores, SAI, Zapatillas, Carrito, Destornillador }
        public const int NivelMaximo = 3;

        public static int Dinero
        {
            get => PlayerPrefs.GetInt("Taller.dinero", 0);
            set { PlayerPrefs.SetInt("Taller.dinero", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        /// <summary>Mejoras del anfitrión cuando juegas en su partida (null = las tuyas).</summary>
        public static int[] Remoto;

        public static int Nivel(Mejora m) => Remoto != null && (int)m < Remoto.Length ? Remoto[(int)m] : PlayerPrefs.GetInt("Taller.mejora." + m, 0);

        public static int Precio(Mejora m) => 150 * (Nivel(m) + 1);

        public static string Descripcion(Mejora m) => m switch
        {
            Mejora.Ventiladores => "Menos sobrecalentamientos",
            Mejora.SAI => "Las baterías aguantan más en los apagones",
            Mejora.Zapatillas => "+10 % de velocidad",
            Mejora.Carrito => "+1 hueco en el carrito",
            Mejora.Destornillador => "+3 usos de batería",
            _ => ""
        };

        public static bool Comprar(Mejora m)
        {
            if (Nivel(m) >= NivelMaximo || Dinero < Precio(m)) return false;
            Dinero -= Precio(m);
            PlayerPrefs.SetInt("Taller.mejora." + m, Nivel(m) + 1);
            PlayerPrefs.Save();
            return true;
        }

        public static int Record(string nivel) => PlayerPrefs.GetInt("Taller.record." + nivel, 0);
        public static int Estrellas(string nivel) => PlayerPrefs.GetInt("Taller.estrellas." + nivel, 0);

        /// <summary>Guarda el resultado. Devuelve true si es récord.</summary>
        public static bool GuardarResultado(string nivel, int puntos, int estrellas)
        {
            Dinero += puntos;
            if (estrellas > Estrellas(nivel)) PlayerPrefs.SetInt("Taller.estrellas." + nivel, estrellas);
            bool record = puntos > Record(nivel);
            if (record) PlayerPrefs.SetInt("Taller.record." + nivel, puntos);
            PlayerPrefs.Save();
            return record;
        }
    }
}
