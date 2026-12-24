using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El modelo de cada personaje se crea la primera vez que se elige (desde Resources/Personajes) y solo se enseña el que toca.
    /// Los que ya vienen puestos en la escena o en el prefab de red son los antiguos: se quitan en cuanto hay uno nuevo que poner,
    /// así cambiar o añadir personajes no obliga a tocar el mapa.
    /// </summary>
    [RequireComponent(typeof(Jugador))]
    public class ModelosJugador : MonoBehaviour
    {
        [Tooltip("Un hueco por personaje, en el orden de Personajes.Nombres (se llenan al elegirlos)")]
        public Animator[] modelos;
        public int Actual { get; private set; } = -1;
        readonly System.Collections.Generic.List<Animator> antiguos = new System.Collections.Generic.List<Animator>();

        void Awake()
        {
            if (!GetComponent<Vestidor>()) gameObject.AddComponent<Vestidor>();   // lo comprado en la tienda
            // la copia del 2.º jugador del mismo PC ya trae la lista completa
            if (modelos != null && modelos.Length == Personajes.Cantidad) return;
            var todos = new Animator[Personajes.Cantidad];
            for (int i = 0; modelos != null && i < modelos.Length; i++)
            {
                if (!modelos[i]) continue;
                if (i < todos.Length && !Personajes.Modelo(i)) todos[i] = modelos[i];   // sin modelo nuevo: vale el de la escena
                else antiguos.Add(modelos[i]);
            }
            modelos = todos;
        }

        void Start()
        {
            // jugando solo: el que está guardado. En red lo decide JugadorRed.
            var j = GetComponent<Jugador>();
            if (Actual >= 0) return;
            if (!GetComponent<JugadorRed>()) Poner(j && j.numeroLocal == 1 ? (Opciones.Personaje + 1) % Personajes.Cantidad : Opciones.Personaje);
            else Poner(0);
        }

        Animator Crear(int i)
        {
            var prefab = Personajes.Modelo(i);
            if (!prefab) { Debug.LogWarning("[ModelosJugador] Falta el modelo de " + Personajes.Nombres[i]); return null; }
            var go = Instantiate(prefab, transform, false);
            go.name = prefab.name + " (modelo)";
            return go.GetComponent<Animator>();
        }

        public void Poner(int i)
        {
            if (modelos == null || modelos.Length == 0) return;
            i = Mathf.Clamp(i, 0, modelos.Length - 1);
            if (!modelos[i]) modelos[i] = Crear(i);
            if (!modelos[i]) return;
            for (int k = 0; k < modelos.Length; k++)
                if (modelos[k]) modelos[k].gameObject.SetActive(k == i);
            foreach (var a in antiguos) if (a) { a.gameObject.SetActive(false); Destroy(a.gameObject); }
            antiguos.Clear();
            Actual = i;
            var j = GetComponent<Jugador>();
            j.animator = modelos[i];
            GetComponent<ColorJugador>()?.Vestir(modelos[i]);
            GetComponent<Vestidor>()?.Vestir();
            j.RefrescarVista();
        }
    }
}
