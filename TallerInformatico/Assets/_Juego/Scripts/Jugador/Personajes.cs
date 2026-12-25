using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Personajes que se pueden elegir (mismo orden que los modelos que lleva cada jugador).</summary>
    public static class Personajes
    {
        /// <summary>Nombre que se ve en el juego.</summary>
        public static readonly string[] Nombres = { "Raúl", "Albert", "Artem", "Clemente", "Joan Ramon" };
        public const int Raul = 0, Albert = 1, Lisboa = 2, Clemente = 3, JoanRamon = 4;
        /// <summary>
        /// Las dos pasivas de cada uno (la primera de Raúl es una habilidad y se lanza con su tecla). Se ven al elegirlo.
        /// Valen para todo el equipo mientras alguien juegue con ese personaje; dos iguales no suman.
        /// </summary>
        public static readonly string[][] Pasivas =
        {
            new[] { "Hackeo a distancia: cada 15 segundos repara el servidor más urgente sin moverse (la mitad de puntos)", "Antivirus: los hackeos tardan el doble en contagiarse" },
            new[] { "Subidón: quien repara algo corre más durante 6 segundos", "Bombero: los fuegos se apagan el doble de rápido" },
            new[] { "Manitas: se repara un 25 % más rápido", "Buen ojo: las averías desconocidas se diagnostican el doble de rápido" },
            new[] { "Trabajo fino: lo reparado no vuelve a fallar en 60 segundos y da un 15 % más de puntos", "Sangre fría: las averías tardan un 10 % más en tirar un equipo" },
            new[] { "Buen ritmo: os movéis un 12 % más rápido", "Pies ligeros: nadie resbala en los charcos" },
        };
        /// <summary>Nombre de sus archivos (modelo, prefab y retrato). La escena trae los antiguos de Raúl y Albert: ModelosJugador pone estos. Artem es "Lisboa" y Clemente, "Clement".</summary>
        static readonly string[] Archivos = { "Raul", "Albert2", "Lisboa", "Clement", "JoanRamon" };
        public static readonly string[] Descripciones =
        {
            "Coleta, pañuelo y guantes. Teclea como si le persiguieran.",
            "Anda como un chad, corre como un loco y repara a puñetazos.",
            "Camiseta de Lisboa y manga larga. Pocas palabras y manos rápidas.",
            "Gafas y sudadera. Mira dos veces, toca una y sale bien.",
            "Auriculares puestos. Todo lo hace al compás.",
        };
        static readonly Texture2D[] retratos = new Texture2D[Nombres.Length];

        public static int Cantidad => Nombres.Length;
        public static int Valido(int i) => Mathf.Clamp(i, 0, Nombres.Length - 1);

        /// <summary>¿Juega alguien con este personaje? Entonces sus pasivas valen para todo el equipo.</summary>
        public static bool EnEquipo(int personaje)
        {
            for (int i = 0; i < Jugador.Todos.Count; i++) { var j = Jugador.Todos[i]; if (j && j.Personaje == personaje) return true; }
            return false;
        }

        // ---- lo que cambian en la partida (1 = nadie juega con él) ----
        public static float RitmoReparar => EnEquipo(Lisboa) ? 1.25f : 1f;
        public static float RitmoDiagnostico => EnEquipo(Lisboa) ? 2f : 1f;
        public static float RitmoFuego => EnEquipo(Albert) ? 2f : 1f;
        public static float MargenHackeo => EnEquipo(Raul) ? 2f : 1f;
        public static float MargenAverias => EnEquipo(Clemente) ? 1.1f : 1f;
        public static float Ritmo => EnEquipo(JoanRamon) ? 1.12f : 1f;
        public static bool NadieResbala => EnEquipo(JoanRamon);
        /// <summary>Segundos que aguanta sin averiarse lo que se repara con Clemente en el equipo.</summary>
        public const float SegundosSinFallo = 60f;

        /// <summary>Modelo listo para usar de los personajes que no vienen puestos en la escena (Resources/Personajes).</summary>
        public static GameObject Modelo(int i) => Resources.Load<GameObject>("Personajes/" + Archivos[Valido(i)]);

        /// <summary>Foto del personaje para el menú (Resources/Retratos).</summary>
        public static Texture2D Retrato(int i)
        {
            i = Valido(i);
            if (!retratos[i]) retratos[i] = Resources.Load<Texture2D>("Retratos/" + Archivos[i]);
            return retratos[i];
        }

        /// <summary>Elige personaje: se guarda y se lo pone al jugador de este ordenador (en red lo ven los demás).</summary>
        public static void Elegir(int i)
        {
            i = Valido(i);
            Opciones.Personaje = i; Opciones.Guardar();
            var j = Jugador.Local;
            if (!j) return;
            if (j.red && j.red.IsSpawned) j.red.CambiarPersonaje(i);
            else j.GetComponent<ModelosJugador>()?.Poner(i);
        }
    }
}
