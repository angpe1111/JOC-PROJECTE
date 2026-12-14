using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Personajes que se pueden elegir (mismo orden que los modelos que lleva cada jugador).</summary>
    public static class Personajes
    {
        public static readonly string[] Nombres = { "Poxe", "Albert" };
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
            if (!retratos[i]) retratos[i] = Resources.Load<Texture2D>("Retratos/" + Nombres[i]);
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
