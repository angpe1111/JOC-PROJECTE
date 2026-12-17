using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TallerInformatico.Editor
{
    /// <summary>
    /// Fotos del mapa sin darle a Play: una planta entera desde arriba y una por sala con el ángulo del juego.
    /// Se lanza con el menú Taller/Capturas del mapa o creando el archivo Temp/capturar_mapa
    /// (deja las fotos en Temp/mapa_*.png y un resumen en Temp/resultado_mapa.txt).
    /// </summary>
    [InitializeOnLoad]
    static class CapturaMapa
    {
        const string Disparador = "Temp/capturar_mapa";
        static double siguiente;

        static CapturaMapa() { EditorApplication.update += Mirar; }

        static void Mirar()
        {
            if (EditorApplication.timeSinceStartup < siguiente) return;
            siguiente = EditorApplication.timeSinceStartup + 1.5;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (File.Exists("Temp/crear_escena")) { File.Delete("Temp/crear_escena"); CreadorEscena.Crear(); File.WriteAllText("Temp/escena_creada.txt", "ok"); return; }
            if (File.Exists("Temp/analizar_tapas")) { File.Delete("Temp/analizar_tapas"); AnalizarTapas(); return; }
            if (File.Exists("Temp/listar_aula")) { File.Delete("Temp/listar_aula"); Listar(); return; }
            if (File.Exists("Temp/capturar_cerca")) { File.Delete("Temp/capturar_cerca"); Cerca(); return; }
            if (File.Exists("Temp/reimportar_props")) { File.Delete("Temp/reimportar_props"); foreach (var f in Directory.GetFiles("Assets/_Juego/Resources/ModelosEscenario", "*.fbx")) AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate); File.WriteAllText("Temp/props_reimportados.txt", "ok"); return; }
            if (!File.Exists(Disparador)) return;
            var etiqueta = File.ReadAllText(Disparador).Trim();
            File.Delete(Disparador);
            Capturar(string.IsNullOrEmpty(etiqueta) ? "antes" : etiqueta);
        }

        [MenuItem("Taller/Capturas del mapa")]
        static void Menu() => Capturar("manual");
        /// <summary>Para lanzarlo sin ventana: Unity -batchmode -executeMethod TallerInformatico.Editor.CapturaMapa.EnSegundoPlano</summary>
        public static void EnSegundoPlano() => Capturar("fondo");

        static void Capturar(string etiqueta)
        {
            var log = new System.Text.StringBuilder();
            EditorSceneManager.OpenScene("Assets/_Juego/Escenas/Taller.unity");
            var aula = GameObject.Find("Aula");
            Bounds b = new Bounds(Vector3.zero, new Vector3(30, 4, 20));
            if (aula)
            {
                var rs = aula.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); }
            }
            log.AppendLine($"Aula: {b.min} .. {b.max}");
            // cuántas cosas hay (para comparar antes/después)
            int rend = 0, tex = 0, luces = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)) { if (r.enabled) rend++; }
            foreach (var t in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Exclude)) tex++;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.enabled) luces++;
            log.AppendLine($"Renderers {rend} · Textos 3D {tex} · Luces {luces}");

            var go = new GameObject("Cámara de captura");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
            var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;

            // planta entera, desde arriba
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(b.extents.z, b.extents.x / (16f / 9f)) * 1.04f;
            go.transform.SetPositionAndRotation(new Vector3(b.center.x, b.max.y + 20, b.center.z), Quaternion.Euler(90, 0, 0));
            Guardar(cam, rt, $"Temp/mapa_{etiqueta}_planta.png");

            // cada cuarto de la planta con el ángulo del juego (cámara cenital a ~14 m, 55°)
            cam.orthographic = false; cam.fieldOfView = 50;
            var sitios = new (string, Vector3)[]
            {
                ("noroeste", new Vector3(b.center.x - b.extents.x * 0.5f, 0, b.center.z + b.extents.z * 0.45f)),
                ("noreste",  new Vector3(b.center.x + b.extents.x * 0.5f, 0, b.center.z + b.extents.z * 0.45f)),
                ("suroeste", new Vector3(b.center.x - b.extents.x * 0.5f, 0, b.center.z - b.extents.z * 0.45f)),
                ("sureste",  new Vector3(b.center.x + b.extents.x * 0.5f, 0, b.center.z - b.extents.z * 0.45f)),
                ("centro",   new Vector3(b.center.x, 0, b.center.z)),
            };
            foreach (var (n, p) in sitios)
            {
                var rot = Quaternion.Euler(55, 0, 0);
                go.transform.SetPositionAndRotation(p - rot * Vector3.forward * 14f, rot);
                Guardar(cam, rt, $"Temp/mapa_{etiqueta}_{n}.png");
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(go);
            rt.Release();
            File.WriteAllText("Temp/resultado_mapa.txt", log.ToString());
        }

        /// <summary>Lista lo que trae el modelo del aula: piezas agrupadas por nombre y sus materiales.</summary>
        static void Listar()
        {
            EditorSceneManager.OpenScene("Assets/_Juego/Escenas/Taller.unity");
            var sb = new System.Text.StringBuilder();
            var aula = GameObject.Find("Suelo/Aula");
            if (!aula) { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == "Aula") { aula = t.gameObject; break; } }
            if (!aula) { File.WriteAllText("Temp/lista_aula.txt", "no hay Aula"); return; }
            var grupos = new System.Collections.Generic.SortedDictionary<string, (int n, string mats, Bounds b, int tris)>();
            foreach (var r in aula.GetComponentsInChildren<Renderer>(true))
            {
                var n = r.gameObject.name; int k = n.LastIndexOf('.'); if (k > 0 && int.TryParse(n.Substring(k + 1), out _)) n = n.Substring(0, k);
                string mats = string.Join(",", System.Array.ConvertAll(r.sharedMaterials, m => m ? m.name + (m.mainTexture ? "[tex]" : "") : "-"));
                var mf = r.GetComponent<MeshFilter>(); int tris = mf && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : 0;
                if (grupos.TryGetValue(n, out var g)) { g.b.Encapsulate(r.bounds); grupos[n] = (g.n + 1, g.mats, g.b, g.tris + tris); }
                else grupos[n] = (1, mats, r.bounds, tris);
            }
            foreach (var kv in grupos) sb.AppendLine($"{kv.Value.n,3}x {kv.Key,-34} tris {kv.Value.tris,7}  {kv.Value.b.center:F1} tam {kv.Value.b.size:F1}  {kv.Value.mats}");
            var luz = Object.FindAnyObjectByType<Light>();
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) sb.AppendLine($"LUZ {l.name} {l.type} int {l.intensity} rot {l.transform.eulerAngles} sombras {l.shadows}");
            File.WriteAllText("Temp/lista_aula.txt", sb.ToString());
        }

        // ---------------------------------------------------------------- qué tapa a qué
        const float Inclinacion = 60f, Distancia = 20f, RadioRecorte = 2.2f, RadioEstacion = 1.3f;
        static readonly Vector4[] huecos = new Vector4[16];
        static int numHuecos;
        static bool conHuecos;

        static Vector3 Camara(Vector3 jugador) { var rot = Quaternion.Euler(Inclinacion, 0, 0); return jugador + Vector3.up * 0.9f - rot * Vector3.forward * Distancia; }

        static float DistLinea(Vector3 p, Vector3 a, Vector3 b, out float t)
        {
            var d = b - a; t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude);
            return Vector3.Distance(p, a + d * t);
        }

        /// <summary>¿Este golpe del rayo se ve en el juego? Las paredes se recortan alrededor del jugador y los muebles altos
        /// (Ocultable) se ocultan si están en la línea cámara-jugador: eso no cuenta como tapar.</summary>
        static bool TapaDeVerdad(RaycastHit h, Vector3 cam, Vector3 jugador)
        {
            var objetivo = jugador + Vector3.up * 0.9f;
            float dist = DistLinea(h.point, cam, objetivo, out float t);
            string n = h.collider.name;
            bool pared = n.StartsWith("colision_paredes") || n == "Pared";
            if (pared && t <= 0.97f && dist < RadioRecorte * 0.75f && h.point.y > 0.25f) return false;   // recortada
            if (pared && conHuecos && h.point.y > 0.25f)
                for (int i = 0; i < numHuecos; i++)
                    if (DistLinea(h.point, cam, huecos[i], out float th) < RadioEstacion * 0.75f && th <= 0.97f) return false;   // hueco de estación
            var oc = h.collider.GetComponentInParent<TallerInformatico.Ocultable>();
            if (oc)
                foreach (var alto in new[] { 0.3f, 1.0f, 1.6f })
                    if (DistLinea(h.point, cam, jugador + Vector3.up * alto, out _) < 0.35f + 0.6f) return false;   // se oculta
            return true;
        }

        static string Quien(Collider c)
        {
            if (c.name.StartsWith("colision_paredes")) return "PARED del aula";
            var e = c.GetComponentInParent<TallerInformatico.Estacion>();
            return e ? e.name : c.name;
        }

        static void AnalizarTapas()
        {
            EditorSceneManager.OpenScene("Assets/_Juego/Escenas/Taller.unity");
            Physics.SyncTransforms();
            conHuecos = File.Exists("Temp/con_huecos");
            numHuecos = conHuecos ? TallerInformatico.RecortePared.BuscarTapadas(Inclinacion, huecos) : 0;
            Shader.SetGlobalVectorArray("_PuntosVer", huecos);
            Shader.SetGlobalFloat("_NumPuntosVer", numHuecos);
            Shader.SetGlobalFloat("_RadioPuntoVer", RadioEstacion);
            var est = new System.Collections.Generic.List<TallerInformatico.Estacion>();
            foreach (var e in Object.FindObjectsByType<TallerInformatico.Estacion>(FindObjectsInactive.Exclude))
                if (e.GetComponent<Collider>()) est.Add(e);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(conHuecos ? $"CON huecos en {numHuecos} estaciones tapadas" : "SIN huecos (como antes)");
            var peores = new System.Collections.Generic.List<(float, string, Vector3, Vector3)>();
            var culpables = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var objetivo in est)
            {
                var col = objetivo.GetComponent<Collider>();
                var b = col.bounds;
                var punto = new Vector3(b.center.x, b.max.y - 0.05f, b.center.z);
                int vistas = 0, tapadas = 0; string porQue = ""; Vector3 peorJ = Vector3.zero;
                // el jugador usando cualquier estación a menos de 6 m (incluida esta)
                foreach (var desde in est)
                {
                    var j = desde.PuntoDeUso; j.y = 0;
                    var dxz = j - objetivo.transform.position; dxz.y = 0;
                    if (dxz.magnitude > 6f) continue;
                    vistas++;
                    var cam = Camara(j);
                    var dir = punto - cam;
                    var hits = Physics.RaycastAll(cam, dir.normalized, dir.magnitude - 0.02f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var h in hits)
                    {
                        if (h.collider == col || h.collider.transform.IsChildOf(objetivo.transform)) continue;
                        if (h.point.y < 0.02f) continue;   // suelo
                        if (!TapaDeVerdad(h, cam, j)) continue;
                        tapadas++; var q = Quien(h.collider); porQue = q; peorJ = j;
                        culpables[q] = (culpables.TryGetValue(q, out var c) ? c : 0) + 1;
                        break;
                    }
                }
                if (vistas == 0) continue;
                float frac = tapadas / (float)vistas;
                sb.AppendLine($"{frac * 100,5:0}% tapada ({tapadas}/{vistas})  {objetivo.name,-28} {objetivo.transform.position:F1}  {(tapadas > 0 ? "por " + porQue : "")}");
                if (tapadas > 0) peores.Add((frac, objetivo.name, objetivo.transform.position, peorJ));
            }
            sb.AppendLine(); sb.AppendLine("QUIÉN TAPA MÁS:");
            foreach (var kv in System.Linq.Enumerable.OrderByDescending(culpables, k => k.Value)) sb.AppendLine($"{kv.Value,4}  {kv.Key}");
            File.WriteAllText("Temp/tapas.txt", sb.ToString());
            if (conHuecos)
            {
                // las mismas fotos de antes, para comparar
                peores.Clear();
                foreach (var (nombre, jx, jz) in new[] { ("taller", -10.0f, -2.3f), ("extintor", 5.8f, 4.6f), ("patito", -5.6f, -4.0f), ("sw4", 9.4f, 1.8f), ("cuadro", 9.4f, 1.8f), ("papelera", -2.3f, -7.8f) })
                    peores.Add((1, nombre, Vector3.zero, new Vector3(jx, 0, jz)));
            }

            // fotos de los 6 peores casos, con la cámara del juego y el recorte puesto
            peores.Sort((x, y) => y.Item1.CompareTo(x.Item1));
            var go = new GameObject("Cámara de captura"); var cm = go.AddComponent<Camera>();
            cm.fieldOfView = 40; cm.nearClipPlane = 0.3f; cm.farClipPlane = 200; cm.clearFlags = CameraClearFlags.SolidColor; cm.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 4 }; cm.targetTexture = rt;
            Shader.SetGlobalFloat("_RadioRecorte", RadioRecorte);
            var marca = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.DestroyImmediate(marca.GetComponent<Collider>());
            marca.name = "Jugador (marca)"; marca.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(1f, 0.3f, 0.8f) };
            for (int i = 0; i < Mathf.Min(6, peores.Count); i++)
            {
                var (_, n, pos, j) = peores[i];
                marca.transform.position = j + Vector3.up * 0.9f;
                Shader.SetGlobalVector("_Recorte0", new Vector4(j.x, j.y, j.z, 1));
                var c = Camara(j); go.transform.SetPositionAndRotation(c, Quaternion.Euler(Inclinacion, 0, 0));
                Guardar(cm, rt, conHuecos ? $"Temp/tapa_{i}_despues.png" : $"Temp/tapa_{i}.png");
                File.AppendAllText("Temp/tapas.txt", $"tapa_{i}.png: {n} en {pos:F1}, jugador en {j:F1}\n");
            }
            Shader.SetGlobalVector("_Recorte0", Vector4.zero);
            cm.targetTexture = null; Object.DestroyImmediate(go); Object.DestroyImmediate(marca); rt.Release();
        }

        /// <summary>Fotos de cerca (Temp/cerca_*.png) para ver hacia dónde mira cada mueble: el mostrador de soporte
        /// y un carrito de prueba. La flecha roja marca el +Z local (el "frente" de la estación); la azul, por dónde se usa.</summary>
        static void Cerca()
        {
            var cosas = new System.Collections.Generic.List<(string nombre, Transform t)>();
            var mostr = GameObject.Find("Modelo Prop_Mostrador");
            if (mostr) cosas.Add(("mostrador", mostr.transform.parent));
            var carro = new GameObject("Carrito de prueba");
            carro.transform.position = new Vector3(-1.6f, 0, 0.4f);   // en el pasillo, sin nada alrededor
            TallerInformatico.Carrito.ConstruirVisual(carro.transform);
            cosas.Add(("carrito", carro.transform));
            var marcas = new System.Collections.Generic.List<GameObject>();
            var cam = new GameObject("Cámara cerca").AddComponent<Camera>();
            cam.fieldOfView = 45;
            var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var log = new System.Text.StringBuilder();
            foreach (var (nombre, t) in cosas)
            {
                var flecha = GameObject.CreatePrimitive(PrimitiveType.Cube);
                flecha.transform.SetParent(t, false); flecha.transform.localPosition = new Vector3(0, 0.05f, 1.0f); flecha.transform.localScale = new Vector3(0.12f, 0.1f, 0.5f);
                flecha.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = Color.red };
                marcas.Add(flecha);
                var est = t.GetComponent<TallerInformatico.Estacion>();
                if (est)
                {
                    var uso = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    uso.transform.position = t.position + est.frente.normalized * 1.0f + Vector3.up * 0.1f; uso.transform.localScale = Vector3.one * 0.2f;
                    uso.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = Color.blue };
                    marcas.Add(uso);
                    log.AppendLine($"{nombre}: frente {est.frente} rotY {t.eulerAngles.y:0}");
                }
                int i = 0;
                foreach (var dir in new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back })
                {
                    cam.transform.position = t.position + dir * 2.6f + Vector3.up * 1.8f;
                    cam.transform.LookAt(t.position + Vector3.up * 0.5f);
                    Guardar(cam, rt, $"Temp/cerca_{nombre}_{i++}.png");
                }
            }
            foreach (var m in marcas) Object.DestroyImmediate(m);
            Object.DestroyImmediate(carro);
            Object.DestroyImmediate(cam.gameObject); rt.Release();
            File.WriteAllText("Temp/resultado_cerca.txt", log.ToString());
        }

        static void Guardar(Camera cam, RenderTexture rt, string ruta)
        {
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tx = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tx.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tx.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(ruta, tx.EncodeToPNG());
            Object.DestroyImmediate(tx);
        }
    }
}
