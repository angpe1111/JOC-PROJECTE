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

        // ---- ajustes sueltos del turno (pantalla de elegir turno y sala): mandan los del anfitrión ----
        public static readonly string[] NombresReparar = { "Rápido", "Normal", "Lento" };
        public static readonly string[] NombresErrores = { "Pocos", "Normal", "Muchos" };
        static int reparar = -1, errores = -1;
        /// <summary>Lo que se tarda en reparar (0 rápido, 1 normal, 2 lento).</summary>
        public static int Reparar
        {
            get { if (reparar < 0) reparar = Mathf.Clamp(PlayerPrefs.GetInt("Taller.op.reparar", 1), 0, 2); return reparar; }
            set { reparar = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("Taller.op.reparar", reparar); }
        }
        /// <summary>Cantidad de errores en los equipos (0 pocos, 1 normal, 2 muchos).</summary>
        public static int Errores
        {
            get { if (errores < 0) errores = Mathf.Clamp(PlayerPrefs.GetInt("Taller.op.errores", 1), 0, 2); return errores; }
            set { errores = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("Taller.op.errores", errores); }
        }
        /// <summary>Multiplica los segundos que cuesta cada reparación.</summary>
        public static float TiempoReparar => Reparar == 0 ? 0.65f : Reparar == 2 ? 1.6f : 1f;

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
                float porJugadores = AveriasCon(Jugadores);
                float porDificultad = Actual switch { Nivel.Facil => 0.75f, Nivel.Dificil => 1.3f, _ => 1f };
                float porErrores = Errores == 0 ? 0.65f : Errores == 2 ? 1.5f : 1f;
                return porJugadores * porDificultad * porErrores;
            }
        }

        /// <summary>Cuántas averías llegan con n jugadores, comparado con tres.</summary>
        public static float AveriasCon(int n) => n switch { <= 1 => 0.4f, 2 => 0.7f, 3 => 1f, 4 => 1.15f, 5 => 1.3f, _ => 1.45f };

        /// <summary>Averías a la vez de más (o de menos) sobre las del nivel.</summary>
        public static int ExtraSimultaneas => (Jugadores - 3) + (Actual == Nivel.Dificil ? 1 : Actual == Nivel.Facil ? -1 : 0) + (Errores - 1) * 2;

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
                // con menos errores cada uno vale más y al revés, para que las estrellas sigan teniendo sentido
                float porErrores = Errores == 0 ? 1.3f : Errores == 2 ? 0.78f : 1f;
                float porReparar = Reparar == 0 ? 0.9f : Reparar == 2 ? 1.15f : 1f;
                return porJugadores * porDificultad * porErrores * porReparar;
            }
        }
    }
}
