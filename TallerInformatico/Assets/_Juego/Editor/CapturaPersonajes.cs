#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TallerInformatico.Editor
{
    /// <summary>
    /// Fotografía cada animación de cada personaje tal como la reproduce Unity (con su Avatar humanoide),
    /// sin entrar en Play. Sirve para ver fallos de retargeting o de pesos. Deja Temp/capturas_[personaje].png.
    /// Menú: Taller/Capturas de personajes (o el archivo Temp/capturar_personajes).
    /// </summary>
    [InitializeOnLoad]
    public static class CapturaPersonajes
    {
        const string Disparo = "Temp/capturar_personajes";
        static CapturaPersonajes()
        {
            EditorApplication.update += () =>
            {
                if (!File.Exists(Disparo) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                File.Delete(Disparo);
                Capturar();
            };
            // fotos dentro del juego (Play): Temp/capturar_juego -> entra en Play, CapturaJuego hace las fotos y se sale
            EditorApplication.update += () =>
            {
                if (File.Exists("Temp/capturar_juego") && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling)
                {
                    File.Delete("Temp/capturar_juego");
                    if (File.Exists(CapturaJuego.Listo)) File.Delete(CapturaJuego.Listo);
                    File.WriteAllText(CapturaJuego.Activo, "1");
                    EditorApplication.isPlaying = true;
                }
                if (EditorApplication.isPlaying && File.Exists(CapturaJuego.Activo) && File.Exists(CapturaJuego.Listo))
                {
                    File.Delete(CapturaJuego.Activo);
                    EditorApplication.isPlaying = false;
                }
            };
        }

        [MenuItem("Taller/Capturas de personajes")]
        public static void Capturar()
        {
            var informe = new System.Text.StringBuilder();
            foreach (var nombre in Personajes.Nombres)
            {
                string fbx = $"Assets/_Juego/Modelos/{nombre}/{nombre}.fbx";
                var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (!modelo) { informe.AppendLine("no encuentro " + fbx); continue; }
                var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).OrderBy(c => c.name).ToList();
                var go = (GameObject)Object.Instantiate(modelo, new Vector3(1000, 0, 1000), Quaternion.identity);
                go.hideFlags = HideFlags.DontSave;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Juego/Modelos/{nombre}/{nombre}_color.png");
                var mat = new Material(Shader.Find("Standard")) { mainTexture = tex };
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                anim.applyRootMotion = false;
                const int Capa = 31;   // el modelo y su luz en una capa propia: la cámara no ve la sala
                foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Capa;
                informe.AppendLine($"{nombre}: avatar {(anim.avatar ? anim.avatar.isValid + " humano " + anim.avatar.isHuman : "NINGUNO")}, {clips.Count} clips");

                var cam = new GameObject("cam captura") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.14f, 0.2f);
                cam.fieldOfView = 40; cam.nearClipPlane = 0.1f; cam.farClipPlane = 20; cam.cullingMask = 1 << Capa;
                var luz = new GameObject("luz captura") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                luz.type = LightType.Point; luz.range = 8; luz.intensity = 2; luz.cullingMask = 1 << Capa; luz.transform.position = go.transform.position + new Vector3(1.5f, 2.5f, 2.5f);
                const int an = 220, al = 280, cols = 5;
                var rt = new RenderTexture(an, al, 24);
                cam.targetTexture = rt;
                var hoja = new Texture2D(an * cols, al * clips.Count, TextureFormat.RGB24, false);
                var lectura = new Texture2D(an, al, TextureFormat.RGB24, false);
                for (int i = 0; i < clips.Count; i++)
                {
                    var c = clips[i];
                    for (int k = 0; k < cols; k++)
                    {
                        float t = c.length * k / cols;
                        // el sistema de animación de verdad (con el Avatar), evaluado a mano en el tiempo t
                        var grafo = PlayableGraph.Create("captura");
                        var salida = AnimationPlayableOutput.Create(grafo, "salida", anim);
                        var pc = AnimationClipPlayable.Create(grafo, c);
                        pc.SetApplyFootIK(false);
                        salida.SetSourcePlayable(pc);
                        anim.Rebind();
                        AnimationMode.StartAnimationMode();
                        AnimationMode.BeginSampling();
                        AnimationMode.SamplePlayableGraph(grafo, 0, t);   // así lo previsualiza el propio editor (con el Avatar)
                        AnimationMode.EndSampling();
                        go.transform.SetPositionAndRotation(new Vector3(1000, 0, 1000), Quaternion.identity);
                        var centro = go.transform.position + Vector3.up * 0.85f;
                        cam.transform.position = centro + new Vector3(1.6f, 0.35f, 2.4f) * 1.25f;
                        cam.transform.LookAt(centro);
                        cam.Render();
                        RenderTexture.active = rt;
                        lectura.ReadPixels(new Rect(0, 0, an, al), 0, 0); lectura.Apply();
                        RenderTexture.active = null;
                        hoja.SetPixels(k * an, (clips.Count - 1 - i) * al, an, al, lectura.GetPixels());
                        AnimationMode.StopAnimationMode();
                        grafo.Destroy();
                    }
                    informe.AppendLine($"  fila {i + 1}: {c.name} ({c.length:0.00} s, bucle {c.isLooping})");
                }
                hoja.Apply();
                File.WriteAllBytes($"Temp/capturas_{nombre}.png", hoja.EncodeToPNG());
                Object.DestroyImmediate(go); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(luz.gameObject);
                rt.Release();
            }
            File.WriteAllText("Temp/capturas_personajes.txt", informe.ToString());
            Debug.Log("[Taller] Capturas de personajes listas en Temp/\n" + informe);
        }
    }
}
#endif
