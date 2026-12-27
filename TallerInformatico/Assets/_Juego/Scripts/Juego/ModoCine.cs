using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Las cinemáticas del juego, para verlas cuando se quiera desde la portada (página «Cine»).</summary>
    public static class ModoCine
    {
        public enum Peli { Intro, Furgoneta, Despido, Victoria1, Victoria2, Victoria3, Reparto }
        public static readonly (Peli peli, string titulo, string de, string icono, int estrellas)[] Cartelera =
        {
            (Peli.Intro, "9life Studio", "La intro del estudio", "jugar", -1),
            (Peli.Furgoneta, "Llega el pedido", "La furgoneta entra en el muelle marcha atrás", "furgoneta", -1),
            (Peli.Despido, "A la calle", "Lo que pasa cuando un turno acaba sin estrellas", "salir", 0),
            (Peli.Victoria1, "Pedir cita", "Turno superado con una estrella: la puerta aguanta tres golpes", "estrella", 1),
            (Peli.Victoria2, "Sin cita previa", "Con dos estrellas: la puerta aguanta dos", "estrella", 2),
            (Peli.Victoria3, "Jornada redonda", "Con tres estrellas: a la primera", "trofeo", 3),
            (Peli.Reparto, "Reparto loco", "Cargar, cerrar y salir por la persiana", "volante", -1),
        };

        /// <summary>Quiénes salen: 1 = solo tu personaje; hasta 6, todo el equipo.</summary>
        public static int Reparto { get => Mathf.Clamp(PlayerPrefs.GetInt("Taller.cine.reparto", 5), 1, 6); set => PlayerPrefs.SetInt("Taller.cine.reparto", Mathf.Clamp(value, 1, 6)); }

        /// <summary>Hay una en marcha (el menú no se dibuja).</summary>
        public static bool EnMarcha => RecursosRumanos.EnCine || Furgoneta.EnCine || IntroEstudio.Tapa || RepartoIntro.EnCine;
        /// <summary>La sesión continua: al acabar una empieza la siguiente.</summary>
        static readonly Queue<Peli> cola = new Queue<Peli>();
        public static bool HayCola => cola.Count > 0;

        public static bool Se(Peli p) => p == Peli.Reparto ? (bool)RepartoIntro.Instancia : p == Peli.Intro || (p == Peli.Furgoneta ? (bool)Furgoneta.Instancia : (bool)RecursosRumanos.Instancia);

        public static void Ver(Peli p)
        {
            switch (p)
            {
                case Peli.Intro: IntroEstudio.Otra(); break;
                case Peli.Furgoneta: Furgoneta.Instancia?.Proyectar(); break;
                case Peli.Reparto: RepartoIntro.Proyectar(); break;
                default: RecursosRumanos.Instancia?.Proyectar(p - Peli.Despido); break;
            }
        }
        public static void VerTodas()
        {
            cola.Clear();
            foreach (var c in Cartelera) if (c.peli != Peli.Victoria1 && c.peli != Peli.Victoria2 && Se(c.peli)) cola.Enqueue(c.peli);
            sesion = true; Siguiente();
        }
        /// <summary>Lo llama el menú en cada fotograma: si no hay ninguna puesta y queda alguna en la cola, la pone.</summary>
        public static void Siguiente()
        {
            if (EnMarcha) return;
            if (cola.Count > 0) Ver(cola.Dequeue()); else if (sesion) { sesion = false; Logros.Conseguir(Logros.Id.Cinefilo); }
        }
        static bool sesion;
        public static void Parar() { cola.Clear(); sesion = false; }
    }

    public partial class RecursosRumanos
    {
        int cine = -1;   // estrellas con las que se proyecta; -1 = no es el modo cine
        float cineFin;
        public static bool EnCine => Instancia && Instancia.cine >= 0;
        int EstrellasGuion => cine >= 0 ? cine : GestorPartida.Instancia.EstrellasFinales;

        public void Proyectar(int estrellas)
        {
            if (cine >= 0 || t >= 0) return;
            cine = Mathf.Clamp(estrellas, 0, 3); cineFin = 0;
        }

        /// <summary>Un momento con la última imagen, fundido y vuelta al menú.</summary>
        void AcabarCine()
        {
            cineFin += Time.deltaTime;
            t += Time.deltaTime;
            if (victoria) MoverVictoria(); else MoverDespido();
            float espera = victoria ? 3f : 1.2f;
            if (cineFin > 0.4f && Input.anyKeyDown) cineFin = espera + 0.6f;
            negro = Mathf.Max(negro, Mathf.InverseLerp(espera, espera + 0.5f, cineFin));
            if (cineFin < espera + 0.6f) return;
            Restaurar(); t = -1; cine = -1; acabada = false;
            foreach (var j in Jugador.Todos) if (j && j.EsPropio) j.RefrescarVista();
        }

        /// <summary>Quién sale: los de la partida o, en el modo cine, tu personaje y los demás de la plantilla.</summary>
        IEnumerable<(Jugador j, int papel)> Elenco()
        {
            if (cine < 0) { foreach (var j in Jugador.Todos.Where(x => x).OrderBy(x => x.IdPartida)) yield return (j, -1); yield break; }
            var yo = Jugador.Local; var mj = yo ? yo.GetComponent<ModelosJugador>() : null;
            if (!mj) { if (yo) yield return (yo, -1); yield break; }
            int mio = Mathf.Max(0, mj.Actual), n = ModoCine.Reparto;
            for (int i = 0; i < n; i++)
            {
                int p = (mio + i) % Personajes.Cantidad;
                mj.Poner(p);
                yield return (yo, p);
            }
            mj.Poner(mio);
        }
    }
}
