using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Texto 3D que se lee bien desde lejos: letra del tema (Bahnschrift) en negrita y un contorno oscuro
    /// hecho con cuatro copias desplazadas detrás. Copia el texto y el color si cambian.
    /// </summary>
    [RequireComponent(typeof(TextMesh))]
    public class TextoLegible : MonoBehaviour
    {
        // 4 copias en diagonal (antes 8): el contorno se lee igual y cuesta la mitad dibujarlo
        static readonly Vector2[] desplazamientos = { new Vector2(1.2f, 1.2f), new Vector2(-1.2f, 1.2f), new Vector2(1.2f, -1.2f), new Vector2(-1.2f, -1.2f) };
        TextMesh tm;
        TextMesh[] sombras;
        TextoTraducido traduccion;
        string ultimo;
        float alfaUltimo = -1;
        MeshRenderer mr;
        bool visto;
        int turno;

        /// <summary>Lo pone en un texto (una sola vez).</summary>
        public static void Aplicar(TextMesh t)
        {
            if (!t || t.GetComponent<TextoLegible>() || t.GetComponentInParent<TextoLegible>() != null && t.transform.parent && t.transform.parent.GetComponent<TextoLegible>()) return;
            t.gameObject.AddComponent<TextoLegible>();
        }

        void Start()
        {
            turno = GetHashCode() & 7;
            tm = GetComponent<TextMesh>();
            traduccion = GetComponent<TextoTraducido>() ?? gameObject.AddComponent<TextoTraducido>();
            traduccion.llevado = true;
            traduccion.Actualizar();
            mr = GetComponent<MeshRenderer>();
            var f = Tema.Fuente;
            if (f)
            {
                tm.font = f;
                GetComponent<MeshRenderer>().sharedMaterial = f.material;
            }
            GetComponent<MeshRenderer>().sortingOrder = 1;   // siempre delante de su contorno (de cerca se pintaba detrás y se veía negro)
            tm.fontStyle = FontStyle.Bold;
            // más resolución en la letra con el mismo tamaño
            if (tm.fontSize < 96) { tm.characterSize *= tm.fontSize / 96f; tm.fontSize = 96; }
            float paso = tm.characterSize * tm.fontSize * 0.0011f;
            sombras = new TextMesh[desplazamientos.Length];
            for (int i = 0; i < sombras.Length; i++)
            {
                var go = new GameObject("Contorno");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(desplazamientos[i].x * paso, desplazamientos[i].y * paso, 0.002f);
                var s = go.AddComponent<TextMesh>();
                s.font = tm.font; s.fontSize = tm.fontSize; s.characterSize = tm.characterSize; s.fontStyle = tm.fontStyle;
                s.anchor = tm.anchor; s.alignment = tm.alignment; s.lineSpacing = tm.lineSpacing;
                go.GetComponent<MeshRenderer>().sharedMaterial = tm.font ? tm.font.material : GetComponent<MeshRenderer>().sharedMaterial;
                sombras[i] = s;
            }
            Copiar();
        }

        void LateUpdate()
        {
            // leer el texto de un TextMesh gasta memoria: se mira cada 6 fotogramas (no todos en el mismo), y los que no se ven, nada
            if (!tm || !mr.enabled) { visto = false; return; }
            if (visto && (Time.frameCount + turno) % 6 != 0) return;
            visto = true;
            if (traduccion) traduccion.Actualizar();   // primero se traduce; luego el contorno copia lo que se ve
            if ((tm.text != ultimo || !Mathf.Approximately(tm.color.a, alfaUltimo))) Copiar();
        }

        void Copiar()
        {
            ultimo = tm.text; alfaUltimo = tm.color.a;
            var c = new Color(0.03f, 0.04f, 0.06f, 0.9f * tm.color.a);
            foreach (var s in sombras) { if (!s) continue; s.text = tm.text; s.color = c; }
        }
    }
}
