using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// "¡Aquí!": un jugador señala un equipo, una mesa o el sitio donde está y lo ven todos unos segundos
    /// (en pantalla, en el minimapa y con un sonido). Cada jugador tiene una sola marca: la nueva quita la anterior.
    /// En red, quien la pone se lo pide al anfitrión y él la reparte (<see cref="Red.DifundirMarca"/>).
    /// </summary>
    public static class Marcas
    {
        public class Marca { public int dueno; public Vector3 pos; public string texto, quien; public Color color; public float hasta; }

        public const float Duracion = 8f, Espera = 1f;
        static readonly List<Marca> activas = new List<Marca>();

        public static List<Marca> Activas
        {
            get { activas.RemoveAll(m => Time.time > m.hasta || m.hasta - Time.time > Duracion + 1f); return activas; }   // (lo segundo: tiempo de otra partida)
        }

        public static void Limpiar() => activas.Clear();

        /// <summary>Qué se señala: lo que se mira; si no, el equipo averiado que haya al lado; si no, el suelo.</summary>
        public static Estacion Objetivo(Jugador j)
        {
            if (j.Mirando) return j.Mirando;
            var ga = GestorAverias.Instancia;
            Servidor mejor = null; float d = 4f;
            if (ga)
                foreach (var s in ga.Rotos)
                {
                    float x = Vector3.Distance(s.transform.position, j.transform.position);
                    if (x < d) { d = x; mejor = s; }
                }
            return mejor;
        }

        /// <summary>Texto que acompaña a la marca (en castellano; se traduce en cada ordenador).</summary>
        public static string Texto(Estacion e)
        {
            switch (e)
            {
                case Servidor s:
                    if (s.EnLlamas) return $"¡Fuego en {s.nombreServidor}!";
                    if (s.Roto && s.Doble) return $"{s.nombreServidor}: hacen falta dos";
                    if (s.Roto && s.Averia) return s.Averia.pieza && (!s.PiezaPuesta || s.Averia.herramienta) ? $"{s.nombreServidor} necesita {s.Averia.pieza.nombre}" : $"Reparad {s.nombreServidor}";
                    return s.nombreServidor;
                case Dispensador d when d.objeto: return d.objeto.nombre;
                case EnSuelo es when es.Contenido: return es.Contenido.Def.nombre;
                default: return "¡Aquí!";
            }
        }

        public static void Poner(int dueno, string quien, Color color, Vector3 pos, string texto)
        {
            activas.RemoveAll(m => m.dueno == dueno);
            activas.Add(new Marca { dueno = dueno, quien = quien, color = color, pos = pos, texto = texto, hasta = Time.time + Duracion });
            GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Marca);
        }
    }
}
