using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Lo que se guarda entre partidas (PlayerPrefs): dinero para la tienda, pasivas compradas y récords.
    /// </summary>
    public static class Progreso
    {
        /// <summary>Pasivas de la tienda. El nombre de cada una es la clave con la que se guarda: no se cambia, y las nuevas van al final.</summary>
        public enum Mejora { Ventiladores, SAI, Zapatillas, Carrito, Destornillador, Cafetera, DetectorHumo, Cortafuegos, Monitorizacion, Contrato, Amuleto, Suelas, Proveedor, Personal, Redundancia }
        public const int NivelMaximo = 3, CantidadMejoras = 15;

        /// <summary>Lo que se ve en la tienda: nombre, dibujo, precio del primer nivel y qué da cada nivel.</summary>
        static readonly (string nombre, string icono, int precio, string efecto)[] Fichas =
        {
            ("Ventiladores", "ventilador", 150, "Menos sobrecalentamientos"),
            ("SAI", "bateria", 150, "Las baterías aguantan más en los apagones"),
            ("Zapatillas", "zapatilla", 150, "+10 % de velocidad"),
            ("Carrito", "carro", 150, "+1 hueco en el carrito"),
            ("Herramientas", "llave", 150, "Reparas un 10 % más rápido"),
            ("Cafetera", "cafe", 120, "El café y las bebidas duran un 25 % más"),
            ("Detector de humo", "llama", 150, "El fuego tarda un 25 % más en empezar y en pasar al de al lado"),
            ("Cortafuegos", "escudo", 150, "Los hackeos tardan un 40 % más en contagiarse"),
            ("Monitorización", "pulso", 250, "Las averías tardan un 8 % más en tirar un equipo"),
            ("Contrato premium", "moneda", 300, "+5 % de puntos, y de dinero, en todo lo que ganáis"),
            ("Amuleto", "estrella", 250, "Los power-ups caen más a menudo y duran un 15 % más"),
            ("Suelas de goma", "gota", 120, "Agarran en los charcos y evitan un tercio de los tropiezos"),
            ("Proveedor amigo", "furgoneta", 200, "Cajas un 10 % más baratas y la furgoneta tarda menos"),
            ("Buen ambiente", "gente", 200, "Los contratados trabajan un 20 % más rápido"),
            ("Redundancia", "red", 200, "La sala recupera el uptime un 40 % más rápido"),
        };

        public static int Dinero
        {
            get => PlayerPrefs.GetInt("Taller.dinero", 0);
            set { PlayerPrefs.SetInt("Taller.dinero", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        /// <summary>Pasivas del anfitrión cuando juegas en su partida (null = las tuyas).</summary>
        public static int[] Remoto;

        static readonly int[] niveles = new int[CantidadMejoras];
        static float repasado = -99f;
        /// <summary>Nivel que cuenta en la partida. En red, las pasivas de uno valen para todos: manda el que la tenga más alta.</summary>
        public static int Nivel(Mejora m)
        {
            if (Remoto != null && (int)m < Remoto.Length) return Remoto[(int)m];
            // lo pregunta cada equipo en cada fotograma: se repasa cuatro veces por segundo
            if (Mathf.Abs(Time.unscaledTime - repasado) > 0.25f)
            {
                repasado = Time.unscaledTime;
                for (int i = 0; i < CantidadMejoras; i++) niveles[i] = Mathf.Max(NivelPropio((Mejora)i), Red.MejoraDelEquipo((Mejora)i));
            }
            return niveles[(int)m];
        }

        /// <summary>Nivel que tienes comprado tú (el de la tienda).</summary>
        public static int NivelPropio(Mejora m) => Mathf.Clamp(PlayerPrefs.GetInt("Taller.mejora." + m, 0), 0, NivelMaximo);

        /// <summary>Tus pasivas en un solo número (2 bits cada una), para que cuenten en la partida de los demás.</summary>
        public static int MejorasJuntas
        {
            get
            {
                int p = 0;
                for (int i = 0; i < CantidadMejoras; i++) p |= NivelPropio((Mejora)i) << (2 * i);
                return p;
            }
        }
        /// <summary>Una pasiva de las que vienen en <see cref="MejorasJuntas"/>.</summary>
        public static int DeJuntas(int juntas, Mejora m) => (juntas >> (2 * (int)m)) & 3;

        public static string Nombre(Mejora m) => Fichas[(int)m].nombre;
        public static string Icono(Mejora m) => Fichas[(int)m].icono;
        public static string Descripcion(Mejora m) => Fichas[(int)m].efecto;
        public static int Precio(Mejora m) => Fichas[(int)m].precio * (NivelPropio(m) + 1);

        // ---- lo que cambia cada pasiva en la partida (1 = nadie la tiene) ----
        public static float RitmoReparar => 1f + 0.1f * Nivel(Mejora.Destornillador);
        public static float DuraCafe => 1f + 0.25f * Nivel(Mejora.Cafetera);
        public static float MargenFuego => 1f + 0.25f * Nivel(Mejora.DetectorHumo);
        public static float MargenHackeo => 1f + 0.4f * Nivel(Mejora.Cortafuegos);
        public static float MargenAverias => 1f + 0.08f * Nivel(Mejora.Monitorizacion);
        public static float FactorPuntos => 1f + 0.05f * Nivel(Mejora.Contrato);
        public static float RitmoPoderes => 1f + 0.2f * Nivel(Mejora.Amuleto);
        public static float DuraPoder => 1f + 0.15f * Nivel(Mejora.Amuleto);
        /// <summary>De 0 a 1: lo que agarran las suelas (1 = ya no se tropieza).</summary>
        public static float Agarre => Nivel(Mejora.Suelas) / (float)NivelMaximo;
        public static float PrecioCajas => 1f - 0.1f * Nivel(Mejora.Proveedor);
        public static float EsperaFurgoneta => 1f - 0.15f * Nivel(Mejora.Proveedor);
        public static float RitmoPersonal => 1f + 0.2f * Nivel(Mejora.Personal);
        public static float RitmoUptime => 1f + 0.4f * Nivel(Mejora.Redundancia);

        public static bool Comprar(Mejora m)
        {
            if (NivelPropio(m) >= NivelMaximo || Dinero < Precio(m)) return false;
            Dinero -= Precio(m);
            PlayerPrefs.SetInt("Taller.mejora." + m, NivelPropio(m) + 1);
            PlayerPrefs.Save();
            repasado = -99f;
            return true;
        }

        public static int Record(string nivel) => PlayerPrefs.GetInt("Taller.record." + nivel, 0);
        public static int Estrellas(string nivel) => PlayerPrefs.GetInt("Taller.estrellas." + nivel, 0);

        /// <summary>Guarda el resultado en este ordenador. En red lo hace cada uno: todos cobran entero y se llevan las estrellas. Devuelve true si es récord.</summary>
        public static bool GuardarResultado(string nivel, int puntos, int estrellas)
        {
            Dinero += puntos;
            if (estrellas > Estrellas(nivel)) PlayerPrefs.SetInt("Taller.estrellas." + nivel, estrellas);
            bool record = puntos > Record(nivel);
            if (record) PlayerPrefs.SetInt("Taller.record." + nivel, puntos);
            PlayerPrefs.Save();
            return record;
        }

        // ---- contrarreloj: el récord es el tiempo aguantado, uno por dificultad ----
        public static int RecordContrarreloj(Dificultad.Nivel d) => PlayerPrefs.GetInt("Taller.contrarreloj." + (int)d, 0);
        public static int MedallasContrarreloj(Dificultad.Nivel d) => PlayerPrefs.GetInt("Taller.contrarreloj.medallas." + (int)d, 0);
        public static bool GuardarContrarreloj(Dificultad.Nivel d, float segundos, int puntos, int medallas)
        {
            Dinero += puntos;
            int s = Mathf.FloorToInt(segundos);
            bool record = s > RecordContrarreloj(d);
            if (record) PlayerPrefs.SetInt("Taller.contrarreloj." + (int)d, s);
            if (medallas > MedallasContrarreloj(d)) PlayerPrefs.SetInt("Taller.contrarreloj.medallas." + (int)d, medallas);
            PlayerPrefs.Save();
            return record;
        }
    }
}
