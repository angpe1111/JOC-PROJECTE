using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Animación del extintor al disparar: mientras quien lo lleva apaga un fuego sale un chorro de CO2 de la boquilla
    /// hacia el equipo, con una nube blanca, un silbido y retroceso (el extintor tiembla y se echa un poco atrás).
    /// Se ve en todos los ordenadores: solo mira si el portador lo lleva en la mano y está trabajando, y eso ya
    /// llega por la red (<see cref="Jugador.EspejoEstado"/>).
    /// </summary>
    [RequireComponent(typeof(Objeto))]
    public class ChorroExtintor : MonoBehaviour
    {
        Objeto obj;
        Jugador portador;
        float tBuscar, fuerza, alto = 0.55f;
        ParticleSystem chorro, nube;
        AudioSource silbido;
        Transform visual;
        Vector3 basePos;
        Quaternion baseRot;
        static AudioClip clipSilbido;
        public static AudioClip ClipSilbido => clipSilbido ? clipSilbido : (clipSilbido = Silbido());

        void Awake() => obj = GetComponent<Objeto>();

        void Start()
        {
            visual = transform.Find("ModeloExtintor");
            if (!visual)
                foreach (Transform h in transform)
                    if (h.GetComponentInChildren<MeshRenderer>() && !h.GetComponent<TextMesh>()) { visual = h; break; }
            if (visual) { basePos = visual.localPosition; baseRot = visual.localRotation; }
            if (obj && obj.Def) alto = Mathf.Clamp(obj.Def.escala.y, 0.3f, 0.8f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if ((tBuscar -= dt) <= 0)
            {
                tBuscar = 0.25f;
                portador = null;
                foreach (var j in Jugador.Todos) if (j && j.EnMano == obj) { portador = j; break; }
            }
            bool rocia = portador && portador.EnMano == obj && portador.Trabajando;
            fuerza = Mathf.MoveTowards(fuerza, rocia ? 1f : 0f, dt * (rocia ? 8f : 5f));
            if (fuerza > 0 && !chorro) Crear();
            if (!chorro) return;

            // la boquilla: arriba del extintor, un poco hacia delante; el chorro va hacia el equipo que se apaga
            var boquilla = transform.TransformPoint(new Vector3(0, alto * 0.92f, 0.07f));
            Vector3 objetivo;
            if (portador && portador.Mirando) objetivo = portador.Mirando.transform.position + Vector3.up * 1.0f;
            else if (portador) objetivo = boquilla + portador.transform.forward * 2f - Vector3.up * 0.4f;
            else objetivo = boquilla + transform.forward;
            var dir = objetivo - boquilla;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            chorro.transform.SetPositionAndRotation(boquilla, Quaternion.LookRotation(dir));
            nube.transform.position = boquilla;

            var e1 = chorro.emission; e1.rateOverTime = 160f * fuerza;
            var e2 = nube.emission; e2.rateOverTime = 22f * fuerza;
            float vol = fuerza * Opciones.VolumenEfectos * 0.55f;
            silbido.volume = vol;
            silbido.pitch = 0.9f + 0.15f * fuerza + Random.Range(-0.02f, 0.02f);
            if (vol > 0.001f && !silbido.isPlaying) silbido.Play();
            else if (vol <= 0.001f && silbido.isPlaying) silbido.Stop();

            // retroceso: tiembla y se inclina hacia atrás mientras dispara
            if (visual)
            {
                float s = fuerza;
                var temblor = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * 0.007f * s;
                visual.localPosition = basePos + temblor + new Vector3(0, 0, -0.025f * s);
                visual.localRotation = baseRot * Quaternion.Euler(-9f * s + Random.Range(-1.5f, 1.5f) * s, Random.Range(-1.5f, 1.5f) * s, 0);
            }
        }

        void Crear()
        {
            chorro = Ambiente.ChorroCO2(transform);
            nube = Ambiente.NubeCO2(transform);
            silbido = gameObject.AddComponent<AudioSource>();
            silbido.clip = clipSilbido ? clipSilbido : (clipSilbido = Silbido());
            silbido.loop = true; silbido.playOnAwake = false; silbido.volume = 0;
            silbido.spatialBlend = 1; silbido.minDistance = 1.2f; silbido.maxDistance = 14f;
            silbido.rolloffMode = AudioRolloffMode.Linear;
        }

        void OnDisable()
        {
            fuerza = 0;
            if (chorro) { var e = chorro.emission; e.rateOverTime = 0; }
            if (nube) { var e = nube.emission; e.rateOverTime = 0; }
            if (silbido) silbido.Stop();
            if (visual) { visual.localPosition = basePos; visual.localRotation = baseRot; }
        }

        /// <summary>Siseo de gas: ruido suavizado que se repite sin cortes (1 s).</summary>
        static AudioClip Silbido()
        {
            const int f = 44100;
            var d = new float[f];
            float a = 0, b = 0;
            var rnd = new System.Random(3);
            for (int i = 0; i < f; i++)
            {
                float n = (float)rnd.NextDouble() * 2 - 1;
                a += (n - a) * 0.35f;          // quita lo más agudo
                b += (a - b) * 0.02f;          // y lo más grave (queda un "shhh")
                d[i] = (a - b) * 0.8f;
            }
            const int fundido = 2000;          // empalme del final con el principio para que no haga clic
            for (int i = 0; i < fundido; i++) { float t = i / (float)fundido; d[f - fundido + i] = Mathf.Lerp(d[f - fundido + i], d[i], t); }
            var c = AudioClip.Create("silbido extintor", f, 1, f, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
