using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Fotos de las piezas para la interfaz: se monta la misma pieza que se lleva en la mano, se le hace una foto con
    /// fondo transparente y se guarda. Como mucho una por fotograma, para que no se note.
    /// </summary>
    public static class FotosPiezas
    {
        static readonly Dictionary<ObjetoDef, Texture2D> fotos = new Dictionary<ObjetoDef, Texture2D>();
        static int ultimoFotograma = -1;
        const int Lado = 128;
        static readonly Vector3 Sitio = new Vector3(-400, 0, 430);

        public static Texture2D De(ObjetoDef d)
        {
            if (!d) return null;
            if (d.contenidoCaja) d = d.contenidoCaja;   // de una caja del pedido interesa lo que trae (la insignia ya dice que es una caja)
            if (fotos.TryGetValue(d, out var t) && t) return t;
            if (Event.current != null && Event.current.type != EventType.Repaint || ultimoFotograma == Time.frameCount) return null;
            ultimoFotograma = Time.frameCount;
            return fotos[d] = Hacer(d);
        }

        static Texture2D Hacer(ObjetoDef d)
        {
            var o = Objeto.Crear(d, Sitio);
            o.transform.SetPositionAndRotation(Sitio, Quaternion.identity);
            var b = new Bounds(Sitio, Vector3.zero); bool hay = false;
            foreach (var r in o.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.GetComponent<TextMesh>() || CartelIcono.Es(r)) { r.enabled = false; continue; }
                if (hay) b.Encapsulate(r.bounds); else { b = r.bounds; hay = true; }
            }
            var raiz = new GameObject("Foto de pieza"); raiz.transform.position = b.center;
            Light Foco(Vector3 donde, float fuerza)
            {
                var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(raiz.transform, false);
                l.transform.localPosition = donde; l.type = LightType.Point; l.range = 6; l.intensity = fuerza; l.renderMode = LightRenderMode.ForcePixel;
                return l;
            }
            Foco(new Vector3(-0.8f, 1.5f, -1.3f), 1.8f); Foco(new Vector3(1.4f, 0.6f, -0.8f), 0.9f);
            var cam = new GameObject("Cámara").AddComponent<Camera>(); cam.enabled = false; cam.transform.SetParent(raiz.transform, false);
            // casi de frente si es alta; desde arriba si es plana (RAM, SSD, cable)
            float plana = Mathf.Clamp01(1f - b.size.y / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z)));
            var giro = Quaternion.Euler(Mathf.Lerp(16, 52, plana), 28, 0);
            cam.transform.localPosition = giro * Vector3.back * 2.5f; cam.transform.rotation = giro;
            float medio = 0.01f;
            for (int i = 0; i < 8; i++)
            {
                var e = Quaternion.Inverse(giro) * Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                medio = Mathf.Max(medio, Mathf.Max(Mathf.Abs(e.x), Mathf.Abs(e.y)));
            }
            cam.orthographic = true; cam.orthographicSize = medio * 1.04f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 5;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
            var rt = RenderTexture.GetTemporary(Lado, Lado, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var activa = RenderTexture.active;
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Lado, Lado, TextureFormat.RGBA32, true) { name = "Foto " + d.nombre, hideFlags = HideFlags.DontSave };
            tex.ReadPixels(new Rect(0, 0, Lado, Lado), 0, 0); tex.Apply();
            RenderTexture.active = activa; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
            raiz.SetActive(false); Object.Destroy(raiz);
            o.gameObject.SetActive(false); Object.Destroy(o.gameObject);
            return tex;
        }
    }
}
