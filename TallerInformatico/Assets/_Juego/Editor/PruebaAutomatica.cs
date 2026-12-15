#if UNITY_EDITOR
using System.IO;
using UnityEditor.Build.Reporting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TallerInformatico.Editor
{
    /// <summary>
    /// Lanza la prueba automática: abre la escena, entra en Play y añade PruebaPartida.
    /// Menú: Taller > Prueba automática. También se lanza si aparece el archivo Temp/ejecutar_prueba_taller
    /// (para poder pedirla desde fuera de Unity). Temp/parar_prueba_taller sale de Play y Temp/refrescar_taller recarga los scripts.
    /// </summary>
    [InitializeOnLoad]
    public static class PruebaAutomatica
    {
        const string Disparador = "Temp/ejecutar_prueba_taller";
        const string Parar = "Temp/parar_prueba_taller";
        const string Refrescar = "Temp/refrescar_taller";
        const string Clave = "Taller.pruebaPendiente";
        const string DisparadorRed = "Temp/ejecutar_prueba_red";
        const string DisparadorCompilar = "Temp/compilar_taller";
        const string ClaveRed = "Taller.pruebaRedPendiente";
        public const string ResultadoCompilar = "Temp/resultado_compilacion.txt";

        static PruebaAutomatica()
        {
            EditorApplication.update += Vigilar;
            EditorApplication.playModeStateChanged += cambio =>
            {
                if (cambio == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Clave, false))
                {
                    SessionState.SetBool(Clave, false);
                    new GameObject("Prueba automática").AddComponent<PruebaPartida>();
                }
                if (cambio == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ClaveRed, false))
                {
                    SessionState.SetBool(ClaveRed, false);
                    new GameObject("Prueba de red").AddComponent<PruebaRed>();
                }
            };
        }

        static void Vigilar()
        {
            if (File.Exists(Parar))
            {
                File.Delete(Parar);
                if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (File.Exists(Refrescar)) { File.Delete(Refrescar); AssetDatabase.Refresh(); return; }   // recompila aunque Unity no tenga el foco
            if (File.Exists(DisparadorCompilar)) { File.Delete(DisparadorCompilar); Compilar(); return; }
            if (File.Exists(DisparadorRed)) { File.Delete(DisparadorRed); LanzarRed(); return; }
            if (!File.Exists(Disparador)) return;
            File.Delete(Disparador);
            Lanzar();
        }

        /// <summary>Compila el juego para Windows en Build/ (lo usa la prueba de red como segundo jugador).</summary>
        [MenuItem("Taller/Compilar para Windows")]
        public static void Compilar()
        {
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            var opciones = new BuildPlayerOptions
            {
                scenes = new[] { CreadorEscena.EscenaRuta },
                locationPathName = PruebaRed.Ejecutable,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var informe = BuildPipeline.BuildPlayer(opciones);
            var s = informe.summary;
            File.WriteAllText(ResultadoCompilar, $"{s.result} · {s.totalErrors} errores · {s.totalWarnings} avisos · {s.totalSize / (1024 * 1024)} MB · {s.totalTime.TotalSeconds:0} s");
            Debug.Log("[Taller] Compilación: " + s.result);
        }

        /// <summary>Compila el juego nativo para Linux (x86_64) en Build/TallerInformatico.x86_64.</summary>
        [MenuItem("Taller/Compilar para Linux")]
        public static void CompilarLinux()
        {
            Directory.CreateDirectory("Build");
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            var opciones = new BuildPlayerOptions
            {
                scenes = new[] { CreadorEscena.EscenaRuta },
                locationPathName = "Build/TallerInformatico.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None,
            };
            var informe = BuildPipeline.BuildPlayer(opciones);
            var s = informe.summary;
            File.WriteAllText(ResultadoCompilar, $"{s.result} · {s.totalErrors} errores · {s.totalWarnings} avisos · {s.totalSize / (1024 * 1024)} MB · {s.totalTime.TotalSeconds:0} s");
            Debug.Log("[Taller] Compilación Linux: " + s.result);
        }

        [MenuItem("Taller/Prueba de red (necesita compilar antes)")]
        public static void LanzarRed()
        {
            if (File.Exists(PruebaRed.ResultadoAnfitrion)) File.Delete(PruebaRed.ResultadoAnfitrion);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(CreadorEscena.EscenaRuta);
            PlayerSettings.runInBackground = true;
            SessionState.SetBool(ClaveRed, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Taller/Quitar servidores en paredes y compilar Linux")]
        public static void QuitarServidoresEnParedesYCompilar()
        {
            var escena = EditorSceneManager.OpenScene(CreadorEscena.EscenaRuta);
            var paredes = new System.Collections.Generic.List<Collider>();
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (!c || !c.enabled) continue;
                if (c.GetComponentInParent<Estacion>()) continue;
                string n = c.gameObject.name.ToLowerInvariant();
                if (n.Contains("suelo") || n.Contains("techo") || n.Contains("floor") || n.Contains("ceiling")) continue;
                if (c.bounds.size.y < 1.2f) continue;
                paredes.Add(c);
            }

            var aBorrar = new System.Collections.Generic.List<GameObject>();
            foreach (var srv in Object.FindObjectsByType<Servidor>(FindObjectsSortMode.None))
            {
                if (!srv || srv.tipo != TipoDispositivo.Servidor) continue;
                var bc = srv.GetComponent<BoxCollider>();
                if (!bc) continue;
                var sb = bc.bounds;
                foreach (var r in srv.GetComponentsInChildren<Renderer>()) sb.Encapsulate(r.bounds);

                bool atraviesa = false;
                var hits = Physics.OverlapBox(sb.center, sb.extents * 0.94f, Quaternion.identity);
                foreach (var h in hits)
                    if (paredes.Contains(h)) { atraviesa = true; break; }

                if (atraviesa)
                {
                    Debug.Log($"[QuitarParedes] Eliminando {srv.gameObject.name} ({srv.nombreServidor}) en {srv.transform.position}");
                    aBorrar.Add(srv.gameObject);
                }
            }

            foreach (var go in aBorrar) Object.DestroyImmediate(go);
            if (aBorrar.Count > 0)
            {
                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                Debug.Log($"[QuitarParedes] Guardada escena sin {aBorrar.Count} servidores.");
            }
            CompilarLinux();
        }

        [MenuItem("Taller/Prueba automática")]
        public static void Lanzar()
        {
            if (File.Exists(PruebaPartida.Resultado)) File.Delete(PruebaPartida.Resultado);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(CreadorEscena.EscenaRuta);
            PlayerSettings.runInBackground = true;   // que siga aunque Unity no tenga el foco
            SessionState.SetBool(Clave, true);
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
