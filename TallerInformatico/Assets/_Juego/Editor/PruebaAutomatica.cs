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

        [MenuItem("Taller/Arreglar estaciones en paredes y compilar Linux")]
        public static void ArreglarEstacionesEnParedesYCompilar()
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

            bool tocado = false;
            var imp = Object.FindFirstObjectByType<Impresora>();
            if (imp)
            {
                imp.transform.position = new Vector3(5.6f, 0f, -5.1f);
                imp.frente = Vector3.right;
                Physics.SyncTransforms();
                Debug.Log($"[FixEstaciones] Impresora recolocada en {imp.transform.position}");
                tocado = true;
            }
            foreach (var est in Object.FindObjectsByType<Estacion>(FindObjectsSortMode.None))
            {
                if (!est) continue;
                var bc = est.GetComponent<BoxCollider>();
                if (!bc) continue;
                var sb = bc.bounds;
                foreach (var r in est.GetComponentsInChildren<Renderer>()) sb.Encapsulate(r.bounds);

                bool Choca(Vector3 delta)
                {
                    var hits = Physics.OverlapBox(sb.center + delta, sb.extents * 0.94f, Quaternion.identity);
                    foreach (var h in hits)
                        if (paredes.Contains(h)) return true;
                    return false;
                }

                if (!Choca(Vector3.zero)) continue;
                Debug.Log($"[FixEstaciones] CHOCA: {est.gameObject.name} ({est.GetType().Name}) pos={est.transform.position}");

                // Buscar el desplazamiento mínimo libre en +Z, -Z, +X, -X o diagonales
                Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left,
                    (Vector3.forward + Vector3.right).normalized, (Vector3.forward + Vector3.left).normalized,
                    (Vector3.back + Vector3.right).normalized, (Vector3.back + Vector3.left).normalized };
                bool movida = false;
                for (float dist = 0.2f; dist <= 2.0f && !movida; dist += 0.15f)
                {
                    foreach (var dir in dirs)
                    {
                        var delta = dir * dist;
                        if (!Choca(delta))
                        {
                            est.transform.position += delta;
                            Debug.Log($"[FixEstaciones] MOVIDA {est.gameObject.name} -> {est.transform.position}");
                            movida = true;
                            tocado = true;
                            break;
                        }
                    }
                }
                if (!movida)
                    Debug.LogWarning($"[FixEstaciones] No se encontró sitio libre para {est.gameObject.name}");
            }

            if (tocado)
            {
                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
            }
            CompilarLinux();
        }

        [MenuItem("Taller/Mapa servidores y paredes")]
        public static void MapaServidoresYParedes()
        {
            EditorSceneManager.OpenScene(CreadorEscena.EscenaRuta);
            // Recopilar todos los MeshFilters del escenario (excluyendo Estacion, suelo, techo)
            var mallasPared = new System.Collections.Generic.List<(string nombre, Transform tr, Mesh mesh, Bounds b)>();
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (!mf || !mf.sharedMesh) continue;
                if (mf.GetComponentInParent<Estacion>()) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (!mr || !mr.enabled) continue;
                string n = mf.gameObject.name.ToLowerInvariant();
                if (n.Contains("suelo") || n.Contains("techo") || n.Contains("floor") || n.Contains("ceiling")) continue;
                var b = mr.bounds;
                if (b.size.y < 1.2f) continue;
                mallasPared.Add((mf.gameObject.name, mf.transform, mf.sharedMesh, b));
            }
            Debug.Log($"[MapaParedes] Mallas altas del escenario: {mallasPared.Count}");
            foreach (var m in mallasPared)
                Debug.Log($"[MapaParedes] MALLA: {m.nombre} bounds={m.b.min}..{m.b.max}");

            foreach (var srv in Object.FindObjectsByType<Servidor>(FindObjectsSortMode.None))
            {
                if (!srv) continue;
                var bc = srv.GetComponent<BoxCollider>();
                var sb = bc ? bc.bounds : new Bounds(srv.transform.position + Vector3.up, Vector3.one);
                foreach (var r in srv.GetComponentsInChildren<Renderer>()) sb.Encapsulate(r.bounds);

                // Comprobar si algún triángulo de pared pasa por dentro del AABB del servidor (en Y entre 0.3 y 1.8)
                var sbTest = new Bounds(new Vector3(sb.center.x, 1.05f, sb.center.z), new Vector3(sb.size.x, 1.5f, sb.size.z));
                var toca = new System.Collections.Generic.List<string>();
                foreach (var m in mallasPared)
                {
                    if (!sbTest.Intersects(m.b)) continue;
                    var verts = m.mesh.vertices;
                    var tris = m.mesh.triangles;
                    bool hit = false;
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        var v0 = m.tr.TransformPoint(verts[tris[i]]);
                        var v1 = m.tr.TransformPoint(verts[tris[i + 1]]);
                        var v2 = m.tr.TransformPoint(verts[tris[i + 2]]);
                        // AABB del triángulo
                        var tmin = Vector3.Min(v0, Vector3.Min(v1, v2));
                        var tmax = Vector3.Max(v0, Vector3.Max(v1, v2));
                        if (tmax.x < sbTest.min.x || tmin.x > sbTest.max.x) continue;
                        if (tmax.y < sbTest.min.y || tmin.y > sbTest.max.y) continue;
                        if (tmax.z < sbTest.min.z || tmin.z > sbTest.max.z) continue;
                        // Cortar triángulo con plano horizontal y = 1.0f y comprobar intersección con el rectángulo XZ del servidor
                        var seg = new System.Collections.Generic.List<Vector2>(2);
                        Vector3[] tri = { v0, v1, v2 };
                        for (int e = 0; e < 3; e++)
                        {
                            var a = tri[e]; var b = tri[(e + 1) % 3];
                            if ((a.y <= 1.0f && b.y >= 1.0f) || (b.y <= 1.0f && a.y >= 1.0f))
                            {
                                float dy = b.y - a.y;
                                float t = Mathf.Abs(dy) > 1e-5f ? (1.0f - a.y) / dy : 0.5f;
                                var p = Vector3.Lerp(a, b, Mathf.Clamp01(t));
                                seg.Add(new Vector2(p.x, p.z));
                            }
                        }
                        if (seg.Count >= 2)
                        {
                            var p0 = seg[0]; var p1 = seg[1];
                            for (int s = 0; s <= 16; s++)
                            {
                                var q = Vector2.Lerp(p0, p1, s / 16f);
                                if (q.x >= sbTest.min.x && q.x <= sbTest.max.x && q.y >= sbTest.min.z && q.y <= sbTest.max.z)
                                { hit = true; break; }
                            }
                        }
                        if (hit) break;
                    }
                    if (hit) toca.Add(m.nombre);
                }
                if (toca.Count > 0)
                    Debug.Log($"[MapaParedes] CHOCA: {srv.gameObject.name} ({srv.nombreServidor}, tipo={srv.tipo}) pos={srv.transform.position} bounds={sb.min}..{sb.max} con [{string.Join(", ", toca)}]");
            }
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
