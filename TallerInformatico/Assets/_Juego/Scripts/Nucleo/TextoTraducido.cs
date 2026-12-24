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

        /// <summary>Lo lleva TextoLegible (si no, se miraría dos veces).</summary>
        [System.NonSerialized] public bool llevado;
        MeshRenderer mr;
        void LateUpdate()
        {
            if (llevado || (Time.frameCount + (GetHashCode() & 7)) % 6 != 0) return;
            if (!mr) mr = GetComponent<MeshRenderer>();
            if (!mr || mr.enabled) Actualizar();
        }

        /// <summary>True si ha cambiado lo que se ve.</summary>
        public bool Actualizar()
        {
            if (!tm) return false;
            string ahora = tm.text;   // cada lectura crea un texto nuevo: una sola vez
            if (ahora == mostrado && version == Idioma.Version) return false;
            if (ahora != mostrado) original = ahora;   // lo ha cambiado el juego
            version = Idioma.Version;
            mostrado = Idioma.T(original);
            tm.text = mostrado;
            return true;
        }
    }
}
