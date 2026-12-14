using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Sonido sin archivos: todos los efectos y la música se sintetizan al empezar (ondas simples).
    /// Zumbido de los servidores, pitidos, alarma, teléfono, reparado, error, gotas, apagón y música
    /// que se acelera en el último minuto. Para sonidos de verdad, cambia los clips en 'propios'.
    /// </summary>
    public class GestorSonido : MonoBehaviour
    {
        public static GestorSonido Instancia { get; private set; }
        public enum Sonido { Coger, Pitido, Averia, Alarma, Reparado, Error, Gota, Telefono, Apagon, Mision, Golpe, Paso, Cuac, Cadena, Impresora, Cafe, Logro }

        [Range(0, 1)] public float volumenEfectos = 0.6f;
        [Range(0, 1)] public float volumenMusica = 0.18f;
        [Tooltip("Puntos donde suena el zumbido de los racks")]
        public List<Vector3> puntosZumbido = new List<Vector3>();

        const int F = 44100;
        readonly Dictionary<Sonido, AudioClip> clips = new Dictionary<Sonido, AudioClip>();
        AudioSource musica, sonidoUI;
        readonly Dictionary<Sonido, float> ultimo = new Dictionary<Sonido, float>();

        void Awake()
        {
            Instancia = this;
            clips[Sonido.Coger] = Clip("coger", 0.08f, t => Onda(t, 880 + 600 * t / 0.08f) * Env(t, 0.08f));
            clips[Sonido.Pitido] = Clip("pitido", 0.15f, t => Cuadrada(t, 1320) * 0.5f * Env(t, 0.15f));
            clips[Sonido.Averia] = Clip("averia", 0.35f, t => Cuadrada(t, t < 0.17f ? 660 : 440) * 0.4f * Env(t, 0.35f));
            clips[Sonido.Alarma] = Clip("alarma", 0.9f, t => Cuadrada(t, Mathf.Repeat(t, 0.3f) < 0.15f ? 950 : 700) * 0.35f * Env(t, 0.9f));
            clips[Sonido.Reparado] = Clip("reparado", 0.4f, t => Onda(t, t < 0.13f ? 523 : t < 0.26f ? 659 : 784) * Env(t, 0.4f));
            clips[Sonido.Error] = Clip("error", 0.3f, t => Sierra(t, 110) * 0.5f * Env(t, 0.3f));
            clips[Sonido.Gota] = Clip("gota", 0.18f, t => Onda(t, 1400 - 2500 * t) * Mathf.Exp(-t * 25));
            clips[Sonido.Telefono] = Clip("telefono", 1.2f, t => (t < 0.8f ? (Onda(t, 440) + Onda(t, 480)) * 0.4f * (Mathf.Repeat(t, 0.1f) < 0.05f ? 1 : 0.3f) : 0));
            clips[Sonido.Apagon] = Clip("apagon", 1.0f, t => Sierra(t, 60 - 40 * t) * 0.6f * (1 - t));
            // golpe seco: un "toc" grave y un poco de ruido (puñetazos de Albert al reparar)
            clips[Sonido.Golpe] = Clip("golpe", 0.16f, t => (Random.value - 0.5f) * Mathf.Exp(-t * 45) * 0.9f + Onda(t, 95 - 120 * t) * Mathf.Exp(-t * 22));
            // pasos suaves, el cuac del patito, la cisterna, la impresora, la cafetera y un logro
            clips[Sonido.Paso] = Clip("paso", 0.07f, t => (Random.value - 0.5f) * Mathf.Exp(-t * 70) * 0.35f + Onda(t, 70) * Mathf.Exp(-t * 60) * 0.25f);
            clips[Sonido.Cuac] = Clip("cuac", 0.32f, t => Sierra(t, 520 - 500 * t + 40 * Onda(t, 30)) * 0.45f * Env(t, 0.32f) * (0.6f + 0.4f * Onda(t, 18)));
            clips[Sonido.Cadena] = Clip("cadena", 1.6f, t => (Random.value - 0.5f) * 0.6f * Mathf.Clamp01(t * 8) * Mathf.Exp(-t * 1.6f) * (0.7f + 0.3f * Onda(t, 3)));
            clips[Sonido.Impresora] = Clip("impresora", 0.8f, t => (Cuadrada(t, 180) * 0.25f + (Random.value - 0.5f) * 0.2f) * (Mathf.Repeat(t, 0.2f) < 0.12f ? 1 : 0.3f) * Env(t, 0.8f));
            clips[Sonido.Cafe] = Clip("cafe", 1.0f, t => ((Random.value - 0.5f) * 0.35f * (0.5f + 0.5f * Onda(t, 7)) + Onda(t, 150) * 0.1f) * Env(t, 1.0f));
            clips[Sonido.Logro] = Clip("logro", 0.6f, t => (Onda(t, t < 0.15f ? 784 : t < 0.3f ? 988 : 1175) + 0.4f * Onda(t, 1568)) * 0.5f * Env(t, 0.6f));
            clips[Sonido.Mision] = Clip("mision", 0.5f, t => Onda(t, t < 0.25f ? 660 : 880) * 0.6f * Env(t, 0.5f));

            sonidoUI = gameObject.AddComponent<AudioSource>();
            sonidoUI.spatialBlend = 0;
            musica = gameObject.AddComponent<AudioSource>();
            musica.clip = Musica();
            musica.loop = true;
            musica.volume = volumenMusica;
            musica.spatialBlend = 0;
        }

        void Start()
        {
            var zumbido = Clip("zumbido", 2f, t => (Onda(t, 60) * 0.5f + Onda(t, 120) * 0.25f + (Random.value - 0.5f) * 0.15f) * 0.5f);
            foreach (var p in puntosZumbido)
            {
                var go = new GameObject("Zumbido racks");
                go.transform.SetParent(transform, false);
                go.transform.position = p;
                var s = go.AddComponent<AudioSource>();
                s.clip = zumbido; s.loop = true; s.volume = 0.25f; s.spatialBlend = 1; s.minDistance = 1.5f; s.maxDistance = 9f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.Play();
            }
            musica.Play();
        }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp) return;
            // la música se acelera en el último minuto y se apaga en los menús
            musica.pitch = gp.Jugando && gp.Restante < 60f ? 1.18f : 1f;
            musica.volume = Opciones.VolumenMusica * 0.36f * (gp.Jugando ? 1f : 0.6f);
            volumenEfectos = Opciones.VolumenEfectos * 0.75f;
            musica.ignoreListenerPause = gp.Fase == GestorPartida.Estado.Pausa;
        }

        /// <summary>Toca un sonido (en un punto del mundo si se da). No repite el mismo más de 8 veces por segundo.</summary>
        /// <summary>Suena aquí y, si eres el anfitrión, también en los demás ordenadores.</summary>
        public void Tocar(Sonido s, Vector3? donde = null)
        {
            TocarLocal(s, donde);
            Red.DifundirSonido(s, donde);
        }

        /// <summary>Suena solo en este ordenador (botones del menú, sonidos que llegan por la red).</summary>
        public void TocarLocal(Sonido s, Vector3? donde = null)
        {
            if (!clips.TryGetValue(s, out var c)) return;
            if (s != Sonido.Paso && ultimo.TryGetValue(s, out var t) && Time.unscaledTime - t < 0.12f) return;
            if (s == Sonido.Paso && donde.HasValue) { AudioSource.PlayClipAtPoint(c, donde.Value, volumenEfectos * 0.35f); return; }
            ultimo[s] = Time.unscaledTime;
            if (donde.HasValue) AudioSource.PlayClipAtPoint(c, donde.Value, volumenEfectos);
            else sonidoUI.PlayOneShot(c, volumenEfectos);
        }

        public AudioClip Clip(Sonido s) => clips.TryGetValue(s, out var c) ? c : null;

        // ------------------------------------------------------------------ síntesis
        delegate float Muestra(float t);

        static AudioClip Clip(string nombre, float dur, Muestra f)
        {
            int n = Mathf.CeilToInt(dur * F);
            var datos = new float[n];
            for (int i = 0; i < n; i++) datos[i] = Mathf.Clamp(f(i / (float)F), -1f, 1f);
            var c = AudioClip.Create(nombre, n, 1, F, false);
            c.SetData(datos, 0);
            return c;
        }

        static float Onda(float t, float hz) => Mathf.Sin(2 * Mathf.PI * hz * t);
        static float Cuadrada(float t, float hz) => Mathf.Repeat(t * hz, 1f) < 0.5f ? 1f : -1f;
        static float Sierra(float t, float hz) => Mathf.Repeat(t * hz, 1f) * 2f - 1f;
        static float Env(float t, float dur) => Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((dur - t) / (dur * 0.6f));

        /// <summary>Bucle de 16 compases con bajo y arpegio (estilo chiptune tranquilo).</summary>
        static AudioClip Musica()
        {
            const float bpm = 112f;
            float negra = 60f / bpm;
            int[] acordes = { 0, 0, 5, 5, 3, 3, 7, 7, 0, 0, 5, 5, 8, 8, 7, 7 };   // semitonos sobre La
            float dur = acordes.Length * 4 * negra;
            return Clip("musica", dur, t =>
            {
                int compas = Mathf.Min(acordes.Length - 1, (int)(t / (4 * negra)));
                float enCompas = t - compas * 4 * negra;
                float raiz = 110f * Mathf.Pow(2, acordes[compas] / 12f);
                float bajo = Cuadrada(t, raiz) * 0.25f * Mathf.Exp(-Mathf.Repeat(enCompas, negra) * 3f);
                int paso = (int)(enCompas / (negra / 2)) % 4;
                float[] arp = { 1f, 1.26f, 1.5f, 2f };
                float nota = raiz * 2 * arp[paso];
                float a = Onda(t, nota) * 0.18f * Mathf.Exp(-Mathf.Repeat(enCompas, negra / 2) * 6f);
                float bombo = Mathf.Repeat(enCompas, negra) < 0.06f ? Onda(t, 60 - 400 * Mathf.Repeat(enCompas, negra)) * 0.3f : 0f;
                return bajo + a + bombo;
            });
        }
    }
}
