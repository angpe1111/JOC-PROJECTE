using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Encargos especiales del jefe que aparecen durante el turno, con tiempo límite y recompensa:
    /// parchear varios servidores, instalar servidores nuevos, reciclar, mantener el uptime, atender el teléfono...
    /// </summary>
    public class GestorMisiones : MonoBehaviour
    {
        public static GestorMisiones Instancia { get; private set; }

        public List<MisionDef> posibles = new List<MisionDef>();
        public int maxActivas = 3;
        [Tooltip("Segundos entre misiones nuevas")]
        public float intervalo = 28f;
        public float primeraMision = 8f;
        [Tooltip("Para pruebas: no crea misiones por su cuenta")]
        public bool pausado;

        [Serializable]
        public class Mision
        {
            public MisionDef def;
            public float restante;
            public int progreso;
            public float uptimeSeguido;
            public readonly List<Servidor> objetivos = new List<Servidor>();
            public float Fraccion => def.tiempoLimite > 0 ? restante / def.tiempoLimite : 0;
            public string Texto => def.tipo == TipoMision.MantenerUptime
                ? $"{Mathf.FloorToInt(uptimeSeguido)}/{def.cantidad} s"
                : $"{progreso}/{def.cantidad}";
        }

        public readonly List<Mision> activas = new List<Mision>();
        public int Completadas { get; private set; }
        public event Action<Mision> AlCompletar;
        public event Action<Mision> AlFallar;

        float siguiente;

        void Awake() { Instancia = this; }

        void Start()
        {
            siguiente = primeraMision;
            if (GestorAverias.Instancia) GestorAverias.Instancia.AlReparar += AlRepararEquipo;
        }

        void AlRepararEquipo(Servidor s, AveriaDef a, bool caido)
        {
            foreach (var m in activas)
                if (m.def.tipo == TipoMision.ArreglarEquipos && m.def.averia == a && m.objetivos.Remove(s))
                    m.progreso++;
        }

        public bool HayActiva(TipoMision t) => activas.Any(m => m.def.tipo == t);

        /// <summary>Avisa de que ha pasado algo que cuenta para una misión (reciclar, instalar, llamada).</summary>
        public void Notificar(TipoMision t)
        {
            var m = activas.FirstOrDefault(x => x.def.tipo == t);
            if (m != null) m.progreso++;
        }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.Jugando || !Red.Simula) return;

            if (!pausado)
            {
                siguiente -= Time.deltaTime;
                if (siguiente <= 0) { siguiente = intervalo * UnityEngine.Random.Range(0.8f, 1.2f); Nueva(); }
            }

            for (int i = activas.Count - 1; i >= 0; i--)
            {
                var m = activas[i];
                if (m.def.tipo == TipoMision.MantenerUptime)
                    m.uptimeSeguido = gp.Uptime >= m.def.umbral ? m.uptimeSeguido + Time.deltaTime : 0f;

                bool hecha = m.def.tipo == TipoMision.MantenerUptime ? m.uptimeSeguido >= m.def.cantidad : m.progreso >= m.def.cantidad;
                if (hecha)
                {
                    activas.RemoveAt(i);
                    Completadas++;
                    gp.Sumar(m.def.recompensa);
                    gp.Aviso($"¡Misión cumplida: {m.def.titulo}!  +{m.def.recompensa}");
                    AlCompletar?.Invoke(m);
                    continue;
                }
                m.restante -= Time.deltaTime;
                if (m.restante <= 0)
                {
                    activas.RemoveAt(i);
                    gp.Sumar(-m.def.penalizacion);
                    gp.Aviso($"Misión fallida: {m.def.titulo}  -{m.def.penalizacion}");
                    AlFallar?.Invoke(m);
                }
            }
        }

        /// <summary>Saca una misión al azar que se pueda hacer ahora mismo.</summary>
        public Mision Nueva()
        {
            if (activas.Count >= maxActivas) return null;
            var opciones = posibles.Where(d => d && activas.All(m => m.def != d) && Posible(d)).ToList();
            if (opciones.Count == 0) return null;
            return Forzar(opciones[UnityEngine.Random.Range(0, opciones.Count)]);
        }

        bool Posible(MisionDef d)
        {
            var ga = GestorAverias.Instancia;
            switch (d.tipo)
            {
                case TipoMision.InstalarServidores:
                    return ga && ga.Equipos.Count(e => e.Estado == Servidor.EstadoServidor.Vacio) >= d.cantidad;
                case TipoMision.ArreglarEquipos:
                    return ga && d.averia && ga.Equipos.Count(e => e.tipo == d.averia.dispositivo && e.Estado == Servidor.EstadoServidor.Funcionando) >= d.cantidad;
                default: return true;
            }
        }

        /// <summary>Empieza una misión concreta (útil para pruebas o tutoriales).</summary>
        public Mision Forzar(MisionDef d)
        {
            var m = new Mision { def = d, restante = d.tiempoLimite };
            if (d.tipo == TipoMision.ArreglarEquipos && GestorAverias.Instancia)
            {
                for (int i = 0; i < d.cantidad; i++)
                {
                    var s = GestorAverias.Instancia.Romper(null, d.averia, true);
                    if (s) m.objetivos.Add(s);
                }
                if (m.objetivos.Count == 0) return null;
                m.progreso = d.cantidad - m.objetivos.Count;   // si no había bastantes equipos, cuenta los que faltan como hechos
            }
            activas.Add(m);
            GestorPartida.Instancia?.Aviso($"Nueva misión: {d.titulo}");
            return m;
        }
    }
}
