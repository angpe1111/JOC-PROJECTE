using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Caja de piezas: da una pieza nueva cada vez. Si le devuelves una igual, la guarda.</summary>
    public class Dispensador : Estacion
    {
        public ObjetoDef objeto;

        protected override void Awake()
        {
            base.Awake();
            if (objeto)
            {
                // muestra de la pieza encima de la caja
                var muestra = Objeto.Crear(objeto, ancla.position);
                muestra.Colocar(ancla);
                muestra.enabled = false;
                var et = muestra.transform.Find("Etiqueta"); if (et) et.gameObject.SetActive(false);
            }
        }

        public override void Pulsar(Jugador j)
        {
            if (!objeto) return;
            if (!j.ConCarrito && j.Lleva && j.Lleva.Def == objeto) { Destroy(j.Soltar().gameObject); return; }   // devolverla
            if (j.PuedeCoger) j.Coger(Objeto.Crear(objeto, ancla.position));
            else GestorPartida.Instancia?.Aviso(j.ConCarrito ? "El carrito está lleno" : "Ya llevas algo en la mano");
        }

        public override bool Acepta(ObjetoDef def) => false;
    }
}
