using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// El equipo de rodaje de las cinemáticas de Recursos Rumanos: los planos, los focos, el cielo de cada decorado,
    /// los personajes copiados y sus manos. Todo ocurre en cada ordenador por su cuenta; al acabar se deja la sala como estaba.
    /// </summary>
    public partial class RecursosRumanos
    {
        // ------------------------------------------------------------------ planos
        const float Franja = 0.115f, Util = 1 - 2 * Franja;   // lo que tapan las franjas negras

        /// <summary>Un plano: dónde está la cámara, a qué mira y cuántos metros de alto se ven ahí sin contar las franjas (de ahí sale la lente).</summary>
        struct Plano
        {
            public Vector3 p, m; public float fov, foco, apertura, enMano, ladeo;
            public Plano(Vector3 desde, Vector3 hacia, float alto, float desenfoque = 0, float mano = 0.6f, float giro = 0)
            {
                p = desde; m = hacia; foco = Mathf.Max(0.2f, Vector3.Distance(desde, hacia));
                fov = Mathf.Clamp(2 * Mathf.Atan(alto / (2 * foco * Util)) * Mathf.Rad2Deg, 8, 80);
                apertura = desenfoque; enMano = mano; ladeo = giro;
            }
            public static Plano Entre(Plano a, Plano b, float k) => new Plano
            {
                p = Vector3.Lerp(a.p, b.p, k), m = Vector3.Lerp(a.m, b.m, k), fov = Mathf.Lerp(a.fov, b.fov, k), foco = Mathf.Lerp(a.foco, b.foco, k),
                apertura = Mathf.Lerp(a.apertura, b.apertura, k), enMano = Mathf.Lerp(a.enMano, b.enMano, k), ladeo = Mathf.Lerp(a.ladeo, b.ladeo, k)
            };
        }

        float temblor, tiron, golpeLente;   // sacudida, acercón de lente e imagen estirada de los golpes

        void Golpetazo(float fuerza, float lente = 0, float acercon = 0)
        {
            temblor = Mathf.Max(temblor, fuerza); golpeLente = Mathf.Max(golpeLente, lente); tiron = Mathf.Max(tiron, acercon);
        }

        float Vaiven(int i) => (Mathf.PerlinNoise(t * 0.45f + i * 13.7f, i * 5.1f) - 0.5f) * 2 + (Mathf.PerlinNoise(i * 7.3f, t * 1.7f + i) - 0.5f) * 0.5f;
        float Sacudida(int i) => (Mathf.PerlinNoise(t * 27f, i * 9.7f) - 0.5f) * 2;

        /// <summary>Pone las cámaras en el plano, con su pulso de cámara al hombro y sus sacudidas.</summary>
        void Rodar(Plano x)
        {
            float dt = Time.deltaTime, s = Opciones.SinSacudidas ? 0 : temblor * temblor, e = x.fov / 42f * x.enMano;
            var giro = Quaternion.LookRotation(x.m - x.p) * Quaternion.Euler(Vaiven(0) * 0.5f * e + Sacudida(1) * s * 1.9f, Vaiven(1) * 0.6f * e + Sacudida(2) * s * 1.9f, x.ladeo + Vaiven(2) * 0.4f * x.enMano + Sacudida(3) * s * 3f);
            var p = x.p + giro * new Vector3(Vaiven(3) * 0.012f * x.enMano + Sacudida(4) * s * 0.06f, Vaiven(4) * 0.012f * x.enMano + Sacudida(5) * s * 0.06f, 0);
            float fov = x.fov * (1 - tiron);
            foreach (var (c, _, _) in camaras)
                if (c) { c.transform.SetPositionAndRotation(p, giro); c.fieldOfView = fov; c.nearClipPlane = 0.05f; }
            Lente.Enfoque = x.foco; Lente.Apertura = x.apertura; Lente.Radial = golpeLente;
            temblor = Mathf.MoveTowards(temblor, 0, dt * 2.2f);
            tiron *= Mathf.Exp(-5f * dt); golpeLente = Mathf.MoveTowards(golpeLente, 0, dt * 0.55f);
        }

        static float Suave(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        /// <summary>0 → 1 → 0 entre a y b, con las rampas de entrada y salida.</summary>
        static float Tramo(float a, float b, float x, float entra = 0.15f, float sale = 0.15f) => Mathf.Clamp01((x - a) / entra) * Mathf.Clamp01((b - x) / sale);

        // ------------------------------------------------------------------ música de fondo
        float fondoMusica = 1;
        /// <summary>Lo que queda de la música del juego durante las cinemáticas (1 = toda).</summary>
        public static float Musica => Instancia ? Instancia.fondoMusica : 1;

        // ------------------------------------------------------------------ focos
        static bool ConSombras => QualitySettings.GetQualityLevel() >= 3 && !Opciones.EsGraficaIntegrada;
        /// <summary>Equipos modestos: solo los focos imprescindibles.</summary>
        static bool Modesto => QualitySettings.GetQualityLevel() < 2 || Opciones.EsGraficaIntegrada;

        /// <summary>Foco de cine. 'fuerza' es la luz que llega al punto al que apunta (1 = bien iluminado).</summary>
        static Light Foco(Transform padre, Vector3 desde, Vector3 hacia, float angulo, float fuerza, Color c, bool sombra = false, Texture persiana = null)
        {
            var l = new GameObject("Foco").AddComponent<Light>();
            l.transform.SetParent(padre, false); l.transform.SetPositionAndRotation(desde, Quaternion.LookRotation(hacia - desde));
            float d = Vector3.Distance(desde, hacia);
            l.type = LightType.Spot; l.spotAngle = angulo; l.range = d * 2.2f; l.intensity = fuerza * 6.2f; l.color = c;
            l.cookie = persiana; l.renderMode = LightRenderMode.ForcePixel; l.shadows = LightShadows.None;
            if (sombra && ConSombras)
            {
                l.shadows = LightShadows.Soft; l.shadowStrength = 0.92f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.2f; l.shadowNearPlane = 0.2f;
                l.shadowResolution = LightShadowResolution.High;
            }
            return l;
        }
        /// <summary>Bombilla: 'fuerza' es la luz que llega a 'radio' metros.</summary>
        static Light Bombilla(Transform padre, Vector3 donde, float radio, float fuerza, Color c)
        {
            var l = new GameObject("Bombilla").AddComponent<Light>();
            l.transform.SetParent(padre, false); l.transform.position = donde;
            l.type = LightType.Point; l.range = radio * 2.2f; l.intensity = fuerza * 6.2f; l.color = c; l.renderMode = LightRenderMode.ForcePixel; l.shadows = LightShadows.None;
            return l;
        }
        static void Nivel(Light l, float fuerza) { if (!l) return; l.intensity = fuerza * 6.2f; l.enabled = fuerza > 0.01f; }

        static Texture2D persiana;
        /// <summary>La sombra de una persiana veneciana, para el despacho.</summary>
        static Texture2D Persiana()
        {
            if (persiana) return persiana;
            const int N = 128;
            persiana = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Persiana" };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (N - 1f), v = y / (N - 1f), r = Mathf.Repeat(v * 10f, 1f);
                    float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.34f, 0.5f, r)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1f, 0.9f, r));
                    a *= Mathf.Clamp01((0.5f - Mathf.Abs(u - 0.5f) - 0.12f) * 30) * Mathf.Clamp01((0.5f - Mathf.Abs(v - 0.5f) - 0.1f) * 30) * Mathf.Clamp01((Mathf.Abs(u - 0.5f) - 0.012f) * 60);
                    px[y * N + x] = new Color(a, a, a, a);
                }
            persiana.SetPixels(px); persiana.Apply(false, true);
            return persiana;
        }

        readonly List<Object> propios = new List<Object>();   // materiales y mallas hechos para la escena: se tiran al acabar
        Material Emite(Color c, float fuerza)
        {
            var m = new Material(Paleta.De(c)); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * fuerza); propios.Add(m); return m;
        }
        Material Pulido(Color c, float brillo, float metal = 0) { var m = Paleta.De(c, brillo, metal); propios.Add(m); return m; }
        static void Vestir(GameObject go, Material m) { if (go) go.GetComponent<Renderer>().sharedMaterial = m; }

        // ------------------------------------------------------------------ cielo de los decorados
        struct Cielo { public AmbientMode modo; public Color arriba, medio, abajo, niebla; public bool guardado; }
        Cielo deLaSala;
        readonly List<Light> soles = new List<Light>();

        /// <summary>Luz ambiente del decorado y fuera el sol. Se repite en cada fotograma: la hora del día la repinta cada segundo.</summary>
        void PonerCielo(Color arriba, Color medio, Color abajo, Color niebla)
        {
            if (!deLaSala.guardado)
            {
                deLaSala = new Cielo { modo = RenderSettings.ambientMode, arriba = RenderSettings.ambientSkyColor, medio = RenderSettings.ambientEquatorColor, abajo = RenderSettings.ambientGroundColor, niebla = RenderSettings.fogColor, guardado = true };
                foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional && l.enabled) { soles.Add(l); l.enabled = false; }
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = arriba; RenderSettings.ambientEquatorColor = medio; RenderSettings.ambientGroundColor = abajo; RenderSettings.fogColor = niebla;
        }
        void DevolverCielo()
        {
            foreach (var l in soles) if (l) l.enabled = true;
            soles.Clear();
            if (!deLaSala.guardado) return;
            RenderSettings.ambientMode = deLaSala.modo; RenderSettings.ambientSkyColor = deLaSala.arriba; RenderSettings.ambientEquatorColor = deLaSala.medio;
            RenderSettings.ambientGroundColor = deLaSala.abajo; RenderSettings.fogColor = deLaSala.niebla; deLaSala.guardado = false;
        }

        // ------------------------------------------------------------------ decorado
        Transform plato;
        Vector3 origen;   // de dónde se cuentan las medidas del decorado que se está montando
        Vector3 P(float x, float y, float z) => origen + new Vector3(x, y, z);

        GameObject Caja(Vector3 centro, Vector3 tam, Color c, Transform padre = null)
        {
            var go = Paleta.Forma(PrimitiveType.Cube, padre ? padre : plato, Vector3.zero, tam, c);
            go.transform.position = origen + centro;
            return go;
        }
        GameObject Pieza(PrimitiveType f, Vector3 centro, Vector3 tam, Color c, Quaternion giro = default)
        {
            var go = Paleta.Forma(f, plato, Vector3.zero, tam, c);
            go.transform.SetPositionAndRotation(origen + centro, giro == default ? Quaternion.identity : giro);
            return go;
        }
        /// <summary>Pared, techo o suelo: recibe sombras pero no las da, y se puede quitar en los planos en que la cámara está detrás.</summary>
        Renderer Muro(Vector3 centro, Vector3 tam, Color c) { var r = Caja(centro, tam, c).GetComponent<Renderer>(); r.shadowCastingMode = ShadowCastingMode.Off; return r; }
        static void Ver(List<Renderer> muros, bool si) { foreach (var r in muros) if (r && r.enabled != si) r.enabled = si; }

        void Letrero(Vector3 donde, Quaternion giro, string texto, float tam, Color c)
        {
            var sh = Resources.Load<Shader>("Shaders/TextoPintado"); var f = Tema.Fuente ? Tema.Fuente : Paleta.Fuente;
            if (!sh || !f) return;
            var go = new GameObject("Placa"); go.transform.SetParent(plato, false); go.transform.position = origen + donde; go.transform.rotation = giro;
            var tm = go.AddComponent<TextMesh>();
            tm.font = f; tm.fontStyle = FontStyle.Bold; tm.fontSize = 96; tm.characterSize = tam; tm.lineSpacing = 0.85f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c; tm.text = texto;
            var r = go.GetComponent<MeshRenderer>(); var m = new Material(sh) { mainTexture = f.material.mainTexture }; propios.Add(m); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        ParticleSystem Rafaga(string nombre, Color c, float min, float max, float vel, float peso, float vida, ParticleSystemRenderMode modo, float crece = 1)
        {
            var go = new GameObject(nombre); go.transform.SetParent(plato, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 700;
            m.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.6f, vida); m.startSpeed = new ParticleSystem.MinMaxCurve(vel * 0.3f, vel); m.startSize = new ParticleSystem.MinMaxCurve(min, max);
            m.startColor = c; m.gravityModifier = peso; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var e = ps.emission; e.enabled = false;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.35f;
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      crece > 1 ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0, 1) }
                                : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.65f), new GradientAlphaKey(0, 1) });
            col.color = g;
            if (crece > 1)   // humo: se abre y se frena
            {
                var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.5f, 1, crece));
                var fr = ps.limitVelocityOverLifetime; fr.enabled = true; fr.limit = vel * 0.18f; fr.dampen = 0.12f;
                var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            }
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Ambiente.MaterialParticulas; r.renderMode = modo;
            if (modo == ParticleSystemRenderMode.Stretch) { r.velocityScale = 0.02f; r.lengthScale = 2.5f; }
            return ps;
        }
        static void Soplar(ParticleSystem p, Vector3 donde, int n) { if (!p) return; p.transform.position = donde; p.Emit(n); }

        // ------------------------------------------------------------------ los personajes, copiados
        class Doble
        {
            public Transform t; public Animator a; public Transform cabeza, pecho, manoIzq, manoDer;
            public Transform[] brazoIzq, brazoDer, piernaIzq, piernaDer;
            public string nombre; public int personaje, reparaciones; public Color color;
            public float alcance;          // hombro a mano
            public bool rocia, volando, sentado, manosSuyas;
            public Transform[] huesos; public Quaternion[] pose, puesta;

            /// <summary>Los giros que se suman a la animación no se acumulan: antes de sumar se vuelve a la pose de la animación.</summary>
            public void Soltar()
            {
                for (int i = 0; i < huesos.Length; i++)
                {
                    var q = huesos[i].localRotation;
                    if (!q.Equals(puesta[i])) pose[i] = q; else huesos[i].localRotation = pose[i];
                }
            }
            public void Guardar() { for (int i = 0; i < huesos.Length; i++) puesta[i] = huesos[i].localRotation; }
            public Vector3 Ojos => cabeza ? cabeza.position + Vector3.up * 0.2f * t.lossyScale.y : t.position + Vector3.up * 1.4f;
        }
        readonly List<Doble> dobles = new List<Doble>();
        DePersonal actor;
        readonly List<(GameObject go, int capa)> apartados = new List<(GameObject, int)>();
        readonly List<(Camera c, int mascara, float cerca)> camaras = new List<(Camera c, int mascara, float cerca)>();
        const int CapaOculta = 31;

        /// <summary>Nada más empezar: fuera los carteles de iconos y los rótulos, que se pintan por encima de la gente.</summary>
        void Preparar()
        {
            foreach (var j in Jugador.Todos)
                if (j && j.EsPropio && j.camara && !camaras.Any(x => x.c == j.camara)) { camaras.Add((j.camara, j.camara.cullingMask, j.camara.nearClipPlane)); j.camara.cullingMask &= ~(1 << CapaOculta); }
            foreach (var c in FindObjectsByType<CartelIcono>()) Apartar(c.transform);
            foreach (var tm in FindObjectsByType<TextMesh>()) if (tm.name != "Placa") Apartar(tm.transform);
            Lente.Quitar(); Lente.Activa = true; Lente.Grano = 0.045f;
            temblor = tiron = golpeLente = 0; negro = 0;
        }

        /// <summary>Copias de los jugadores para la cinemática; los de verdad dejan de verse.</summary>
        void HacerDobles()
        {
            foreach (var (j, papel) in Elenco())
            {
                if (!j.animator) continue;
                var go = Instantiate(j.animator.gameObject, transform.parent);
                go.name = "Doble";
                foreach (var c in go.GetComponentsInChildren<CuerpoJugador>(true)) DestroyImmediate(c);
                foreach (var l in go.GetComponentsInChildren<Light>(true)) Destroy(l.gameObject);
                foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true)) Destroy(p.gameObject);
                go.transform.localScale = j.animator.transform.lossyScale;
                var flojo = new MaterialPropertyBlock(); flojo.SetFloat("_Borde", 0.16f);   // el borde de luz de su color, más suave: a oscuras parecería neón
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.enabled = true; r.shadowCastingMode = ShadowCastingMode.On; r.SetPropertyBlock(flojo); if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; }
                var d = new Doble { t = go.transform, a = go.GetComponent<Animator>(), reparaciones = j.ReparacionesTotal };
                d.a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                d.a.Rebind();
                var todos = go.GetComponentsInChildren<Transform>(true);
                Transform H(string n) => todos.FirstOrDefault(x => x.name == n || x.name.EndsWith(":" + n));
                d.cabeza = H("Head"); d.pecho = H("Spine2") ?? H("Spine1") ?? H("Spine");
                d.brazoIzq = new[] { H("LeftArm"), H("LeftForeArm"), H("LeftHand") }; d.brazoDer = new[] { H("RightArm"), H("RightForeArm"), H("RightHand") };
                d.piernaIzq = new[] { H("LeftUpLeg"), H("LeftLeg"), H("LeftFoot") }; d.piernaDer = new[] { H("RightUpLeg"), H("RightLeg"), H("RightFoot") };
                d.manoIzq = d.brazoIzq[2]; d.manoDer = d.brazoDer[2];
                if (d.cabeza && d.cabeza.localScale.x < 0.1f) d.cabeza.localScale *= 1000f;   // en primera persona se la encoge
                d.alcance = d.brazoDer.All(x => x) ? Vector3.Distance(d.brazoDer[0].position, d.brazoDer[1].position) + Vector3.Distance(d.brazoDer[1].position, d.brazoDer[2].position) : 0.45f;
                d.huesos = new[] { d.pecho, d.cabeza }.Concat(d.brazoIzq).Concat(d.brazoDer).Concat(d.piernaIzq).Concat(d.piernaDer).Where(x => x).ToArray();
                d.pose = d.huesos.Select(x => x.localRotation).ToArray(); d.puesta = d.huesos.Select(x => new Quaternion(9, 9, 9, 9)).ToArray();
                var mj = j.GetComponent<ModelosJugador>();
                d.personaje = mj ? Mathf.Max(0, mj.Actual) : 0;
                if (papel >= 0) { d.personaje = papel; d.reparaciones = 9 - dobles.Count * 2; }
                d.nombre = j.red ? j.red.NombreMostrado : j.numeroLocal == 1 ? "Jugador 2" : Jugador.Todos.Count > 1 ? "Jugador 1" : "Tú";
                if (papel >= 0) d.nombre = Personajes.Nombres[papel];
                d.t.position = new Vector3(400, 0, 400);
                dobles.Add(d);
            }
            // los de verdad (y los contratados) se quitan de en medio: solo dejan de verse
            foreach (var j in Jugador.Todos) if (j) { Apartar(j.transform); if (j.Mirando) j.Mirando.Resaltar(false); }
            foreach (var a in FindObjectsByType<Npc>()) if (!(a is DePersonal) && (a.transform.position - Sitio).sqrMagnitude < 7f * 7f) Apartar(a.transform);
        }

        void Apartar(Transform raiz)
        {
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.layer == CapaOculta) continue;
                apartados.Add((r.gameObject, r.gameObject.layer));
                r.gameObject.layer = CapaOculta;
            }
        }

        void Gesto(Doble d, string estado, float mezcla, float desde = 0)
        {
            if (!d.a) return;
            int h = Animator.StringToHash(estado);
            if (d.a.HasState(0, h)) d.a.CrossFadeInFixedTime(h, mezcla, 0, desde);
        }
        /// <summary>Animación parada en un punto (0 a 1): la lleva la escena, no el reloj.</summary>
        static void Congelar(Doble d, string estado, float punto)
        {
            int h = Animator.StringToHash(estado);
            if (!d.a || !d.a.HasState(0, h)) return;
            d.a.speed = 0; d.a.Play(h, 0, Mathf.Clamp(punto, 0, 0.995f));
        }

        // ------------------------------------------------------------------ manos, piernas y espalda (después de la animación)
        /// <summary>Lleva la mano al sitio doblando el codo hacia la pista, sin estirar el brazo.</summary>
        static void Alargar(Transform[] h, Vector3 meta, Vector3 pista, float peso = 1)
        {
            if (h == null || !h[0] || !h[1] || !h[2]) return;
            Transform a = h[0], b = h[1], c = h[2];
            float la = Vector3.Distance(a.position, b.position), lb = Vector3.Distance(b.position, c.position);
            meta = Vector3.Lerp(c.position, meta, peso);
            var dir = meta - a.position; float d = Mathf.Clamp(dir.magnitude, Mathf.Abs(la - lb) + 0.001f, (la + lb) * 0.985f); dir.Normalize();
            meta = a.position + dir * d;
            var lado = Vector3.ProjectOnPlane(pista - a.position, dir); if (lado.sqrMagnitude < 1e-6f) lado = Vector3.ProjectOnPlane(Vector3.down, dir);
            float ang = Mathf.Acos(Mathf.Clamp((la * la + d * d - lb * lb) / (2 * la * d), -1f, 1f));
            var codo = a.position + (dir * Mathf.Cos(ang) + lado.normalized * Mathf.Sin(ang)) * la;
            a.rotation = Quaternion.FromToRotation(b.position - a.position, codo - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, meta - b.position) * b.rotation;
        }
        /// <summary>Sube el muslo hacia delante y dobla la rodilla (grados).</summary>
        static void Doblar(Transform[] h, Vector3 eje, float muslo, float rodilla)
        {
            if (h == null || !h[0] || !h[1]) return;
            h[0].rotation = Quaternion.AngleAxis(-muslo, eje) * h[0].rotation;
            h[1].rotation = Quaternion.AngleAxis(rodilla, eje) * h[1].rotation;
        }
        static void Inclinar(Transform h, Vector3 eje, float grados) { if (h) h.rotation = Quaternion.AngleAxis(grados, eje) * h.rotation; }

        /// <summary>Sentado en alto: rodillas dobladas, espalda vencida y las manos en las rodillas.</summary>
        void Sentar(Doble d, int i)
        {
            float r = Mathf.Sin(t * 1.5f + i * 1.7f);
            Inclinar(d.pecho, d.t.right, 15 + 1.5f * r); Inclinar(d.cabeza, d.t.right, 17 + 3f * Mathf.Sin(t * 0.7f + i));
            Doblar(d.piernaIzq, d.t.right, 80 + i * 2 % 7, 74); Doblar(d.piernaDer, d.t.right, 74 + i * 3 % 9, 82);
            if (d.piernaIzq[1] && d.piernaDer[1])
            {
                Alargar(d.brazoIzq, d.piernaIzq[1].position + Vector3.up * 0.07f, d.brazoIzq[0].position - d.t.right * 0.5f - Vector3.up * 0.2f);
                if (i % 3 == 1) Alargar(d.brazoDer, d.cabeza.position + d.t.forward * 0.16f - Vector3.up * 0.01f, d.brazoDer[0].position + d.t.right * 0.3f - Vector3.up * 0.6f);   // la mano en la cara
                else Alargar(d.brazoDer, d.piernaDer[1].position + Vector3.up * 0.07f, d.brazoDer[0].position + d.t.right * 0.5f - Vector3.up * 0.2f);
            }
        }

        // ------------------------------------------------------------------ recoger
        void Restaurar()
        {
            foreach (var (go, capa) in apartados) if (go) go.layer = capa;
            foreach (var (c, mascara, cerca) in camaras) if (c) { c.cullingMask = mascara; c.nearClipPlane = cerca; }
            foreach (var d in dobles) if (d.t) Destroy(d.t.gameObject);
            if (actor) Destroy(actor.gameObject);
            foreach (var f in focos) if (f) Destroy(f.gameObject);
            if (plato) Destroy(plato.gameObject);
            foreach (var o in propios) if (o) Destroy(o);
            plato = null; actor = null;
            DevolverCielo(); Lente.Quitar();
            RestaurarVictoria(); RestaurarCalle();
            apartados.Clear(); camaras.Clear(); dobles.Clear(); focos.Clear(); propios.Clear();
            fondoMusica = 1; negro = 0;
        }
        readonly List<Light> focos = new List<Light>();   // los que se ponen en la sala de verdad
        float negro;   // fundido
    }

    /// <summary>El de personal: el mismo muñeco que los demás de la sala, con la cabeza suelta para que asienta, hable y ponga caras.</summary>
    public class DePersonal : Npc
    {
        public enum Gesto { Nada, Senalar, Sacudirse, Hablar, Lanzar, Sellar, Susto, Cubrirse, Aplastado, Mareado, Caido, Bandera }
        Gesto gesto;
        float patada, peso, reloj, desde;
        /// <summary>Velocidad de su reloj (cámara lenta).</summary>
        public float ritmo = 1;
        /// <summary>Cejas: 0 normal, 1 enfadado. Sorpresa: ojos y cejas arriba.</summary>
        public float ceno, sorpresa;
        public bool habla;
        /// <summary>A dónde mira con la cabeza (null: al frente).</summary>
        public Vector3? mira;

        Transform cabeza, boca, sello, bandera;
        readonly Transform[] ojos = new Transform[2], cejas = new Transform[2], equis = new Transform[2];
        float cenoYa, sorpresaYa, bocaYa; Quaternion giroCabeza = Quaternion.identity;

        protected override void Start() { colorCuerpo = new Color(0.12f, 0.13f, 0.18f); base.Start(); }
        protected override void Update() { }   // lo mueve RecursosRumanos

        protected override void ConstruirCuerpo()
        {
            base.ConstruirCuerpo();
            cabeza = new GameObject("Cabeza").transform; cabeza.SetParent(cuerpo, false); cabeza.localPosition = new Vector3(0, 1.38f, 0);
            var partes = new List<Transform>(); foreach (Transform h in cuerpo) if (h != cabeza && h.localPosition.y > 1.5f) partes.Add(h);
            foreach (var h in partes)
            {
                var p = h.localPosition; int i = p.x < 0 ? 0 : 1; h.SetParent(cabeza, true);
                if (Mathf.Abs(p.y - 1.6f) < 0.005f && p.z > 0.15f) ojos[i] = h; else if (p.y > 1.64f) cejas[i] = h;
            }
            boca = Paleta.Forma(PrimitiveType.Sphere, cabeza, new Vector3(0, 0.082f, 0.163f), new Vector3(0.1f, 0.012f, 0.03f), new Color(0.22f, 0.05f, 0.06f)).transform;
            // ojos en cruz, para cuando le cae el extintor
            for (int i = 0; i < 2; i++)
            {
                equis[i] = new GameObject("Equis").transform; equis[i].SetParent(cabeza, false); equis[i].localPosition = new Vector3(i == 0 ? -0.08f : 0.08f, 0.222f, 0.172f);
                for (int k = 0; k < 2; k++) Paleta.Forma(PrimitiveType.Cube, equis[i], Vector3.zero, new Vector3(0.1f, 0.022f, 0.022f), Color.black).transform.localRotation = Quaternion.Euler(0, 0, k == 0 ? 45 : -45);
                equis[i].gameObject.SetActive(false);
            }
        }

        public void IrA(Vector3 p, Vector3 haciaDonde, Gesto g, float vel = 4.5f)
        {
            var d = p - transform.position; d.y = 0;
            transform.position = Vector3.MoveTowards(transform.position, p, vel * Time.deltaTime);
            var hacia = g == Gesto.Senalar || g == Gesto.Hablar || d.magnitude < 0.02f ? haciaDonde : d;   // señalando, no deja de mirar a la fila
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(hacia), Time.deltaTime * 10f);
            if (g != gesto) Poner(g);
            patada = 0;
        }
        public void Patada(float k) { patada = k; }

        public void Poner(Gesto g, bool yaHecho = false) { gesto = g; peso = yaHecho ? 1 : 0; desde = yaHecho ? -9 : reloj; }
        public void Llevar(Vector3 p, Vector3 haciaDonde) { transform.SetPositionAndRotation(p, Quaternion.LookRotation(haciaDonde)); }
        public Vector3 Cabeza => cabeza ? cabeza.TransformPoint(new Vector3(0, 0.17f, 0)) : transform.position + Vector3.up * 1.55f;
        public Vector3 Mano => brazos[1] ? brazos[1].TransformPoint(new Vector3(0, -0.5f, 0)) : transform.position + Vector3.up;
        public Vector3 Manos => brazos[0] ? (Mano + brazos[0].TransformPoint(new Vector3(0, -0.5f, 0))) / 2 : Mano;
        public Vector3 Coronilla => cabeza ? cabeza.TransformPoint(new Vector3(0, 0.36f, 0)) : transform.position + Vector3.up * 1.74f;
        public const float CadaSello = 0.46f, PrimerSello = 0.42f;

        void Postura()
        {
            float s = reloj - desde, k = Mathf.SmoothStep(0, 1, peso);
            cuerpo.localScale = Vector3.one;
            Quaternion Q(float x, float y, float z) => Quaternion.Euler(x, y, z);
            if (gesto == Gesto.Sellar)
            {
                // sentado, sellando despidos: tres golpes de sello y al cuarto se queda con el brazo en alto
                float c = (s - PrimerSello) / CadaSello, u = Mathf.Repeat(c, 1); bool sella = c < 2.02f && s > 0;
                float alto = sella ? c < 0 ? Mathf.InverseLerp(0, PrimerSello, s) : u < 0.16f ? 0 : Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.16f, 1f, u)) : Mathf.Lerp(0, 0.85f, Mathf.InverseLerp(2.02f, 2.5f, c));
                float levanta = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.7f, 3.3f, c));
                cuerpo.localPosition = new Vector3(0, -0.12f, 0); cuerpo.localRotation = Q(Mathf.Lerp(11 - 4 * alto, 0, levanta), 0, 0);
                for (int i = 0; i < 2; i++) piernas[i].localRotation = Q(-82, 0, 0);
                brazos[0].localRotation = Q(-58, 14, 0); brazos[1].localRotation = Q(-60 - 58 * alto, -10, 0);
            }
            else if (gesto == Gesto.Susto)
            {
                // con la puerta por los aires se levanta con las manos arriba, y luego señala la salida
                cuerpo.localPosition = Vector3.Lerp(new Vector3(0, -0.12f, 0), new Vector3(0, 0.05f * Mathf.Abs(Mathf.Sin(s * 14f)), 0), k);
                cuerpo.localRotation = Q(Mathf.Lerp(0, -8, k), 0, 0);
                for (int i = 0; i < 2; i++) { piernas[i].localRotation = Q(Mathf.Lerp(-82, 0, k), 0, 0); brazos[i].localRotation = Quaternion.Slerp(Q(-90, 0, 0), Q(-162 + 12 * Mathf.Sin(s * 22f + i), 0, i == 0 ? -20 : 20), k); }
            }
            else if (gesto == Gesto.Cubrirse)
            {
                cuerpo.localRotation = Q(-13 * k, 0, 3 * Mathf.Sin(s * 26f)); cuerpo.localPosition = Vector3.down * 0.05f * k;
                for (int i = 0; i < 2; i++) { brazos[i].localRotation = Q(-128 + 9 * Mathf.Sin(s * 24f + i * 2), i == 0 ? 24 : -24, 0); piernas[i].localRotation = Q(i == 0 ? -16 : 8, 0, 0); }
            }
            else if (gesto == Gesto.Aplastado)
            {
                float q = Mathf.Clamp01(s / 0.07f) * Mathf.Exp(-s * 1.5f);   // la cabeza se le mete en los hombros, como un acordeón, y rebota
                float r = 1 + 0.35f * Mathf.Sin(s * 26f) * Mathf.Exp(-s * 5f);
                cabeza.localScale = new Vector3(1 + 0.42f * q * r, 1 - 0.5f * q * r, 1 + 0.42f * q * r); cabeza.localPosition = new Vector3(0, 1.38f - 0.09f * q * r, 0);
                cuerpo.localScale = new Vector3(1 + 0.13f * q, 1 - 0.17f * q, 1 + 0.13f * q); cuerpo.localRotation = Q(7 * q, 0, 0); cuerpo.localPosition = Vector3.zero;
                for (int i = 0; i < 2; i++) brazos[i].localRotation = Q(0, 0, (i == 0 ? -78 : 78) * q);
            }
            else if (gesto == Gesto.Mareado)
            {
                cabeza.localScale = Vector3.Lerp(cabeza.localScale, Vector3.one, 0.2f); cabeza.localPosition = new Vector3(0, 1.38f, 0);
                cuerpo.localPosition = Vector3.zero; cuerpo.localRotation = Q(9 * Mathf.Sin(s * 5.1f), 0, 13 * Mathf.Sin(s * 6.3f));
                for (int i = 0; i < 2; i++) { brazos[i].localRotation = Q(24 * Mathf.Sin(s * 6f + i * 2), 0, i == 0 ? -34 : 34); piernas[i].localRotation = Q((i == 0 ? 24 : -24) * Mathf.Sin(s * 11f), 0, 0); }
            }
            else   // Caido y Bandera: tieso como una tabla
            {
                cabeza.localScale = Vector3.one; cabeza.localPosition = new Vector3(0, 1.38f, 0);
                bool ondea = gesto == Gesto.Bandera; float q = ondea ? 1 : Mathf.Clamp01(s / 0.36f); q *= q;
                float bota = ondea || s < 0.36f ? 0 : 0.07f * Mathf.Exp(-(s - 0.36f) * 9f) * Mathf.Abs(Mathf.Sin((s - 0.36f) * 16f));
                cuerpo.localRotation = Q(-88 * q, 0, 0); cuerpo.localPosition = new Vector3(0, 0.17f * q + bota, 0);
                for (int i = 0; i < 2; i++) { brazos[i].localRotation = Q(0, 0, (i == 0 ? -70 : 70) * q); piernas[i].localRotation = Q(!ondea && s > 0.36f && s < 1.1f ? -16 * Mathf.Abs(Mathf.Sin((s - 0.36f) * 12f + i)) : 0, 0, (i == 0 ? -9 : 9) * q); }
                if (ondea)
                {
                    float sale = Mathf.SmoothStep(0, 1, s / 0.35f);
                    brazos[1].localRotation = Q(Mathf.Lerp(0, -96, sale) + 5 * Mathf.Sin(s * 4.1f), 0, Mathf.Lerp(70, 0, sale) + 20 * Mathf.Sin(s * 5.4f));
                }
            }
        }

        /// <summary>El sello de los despidos en la mano.</summary>
        public void DarSello(bool si)
        {
            if (!sello && si && brazos[1])
            {
                sello = new GameObject("Sello").transform; sello.SetParent(brazos[1], false); sello.localPosition = new Vector3(0, -0.52f, 0.02f); sello.localRotation = Quaternion.Euler(62, 0, 0);
                Paleta.Forma(PrimitiveType.Cylinder, sello, new Vector3(0, 0.03f, 0), new Vector3(0.035f, 0.05f, 0.035f), new Color(0.42f, 0.26f, 0.15f));
                Paleta.Forma(PrimitiveType.Cube, sello, new Vector3(0, -0.045f, 0), new Vector3(0.12f, 0.05f, 0.075f), new Color(0.75f, 0.14f, 0.12f));
            }
            if (sello) sello.gameObject.SetActive(si);
        }
        /// <summary>La bandera blanca que asoma entre la espuma.</summary>
        public void DarBandera()
        {
            if (bandera || !brazos[1]) return;
            bandera = new GameObject("Bandera blanca").transform; bandera.SetParent(brazos[1], false); bandera.localPosition = new Vector3(0, -0.5f, 0); bandera.localRotation = Quaternion.Euler(180, 0, 0);
            Paleta.Forma(PrimitiveType.Cylinder, bandera, new Vector3(0, 0.2f, 0), new Vector3(0.018f, 0.24f, 0.018f), new Color(0.6f, 0.45f, 0.28f));
            for (int i = 0; i < 4; i++) Paleta.Forma(PrimitiveType.Cube, bandera, new Vector3(0.045f + i * 0.066f, 0.33f, 0), new Vector3(0.068f, 0.19f, 0.008f), new Color(0.97f, 0.97f, 0.95f)).name = "Tela";
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!cuerpo) return;
            float dt = Time.deltaTime * ritmo; reloj += dt;
            peso = Mathf.MoveTowards(peso, 1, dt * 4f);
            float s = reloj;
            if (gesto >= Gesto.Sellar) Postura();
            else
            {
                if (gesto == Gesto.Senalar)
                    brazos[1].localRotation = Quaternion.Slerp(brazos[1].localRotation, Quaternion.Euler(-84 + 11 * Mathf.Sin(s * 9f), 7 * Mathf.Sin(s * 4f), 0), peso);
                else if (gesto == Gesto.Hablar)
                {
                    brazos[1].localRotation = Quaternion.Slerp(brazos[1].localRotation, Quaternion.Euler(-46 + 15 * Mathf.Sin(s * 6.2f), -10, 12), peso);
                    brazos[0].localRotation = Quaternion.Slerp(brazos[0].localRotation, Quaternion.Euler(12, 0, -20), peso);   // la otra, a la cintura
                }
                else if (gesto == Gesto.Lanzar)
                {
                    float q = reloj - desde, a = q < 0.45f ? Mathf.Lerp(-20, -150, Mathf.SmoothStep(0, 1, q / 0.45f)) : Mathf.Lerp(-150, -35, Mathf.Clamp01((q - 0.45f) / 0.13f));
                    for (int i = 0; i < 2; i++) brazos[i].localRotation = Quaternion.Euler(a, i == 0 ? 12 : -12, 0);
                }
                else if (gesto == Gesto.Sacudirse)
                    for (int i = 0; i < 2; i++) brazos[i].localRotation = Quaternion.Slerp(brazos[i].localRotation, Quaternion.Euler(-66 + (i == 0 ? 15 : -15) * Mathf.Sin(s * 13f), i == 0 ? 30 : -30, 0), peso);
                if (patada > 0) { piernas[1].localRotation = Quaternion.Euler(-98 * patada, 0, 0); cuerpo.localRotation = Quaternion.Euler(-15 * patada, 0, 0); }
                else cuerpo.localRotation = Quaternion.identity;
            }
            if (bandera) { int n = 0; foreach (Transform h in bandera) if (h.name == "Tela") { h.localRotation = Quaternion.Euler(0, 26 * Mathf.Sin(s * 11f - n * 1.1f), 0); h.localPosition = new Vector3(0.045f + n * 0.066f, 0.33f, 0.02f * n * Mathf.Sin(s * 11f - n * 1.1f)); n++; } }
            if (cabeza) Cara(dt, s);
        }

        void Cara(float dt, float s)
        {
            bool cruz = gesto == Gesto.Aplastado || gesto == Gesto.Mareado || gesto == Gesto.Caido || gesto == Gesto.Bandera;
            cenoYa = Mathf.MoveTowards(cenoYa, ceno, dt * 6); sorpresaYa = Mathf.MoveTowards(sorpresaYa, sorpresa, dt * 9);
            float abre = habla ? 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(s * 13.7f) * Mathf.Sin(s * 5.3f + 1)) : sorpresaYa > 0.5f ? 0.8f : cruz ? 0.5f : 0;
            bocaYa = Mathf.Lerp(bocaYa, abre, 1 - Mathf.Exp(-24 * dt));
            if (boca) { boca.localScale = new Vector3(0.1f - 0.03f * bocaYa, 0.012f + 0.062f * bocaYa, 0.03f); boca.localPosition = new Vector3(0, 0.082f - 0.012f * bocaYa, 0.163f - 0.006f * bocaYa); }
            float parpadea = Mathf.Repeat(s, 2.9f) < 0.09f && sorpresaYa < 0.5f ? 0.15f : 1;
            for (int i = 0; i < 2; i++)
            {
                float lado = i == 0 ? -1 : 1;
                if (ojos[i]) { ojos[i].gameObject.SetActive(!cruz); ojos[i].localScale = new Vector3(0.05f, 0.05f * parpadea * (1 - 0.35f * cenoYa), 0.02f) * (1 + 0.45f * sorpresaYa); }
                if (equis[i]) equis[i].gameObject.SetActive(cruz);
                if (cejas[i]) { cejas[i].localRotation = Quaternion.Euler(0, 0, lado * (24 * cenoYa - 12 * sorpresaYa)); cejas[i].localPosition = new Vector3(lado * (0.08f - 0.008f * cenoYa), 0.267f - 0.012f * cenoYa + 0.04f * sorpresaYa, 0.153f + 0.012f * cenoYa); cejas[i].localScale = new Vector3(0.08f, 0.018f, 0.022f); }
            }
            // la cabeza sigue lo que mira, sin pasarse de lo que da el cuello
            var meta = Quaternion.identity;
            if (mira.HasValue && !cruz)
            {
                var v = cuerpo.InverseTransformDirection(mira.Value - Cabeza);
                if (v.sqrMagnitude > 1e-4f) meta = Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg, -28, 34), Mathf.Clamp(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, -62, 62), 0);
            }
            if (habla) meta *= Quaternion.Euler(3.5f * Mathf.Sin(s * 7.1f), 3f * Mathf.Sin(s * 3.3f), 2.5f * Mathf.Sin(s * 4.7f));
            giroCabeza = Quaternion.Slerp(giroCabeza, meta, 1 - Mathf.Exp(-13 * dt));
            cabeza.localRotation = giroCabeza;
        }
    }
}
