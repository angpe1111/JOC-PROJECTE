using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Personajes que se pueden elegir (mismo orden que los modelos que lleva cada jugador).</summary>
    public static class Personajes
    {
        /// <summary>Nombre que se ve en el juego.</summary>
        public static readonly string[] Nombres = { "Raúl", "Albert", "Artem", "Klemen", "Joan Ramon" };
        public const int Raul = 0, Albert = 1, Lisboa = 2, Klemen = 3, JoanRamon = 4;
        /// <summary>Qué sabe hacer cada uno (se ve al elegirlo).</summary>
        public static readonly string[] Habilidades =
        {
            "Hackeo a distancia: cada 15 segundos repara el servidor más urgente sin moverse (la mitad de puntos)",
            "Subidón: cada vez que repara algo corre más durante 6 segundos",
            "Manitas: repara un 25 % más rápido",
            "Trabajo fino: lo que repara no vuelve a fallar en 60 segundos y da un 15 % más de puntos",
            "Buen ritmo: él y quien tenga cerca se mueven un 12 % más rápido",
        };
        /// <summary>Nombre de sus archivos (modelo, prefab y retrato). La escena trae los antiguos de Raúl y Albert: ModelosJugador pone estos. Artem es "Lisboa" y Klemen, "Clement".</summary>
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

        /// <summary>Lo que va más rápido reparando este personaje (1 = normal).</summary>
        public static float RitmoReparar(int i) => i == Lisboa ? 1.25f : 1f;

        /// <summary>Segundos que aguanta sin averiarse lo que repara Klemen.</summary>
        public const float SegundosSinFallo = 60f;
        /// <summary>Metros a los que llega el buen ritmo de Joan Ramon y cuánto ayuda.</summary>
        public const float RadioRitmo = 6f, FuerzaRitmo = 1.12f;

        /// <summary>¿Hay un Joan Ramon lo bastante cerca (o es él)?</summary>
        public static bool ConRitmo(Jugador j)
        {
            foreach (var o in Jugador.Todos)
                if (o && o.Personaje == JoanRamon && (o == j || (o.transform.position - j.transform.position).sqrMagnitude < RadioRitmo * RadioRitmo)) return true;
            return false;
        }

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
