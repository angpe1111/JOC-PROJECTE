using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Cada jugador lleva todos los modelos (cada uno con su Animator) y solo enseña el elegido.
    /// Así cambiar de personaje es inmediato y no hace falta un prefab por personaje.
    /// </summary>
    [RequireComponent(typeof(Jugador))]
    public class ModelosJugador : MonoBehaviour
    {
        [Tooltip("Un modelo por personaje, en el orden de Personajes.Nombres")]
        public Animator[] modelos;
        public int Actual { get; private set; } = -1;

        void Start()
        {
            // jugando solo: el que está guardado. En red lo decide JugadorRed.
            var j = GetComponent<Jugador>();
            if (!GetComponent<JugadorRed>()) Poner(j && j.numeroLocal == 1 ? (Opciones.Personaje + 1) % Personajes.Cantidad : Opciones.Personaje);
            else if (Actual < 0) Poner(0);
        }

        public void Poner(int i)
        {
            if (modelos == null || modelos.Length == 0) return;
            i = Mathf.Clamp(i, 0, modelos.Length - 1);
            for (int k = 0; k < modelos.Length; k++)
                if (modelos[k]) modelos[k].gameObject.SetActive(k == i);
            Actual = i;
            var j = GetComponent<Jugador>();
            j.animator = modelos[i];
            j.RefrescarVista();
        }
    }
}
