using System.Collections.Generic;

namespace TallerInformatico
{
    /// <summary>Un premio distinto para cada jugador al acabar el turno, según en qué ha destacado. Nadie se va sin el suyo.</summary>
    public static class Premios
    {
        static readonly (string titulo, System.Func<Jugador, float> cuenta, float minimo)[] Lista =
        {
            ("Manitas del turno", j => j.ReparacionesTotal, 1),
            ("Bombero de guardia", j => j.FuegosTotal, 1),
            ("Buen compañero", j => j.PasesTotal, 1),
            ("Rey del tropiezo", j => j.TropiezosTotal, 1),
            ("Mozo de almacén", j => j.PiezasTotal, 1),
            ("Puntería de oficina", j => j.PiezazosTotal, 1),
            ("Maratoniano", j => j.MetrosTotal, 50),
        };
        static readonly string[] Consuelo = { "Relaciones públicas", "Supervisor de sillas", "Apoyo moral", "Experto en pausas", "Becario honorífico", "Calienta el banquillo" };

        static readonly Dictionary<Jugador, string> dados = new Dictionary<Jugador, string>();
        static float hechos = -9;

        public static string De(Jugador j, List<Jugador> todos)
        {
            if (UnityEngine.Time.unscaledTime - hechos > 0.5f || !dados.ContainsKey(j)) Repartir(todos);
            return dados.TryGetValue(j, out var p) ? p : "";
        }

        static void Repartir(List<Jugador> todos)
        {
            hechos = UnityEngine.Time.unscaledTime; dados.Clear();
            // mismo reparto en todos los ordenadores: se mira por orden de premio y, a igualdad, por número de jugador
            foreach (var (titulo, cuenta, minimo) in Lista)
            {
                Jugador mejor = null;
                foreach (var x in todos)
                {
                    if (dados.ContainsKey(x) || cuenta(x) < minimo) continue;
                    if (!mejor || cuenta(x) > cuenta(mejor) || cuenta(x) == cuenta(mejor) && x.IdPartida < mejor.IdPartida) mejor = x;
                }
                // solo si de verdad es quien más tiene de toda la partida
                if (mejor && todos.TrueForAll(x => cuenta(x) <= cuenta(mejor))) dados[mejor] = titulo;
            }
            foreach (var (titulo, cuenta, minimo) in Lista)   // a quien le queda uno en el que no es el primero, también
                foreach (var x in todos)
                    if (!dados.ContainsKey(x) && !dados.ContainsValue(titulo) && cuenta(x) >= minimo) { dados[x] = titulo; break; }
            foreach (var x in todos)
                if (!dados.ContainsKey(x))
                {
                    int i = UnityEngine.Mathf.Abs(x.IdPartida) % Consuelo.Length;
                    for (int n = 1; n < Consuelo.Length && dados.ContainsValue(Consuelo[i]); n++) i = (i + 1) % Consuelo.Length;
                    dados[x] = Consuelo[i];
                }
        }
    }
}
