using System;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Logros guardados en este ordenador (PlayerPrefs). Al conseguir uno sale un aviso y suena.</summary>
    public static class Logros
    {
        public enum Id { Patito, BecarioPillado, Cafe, ServidorArmario, Poster, SinCaidas, ExamenAprobado, Evacuacion, Impresora, Profe, TresEstrellas, DosJugadores, HoraPunta, ClienteVip, Ciberataque, RachaMaxima, JefeFinal, Cabezazo, Cinefilo, Aguante, Repartidor }

        public static readonly string[] Nombres =
        {
            "Debugging con patito", "Pillado in fraganti", "Cafeína", "Inventario incompleto", "Lector de letra pequeña",
            "Ni un segundo caído", "Examen aprobado", "Simulacro", "Atasco resuelto", "El profe te debe una", "Turno perfecto", "Trabajo en equipo",
            "Hora punta", "Trato VIP", "Cortafuegos humano", "En racha", "Antivirus con patas",
            "Fuego amigo", "Sesión continua", "Sin hora de salida", "Leyenda de la ciudad",
        };
        public static readonly string[] Descripciones =
        {
            "Cuéntale un problema al patito del lavabo.", "Pilla al becario vapeando en el váter.", "Tómate un café en la máquina.",
            "Encuentra el servidor escondido del pasillo norte.", "Lee el póster del aula entero.", "Acaba un turno sin que caiga ningún equipo.",
            "Que la red aguante durante un examen online.", "Llega al punto de encuentro en una alarma de incendios.", "Desatasca la impresora.",
            "Arregla el ordenador del profe a tiempo.", "Consigue 3 estrellas en un turno.", "Juega un turno con dos jugadores en el mismo ordenador.",
            "Repara 3 equipos en una hora punta.", "Arregla el equipo de un cliente VIP antes de que se caiga.", "Repele un ciberataque entero.",
            "Repara un equipo con la racha al máximo.", "Acaba con el virus gigante del último turno.",
            "Tira al suelo a un compañero de un piezazo en la cabeza.", "Ve todas las cinemáticas seguidas en el cine.", "Aguanta 10 minutos en el turno infinito.", "Saca el carné S en Reparto loco.",
        };

        public static int Cantidad => Nombres.Length;
        static string Clave(Id id) => "Taller.logro." + id;
        public static bool Tiene(Id id) => PlayerPrefs.GetInt(Clave(id), 0) == 1;
        public static int Conseguidos { get { int n = 0; foreach (Id id in Enum.GetValues(typeof(Id))) if (Tiene(id)) n++; return n; } }

        /// <summary>Lo da (una sola vez). Devuelve true si es nuevo.</summary>
        public static bool Conseguir(Id id)
        {
            if (Tiene(id)) return false;
            PlayerPrefs.SetInt(Clave(id), 1);
            PlayerPrefs.Save();
            Ultimo = id; TiempoUltimo = 4f;
            GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Logro);
            return true;
        }

        /// <summary>Para el cartel de "¡Logro!" del HUD.</summary>
        public static Id Ultimo { get; private set; }
        public static float TiempoUltimo { get; set; }
    }
}
