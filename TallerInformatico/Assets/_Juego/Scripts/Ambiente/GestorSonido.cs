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
        public enum Sonido { Coger, Pitido, Averia, Alarma, Reparado, Error, Gota, Telefono, Apagon, Mision, Golpe, Paso, Cuac, Cadena, Impresora, Cafe, Logro, AvCable, AvEnergia, AvCalor, AvVirus, AvRed, AvDesconocida, Marca, Motor, MarchaAtras, Persiana, Portazo, Frenazo, Bocina, PowerCae, PowerUp, PowerFin, Derrota, Clonc, Madera, Chispa,
            Zas, Bum, Caminata, Tension, Foto, Trueno, Lluvia, Trombon, Pisada }   // los de las cinemáticas (solo suenan en cada ordenador)

        [Range(0, 1)] public float volumenEfectos = 0.6f;
        [Range(0, 1)] public float volumenMusica = 0.18f;
        [Tooltip("Puntos donde suena el zumbido de los racks")]
        public List<Vector3> puntosZumbido = new List<Vector3>();

        const int F = 44100;
        readonly Dictionary<Sonido, AudioClip> clips = new Dictionary<Sonido, AudioClip>();
        AudioSource musica, prisa, sonidoUI;
        float nivelPrisa;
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
            // el extintorazo (campana hueca), la puerta reventada y el chisporroteo de una reparación
            clips[Sonido.Clonc] = Clip("clonc", 1.1f, t => (Onda(t, 392) * 0.5f + Onda(t, 1043) * 0.32f * Mathf.Exp(-t * 5) + Onda(t, 1787) * 0.2f * Mathf.Exp(-t * 9)) * Mathf.Exp(-t * 4.2f) + (Random.value - 0.5f) * Mathf.Exp(-t * 90) * 0.8f);
            clips[Sonido.Madera] = Clip("madera", 0.9f, t => (Random.value - 0.5f) * (Mathf.Exp(-t * 11) + 0.5f * Mathf.Exp(-Mathf.Abs(t - 0.14f) * 60) + 0.35f * Mathf.Exp(-Mathf.Abs(t - 0.3f) * 50)) + Onda(t, 70 - 30 * t) * Mathf.Exp(-t * 9) * 0.8f);
            clips[Sonido.Chispa] = Clip("chispa", 0.12f, t => (Random.value - 0.5f) * (Random.value > 0.6f ? 0.6f : 0.1f) * Mathf.Exp(-t * 26));
            clips[Sonido.Golpe] = Clip("golpe", 0.16f, t => (Random.value - 0.5f) * Mathf.Exp(-t * 45) * 0.9f + Onda(t, 95 - 120 * t) * Mathf.Exp(-t * 22));
            // pasos suaves, el cuac del patito, la cisterna, la impresora, la cafetera y un logro
            clips[Sonido.Paso] = Clip("paso", 0.07f, t => (Random.value - 0.5f) * Mathf.Exp(-t * 70) * 0.35f + Onda(t, 70) * Mathf.Exp(-t * 60) * 0.25f);
            clips[Sonido.Cuac] = Clip("cuac", 0.32f, t => Sierra(t, 520 - 500 * t + 40 * Onda(t, 30)) * 0.45f * Env(t, 0.32f) * (0.6f + 0.4f * Onda(t, 18)));
            clips[Sonido.Cadena] = Clip("cadena", 1.6f, t => (Random.value - 0.5f) * 0.6f * Mathf.Clamp01(t * 8) * Mathf.Exp(-t * 1.6f) * (0.7f + 0.3f * Onda(t, 3)));
            clips[Sonido.Impresora] = Clip("impresora", 0.8f, t => (Cuadrada(t, 180) * 0.25f + (Random.value - 0.5f) * 0.2f) * (Mathf.Repeat(t, 0.2f) < 0.12f ? 1 : 0.3f) * Env(t, 0.8f));
            clips[Sonido.Cafe] = Clip("cafe", 1.0f, t => ((Random.value - 0.5f) * 0.35f * (0.5f + 0.5f * Onda(t, 7)) + Onda(t, 150) * 0.1f) * Env(t, 1.0f));
            clips[Sonido.Logro] = Clip("logro", 0.6f, t => (Onda(t, t < 0.15f ? 784 : t < 0.3f ? 988 : 1175) + 0.4f * Onda(t, 1568)) * 0.5f * Env(t, 0.6f));
            // un sonido por tipo de avería, para saber qué ha pasado sin mirar (las piezas usan el de siempre, "averia")
            clips[Sonido.AvCable] = Clip("av_cable", 0.34f, t => Clac(t, 0f) + Clac(t, 0.12f) + Onda(t, 300 - 420 * t) * 0.35f * Env(t, 0.34f));   // clac-clac y tono que cae: algo se ha soltado
            clips[Sonido.AvEnergia] = Clip("av_energia", 0.5f, t => (Sierra(t, 100) * 0.35f + (Random.value - 0.5f) * 0.9f) * (Mathf.Repeat(t * 17f, 1f) < 0.45f ? 1f : 0.12f) * Mathf.Exp(-t * 5f));   // chispazo
            clips[Sonido.AvCalor] = Clip("av_calor", 0.8f, t => (Random.value - 0.5f) * 0.55f * Mathf.Clamp01(t * 6f) * Mathf.Clamp01((0.8f - t) * 3f) + Onda(t, 420 + 500 * t) * 0.16f * Env(t, 0.8f));   // vapor de olla
            clips[Sonido.AvVirus] = Clip("av_virus", 0.55f, t => Cuadrada(t, new[] { 988, 415, 1245, 311, 740, 233 }[Mathf.Min(5, (int)(t / 0.092f))]) * 0.34f * Env(t, 0.55f));   // arpegio roto
            clips[Sonido.AvRed] = Clip("av_red", 0.6f, t => (Onda(t, Mathf.Repeat(t, 0.16f) < 0.08f ? 2100 : 1300) * 0.3f + (t > 0.32f ? (Random.value - 0.5f) * 0.25f : 0)) * Env(t, 0.6f));   // módem
            clips[Sonido.AvDesconocida] = Clip("av_desconocida", 0.6f, t => Onda(t, t < 0.28f ? 392 : 554 + 160 * (t - 0.28f)) * 0.55f * Env(t < 0.28f ? t : t - 0.28f, 0.3f));   // ¿eh?
            // furgoneta: motor diésel (en bucle), pitido de marcha atrás, persiana, puertas, frenos y bocina
            clips[Sonido.Motor] = Clip("motor", 0.5f, t => (Sierra(t, 44) * 0.42f + Onda(t, 88) * 0.3f + Cuadrada(t, 22) * 0.12f) * (0.75f + 0.25f * Onda(t, 22)) * 0.6f);
            clips[Sonido.MarchaAtras] = Clip("marcha_atras", 0.26f, t => Onda(t, 1180) * 0.4f * Mathf.Clamp01(t * 90f) * Mathf.Clamp01((0.26f - t) * 60f));
            clips[Sonido.Persiana] = Clip("persiana", 1.9f, t => ((Random.value - 0.5f) * 0.5f + Sierra(t, 70) * 0.12f) * Mathf.Exp(-Mathf.Repeat(t, 0.085f) * 45f) * Mathf.Clamp01(t * 8f) * Mathf.Clamp01((1.9f - t) * 5f));
            clips[Sonido.Portazo] = Clip("portazo", 0.3f, t => (Random.value - 0.5f) * Mathf.Exp(-t * 38f) * 0.9f + Onda(t, 120 - 150 * t) * Mathf.Exp(-t * 15f) * 0.8f);
            clips[Sonido.Frenazo] = Clip("frenazo", 0.55f, t => (t < 0.3f ? (Onda(t, 2300 - 900 * t) * 0.12f + (Random.value - 0.5f) * 0.12f) * Env(t, 0.3f) : (Random.value - 0.5f) * 0.6f * Mathf.Exp(-(t - 0.3f) * 14f)));   // chirrido y soplido del aire
            clips[Sonido.Bocina] = Clip("bocina", 0.42f, t => (t < 0.14f || t > 0.2f) ? (Cuadrada(t, 370) + Cuadrada(t, 466)) * 0.2f : 0);
            // power-ups: brillo al caer, fanfarria al activarlo y aviso al acabarse
            clips[Sonido.PowerCae] = Clip("power_cae", 0.9f, t => { float f = 1568 - 1046 * Mathf.Min(1, Mathf.Floor(t / 0.07f) * 0.07f / 0.5f); return (Onda(t, f) * 0.3f + Onda(t, f * 2.01f) * 0.16f) * Env(t, 0.9f) * (0.75f + 0.25f * Onda(t, 14)); });
            clips[Sonido.PowerUp] = Clip("power_up", 1.1f, t => { float f = t < 0.1f ? 523 : t < 0.2f ? 659 : t < 0.3f ? 784 : 1047; float e = t < 0.3f ? 1 : Env(t - 0.3f, 0.8f); return (Cuadrada(t, f) * 0.13f + Onda(t, f) * 0.28f + (t > 0.3f ? Onda(t, 1319) * 0.16f + Onda(t, 1568) * 0.12f : 0)) * e; });
            clips[Sonido.PowerFin] = Clip("power_fin", 0.45f, t => Onda(t, t < 0.15f ? 784 : t < 0.3f ? 622 : 466) * 0.35f * Env(t, 0.45f));
            // turno perdido: golpe grave y tres notas que bajan
            clips[Sonido.Derrota] = Clip("derrota", 2.2f, t => { float f = t < 0.45f ? 196 : t < 0.9f ? 185 : 147, u = t < 0.45f ? t : t < 0.9f ? t - 0.45f : t - 0.9f; float e = t < 0.9f ? Env(u, 0.5f) : Env(u, 1.3f); return (Sierra(t, f) * 0.11f + Sierra(t, f * 1.005f) * 0.11f + Onda(t, f / 2) * 0.3f) * e + Onda(t, 70 - 25 * Mathf.Min(1, t)) * Mathf.Exp(-t * 7f) * 0.5f; });
            clips[Sonido.Marca] = Clip("marca", 0.3f, t => (Onda(t, t < 0.1f ? 1047 : 1568) + 0.3f * Onda(t, 3136)) * 0.5f * Env(t, 0.3f));
            clips[Sonido.Mision] = Clip("mision", 0.5f, t => Onda(t, t < 0.25f ? 660 : 880) * 0.6f * Env(t, 0.5f));

            sonidoUI = gameObject.AddComponent<AudioSource>();
            sonidoUI.spatialBlend = 0;
            musica = gameObject.AddComponent<AudioSource>();
            musica.clip = Musica();
            musica.loop = true;
            musica.volume = volumenMusica;
            musica.spatialBlend = 0;
            // segunda capa (charles y caja): entra poco a poco en el último minuto, a la vez que la música acelera
            prisa = gameObject.AddComponent<AudioSource>();
            prisa.clip = Prisa();
            prisa.loop = true;
            prisa.volume = 0;
            prisa.spatialBlend = 0;
            gameObject.AddComponent<MusicaBailes>();
        }

        void Start()
        {
            zumbido = Clip("zumbido", 2f, t => (Onda(t, 60) * 0.5f + Onda(t, 120) * 0.25f + (Random.value - 0.5f) * 0.15f) * 0.5f);
            Zumbar();
            double ya = AudioSettings.dspTime + 0.1;
            musica.PlayScheduled(ya);
            prisa.PlayScheduled(ya);   // a la vez y con el mismo tempo: van siempre juntas
        }

        AudioClip zumbido;
        readonly List<GameObject> zumbidos = new List<GameObject>();
        /// <summary>El zumbido de los racks, donde estén en el mapa que está puesto.</summary>
        public void Zumbar()
        {
            if (!zumbido) return;   // aún no ha empezado: lo hará Start
            foreach (var z in zumbidos) if (z) Destroy(z);
            zumbidos.Clear();
            if (!Mapas.EnCiudad) foreach (var p in Mapas.EnCircuito ? Mapas.Instancia.zumbidoCircuito : puntosZumbido)
            {
                var go = new GameObject("Zumbido racks");
                go.transform.SetParent(transform, false);
                go.transform.position = p;
                var s = go.AddComponent<AudioSource>();
                s.clip = zumbido; s.loop = true; s.volume = 0.25f; s.spatialBlend = 1; s.minDistance = 1.5f; s.maxDistance = 9f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.Play();
                zumbidos.Add(go);
            }
        }

        /// <summary>Las dos músicas vuelven a empezar en ese instante (AudioSettings.dspTime): la del menú entra justo al acabar la intro.</summary>
        public void MusicaDesde(double cuando)
        {
            foreach (var m in new[] { musica, prisa })
            {
                if (!m) continue;
                m.Stop();
                m.timeSamples = 0;
                m.PlayScheduled(cuando);
            }
        }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp) return;
            // la música se acelera en el último minuto y se apaga en los menús
            float aprieta = gp.EsContrarreloj ? 30f : gp.EsReparto ? 0.01f : 60f;   // en el contrarreloj casi siempre queda menos de un minuto
            float final_ = gp.Jugando || gp.EnPausa && gp.Restante > 0 ? Mathf.Clamp01((aprieta - gp.Restante) / aprieta) : 0;   // 0 cuando queda un minuto, 1 al acabar
            bool ultimo60 = gp.Jugando && gp.Restante < aprieta;
            musica.pitch = prisa.pitch = ultimo60 ? Mathf.Lerp(1.08f, 1.36f, final_) : 1f;
            musica.volume = Opciones.VolumenMusica * 0.36f * (gp.Jugando ? 1f : 0.6f) * MusicaBailes.Fondo * RecursosRumanos.Musica * MusicaReparto.Fondo;
            nivelPrisa = Mathf.MoveTowards(nivelPrisa, ultimo60 ? Opciones.VolumenMusica * Mathf.Lerp(0.14f, 0.42f, final_) : 0, Time.unscaledDeltaTime * 0.3f);
            prisa.volume = nivelPrisa * MusicaBailes.Fondo * MusicaReparto.Fondo;
            volumenEfectos = Opciones.VolumenEfectos * 0.75f;
            musica.ignoreListenerPause = prisa.ignoreListenerPause = gp.Fase == GestorPartida.Estado.Pausa;
        }

        /// <summary>Toca un sonido (en un punto del mundo si se da). No repite el mismo más de 8 veces por segundo.</summary>
        /// <summary>Suena aquí y, si eres el anfitrión, también en los demás ordenadores.</summary>
        public void Tocar(Sonido s, Vector3? donde = null)
        {
            TocarLocal(s, donde);
            Red.DifundirSonido(s, donde);
        }

        /// <summary>Suena solo en este ordenador (botones del menú, sonidos que llegan por la red).</summary>
        /// <summary>El clip tal cual, para los que suenan en bucle con su propia fuente (el motor de la furgoneta).</summary>
        public AudioClip ClipDe(Sonido s) => clips.TryGetValue(s, out var c) ? c : null;

        public void TocarLocal(Sonido s, Vector3? donde = null)
        {
            if (!clips.TryGetValue(s, out var c) && !(c = DeCine(s))) return;
            if (s != Sonido.Paso && ultimo.TryGetValue(s, out var t) && Time.unscaledTime - t < 0.12f) return;
            if (s == Sonido.Paso && donde.HasValue) { AudioSource.PlayClipAtPoint(c, donde.Value, volumenEfectos * 0.35f); return; }
            ultimo[s] = Time.unscaledTime;
            string dice = Subtitulo(s);
            if (dice != null) { Subtitulado = dice; SubtituloDonde = donde; SubtituloHasta = Time.unscaledTime + 2.2f; }
            float v = volumenEfectos * (EsAlarma(s) ? Opciones.VolumenAlarmas : 1f);
            if (donde.HasValue) AudioSource.PlayClipAtPoint(c, donde.Value, v);
            else sonidoUI.PlayOneShot(c, v);
        }

        AudioSource notas; static readonly int[] escalon = { 0, 2, 4, 7, 9 };
        /// <summary>El mismo sonido subiendo por la escala: cada truco seguido suena más agudo que el anterior.</summary>
        public void TocarNota(Sonido s, int grado)
        {
            if (!clips.TryGetValue(s, out var c)) return; if (!notas) { notas = gameObject.AddComponent<AudioSource>(); notas.playOnAwake = false; notas.spatialBlend = 0; } grado = Mathf.Clamp(grado, 0, 9); notas.pitch = Mathf.Pow(2, (escalon[grado % 5] + 12 * (grado / 5)) / 12f) * 0.72f; notas.PlayOneShot(c, volumenEfectos * 0.8f);
        }

        // ------------------------------------------------------------------ subtítulos y alarmas
        public static string Subtitulado { get; private set; }
        public static Vector3? SubtituloDonde { get; private set; }
        public static float SubtituloHasta { get; private set; }
        static bool EsAlarma(Sonido s) => s == Sonido.Alarma || s == Sonido.Averia || s >= Sonido.AvCable && s <= Sonido.AvDesconocida;
        static string Subtitulo(Sonido s)
        {
            switch (s)
            {
                case Sonido.Alarma: return "Suena la alarma";
                case Sonido.Averia: case Sonido.AvDesconocida: return "Pitido de avería";
                case Sonido.AvCable: return "Un cable se suelta";
                case Sonido.AvEnergia: return "Chispazo eléctrico";
                case Sonido.AvCalor: return "Un equipo se recalienta";
                case Sonido.AvVirus: return "Suena un virus";
                case Sonido.AvRed: return "La red falla";
                case Sonido.Telefono: return "Suena el teléfono";
                case Sonido.Gota: return "Gotea agua";
                case Sonido.Apagon: return "Se va la luz";
                case Sonido.Bocina: return "Bocina de la furgoneta";
                case Sonido.Impresora: return "La impresora se atasca";
                case Sonido.PowerCae: return "Cae un potenciador";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ los de las cinemáticas
        /// <summary>Se fabrican la primera vez que hacen falta, para no alargar el arranque del juego.</summary>
        public AudioClip DeCine(Sonido s)
        {
            if (clips.TryGetValue(s, out var c)) return c;
            if (s < Sonido.Zas) return null;
            return clips[s] = FabricarDeCine(s);
        }
        /// <summary>Al empezar la escena, para que ninguno dé un tirón en mitad de un plano.</summary>
        public void PrepararCine(params Sonido[] cuales) { foreach (var s in cuales) DeCine(s); }

        static AudioClip FabricarDeCine(Sonido s)
        {
            float grave = 0, banda = 0, fase = 0;   // filtro que se puede mover mientras suena
            float Filtro(float x, float hz, float q, bool bajo)
            {
                float f = 2 * Mathf.Sin(Mathf.PI * Mathf.Min(hz, 6800f) / F);
                grave += f * banda; banda += f * (x - grave - q * banda);
                return bajo ? grave : banda;
            }
            float Ruido() => Random.value * 2 - 1;
            switch (s)
            {
                case Sonido.Zas:   // algo que corta el aire
                    return Clip("zas", 0.42f, t => { float b = Mathf.Sin(Mathf.PI * Mathf.Pow(t / 0.42f, 0.8f)); b *= b; return Filtro(Ruido(), 320 + 2700 * b, 0.5f, false) * b * 0.8f; });
                case Sonido.Bum:   // golpe de cine: grave, largo y un poco roto
                    return Clip("bum", 1.7f, t =>
                    {
                        fase += (36 + 74 * Mathf.Exp(-t * 16)) / F;
                        float g = Mathf.Sin(2 * Mathf.PI * fase) * Mathf.Exp(-t * 2.9f) * 1.5f + Filtro(Ruido(), 180 + 1700 * Mathf.Exp(-t * 14), 0.8f, true) * Mathf.Exp(-t * 6) * 1.1f;
                        return g / (1 + Mathf.Abs(g)) * 1.25f * Mathf.Clamp01((1.7f - t) * 4);
                    });
                case Sonido.Pisada:   // pasos de alguien muy enfadado, al otro lado de la pared
                    return Clip("pisada", 0.5f, t => { fase += (38 + 34 * Mathf.Exp(-t * 26)) / F; return (Mathf.Sin(2 * Mathf.PI * fase) * 0.95f + Filtro(Ruido(), 260, 0.9f, true) * 0.6f) * Mathf.Exp(-t * 10) * Mathf.Clamp01(t * 260); });
                case Sonido.Tension:   // platillo al revés: crece y se corta justo en el golpe
                    return Clip("tension", 0.88f, t =>
                    {
                        float k = t / 0.88f, e = k * k * k; fase += (150 + 210 * k * k) / F;
                        return (Filtro(Ruido(), 2200 + 4300 * k, 0.7f, false) * 0.55f + (Mathf.Sin(2 * Mathf.PI * fase) + Mathf.Sin(2 * Mathf.PI * fase * 1.505f)) * 0.17f) * e * Mathf.Clamp01((0.88f - t) * 120);
                    });
                case Sonido.Foto:   // cortinilla de la cámara y flash cargando
                    return Clip("foto", 0.75f, t =>
                    {
                        fase += Mathf.Lerp(2600, 6200, t / 0.75f) / F;
                        float c1 = Mathf.Exp(-t * 130), c2 = t > 0.075f ? Mathf.Exp(-(t - 0.075f) * 90) : 0;
                        return Ruido() * (c1 * 0.7f + c2 * 0.55f) + Onda(t, 1900) * (c1 + c2) * 0.2f + Mathf.Sin(2 * Mathf.PI * fase) * 0.035f * Mathf.Clamp01((t - 0.1f) * 8) * Mathf.Clamp01((0.75f - t) * 5);
                    });
                case Sonido.Trueno:
                    return Clip("trueno", 3.0f, t =>
                    {
                        float ruge = 0.55f + 0.45f * Mathf.Sin(t * 9.3f + 2 * Mathf.Sin(t * 5.1f));
                        return (Filtro(Ruido(), 90 + 900 * Mathf.Exp(-t * 4), 0.75f, true) * (0.35f + ruge) * Mathf.Exp(-t * 1.25f) * 2.4f + Ruido() * Mathf.Exp(-t * 26) * 0.55f) * Mathf.Clamp01((3f - t) * 1.5f);
                    });
                case Sonido.Trombon:   // el «ua, ua, ua, uaaaa» de quien ha perdido
                    return Clip("trombon", 2.75f, t =>
                    {
                        int n = Mathf.Min(3, (int)(t / 0.38f)); float u = t - n * 0.38f, dura = n < 3 ? 0.35f : 1.55f;
                        float hz = new[] { 233.1f, 220f, 207.7f, 196f }[n];
                        if (n == 3) hz *= 1 + 0.028f * Mathf.Sin(u * 34f) * Mathf.Clamp01(u * 1.6f) - 0.05f * Mathf.Clamp01((u - 0.9f) / 0.65f);
                        fase += hz / F;
                        float x = (Mathf.Repeat(fase, 1f) * 2 - 1) * 0.65f + Mathf.Sin(2 * Mathf.PI * fase) * 0.35f;
                        float ua = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / (n < 3 ? 0.36f : 0.75f)));   // la sordina se abre y se cierra
                        return Filtro(x, 330 + 1500 * ua, 0.55f, true) * Mathf.Clamp01(u * 45) * Mathf.Clamp01((dura - u) * (n < 3 ? 22 : 3.2f)) * 0.5f;
                    });
                case Sonido.Caminata:   // contrabajo, chasquidos y escobillas: un golpe por paso
                {
                    float[] bajo = { 55f, 65.41f, 73.42f, 77.78f, 82.41f, 98f, 82.41f, 77.78f, 55f }; float antes = 0;
                    return Clip("caminata", 4.5f, t =>
                    {
                        const float P = 0.775f, Sw = P * 0.66f;
                        int g = Mathf.Min(4, (int)(t / P)); float c = t - g * P; bool dos = g < 4 && c >= Sw; float n = dos ? c - Sw : c, hz = bajo[g * 2 + (dos ? 1 : 0)];
                        float cuerda = (Onda(n, hz) + 0.5f * Onda(n, hz * 2) + 0.26f * Onda(n, hz * 3) + 0.12f * Onda(n, hz * 4)) * (1 - Mathf.Exp(-n * 260)) * Mathf.Exp(-n * (g == 4 ? 1.9f : dos ? 7f : 4.4f));
                        float v = cuerda * 0.42f + Onda(c, 46 + 50 * Mathf.Exp(-c * 34)) * Mathf.Exp(-c * 11) * 0.42f;
                        float r = Ruido(), agudo = r - antes; antes = r;
                        if (g < 4) v += agudo * (Mathf.Exp(-c * 30) * 0.045f + (dos ? Mathf.Exp(-n * 42) * 0.07f : 0));
                        if (g % 2 == 1 || g == 4) v += (agudo * 0.3f * Mathf.Exp(-c * 75) + Onda(c, 1750) * 0.2f * Mathf.Exp(-c * 58)) * (c < 0.25f ? 1 : 0);   // chasquido de dedos
                        return v * 0.95f * Mathf.Clamp01((4.5f - t) * 3);
                    });
                }
                case Sonido.Lluvia:   // en bucle: el final se funde con el principio
                {
                    int n = 3 * F, m = F / 5; var d = new float[n + m]; float gota = 0, tono = 0;
                    for (int i = 0; i < d.Length; i++)
                    {
                        if (Random.value < 0.0011f) { gota = Random.Range(0.08f, 0.32f); tono = Random.Range(900f, 2600f); }
                        gota *= 0.9975f; fase += tono / F;
                        d[i] = Filtro(Ruido(), 1500, 1.5f, false) * 0.2f + Ruido() * 0.025f + Mathf.Sin(2 * Mathf.PI * fase) * gota * 0.4f;
                    }
                    for (int i = 0; i < m; i++) { float k = i / (float)m; d[i] = d[i] * k + d[n + i] * (1 - k); }
                    System.Array.Resize(ref d, n);
                    var c = AudioClip.Create("lluvia", n, 1, F, false); c.SetData(d, 0); return c;
                }
            }
            return null;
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

        static float Clac(float t, float en) => t < en ? 0 : ((Random.value - 0.5f) * 0.9f + Onda(t, 1800) * 0.3f) * Mathf.Exp(-(t - en) * 90f);

        /// <summary>Un compás de charles en corcheas y caja en el 2 y el 4, al mismo tempo que la música.</summary>
        static AudioClip Prisa()
        {
            const float negra = 60f / 112f;
            return Clip("prisa", 4 * negra, t =>
            {
                float c = Mathf.Repeat(t, negra / 2), n = Mathf.Repeat(t, negra * 2) - negra;
                float charles = (Random.value - 0.5f) * 0.5f * Mathf.Exp(-c * 60f);
                float caja = n >= 0 ? ((Random.value - 0.5f) * 0.9f + Onda(t, 190) * 0.4f) * Mathf.Exp(-n * 22f) : 0;
                return charles + caja;
            });
        }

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
