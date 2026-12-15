using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Traduce un texto 3D al idioma elegido (y lo vuelve a traducir si cambia el texto o el idioma).</summary>
    [RequireComponent(typeof(TextMesh))]
    public class TextoTraducido : MonoBehaviour
    {
        TextMesh tm;
        string original, mostrado;
        int version = -1;

        /// <summary>El texto ya traducido (para copiarlo al contorno).</summary>
        public string Mostrado => mostrado;

        void Awake() { tm = GetComponent<TextMesh>(); }

        void LateUpdate() { Actualizar(); }

        /// <summary>True si ha cambiado lo que se ve.</summary>
        public bool Actualizar()
        {
            if (!tm) return false;
            if (tm.text == mostrado && version == Idioma.Version) return false;
            if (tm.text != mostrado) original = tm.text;   // lo ha cambiado el juego
            version = Idioma.Version;
            mostrado = Idioma.T(original);
            tm.text = mostrado;
            return true;
        }
    }
}
