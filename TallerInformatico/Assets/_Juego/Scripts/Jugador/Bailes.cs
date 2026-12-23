namespace TallerInformatico
{
    /// <summary>Bailes de la ruleta (tecla B). El índice 0 es "sin bailar"; los bailes van del 1 a Cantidad.</summary>
    public static class Bailes
    {
        /// <summary>Nombre que se ve en la ruleta.</summary>
        public static readonly string[] Nombres = { "Pantallazo azul", "Reiniciar", "El pollo", "El gusano", "Robot", "Giro", "Saludar", "Celebrar", "El 67", "El caballito", "El rebote" };
        /// <summary>Clip de animación de cada baile (los tienen todos los personajes).</summary>
        public static readonly string[] Clips = { "Baile_Pantallazo", "Baile_Reiniciar", "Baile_Pollo", "Baile_Gusano", "Baile_Robot", "Baile_Giro", "Saludar", "Celebrar", "Baile_67", "Baile_Caballito", "Baile_Rebote" };
        public static int Cantidad => Nombres.Length;
        /// <summary>Estado del Animator del baile n (1..Cantidad).</summary>
        public static string Estado(int n) => "Baile " + n;
    }
}
