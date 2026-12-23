using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Máquina de café (secreto del pasillo): E = un café que te hace ir más rápido un rato.</summary>
    public class Cafetera : Estacion
    {
        public float segundos = 10f;
        public float esperaPorJugador = 25f;
        readonly Dictionary<Jugador, float> siguiente = new Dictionary<Jugador, float>();

        public override bool Acepta(ObjetoDef def) => false;

        public override void Pulsar(Jugador j)
        {
            var gp = GestorPartida.Instancia;
            if (siguiente.TryGetValue(j, out var t) && Time.time < t)
            {
                gp?.Aviso($"La máquina aún está calentando ({Mathf.CeilToInt(t - Time.time)} s)");
                return;
            }
            siguiente[j] = Time.time + esperaPorJugador;
            j.DarImpulso(Jugador.Impulso.Cafe, segundos);
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Cafe, transform.position);
            gp?.Aviso("¡Café! Vas más rápido un rato");
            if (j.EsPropio) Logros.Conseguir(Logros.Id.Cafe);
        }
    }
}
