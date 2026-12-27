using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Lo que se acumula entre partidas: tres misiones por semana (las mismas para todos), las estadísticas de siempre y el nivel de
    /// técnico. Se guarda en cada ordenador con lo que ha hecho su jugador.
    /// </summary>
    public static class Retos
    {
        public enum Tipo { Reparar, Turnos, Estrellas, Piezazos, Fuegos, Metros, Piezas, Racha }
        public struct Mision { public Tipo tipo; public int meta, premio; public string texto; }
        static readonly (Tipo tipo, int meta, int premio, string texto)[] Bolsa =
        {
            (Tipo.Reparar, 150, 1500, "Repara {0} equipos"), (Tipo.Turnos, 8, 1300, "Acaba {0} turnos"), (Tipo.Estrellas, 12, 1800, "Gana {0} estrellas"),
            (Tipo.Piezazos, 5, 1000, "Tira al suelo a {0} compañeros de un piezazo"), (Tipo.Fuegos, 10, 1500, "Apaga {0} fuegos"),
            (Tipo.Metros, 5000, 1200, "Recorre {0} metros"), (Tipo.Piezas, 100, 1200, "Coloca {0} piezas"), (Tipo.Racha, 12, 1600, "Encadena {0} reparaciones sin caídas"),
        };

        public static int Semana => Mathf.FloorToInt((GestorPartida.Hoy + 3) / 7f);   // de lunes a domingo
        public static int DiasQueQuedan => 7 - ((GestorPartida.Hoy + 3) % 7 + 7) % 7;

        static List<Mision> lista; static int listaDe = int.MinValue;
        public static List<Mision> DeLaSemana
        {
            get
            {
                if (lista != null && listaDe == Semana) return lista;
                listaDe = Semana; lista = new List<Mision>();
                var r = new System.Random(Semana * 6151 + 3); var quedan = new List<int>(); for (int i = 0; i < Bolsa.Length; i++) quedan.Add(i);
                while (lista.Count < 3) { int k = r.Next(quedan.Count); var b = Bolsa[quedan[k]]; quedan.RemoveAt(k); lista.Add(new Mision { tipo = b.tipo, meta = b.meta, premio = b.premio, texto = string.Format(b.texto, b.meta) }); }
                return lista;
            }
        }
        static string Clave(Tipo t) => $"Taller.semana.{Semana}.{t}";
        public static int Llevas(Mision m) => Mathf.Min(m.meta, PlayerPrefs.GetInt(Clave(m.tipo), 0));
        public static bool Hecha(Mision m) => PlayerPrefs.GetInt(Clave(m.tipo) + ".cobrada", 0) == 1;

        // ---- de siempre ----
        public static int Total(Tipo t) => PlayerPrefs.GetInt("Taller.total." + t, 0);
        static int Experiencia => Total(Tipo.Reparar) * 10 + Total(Tipo.Estrellas) * 40 + Total(Tipo.Turnos) * 25 + Total(Tipo.Fuegos) * 15;
        /// <summary>Nivel de técnico: cada uno cuesta un poco más que el anterior.</summary>
        public static int Nivel => 1 + Mathf.FloorToInt(Mathf.Sqrt(Experiencia / 120f));
        public static float HastaElSiguiente { get { int n = Nivel - 1; float a = n * n * 120f, b = (n + 1) * (n + 1) * 120f; return Mathf.InverseLerp(a, b, Experiencia); } }
        static readonly string[] Rangos = { "Prácticas", "Técnico junior", "Técnico", "Técnico sénior", "Jefe de sala", "Leyenda del rack" };
        public static string Rango => Rangos[Mathf.Clamp((Nivel - 1) / 4, 0, Rangos.Length - 1)];

        /// <summary>Al acabar un turno: suma lo de este jugador y paga las misiones que se cumplan.</summary>
        public static void AlAcabar(GestorPartida gp)
        {
            var j = Jugador.Local; if (!j) return;
            if (j.PiezazosTotal > 0) Logros.Conseguir(Logros.Id.Cabezazo);
            Sumar(Tipo.Reparar, j.ReparacionesTotal); Sumar(Tipo.Turnos, 1); Sumar(Tipo.Estrellas, gp.EsContrarreloj ? 0 : gp.EstrellasFinales);
            Sumar(Tipo.Piezazos, j.PiezazosTotal); Sumar(Tipo.Fuegos, j.FuegosTotal); Sumar(Tipo.Metros, Mathf.RoundToInt(j.MetrosTotal)); Sumar(Tipo.Piezas, j.PiezasTotal);
            if (gp.MejorSeguidas > PlayerPrefs.GetInt(Clave(Tipo.Racha), 0)) PlayerPrefs.SetInt(Clave(Tipo.Racha), gp.MejorSeguidas);
            if (gp.MejorSeguidas > Total(Tipo.Racha)) PlayerPrefs.SetInt("Taller.total." + Tipo.Racha, gp.MejorSeguidas);
            foreach (var m in DeLaSemana)
            {
                if (Hecha(m) || Llevas(m) < m.meta) continue;
                PlayerPrefs.SetInt(Clave(m.tipo) + ".cobrada", 1);
                Progreso.Dinero += m.premio;
                gp.AvisoLocal($"Misión de la semana cumplida: +{m.premio} €");
            }
            PlayerPrefs.Save();
        }
        static void Sumar(Tipo t, int n)
        {
            if (n <= 0) return;
            PlayerPrefs.SetInt(Clave(t), PlayerPrefs.GetInt(Clave(t), 0) + n);
            PlayerPrefs.SetInt("Taller.total." + t, Total(t) + n);
        }
    }
}
