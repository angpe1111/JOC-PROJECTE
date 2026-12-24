using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Qué piezas hacen falta ahora mismo para las averías que hay, sin contar las que ya lleva alguien. Si la pieza sale de
    /// una máquina (el SSD se clona, el USB se graba, el cable se crimpa), cuenta también lo que hay que meter en ella.
    /// Lo usan los carteles de los mostradores, las máquinas y el minimapa para señalar adónde ir.
    /// </summary>
    public static class Necesidades
    {
        static readonly Dictionary<ObjetoDef, int> faltan = new Dictionary<ObjetoDef, int>();
        static readonly List<ObjetoDef> cola = new List<ObjetoDef>();
        static float hasta = -1;

        public static bool Falta(ObjetoDef d)
        {
            if (!d) return false;
            if (Time.time >= hasta || hasta > Time.time + 1f) Contar();
            return faltan.TryGetValue(d, out var n) && n > 0;
        }

        static void Sumar(ObjetoDef d, int n) { if (d) { faltan.TryGetValue(d, out var v); faltan[d] = v + n; } }

        static void Contar()
        {
            hasta = Time.time + 0.25f;
            faltan.Clear();
            var gp = GestorPartida.Instancia;
            if (gp && !gp.Jugando) return;
            var ga = GestorAverias.Instancia;
            if (ga)
                foreach (var s in ga.Rotos)
                    if (s && s.Averia && s.Averia.pieza && !s.AlInstante && (!s.PiezaPuesta || s.Averia.herramienta || s.EnLlamas)) Sumar(s.Averia.pieza, 1);
            foreach (var j in Jugador.Todos)
            {
                if (!j) continue;
                if (j.ConCarrito) foreach (var o in j.Carga) { if (o) Restar(o.Def); }
                else if (j.Lleva) Restar(j.Lleva.Def);
            }
            // lo que se hace en una máquina: hace falta lo que entra, si no hay ya una puesta o hecha
            cola.Clear();
            foreach (var par in faltan) if (par.Value > 0) cola.Add(par.Key);
            foreach (var d in cola)
            {
                int hechas = 0; ObjetoDef entrada = null;
                foreach (var e in EstacionProceso.Todas)
                {
                    if (!e) continue;
                    foreach (var p in e.procesos)
                    {
                        if (!p || p.salida != d) continue;
                        entrada = p.entrada;
                        if (e.Contenido && (e.Contenido.Def == p.entrada || e.Contenido.Def == d)) hechas++;
                    }
                }
                if (!entrada || hechas >= faltan[d]) continue;
                int llevan = 0;
                foreach (var j in Jugador.Todos) if (j && j.Lleva && j.Lleva.Def == entrada) llevan++;
                if (faltan[d] - hechas - llevan > 0) Sumar(entrada, faltan[d] - hechas - llevan);
            }
        }

        static void Restar(ObjetoDef d) { if (d && faltan.TryGetValue(d, out var v) && v > 0) faltan[d] = v - 1; }
    }
}
