using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Personajes que se pueden elegir (mismo orden que los modelos que lleva cada jugador).</summary>
    public static class Personajes
    {
        /// <summary>Nombre que se ve en el juego.</summary>
        public static readonly string[] Nombres = { "Raúl", "Albert" };
        public const int Raul = 0, Albert = 1;
        /// <summary>Qué sabe hacer cada uno (se ve al elegirlo).</summary>
        public static readonly string[] Habilidades =
        {
            "Hackeo a distancia: cada 15 segundos repara el servidor más urgente sin moverse (la mitad de puntos)",
            "Subidón: cada vez que repara algo corre más durante 6 segundos",
        };
        /// <summary>Nombre de sus archivos (modelo, retrato): el primero se sigue llamando Poxe.</summary>
        static readonly string[] Archivos = { "Poxe", "Albert" };
        public static readonly string[] Descripciones =
        {
            "Coleta y sudadera. Repara con calma y buena cara.",
            "Anda como un chad, corre como un loco y repara a puñetazos.",
        };
        static readonly Texture2D[] retratos = new Texture2D[Nombres.Length];

        public static int Cantidad => Nombres.Length;
        public static int Valido(int i) => Mathf.Clamp(i, 0, Nombres.Length - 1);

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
