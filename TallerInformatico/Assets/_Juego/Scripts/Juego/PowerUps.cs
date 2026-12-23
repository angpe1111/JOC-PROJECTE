using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Power-ups que caen al azar, delante de quien va corriendo o al reparar algo. Se activan al chocar con ellos y son para todo el equipo:
    /// · Moneda x2: doble de puntos.                          · Pendrive root: se repara al instante y sin piezas.
    /// · Botón de reinicio: arregla todo lo averiado.         · Disquete: repone el almacén.
    /// · Pantallazo azul: se para el tiempo de las averías.   · Procesador: todos corren más y no resbalan ni tropiezan.
    /// Lo decide el anfitrión; a los demás les llega con la foto de la partida lo que hay en el suelo, lo que está activo
    /// y quién ha activado lo último. Se crea solo (ver GestorPartida.Awake).
    /// </summary>
    public class PowerUps : MonoBehaviour
    {
        public enum Tipo : byte { Moneda, Admin, Reinicio, Copia, Pantallazo, Overclock }
        public const int Cantidad = 6;

        public static readonly string[] Nombres = { "DOBLE PUNTOS", "MODO ADMIN", "REINICIO TOTAL", "COPIA DE SEGURIDAD", "PANTALLAZO AZUL", "OVERCLOCK" };
        public static readonly string[] Detalles =
        {
            "Todo lo que ganéis vale el doble", "Mantén Reparar y listo: no hacen falta piezas", "Todas las averías arregladas de golpe",
            "Almacén restaurado: todo a tope", "Las averías no avanzan ni llegan nuevas", "Corréis más y no resbaláis ni tropezáis"
        };
        static readonly string[] Modelos = { "Moneda", "Admin", "Reinicio", "Copia", "Pantallazo", "Overclock" };
        /// <summary>Segundos que dura cada efecto (0 = es al momento).</summary>
        public static readonly float[] Duracion = { 30f, 20f, 0f, 0f, 15f, 20f };
        public static readonly Color[] Colores =
        {
            Tema.Hex(0xFFC83C), Tema.Hex(0xFF6A5C), Tema.Hex(0xFF8A2A), Tema.Hex(0x7FA6FF), Tema.Hex(0x4CC3FF), Tema.Hex(0x5BE08A)
        };

        public static PowerUps Instancia { get; private set; }

        public class Caido { public int id; public Tipo tipo; public Vector3 pos; public float queda, edad; public GameObject go; public Transform giro; }

        [Tooltip("Para pruebas: no cae nada por su cuenta")] public bool pausado;
        [Tooltip("Probabilidad de que caiga uno al reparar")] public float alReparar = 0.16f;
        public float vida = 25f;
        const float Radio = 1.1f, Separacion = 12f;
        const int MaxCaidos = 2;

        public readonly List<Caido> Caidos = new List<Caido>();
        readonly float[] activo = new float[Cantidad];
        readonly List<Tipo> bolsa = new List<Tipo>();
        float siguiente = 40f, ultimoCaido = -99f;
        int siguienteId = 1;

        // lo último que se ha activado (para el cartel de cada ordenador)
        public Tipo UltimoTipo { get; private set; }
        public string UltimoQuien { get; private set; } = "";
        /// <summary>Momento (sin escalar) en que empezó el cartel de lo último activado.</summary>
        public float UltimoCuando { get; private set; } = -99f;
        byte serie; bool serieLeida;

        public static bool Activo(Tipo t) => Instancia && Instancia.activo[(int)t] > 0;
        public float Restante(Tipo t) => activo[(int)t];
        /// <summary>El tiempo de las averías está parado.</summary>
        public static bool Congelado => Activo(Tipo.Pantallazo);
        public static int FactorPuntos => Activo(Tipo.Moneda) ? 2 : 1;

        void Awake() { Instancia = this; }
        void Start() { if (GestorAverias.Instancia) GestorAverias.Instancia.AlReparar += AlReparar; }
        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            if (GestorAverias.Instancia) GestorAverias.Instancia.AlReparar -= AlReparar;
        }

        /// <summary>Turno nuevo: sin nada en el suelo ni activo.</summary>
        public void Configurar()
        {
            foreach (var c in Caidos) if (c.go) Destroy(c.go);
            Caidos.Clear(); bolsa.Clear();
            System.Array.Clear(activo, 0, Cantidad);
            rumbos.Clear();
            siguiente = Random.Range(20f, 35f); ultimoCaido = -99f; UltimoCuando = -99f;
        }

        // ------------------------------------------------------------------ cada fotograma
        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (gp && gp.Jugando)
            {
                float dt = Time.deltaTime;
                for (int i = 0; i < Cantidad; i++)
                    if (activo[i] > 0 && (activo[i] -= dt) <= 0) { activo[i] = 0; GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.PowerFin); }
                for (int i = Caidos.Count - 1; i >= 0; i--)
                {
                    var c = Caidos[i];
                    c.queda -= dt; c.edad += dt;
                    if (c.queda <= 0 && Red.Simula) Quitar(i);
                }
                if (Red.Simula) Simular(gp, dt);
            }
            foreach (var c in Caidos) Dibujar(c);
        }

        void Simular(GestorPartida gp, float dt)
        {
            for (int i = Caidos.Count - 1; i >= 0; i--)
            {
                var c = Caidos[i];
                if (c.edad < 0.4f) continue;   // aún está cayendo
                foreach (var j in Jugador.Todos)
                {
                    if (!j || j.Aturdido > 0) continue;
                    var d = j.transform.position - c.pos;
                    if (Mathf.Abs(d.y) > 1.6f || d.x * d.x + d.z * d.z > Radio * Radio) continue;
                    var tipo = c.tipo;
                    Quitar(i);
                    Activar(j, tipo);
                    break;
                }
            }
            Rumbos(dt);
            if (pausado || (siguiente -= dt) > 0) return;
            if (gp.Restante < 15f || Jugador.Todos.Count == 0) return;
            if (Caidos.Count >= MaxCaidos || Time.time - ultimoCaido < Separacion) return;
            // le cae en las narices a alguien que vaya andando o corriendo; si en un rato no se mueve nadie, cerca de cualquiera
            int n = Jugador.Todos.Count, primero = Random.Range(0, n);
            for (int i = 0; i < n; i++)
                if (Delante(Jugador.Todos[(primero + i) % n], out var p)) { Soltar(Sacar(), p); siguiente = Random.Range(30f, 55f); return; }
            if (siguiente > -10f) return;
            siguiente = Random.Range(30f, 55f);
            if (Jugador.Todos[primero]) Intentar(Jugador.Todos[primero].transform.position, 2.5f, 6f);
        }

        // hacia dónde y a qué velocidad va cada jugador (también los de otros ordenadores: sale de cómo cambia su posición)
        readonly Dictionary<Jugador, (Vector3 pos, Vector3 vel)> rumbos = new Dictionary<Jugador, (Vector3, Vector3)>();
        void Rumbos(float dt)
        {
            if (dt <= 0) return;
            foreach (var j in Jugador.Todos)
            {
                if (!j) continue;
                var p = j.transform.position; p.y = 0;
                var v = rumbos.TryGetValue(j, out var r) ? (p - r.pos) / dt : Vector3.zero;
                rumbos[j] = (p, v.sqrMagnitude > 400f ? Vector3.zero : Vector3.Lerp(r.vel, v, 1f - Mathf.Exp(-8f * dt)));
            }
        }

        /// <summary>Un sitio en plena trayectoria: a la distancia justa para que llegue cuando ya ha caído y se lo trague sin querer.</summary>
        bool Delante(Jugador j, out Vector3 p)
        {
            p = default;
            if (!j || j.Aturdido > 0 || !rumbos.TryGetValue(j, out var r)) return false;
            float v = r.vel.magnitude;
            if (v < 2f) return false;
            float lejos = Mathf.Clamp(1.6f + v * 0.6f, 3f, 7f);
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0, Random.Range(-6f, 6f), 0) * (r.vel / v);
                p = r.pos + dir * (lejos + Random.Range(-0.3f, 0.5f));
                if (Libre(r.pos, p)) return true;
            }
            return false;
        }

        void AlReparar(Servidor s, AveriaDef a, bool caido)
        {
            if (!Red.Simula || pausado || arrasando || !s || s.Roto || s.tipo == TipoDispositivo.Portatil) return;
            if (Random.value < alReparar) Intentar(s.PuntoDeUso, 1.3f, 2.4f, true);
        }

        void Intentar(Vector3 desde, float min, float max, bool aSusPies = false)
        {
            if (Caidos.Count >= MaxCaidos || Time.time - ultimoCaido < Separacion) return;
            if (HuecoLibre(desde, min, max, out var p) || HuecoLibre(desde, min, max + 2f, out p)) Soltar(Sacar(), p);
            else if (aSusPies) Soltar(Sacar(), new Vector3(desde.x, 0, desde.z));   // entre armarios no hay hueco: donde está quien repara
        }

        /// <summary>Sale de una bolsa con los seis, para que no se repitan; el reinicio y la copia esperan a que sirvan de algo.</summary>
        Tipo Sacar()
        {
            if (bolsa.Count == 0)
                for (int i = 0; i < Cantidad; i++) bolsa.Insert(Random.Range(0, bolsa.Count + 1), (Tipo)i);
            int cual = bolsa.FindIndex(Util);
            if (cual < 0) return Tipo.Moneda;
            var t = bolsa[cual]; bolsa.RemoveAt(cual);
            return t;
        }

        static bool Util(Tipo t)
        {
            if (t == Tipo.Reinicio)
            {
                int n = 0; var ga = GestorAverias.Instancia;
                if (ga) foreach (var s in ga.Equipos) if (s && s.Roto) n++;
                return n >= 2;
            }
            if (t == Tipo.Copia)
            {
                int hay = 0, caben = 0;
                foreach (var d in FindObjectsByType<Dispensador>()) if (d && !d.Ilimitado) { hay += d.existencias; caben += d.maximo; }
                return hay < caben * 0.75f;
            }
            return true;
        }

        /// <summary>¿Es suelo sin muebles y se llega en línea recta desde ahí? (así no cae al otro lado de una pared)</summary>
        static bool Libre(Vector3 desde, Vector3 p)
        {
            if (p.z < -7.3f && p.x > -5f && p.x < 0.5f) return false;   // por la persiana del muelle entra la furgoneta
            if (Physics.CheckBox(p + Vector3.up * 0.75f, new Vector3(0.35f, 0.6f, 0.35f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 0.7f, ~0, QueryTriggerInteraction.Ignore)) return false;
            var ojo = new Vector3(desde.x, 1f, desde.z);
            var d = new Vector3(p.x, 1f, p.z) - ojo;
            return !Physics.SphereCast(ojo, 0.2f, d, out var h, d.magnitude, ~0, QueryTriggerInteraction.Ignore) || h.collider.GetComponentInParent<Jugador>();
        }

        /// <summary>Un sitio libre alrededor.</summary>
        static bool HuecoLibre(Vector3 desde, float min, float max, out Vector3 p)
        {
            for (int i = 0; i < 60; i++)
            {
                float a = Random.value * Mathf.PI * 2f, d = Random.Range(min, max);
                p = new Vector3(desde.x + Mathf.Cos(a) * d, 0, desde.z + Mathf.Sin(a) * d);
                if (Libre(desde, p)) return true;
            }
            p = default;
            return false;
        }

        /// <summary>Deja caer uno (también lo usan las pruebas).</summary>
        public void Soltar(Tipo t, Vector3 pos)
        {
            if (!Red.Simula) return;
            ultimoCaido = Time.time;
            Caidos.Add(new Caido { id = siguienteId++, tipo = t, pos = pos, queda = vida });
        }

        void Quitar(int i)
        {
            if (Caidos[i].go) Destroy(Caidos[i].go);
            Caidos.RemoveAt(i);
        }

        // ------------------------------------------------------------------ activarlo
        bool arrasando;
        void Activar(Jugador j, Tipo t)
        {
            serie++;
            float dura = Duracion[(int)t];
            if (dura > 0) activo[(int)t] = dura;
            Activado(t, j.IdPartida, j.NombrePartida);
            switch (t)
            {
                case Tipo.Reinicio:
                    var ga = GestorAverias.Instancia;
                    if (!ga) break;
                    arrasando = true;
                    foreach (var s in new List<Servidor>(ga.Equipos)) if (s && s.Roto && s.tipo != TipoDispositivo.Portatil) s.ArreglarDeGolpe();
                    arrasando = false;
                    break;
                case Tipo.Copia:
                    foreach (var d in FindObjectsByType<Dispensador>()) if (d) d.Rellenar(d.maximo);
                    break;
                case Tipo.Overclock:
                    foreach (var x in Jugador.Todos) if (x) x.DarImpulso(Jugador.Impulso.Turbo, dura);
                    break;
            }
        }

        int ultimoId;
        /// <summary>Lo que se ve y se oye al activarlo, en cada ordenador.</summary>
        void Activado(Tipo t, int id, string quien)
        {
            UltimoTipo = t; UltimoQuien = quien; ultimoId = id; UltimoCuando = Time.unscaledTime;
            GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.PowerUp);
            foreach (var j in Jugador.Todos)
            {
                if (!j || j.IdPartida != id) continue;
                Estallido(j.transform, Colores[(int)t]);
                break;
            }
        }

        // ------------------------------------------------------------------ aspecto
        static GameObject Modelo(Tipo t, Transform padre, float alto)
        {
            var g = Paleta.Prop("Power_" + Modelos[(int)t], padre, Vector3.zero, 0, alto);
            return g ? g : Paleta.Forma(PrimitiveType.Sphere, padre, Vector3.zero, Vector3.one * 0.4f, Colores[(int)t]);
        }

        void Vestir(Caido c)
        {
            var col = Colores[(int)c.tipo];
            c.go = new GameObject("Power-up " + Modelos[(int)c.tipo]);
            c.go.transform.SetParent(transform, false);
            c.go.transform.position = c.pos;
            c.giro = new GameObject("Giro").transform;
            c.giro.SetParent(c.go.transform, false);
            Modelo(c.tipo, c.giro, 0);
            foreach (var r in c.giro.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Paleta.Etiqueta(c.go.transform, Nombres[(int)c.tipo], new Vector3(0, 1.75f, 0), 0.06f, col);

            // resplandor: halo detrás, charco de luz en el suelo y motas que suben
            Halo(c.go.transform, new Vector3(0, 0.95f, 0), new Vector3(1.7f, 1.9f, 1f), Tema.ConAlfa(col, 0.55f), true);
            Halo(c.go.transform, new Vector3(0, 0.03f, 0), new Vector3(2.1f, 2.1f, 1f), Tema.ConAlfa(col, 0.5f), false);
            Motas(c.go.transform, col);
            var l = new GameObject("Brillo").AddComponent<Light>();
            l.transform.SetParent(c.go.transform, false); l.transform.localPosition = new Vector3(0, 1.1f, 0);
            l.type = LightType.Point; l.color = col; l.range = 3.5f; l.intensity = 1.8f; l.shadows = LightShadows.None;

            GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.PowerCae, c.pos + Vector3.up);
        }

        static void Halo(Transform padre, Vector3 pos, Vector3 tam, Color c, bool aLaCamara)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Halo";
            q.transform.SetParent(padre, false);
            q.transform.localPosition = pos; q.transform.localScale = tam;
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = Ambiente.MaterialParticulas;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            // el color va en los vértices: así todos usan el mismo material
            var m = q.GetComponent<MeshFilter>().mesh;
            m.colors = new[] { c, c, c, c };
            if (aLaCamara) q.AddComponent<MirarCamara>(); else q.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        /// <summary>Chispazo de luz alrededor de quien lo activa.</summary>
        static void Estallido(Transform quien, Color c)
        {
            var go = new GameObject("Estallido");
            go.transform.SetParent(quien, false);
            go.transform.localPosition = Vector3.up * 0.9f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(c, Color.white, 0.6f), c);
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.35f;
            var fr = ps.limitVelocityOverLifetime; fr.enabled = true; fr.dampen = 0.12f; fr.limit = 0.4f;
            var tam = ps.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Ambiente.MaterialParticulas;
            ps.Play(); ps.Emit(60);
            Destroy(go, 1f);
        }

        static void Motas(Transform padre, Color c)
        {
            var go = new GameObject("Motas");
            go.transform.SetParent(padre, false);
            go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(c, Color.white, 0.6f), c);
            main.maxParticles = 40;
            var em = ps.emission; em.rateOverTime = 16f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.45f;
            var tam = ps.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Ambiente.MaterialParticulas;
            ps.Play();
        }

        void Dibujar(Caido c)
        {
            if (!c.go) Vestir(c);
            // cae desde arriba, bota y se queda flotando; al final parpadea, cada vez más deprisa
            float e = c.edad, y = 0.95f + 0.1f * Mathf.Sin(e * 2.6f);
            if (e < 0.7f) { float k = e / 0.7f; y += k < 0.55f ? 3.2f * (1f - k * k / 0.3025f) : 0.45f * Mathf.Sin((k - 0.55f) / 0.45f * Mathf.PI); }
            c.giro.localPosition = new Vector3(0, y, 0);
            c.giro.localRotation = Quaternion.Euler(0, e * 95f, 0);
            c.giro.localScale = Vector3.one * (Mathf.Clamp01(e * 6f) * 1.25f);
            bool ver = c.queda > 6f || Mathf.Repeat(c.queda * (c.queda < 2.5f ? 5f : 2.5f), 1f) > 0.35f;
            if (c.giro.gameObject.activeSelf != ver) c.giro.gameObject.SetActive(ver);
        }

        // ---- iconos para el HUD: una foto de cada modelo, hecha una vez ----
        static readonly Texture2D[] iconos = new Texture2D[Cantidad];
        public static Texture2D Icono(Tipo t)
        {
            int i = (int)t;
            if (iconos[i]) return iconos[i];
            const int T = 160;
            var sitio = new Vector3(-400, 0, 400);
            var raiz = new GameObject("Foto de power-up"); raiz.transform.position = sitio;
            Modelo(t, raiz.transform, 0);
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(raiz.transform, false);
            luz.transform.localPosition = new Vector3(-0.6f, 0.9f, -1.2f); luz.type = LightType.Point; luz.range = 5; luz.intensity = 2.2f; luz.renderMode = LightRenderMode.ForcePixel;
            var cam = new GameObject("Cámara").AddComponent<Camera>(); cam.transform.SetParent(raiz.transform, false); cam.enabled = false;
            cam.transform.localPosition = new Vector3(0, 0.12f, -1.5f); cam.transform.LookAt(sitio);
            cam.orthographic = true; cam.orthographicSize = 0.33f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 4;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
            var rt = RenderTexture.GetTemporary(T, T, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            cam.targetTexture = rt; cam.Render();
            var antes = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(T, T, TextureFormat.RGBA32, false) { name = "Icono " + Modelos[i], hideFlags = HideFlags.DontSave };
            tex.ReadPixels(new Rect(0, 0, T, T), 0, 0); tex.Apply();
            RenderTexture.active = antes; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
            raiz.SetActive(false); Destroy(raiz);
            return iconos[i] = tex;
        }

        // ------------------------------------------------------------------ red
        public void EscribirRed(FastBufferWriter w)
        {
            w.WriteValueSafe((byte)Caidos.Count);
            foreach (var c in Caidos) { w.WriteValueSafe(c.id); w.WriteValueSafe((byte)c.tipo); w.WriteValueSafe(c.pos); w.WriteValueSafe(c.queda); }
            for (int i = 0; i < Cantidad; i++) w.WriteValueSafe(activo[i]);
            w.WriteValueSafe(serie); w.WriteValueSafe((byte)UltimoTipo); w.WriteValueSafe(ultimoId); w.WriteValueSafe(UltimoQuien);
        }

        static readonly HashSet<int> vistos = new HashSet<int>();
        public void LeerRed(FastBufferReader r)
        {
            vistos.Clear();
            r.ReadValueSafe(out byte n);
            for (int k = 0; k < n; k++)
            {
                r.ReadValueSafe(out int id); r.ReadValueSafe(out byte tipo); r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out float queda);
                vistos.Add(id);
                var c = Caidos.Find(x => x.id == id);
                if (c == null) Caidos.Add(new Caido { id = id, tipo = (Tipo)Mathf.Min(tipo, Cantidad - 1), pos = pos, queda = queda });
                else c.queda = queda;
            }
            for (int i = Caidos.Count - 1; i >= 0; i--) if (!vistos.Contains(Caidos[i].id)) Quitar(i);
            for (int i = 0; i < Cantidad; i++)
            {
                r.ReadValueSafe(out float a);
                if (activo[i] > 0 && a <= 0) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.PowerFin);
                activo[i] = a;
            }
            r.ReadValueSafe(out byte s); r.ReadValueSafe(out byte ut); r.ReadValueSafe(out int uid); r.ReadValueSafe(out string quien);
            // la primera foto solo dice por dónde van: lo de antes de entrar no se repite
            if (serieLeida && s != serie) Activado((Tipo)Mathf.Min(ut, Cantidad - 1), uid, quien);
            serie = s; serieLeida = true;
        }
    }
}
