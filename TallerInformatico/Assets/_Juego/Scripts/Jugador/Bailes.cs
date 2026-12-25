using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Bailes de la ruleta (tecla B). El índice 0 es "sin bailar"; los bailes van del 1 a Cantidad.
    /// Los primeros son de todos; los demás se compran en la tienda (Cosmeticos). En la ruleta caben doce, los que elija cada uno.
    /// </summary>
    public static class Bailes
    {
        /// <summary>Nombre que se ve en la ruleta.</summary>
        public static readonly string[] Nombres = { "Pantallazo azul", "Reiniciar", "El pollo", "El gusano", "Robot", "Giro", "Saludar", "Celebrar", "El 67", "El caballito", "El rebote",
                                                    "Paso lunar", "El cosaco", "La onda", "El tornillo", "Taconeo", "La sardana", "DJ del rack",
                                                    "El zombi", "A nadar", "La batidora", "Solo de guitarra", "El egipcio", "Boxeo de sombra", "La marioneta", "Batería de aire",
                                                    "El molino", "La comba", "El vals", "En línea", "Buscando wifi", "Dar cera", "Rey de la pista" };
        /// <summary>Clip de animación de cada baile (los tienen todos los personajes; los de la tienda, en su [personaje]_tienda.fbx).</summary>
        public static readonly string[] Clips = { "Baile_Pantallazo", "Baile_Reiniciar", "Baile_Pollo", "Baile_Gusano", "Baile_Robot", "Baile_Giro", "Saludar", "Celebrar", "Baile_67", "Baile_Caballito", "Baile_Rebote",
                                                  "Baile_Lunar", "Baile_Cosaco", "Baile_Onda", "Baile_Tornillo", "Baile_Flamenco", "Baile_Sardana", "Baile_DJ",
                                                    "Baile_Zombi", "Baile_Nadar", "Baile_Batidora", "Baile_Guitarra", "Baile_Egipcio", "Baile_Boxeo", "Baile_Marioneta", "Baile_Bateria", "Baile_Molino", "Baile_Comba", "Baile_Vals", "Baile_Country", "Baile_Wifi", "Baile_Cristales", "Baile_Foco" };
        /// <summary>Los que tiene todo el mundo desde el principio.</summary>
        public const int Gratis = 11;
        public static int Cantidad => Nombres.Length;
        /// <summary>Estado del Animator del baile n (1..Cantidad).</summary>
        public static string Estado(int n) => "Baile " + n;

        static HashSet<string> hechos;
        /// <summary>¿Está hecha la animación? (la tienda no vende un baile que no se vería)</summary>
        public static bool Existe(int n)
        {
            if (hechos == null)
            {
                var m = Personajes.Modelo(0); var a = m ? m.GetComponent<Animator>() : null;
                if (!a || !a.runtimeAnimatorController) return n <= Gratis;
                hechos = new HashSet<string>(a.runtimeAnimatorController.animationClips.Select(c => c.name));
            }
            return n >= 1 && n <= Cantidad && hechos.Contains(Clips[n - 1]);
        }

        // ---- los que lleva cada uno en su ruleta ----
        public const int Huecos = 12;
        const string Clave = "Taller.op.ruleta";
        static List<int> ruleta;
        /// <summary>Bailes que salen en tu ruleta, en orden.</summary>
        public static IReadOnlyList<int> Ruleta
        {
            get
            {
                if (ruleta == null)
                {
                    ruleta = new List<int>();
                    foreach (var s in PlayerPrefs.GetString(Clave, "").Split(','))
                        if (int.TryParse(s, out int n) && Tienes(n) && !ruleta.Contains(n) && ruleta.Count < Huecos) ruleta.Add(n);
                    if (ruleta.Count == 0) ruleta.AddRange(Enumerable.Range(1, Gratis));
                }
                return ruleta;
            }
        }
        public static bool Tienes(int n) => n >= 1 && n <= Cantidad && (n <= Gratis || Cosmeticos.Tiene(Cosmeticos.Buscar(Cosmeticos.Tipo.Baile, n)));
        public static bool EnRuleta(int n) => Ruleta.Contains(n);

        /// <summary>Lo pone o lo quita de la ruleta. Si está llena, el nuevo ocupa el sitio del último que venía de serie.</summary>
        public static void PonerEnRuleta(int n, bool dentro)
        {
            if (Ruleta.Count == 0 || dentro == EnRuleta(n) || !Tienes(n)) return;
            if (!dentro) { if (ruleta.Count > 1) ruleta.Remove(n); }
            else
            {
                if (ruleta.Count >= Huecos) { int fuera = ruleta.FindLastIndex(b => b <= Gratis); ruleta.RemoveAt(fuera >= 0 ? fuera : ruleta.Count - 1); }
                ruleta.Add(n);
            }
            Guardar();
        }
        static void Guardar() { PlayerPrefs.SetString(Clave, string.Join(",", ruleta)); PlayerPrefs.Save(); }

        /// <summary>Pone el baile n en una casilla (0 = la deja libre). Si ya estaba en otra, se cambian el sitio.</summary>
        public static void PonerEn(int casilla, int n)
        {
            if (Ruleta.Count == 0 || n > 0 && !Tienes(n)) return;
            if (n == 0) { if (casilla < ruleta.Count && ruleta.Count > 1) ruleta.RemoveAt(casilla); }
            else
            {
                int otra = ruleta.IndexOf(n);
                if (casilla >= ruleta.Count) { if (otra < 0) ruleta.Add(n); }
                else { if (otra >= 0) ruleta[otra] = ruleta[casilla]; ruleta[casilla] = n; }
            }
            Guardar();
        }

        /// <summary>Cambia la ruleta entera (los conjuntos guardados).</summary>
        public static void Poner(IEnumerable<int> lista)
        {
            var nueva = lista.Where(Tienes).Distinct().Take(Huecos).ToList();
            if (nueva.Count == 0) return;
            ruleta = nueva; Guardar();
        }

        public static void RuletaDeSerie() { PlayerPrefs.DeleteKey(Clave); ruleta = null; }
    }
}
