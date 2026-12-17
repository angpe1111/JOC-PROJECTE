using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Dificultad elegida (Fácil, Normal, Difícil) y ajustes según cuántos jugadores hay.
    /// Todo lo que cambia el ritmo del juego sale de aquí, para tenerlo en un sitio:
    /// · cada cuánto se rompe algo (menos averías con pocos jugadores y en Fácil);
    /// · cuánto tarda un equipo averiado en caerse;
    /// · cuánto uptime se pierde con equipos caídos;
    /// · cuántos puntos vale cada cosa (más por jugador si sois pocos, para que las estrellas
    ///   se puedan conseguir igual jugando solo que con cuatro).
    /// Lo decide el anfitrión: los demás reciben su dificultad con la foto de la partida.
    /// </summary>
    public static class Dificultad
    {
        public enum Nivel { Facil, Normal, Dificil }
        public static readonly string[] Nombres = { "Fácil", "Normal", "Difícil" };
        public static readonly string[] Descripciones =
        {
            "Menos averías y más tiempo para arreglarlas",
            "Como está pensado el juego",
            "Más averías, menos margen y la sala aguanta menos",
        };

        /// <summary>La que ha elegido este jugador (se guarda).</summary>
        public static Nivel Elegida
        {
            get => (Nivel)Mathf.Clamp(PlayerPrefs.GetInt("Taller.op.dificultad", 1), 0, 2);
            set => PlayerPrefs.SetInt("Taller.op.dificultad", (int)value);
        }

        /// <summary>La de la partida en curso (la del anfitrión en red).</summary>
        public static Nivel Actual => GestorPartida.Instancia ? GestorPartida.Instancia.DificultadPartida : Elegida;

        /// <summary>Jugadores en la sala: en red y en el mismo ordenador (pantalla partida) cuentan igual.</summary>
        public static int Jugadores
        {
            get
            {
                int n = 0;
                foreach (var j in Jugador.Todos) if (j) n++;
                return Mathf.Clamp(n, 1, Red.MaxJugadores);
            }
        }

        /// <summary>Multiplica la velocidad a la que llegan averías nuevas (1 = como en el nivel).</summary>
        public static float RitmoAverias
        {
            get
            {
                // el nivel está pensado para 3 técnicos: con menos, llegan más despacio
                float porJugadores = Jugadores switch { 1 => 0.4f, 2 => 0.7f, 3 => 1f, 4 => 1.15f, 5 => 1.3f, _ => 1.45f };
                float porDificultad = Actual switch { Nivel.Facil => 0.75f, Nivel.Dificil => 1.3f, _ => 1f };
                return porJugadores * porDificultad;
            }
        }

        /// <summary>Averías a la vez de más (o de menos) sobre las del nivel.</summary>
        public static int ExtraSimultaneas => (Jugadores - 3) + (Actual == Nivel.Dificil ? 1 : Actual == Nivel.Facil ? -1 : 0);

        /// <summary>Velocidad a la que corre el tiempo de una avería antes de caerse (menos = más margen).</summary>
        public static float PrisaAverias => Actual switch { Nivel.Facil => 0.8f, Nivel.Dificil => 1.2f, _ => 1f };

        /// <summary>Multiplica el uptime que se pierde con equipos caídos.</summary>
        public static float PerdidaUptime => Actual switch { Nivel.Facil => 0.7f, Nivel.Dificil => 1.3f, _ => 1f };

        /// <summary>
        /// Multiplica los puntos que se ganan. Con pocos jugadores cada reparación vale más, así los
        /// puntos de las estrellas valen para cualquier número de jugadores.
        /// </summary>
        public static float FactorPuntos
        {
            get
            {
                // es la inversa del ritmo de averías: con menos jugadores se rompen menos cosas, pero cada una vale más,
                // así el total del equipo sale parecido jugando 1, 2, 3 o 4 (comprobado con la simulación)
                float porJugadores = Jugadores switch { 1 => 2.5f, 2 => 1.45f, 3 => 1f, 4 => 0.87f, 5 => 0.78f, _ => 0.7f };
                float porDificultad = Actual switch { Nivel.Facil => 1.2f, Nivel.Dificil => 0.9f, _ => 1f };
                return porJugadores * porDificultad;
            }
        }
    }
}
