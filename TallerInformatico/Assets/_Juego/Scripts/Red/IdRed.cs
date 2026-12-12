using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Número con el que el anfitrión y los demás se refieren a algo que aparece durante la partida
    /// (una pieza, un charco, un carrito...). Lo pone el anfitrión; los demás copian el suyo.</summary>
    public class IdRed : MonoBehaviour
    {
        public int Id;
        public bool EsObjeto;

        void OnDestroy() { if (Id != 0) Red.Baja(this); }
    }
}
