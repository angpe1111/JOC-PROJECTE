using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Teclas de cada acción para el jugador 1 y el 2 (mismo ordenador), guardadas en PlayerPrefs.
    /// Se cambian en Menú > Controles y se aplican al momento a los jugadores.
    /// </summary>
    public static class Teclas
    {
        public enum Accion { Arriba, Abajo, Izquierda, Derecha, Correr, Coger, Reparar, Soltar, Carrito, Pieza, Vista, Bailes, Mapa, Reiniciar, Habilidad, Marcar, Lanzar }

        public static readonly string[] Nombres =
        {
            "Andar arriba", "Andar abajo", "Andar izquierda", "Andar derecha", "Correr", "Coger / dejar", "Reparar (mantener)",
            "Soltar al suelo", "Aparcar el carrito", "Cambiar pieza", "Cambiar de vista", "Ruleta de bailes", "Mapa grande", "Reiniciar turno (x2)", "Habilidad del personaje", "Señalar a los compañeros", "Lanzar la pieza",
        };

        static readonly KeyCode[,] PorDefecto =
        {
            { KeyCode.W, KeyCode.UpArrow }, { KeyCode.S, KeyCode.DownArrow }, { KeyCode.A, KeyCode.LeftArrow }, { KeyCode.D, KeyCode.RightArrow },
            { KeyCode.LeftShift, KeyCode.None }, { KeyCode.E, KeyCode.Return }, { KeyCode.F, KeyCode.RightShift }, { KeyCode.Q, KeyCode.RightControl },
            { KeyCode.G, KeyCode.Backspace }, { KeyCode.Tab, KeyCode.End }, { KeyCode.V, KeyCode.None }, { KeyCode.B, KeyCode.None }, { KeyCode.N, KeyCode.None }, { KeyCode.R, KeyCode.None }, { KeyCode.H, KeyCode.PageDown }, { KeyCode.C, KeyCode.PageUp }, { KeyCode.X, KeyCode.Delete },
        };

        public static int Cantidad => Nombres.Length;
        static string Clave(int jugador, Accion a) => $"Taller.tecla.{jugador}.{a}";

        public static KeyCode Tecla(int jugador, Accion a) =>
            (KeyCode)PlayerPrefs.GetInt(Clave(jugador, a), (int)PorDefecto[(int)a, Mathf.Clamp(jugador, 0, 1)]);

        /// <summary>Pone una tecla; si el mismo jugador ya la usaba en otra acción, se intercambian.</summary>
        public static void Poner(int jugador, Accion a, KeyCode k)
        {
            var anterior = Tecla(jugador, a);
            if (k != KeyCode.None)
                for (int i = 0; i < Cantidad; i++)
                    if ((Accion)i != a && Tecla(jugador, (Accion)i) == k) PlayerPrefs.SetInt(Clave(jugador, (Accion)i), (int)anterior);
            PlayerPrefs.SetInt(Clave(jugador, a), (int)k);
            PlayerPrefs.Save();
            AplicarATodos();
        }

        public static void Restablecer()
        {
            for (int j = 0; j < 2; j++) for (int i = 0; i < Cantidad; i++) PlayerPrefs.DeleteKey(Clave(j, (Accion)i));
            PlayerPrefs.Save();
            AplicarATodos();
        }

        /// <summary>Copia las teclas guardadas al jugador (0 = jugador 1, 1 = jugador 2 del mismo ordenador).</summary>
        public static void Aplicar(Jugador j)
        {
            if (!j) return;
            int n = Mathf.Clamp(j.numeroLocal, 0, 1);
            j.arriba = Tecla(n, Accion.Arriba); j.abajo = Tecla(n, Accion.Abajo);
            j.izquierda = Tecla(n, Accion.Izquierda); j.derecha = Tecla(n, Accion.Derecha);
            j.correr = Tecla(n, Accion.Correr); j.accion = Tecla(n, Accion.Coger); j.trabajar = Tecla(n, Accion.Reparar);
            j.soltarSuelo = Tecla(n, Accion.Soltar); j.dejarCarrito = Tecla(n, Accion.Carrito); j.cambiarPieza = Tecla(n, Accion.Pieza);
            j.cambiarVista = Tecla(n, Accion.Vista); j.ruleta = Tecla(n, Accion.Bailes); j.habilidad = Tecla(n, Accion.Habilidad); j.marcar = Tecla(n, Accion.Marcar); j.lanzar = Tecla(n, Accion.Lanzar);
        }

        public static void AplicarATodos() { foreach (var j in Jugador.Todos) if (j && j.EsPropio) Aplicar(j); }

        /// <summary>Nombre corto en español para mostrar la tecla.</summary>
        public static string Nombre(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.None: return "—";
                case KeyCode.LeftShift: return "Mayús izq.";
                case KeyCode.RightShift: return "Mayús dcha.";
                case KeyCode.LeftControl: return "Ctrl izq.";
                case KeyCode.RightControl: return "Ctrl dcho.";
                case KeyCode.LeftAlt: return "Alt";
                case KeyCode.RightAlt: return "Alt Gr";
                case KeyCode.Return: return "Enter";
                case KeyCode.KeypadEnter: return "Enter (num.)";
                case KeyCode.Space: return "Espacio";
                case KeyCode.Backspace: return "Retroceso";
                case KeyCode.Delete: return "Supr";
                case KeyCode.End: return "Fin";
                case KeyCode.PageDown: return "Av Pág";
                case KeyCode.PageUp: return "Re Pág";
                case KeyCode.Home: return "Inicio";
                case KeyCode.UpArrow: return "Flecha arriba";
                case KeyCode.DownArrow: return "Flecha abajo";
                case KeyCode.LeftArrow: return "Flecha izq.";
                case KeyCode.RightArrow: return "Flecha dcha.";
                case KeyCode.Tab: return "Tab";
            }
            var s = k.ToString();
            if (s.StartsWith("Alpha")) return s.Substring(5);
            if (s.StartsWith("Keypad")) return "Num " + s.Substring(6);
            return s;
        }
    }
}
