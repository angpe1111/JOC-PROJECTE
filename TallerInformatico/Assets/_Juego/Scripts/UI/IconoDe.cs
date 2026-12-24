using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Con qué foto o dibujo se representa cada cosa donde antes había letras: las tarjetas de averías, las teclas,
    /// las flechas, las marcas de los compañeros y el minimapa. Así en todas partes se ve lo mismo.
    /// </summary>
    public static class IconoDe
    {
        public struct Cosa
        {
            public ObjetoDef pieza;   // foto de una pieza...
            public string icono;      // ...o dibujo de Resources/UI
            public Color color;
            public bool Hay => pieza || icono != null;
            public static implicit operator Cosa(ObjetoDef d) => new Cosa { pieza = d, color = d ? d.color : Tema.Tinta };
            public static implicit operator Cosa(string dibujo) => new Cosa { icono = dibujo, color = Tema.Tinta };
        }

        public static Cosa Dibujo(string icono, Color c) => new Cosa { icono = icono, color = c };

        /// <summary>Lo que pide un equipo averiado: la pieza o la herramienta; una llave si ya solo queda repararlo.</summary>
        public static Cosa Averia(Servidor s)
        {
            if (s.AlInstante) return Dibujo("rayo", Tema.Acento);
            if (s.Averia && s.Averia.pieza && (!s.PiezaPuesta || s.Averia.herramienta || s.EnLlamas)) return s.Averia.pieza;
            return "llave";
        }

        /// <summary>Verde, mostaza o rojo según el tiempo que le queda; naranja si arde.</summary>
        public static Color Urgencia(Servidor s) =>
            s.EnLlamas ? Tema.Hex(0xFF8A2A) : s.Estado == Servidor.EstadoServidor.Caido || s.FraccionRestante < 0.25f ? Tema.Peligro
            : s.FraccionRestante < 0.55f ? Tema.Acento : Tema.Ok;

        /// <summary>Qué hay en una mesa, máquina o equipo. Sin nada que contar, devuelve una cosa vacía.</summary>
        public static Cosa Sitio(Estacion e)
        {
            switch (e)
            {
                case null: return default;
                case Servidor s: return s.Roto ? Averia(s) : s.Estado == Servidor.EstadoServidor.Vacio ? Dibujo("llave", Tema.Info) : Dibujo("pulso", Tema.Ok);
                case Dispensador d: return d.objeto ? d.objeto : default(Cosa);
                case EstacionProceso p:
                    if (p.Contenido) return p.Contenido.Def;
                    foreach (var x in p.procesos) if (x && x.estacion == p.tipo && x.entrada && x.salida) return x.salida;
                    return default;
                case Telefono _: return "telefono";
                case Impresora _: return "impresora";
                case CuadroElectrico _: return "rayo";
                case Papelera _: return "reciclar";
                case Cafetera _: return "cafe";
                case PuestoVendedor _: return "tienda";
                case PuestoContratar _: return "gente";
                case OrdenadorPizarra pc: return pc.Colgado && !pc.TienePendrive && GestorPizarra.Pendrive ? GestorPizarra.Pendrive : (Cosa)"sistema";
                case CajaMaterial _: return Dibujo("caja", Tema.Hex(0xD9A25C));
                case Charco c: return c.EsPapel ? "papel" : Dibujo("gota", Tema.Info);
                case CableSuelo _: return Dibujo("aviso", Tema.Acento);
                case Carrito _: return "carro";
                case Furgoneta _: return "furgoneta";
                default: return e.Contenido ? e.Contenido.Def : default(Cosa);
            }
        }

        static readonly List<Estacion> todas = new List<Estacion>();
        static float hasta = -1;
        /// <summary>Todas las estaciones de la escena; se vuelven a buscar un par de veces por segundo.</summary>
        public static List<Estacion> Estaciones()
        {
            if (Time.unscaledTime >= hasta || hasta > Time.unscaledTime + 1f)
            {
                hasta = Time.unscaledTime + 0.4f;
                todas.Clear();
                todas.AddRange(Object.FindObjectsByType<Estacion>());
                todas.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));   // siempre en el mismo orden, para que el minimapa no baile
            }
            return todas;
        }

        /// <summary>Lo que hay justo en ese punto (una marca apunta al centro de lo que señala).</summary>
        public static Cosa En(Vector3 pos)
        {
            foreach (var e in Estaciones())
                if (e && (e.transform.position - pos).sqrMagnitude < 0.04f) return Sitio(e);
            return default;
        }
    }
}
