#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TallerInformatico.Editor
{
    /// <summary>Hace las fotos de las fichas de la tienda (Resources/Cosmeticos/Fotos) con los personajes del juego. Hay que repetirlas si cambia una skin, un accesorio o un baile.</summary>
    public static class FotosTienda
    {
        const string Carpeta = "Assets/_Juego/Resources/Cosmeticos/Fotos";
        const int Capa = 31, Lado = 256;
        static readonly string[] Gente = { "Raul", "Albert2", "Lisboa", "Clement", "JoanRamon" };
        static readonly Vector3 Lugar = new Vector3(1000, 0, 1000);

        /// <summary>Personajes (con sus bailes y sus anclas) y fotos, todo seguido.</summary>
        public static void PersonajesYFotos() { CreadorEscena.PrepararPersonajesSueltos(); Hacer(); }

        [MenuItem("Taller/Fotos de la tienda")]
        public static void Hacer()
        {
            Directory.CreateDirectory(Carpeta);
            var antes = (RenderSettings.ambientMode, RenderSettings.ambientLight);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.46f, 0.47f, 0.50f);
            var estudio = new GameObject("Estudio");
            var cam = new GameObject("Cámara").AddComponent<Camera>(); cam.transform.SetParent(estudio.transform);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.fieldOfView = 24; cam.nearClipPlane = 0.1f; cam.farClipPlane = 20; cam.cullingMask = 1 << Capa;
            foreach (var (fuerza, giro) in new[] { (1.05f, new Vector3(38, 150, 0)), (0.5f, new Vector3(20, -60, 0)) })
            { var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(estudio.transform); l.type = LightType.Directional; l.intensity = fuerza; l.cullingMask = 1 << Capa; l.transform.rotation = Quaternion.Euler(giro); }
            var rt = new RenderTexture(Lado, Lado, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt;
            var rutas = new List<string>();
            try
            {
                foreach (var a in Cosmeticos.Catalogo)
                    if (a.tipo != Cosmeticos.Tipo.Titulo && a.tipo != Cosmeticos.Tipo.Baile) rutas.Add(Una(cam, rt, a.clave, a.tipo, a.numero, 0));
                for (int b = 1; b <= Bailes.Cantidad; b++) rutas.Add(Una(cam, rt, b <= Bailes.Gratis ? "baile_" + b : Cosmeticos.Buscar(Cosmeticos.Tipo.Baile, b).clave, Cosmeticos.Tipo.Baile, b, b));
            }
            finally { Object.DestroyImmediate(estudio); rt.Release(); (RenderSettings.ambientMode, RenderSettings.ambientLight) = antes; }
            AssetDatabase.Refresh();
            foreach (var ruta in rutas.Where(x => x != null))
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
                if (imp.textureType == TextureImporterType.GUI && !imp.mipmapEnabled) continue;
                imp.textureType = TextureImporterType.GUI; imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.maxTextureSize = Lado; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
            }
            Debug.Log($"[Taller] Fotos de la tienda: {rutas.Count(x => x != null)}");
        }

        static string Una(Camera cam, RenderTexture rt, string clave, Cosmeticos.Tipo tipo, int numero, int baile)
        {
            string quien = Gente[numero % Gente.Length];
            var clip = Clip(quien, baile > 0 ? Bailes.Clips[baile - 1] : tipo == Cosmeticos.Tipo.Estela ? "Correr" : "Quieto");
            if (!clip) { Debug.LogWarning($"[Taller] Sin foto de {clave}: {quien} no tiene ese clip"); return null; }
            var go = Object.Instantiate(Resources.Load<GameObject>("Personajes/" + quien), Lugar, Quaternion.identity);
            var materiales = new List<Material>(); var temporales = new List<Object>();
            ColorJugador.PrepararMateriales(go, materiales);
            foreach (var m in materiales) m.SetColor("_ColorJugador", ColorJugador.Colores[numero % ColorJugador.Colores.Length]);
            if (tipo != Cosmeticos.Tipo.Baile) Vestidor.Vestir(go, new Aspecto().Con(tipo, numero), new List<GameObject>());
            clip.SampleAnimation(go, clip.length * (baile > 0 ? 0.32f : 0.2f));
            // fuera del juego la piel no se recalcula sola: se cuece la postura en una malla suelta
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var malla = new Mesh(); r.BakeMesh(malla, true); var uv = new List<Vector4>();
                for (int k = 2; k < 4; k++) { r.sharedMesh.GetUVs(k, uv); if (uv.Count == malla.vertexCount) malla.SetUVs(k, uv); }
                var g = new GameObject("Malla"); g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale; g.transform.SetParent(go.transform, true);
                g.AddComponent<MeshFilter>().sharedMesh = malla; g.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials; r.enabled = false; temporales.Add(malla);
            }
            if (tipo == Cosmeticos.Tipo.Estela) { var ps = Estelas.Crear(go.transform, numero, true); if (ps) ps.Simulate(1.6f, true, true); }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Capa;

            var (alto, lejos, angulo) = tipo switch
            {
                Cosmeticos.Tipo.Cabeza => (1.57f, 2.05f, 24f), Cosmeticos.Tipo.Cara => (1.46f, 1.6f, 22f), Cosmeticos.Tipo.Espalda => (1.10f, 3.3f, 205f),
                Cosmeticos.Tipo.Estela => (0.80f, 4.9f, 230f), Cosmeticos.Tipo.Baile => (0.84f, 4.7f, 12f), _ => (0.80f, 4.2f, 22f),
            };
            var p = Lugar + Vector3.up * alto;
            cam.transform.position = p + Quaternion.Euler(-6, angulo, 0) * Vector3.forward * lejos; cam.transform.LookAt(p); cam.Render();
            var lee = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false);
            RenderTexture.active = rt; lee.ReadPixels(new Rect(0, 0, Lado, Lado), 0, 0); lee.Apply(); RenderTexture.active = null;
            string ruta = $"{Carpeta}/{clave}.png"; File.WriteAllBytes(ruta, lee.EncodeToPNG());
            Object.DestroyImmediate(lee); Object.DestroyImmediate(go); foreach (var o in temporales) Object.DestroyImmediate(o); foreach (var m in materiales) Object.DestroyImmediate(m);
            return ruta;
        }

        static AnimationClip Clip(string quien, string nombre)
        {
            foreach (var f in new[] { $"{quien}.fbx", $"{quien}_tienda.fbx" })
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"Assets/_Juego/Modelos/{quien}/{f}")) if (o is AnimationClip c && c.name == nombre) return c;
            return null;
        }
    }
}
#endif
