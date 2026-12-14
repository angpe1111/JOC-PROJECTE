using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Número que salta y sube desde donde ha pasado algo ("+25" al reparar), mirando a la cámara.</summary>
    public class TextoFlotante : MonoBehaviour
    {
        const float Vida = 1.3f;
        TextMesh tm;
        Color color;
        float t;
        Vector3 inicio;

        public static void Crear(Vector3 pos, string texto, Color color)
        {
            var go = new GameObject("Texto flotante");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = texto; tm.fontSize = 64; tm.characterSize = 0.06f; tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center; tm.fontStyle = FontStyle.Bold; tm.color = color;
            var f = Tema.Fuente ? Tema.Fuente : Paleta.Fuente;
            tm.font = f;
            go.GetComponent<MeshRenderer>().sharedMaterial = f.material;
            var tf = go.AddComponent<TextoFlotante>();
            tf.tm = tm; tf.color = color; tf.inicio = pos;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            float k = t / Vida;
            // salto rápido al aparecer y subida lenta
            float escala = k < 0.15f ? Mathf.Lerp(0.4f, 1.25f, k / 0.15f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((k - 0.15f) / 0.2f));
            transform.position = inicio + Vector3.up * (1f - Mathf.Pow(1f - k, 3f)) * 1.1f;
            transform.localScale = Vector3.one * escala * 2.2f;
            var cam = Camera.main;
            if (cam) transform.rotation = cam.transform.rotation;
            var c = color; c.a = k > 0.65f ? Mathf.InverseLerp(1f, 0.65f, k) : 1f;
            tm.color = c;
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
