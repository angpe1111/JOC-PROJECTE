using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// La parte que se ve y se oye de la furgoneta. Todo sale de la fase y su tiempo (no guarda estado propio), así que en red
    /// cada ordenador dibuja la misma maniobra sin enviar nada más.
    /// Llega: bocina y persiana, marcha atrás en curva con pitidos e intermitentes, frenazo, se asienta y abre las puertas.
    /// Se va: cierra de un portazo, arranca con humo, acelera y baja la persiana.
    /// </summary>
    public partial class Furgoneta
    {
        const float Cerrar = 0.9f;        // lo que tarda en cerrar las puertas antes de arrancar
        const float RadioRueda = 0.34f;

        Transform chasis, bisagraIzq, bisagraDer;
        readonly Transform[] ruedas = new Transform[4];          // giran; las dos de delante, además, hacen de dirección
        readonly List<GameObject> porton = new List<GameObject>(), techo = new List<GameObject>(), cajas = new List<GameObject>();
        readonly List<Renderer> pilotos = new List<Renderer>(), intermitentes = new List<Renderer>(), faros = new List<Renderer>();
        Material pilotoApagado, interApagado, faroApagado;
        Renderer atrasIzq, atrasDer, avisador;
        ParticleSystem tubo, polvo;
        AudioSource motor;
        Vector3 persianaEn;

        /// <summary>Reparte las piezas del modelo en ruedas, chasis y puertas con bisagra. Se hace al arrancar: la escena no cambia.</summary>
        void Montar()
        {
            if (!cuerpo || !Application.isPlaying) return;
            if (persiana) persianaEn = persiana.localPosition;
            // cajas de dentro: lo que cuelga directamente del cuerpo y no es el modelo ni las puertas
            Transform modelo = null;
            foreach (var t in cuerpo.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Neumático")) { modelo = t; break; }
            while (modelo && modelo.parent != cuerpo) modelo = modelo.parent;
            foreach (Transform h in cuerpo) if (h != modelo && h != puertas && h != puertasCerradas && modelo) cajas.Add(h.gameObject);

            chasis = new GameObject("Chasis").transform;
            chasis.SetParent(cuerpo, false);
            chasis.localPosition = new Vector3(0, 0.35f, 0);
            var hijos = new List<Transform>();
            foreach (Transform h in cuerpo) if (h != chasis) hijos.Add(h);
            foreach (var h in hijos) h.SetParent(chasis, true);

            foreach (var r in chasis.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                if (n.StartsWith("Piloto")) { pilotos.Add(r); pilotoApagado = r.sharedMaterial; }
                else if (n.StartsWith("Intermitente") || n.StartsWith("Luz de techo")) { intermitentes.Add(r); interApagado = r.sharedMaterial; }
                else if (n.StartsWith("Faro")) { faros.Add(r); faroApagado = r.sharedMaterial; }
            }

            // ruedas: un eje por neumático y, dentro, su llanta y su buje
            int k = 0;
            var partes = new List<Renderer>();
            foreach (var r in chasis.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Llanta") || r.name.StartsWith("Buje")) partes.Add(r);
            foreach (var r in chasis.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("Neumático") || k >= 4) continue;
                var eje = new GameObject("Rueda " + k).transform;
                eje.SetParent(cuerpo, false);
                eje.position = r.bounds.center;
                foreach (var p in partes) if ((p.bounds.center - r.bounds.center).sqrMagnitude < 0.09f) p.transform.SetParent(eje, true);
                r.transform.SetParent(eje, true);
                ruedas[k++] = eje;
            }

            // puertas de atrás: cuelgan de su bisagra y se abren girando
            if (puertas)
            {
                foreach (Transform h in new List<Transform>(Hijos(puertas)))
                {
                    if (h.name != "Puerta") continue;
                    float s = Mathf.Sign(h.localPosition.x);
                    var b = new GameObject("Bisagra").transform;
                    b.SetParent(chasis, false);
                    b.position = puertas.TransformPoint(new Vector3(0.94f * s, 1.2f, -1.81f));
                    h.localScale = new Vector3(h.localScale.x, h.localScale.y, 0.935f);   // un poco más anchas: cerradas quedaba una rendija en medio
                    h.localPosition = new Vector3(0.94f * s, h.localPosition.y, -1.81f - 0.4675f);
                    h.SetParent(b, true);
                    if (s < 0) bisagraIzq = b; else bisagraDer = b;
                }
            }
            if (puertasCerradas)
                foreach (var h in Hijos(puertasCerradas)) (h.name.StartsWith("Techo") ? techo : porton).Add(h.gameObject);
            if (bisagraIzq && bisagraDer) foreach (var p in porton) p.SetActive(false);   // ahora cierran las puertas de verdad

            Renderer Luz(float x, float y, float z, Vector3 tam)
            {
                var g = Paleta.Forma(PrimitiveType.Cube, cuerpo, new Vector3(x, y, z), tam, new Color(0.75f, 0.75f, 0.75f));
                g.name = "Luz"; g.transform.SetParent(chasis, true);
                var r = g.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return r;
            }
            atrasIzq = Luz(-0.84f, 0.68f, -1.83f, new Vector3(0.12f, 0.12f, 0.04f));
            atrasDer = Luz(0.84f, 0.68f, -1.83f, new Vector3(0.12f, 0.12f, 0.04f));
            intermitentes.Add(Luz(-0.84f, 1.2f, -1.83f, new Vector3(0.12f, 0.1f, 0.04f)));
            intermitentes.Add(Luz(0.84f, 1.2f, -1.83f, new Vector3(0.12f, 0.1f, 0.04f)));

            // avisador naranja al lado de la persiana
            if (persiana)
            {
                avisador = Paleta.Forma(PrimitiveType.Sphere, transform, new Vector3(1.62f, 2.75f, -1.62f), new Vector3(0.2f, 0.24f, 0.2f), new Color(0.45f, 0.25f, 0.05f)).GetComponent<Renderer>();
                avisador.name = "Avisador"; avisador.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            tubo = Ambiente.Humo(cuerpo, new Vector3(0.6f, 0.3f, -1.95f));
            var main = tubo.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.75f, 0.75f, 0.78f, 0.6f);
            main.maxParticles = 90;
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            polvo = Ambiente.PolvoPasos(cuerpo);

            motor = cuerpo.gameObject.AddComponent<AudioSource>();
            motor.loop = true; motor.playOnAwake = false; motor.spatialBlend = 1f; motor.minDistance = 4f; motor.maxDistance = 26f;
            motor.rolloffMode = AudioRolloffMode.Linear; motor.dopplerLevel = 0;
        }

        static List<Transform> Hijos(Transform t) { var l = new List<Transform>(); foreach (Transform h in t) l.Add(h); return l; }

        // ------------------------------------------------------------------ la maniobra, como función del tiempo
        /// <summary>Lo lejos que está: 1 = en la calle, 0 = aparcada.</summary>
        float Fuera(Fase f, float tt)
        {
            switch (f)
            {
                case Fase.Llegando:
                {
                    float u = Mathf.Clamp01((tt - Espera) / entrada);
                    // entra con decisión, frena, se queda un momento a un metro y termina despacio
                    if (u < 0.68f) { float a = 1f - u / 0.68f; return 0.075f + 0.925f * Mathf.Pow(a, 1.8f); }
                    if (u < 0.77f) return 0.075f;
                    return 0.075f * (1f - Suave((u - 0.77f) / 0.23f));
                }
                case Fase.Saliendo:
                {
                    float u = Mathf.Clamp01((tt - Cerrar) / (entrada - Cerrar));
                    return u * u * (1.35f - 0.35f * u);   // acelera
                }
                case Fase.Aparcada: return 0f;
                default: return 1f;
            }
        }

        /// <summary>Desvío hacia un lado: viene de la calle en curva y se endereza antes de llegar a la persiana.</summary>
        static float Lado(float f) => 1.25f * Suave(Mathf.Clamp01((f - 0.2f) / 0.8f));

        void Dibujar()
        {
            float f = Fuera(Estado, t), largo = recorrido.magnitude;
            const float e = 0.04f;
            float antes = Fuera(Estado, t - e), luego = Fuera(Estado, t + e);
            float vel = (luego - antes) / (2 * e) * largo;                       // m/s; negativa = marcha atrás hacia dentro
            float ace = (luego - 2 * f + antes) / (e * e) * largo;
            bool llega = Estado == Fase.Llegando && t >= Espera, sale = Estado == Fase.Saliendo, enMarcha = llega || sale;

            if (cuerpo)
            {
                bool visible = f < 0.999f;
                if (cuerpo.gameObject.activeSelf != visible) cuerpo.gameObject.SetActive(visible);
                var paso = recorrido.normalized;
                cuerpo.localPosition = posAparcada + recorrido * f + Vector3.right * Lado(f);
                // mira hacia donde va la curva
                float giro = Mathf.Atan2((Lado(f + 0.01f) - Lado(f - 0.01f)) / 0.02f, largo) * Mathf.Rad2Deg;
                cuerpo.localRotation = Quaternion.Euler(0, 180f - giro, 0);
                if (chasis) Carroceria(f, vel, ace, giro, largo);
            }

            // ---- puertas y techo ----
            float abiertas = Estado == Fase.Aparcada ? Suave(Mathf.Clamp01((t - 0.35f) / 0.75f)) : sale ? 1f - Suave(Mathf.Clamp01(t / (Cerrar - 0.25f))) : 0f;
            if (chasis)
            {
                // abiertas del todo quedan rectas hacia atrás; cerradas, giradas 90º tapando el hueco
                if (bisagraIzq) bisagraIzq.localRotation = Quaternion.Euler(0, -90f * (1f - abiertas), 0);
                if (bisagraDer) bisagraDer.localRotation = Quaternion.Euler(0, 90f * (1f - abiertas), 0);
                foreach (var g in techo) if (g && g.activeSelf != abiertas < 0.5f) g.SetActive(abiertas < 0.5f);
                int ver = Estado == Fase.Saliendo || Estado == Fase.Fuera ? 0 : carga.Count;
                for (int i = 0; i < cajas.Count; i++) if (cajas[i] && cajas[i].activeSelf != i < ver) cajas[i].SetActive(i < ver);
                if (puertas && puertas.gameObject.activeSelf != abiertas > 0.3f) puertas.gameObject.SetActive(abiertas > 0.3f);   // la luz de la caja
            }
            else
            {
                if (puertas) puertas.gameObject.SetActive(Estado == Fase.Aparcada);
                if (puertasCerradas) puertasCerradas.gameObject.SetActive(Estado != Fase.Aparcada);
            }

            if (persiana) Persiana();
            if (!chasis) return;
            Luces(vel, ace, enMarcha);
            Sonidos(vel, ace, enMarcha);
            Camara();
        }

        /// <summary>Suspensión, vibración del motor y ruedas.</summary>
        void Carroceria(float f, float vel, float ace, float giro, float largo)
        {
            // al frenar marcha atrás se hunde de atrás; al arrancar hacia delante, también. Al parar, un par de vaivenes
            float cabeceo = Mathf.Clamp(-ace * 0.45f, -2.6f, 2.6f), balanceo = Mathf.Clamp(giro * vel * 0.03f, -1.6f, 1.6f), bote = 0;
            if (Estado == Fase.Aparcada && t < 2f) cabeceo += 1.7f * Mathf.Exp(-3.2f * t) * Mathf.Cos(13f * t);
            bool motorOn = MotorEnMarcha;
            if (motorOn) { bote = Mathf.Sin(Time.time * 47f) * 0.004f; balanceo += Mathf.Sin(Time.time * 31f) * 0.12f; }
            if (Mathf.Abs(vel) > 0.5f) bote += Mathf.PerlinNoise(f * largo * 1.7f, 0.3f) * 0.025f;
            cabeceoVe = Mathf.Lerp(cabeceoVe, cabeceo, 1f - Mathf.Exp(-14f * Time.deltaTime));
            chasis.localRotation = Quaternion.Euler(cabeceoVe, 0, balanceo);
            chasis.localPosition = new Vector3(0, 0.35f + bote, 0);

            float vueltas = -f * largo / RadioRueda * Mathf.Rad2Deg;   // lo que ha rodado
            float volante = Mathf.Clamp(-giro * 2.4f, -28f, 28f);
            foreach (var r in ruedas)
            {
                if (!r) continue;
                bool delante = r.localPosition.z > 0;
                r.localRotation = Quaternion.Euler(0, delante ? volante : 0, 0) * Quaternion.Euler(-vueltas, 0, 0);
            }
        }
        float cabeceoVe;

        bool MotorEnMarcha => Estado == Fase.Llegando && t >= Espera - 0.2f || Estado == Fase.Aparcada && t < 1.4f || Estado == Fase.Saliendo && t > Cerrar - 0.35f;

        void Persiana()
        {
            // sube 2 s antes de que asome la furgoneta y baja cuando ya está fuera (el pivote está arriba)
            float x;
            switch (Estado)
            {
                case Fase.Llegando: x = Mathf.Clamp01((t - (Espera - 2f)) / 2f); break;
                case Fase.Aparcada: x = 1f; break;
                case Fase.Saliendo: x = 1f - Mathf.Clamp01((t - entrada * 0.68f) / (entrada * 0.32f)); break;
                default: x = 0f; break;
            }
            bool semueve = x > 0.001f && x < 0.999f;
            persiana.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.1f, Suave(x)), 1f);
            persiana.localPosition = persianaEn + (semueve && Time.timeScale > 0 ? new Vector3(Mathf.Sin(Time.time * 60f) * 0.008f, 0, Mathf.Sin(Time.time * 43f) * 0.012f) : Vector3.zero);
            if (avisador)
            {
                bool on = (semueve || Estado == Fase.Llegando && t > Espera - 3f || Estado == Fase.Saliendo) && Mathf.Repeat(t, 0.5f) < 0.28f;
                avisador.sharedMaterial = on ? Paleta.Luz(new Color(1f, 0.55f, 0.08f)) : Paleta.De(new Color(0.45f, 0.25f, 0.05f));
            }
        }

        void Luces(float vel, float ace, bool enMarcha)
        {
            bool frena = enMarcha && vel * ace < -0.5f || Estado == Fase.Llegando && t >= Espera && Mathf.Abs(vel) < 0.3f || Estado == Fase.Aparcada && t < 1.4f;
            bool atras = Estado == Fase.Llegando && t >= Espera;
            bool parpadeo = (atras || Estado == Fase.Aparcada || Estado == Fase.Saliendo && t < Cerrar) && Mathf.Repeat(t, 0.7f) < 0.36f;
            var rojo = Paleta.Luz(new Color(1f, 0.08f, 0.05f)); var naranja = Paleta.Luz(new Color(1f, 0.5f, 0.06f)); var blanca = Paleta.Luz(new Color(1f, 0.97f, 0.88f));
            var gris = Paleta.De(new Color(0.75f, 0.75f, 0.75f));
            foreach (var r in pilotos) if (r) r.sharedMaterial = frena ? rojo : pilotoApagado;
            foreach (var r in intermitentes) if (r) r.sharedMaterial = parpadeo ? naranja : interApagado;
            foreach (var r in faros) if (r) r.sharedMaterial = MotorEnMarcha ? blanca : faroApagado;
            atrasIzq.sharedMaterial = atrasDer.sharedMaterial = atras ? blanca : gris;
            var em = tubo.emission; em.enabled = MotorEnMarcha; em.rateOverTime = 10f + Mathf.Clamp(ace, 0, 6f) * 7f;
        }

        // ------------------------------------------------------------------ sonidos: cada uno en su momento, una vez
        readonly HashSet<int> hechos = new HashSet<int>();
        Fase faseSonido;
        void Sonar(int id, float cuando, GestorSonido.Sonido s)
        {
            if (t < cuando || !hechos.Add(id)) return;
            if (t - cuando < 0.4f) GestorSonido.Instancia?.TocarLocal(s, cuerpo && cuerpo.gameObject.activeSelf ? cuerpo.position + Vector3.up : transform.position + Vector3.up * 2f);
        }

        void Sonidos(float vel, float ace, bool enMarcha)
        {
            if (faseSonido != Estado) { faseSonido = Estado; hechos.Clear(); }
            switch (Estado)
            {
                case Fase.Llegando:
                    Sonar(1, Espera - 2f, GestorSonido.Sonido.Persiana);
                    Sonar(2, Espera - 0.7f, GestorSonido.Sonido.Bocina);
                    Sonar(3, Espera + entrada * 0.55f, GestorSonido.Sonido.Frenazo);
                    if (t >= Espera && t < Espera + entrada * 0.97f) { int n = (int)((t - Espera) / 0.6f); Sonar(100 + n, Espera + n * 0.6f, GestorSonido.Sonido.MarchaAtras); }
                    if (t >= Espera + entrada * 0.55f && t < Espera + entrada * 0.68f && polvo && Time.timeScale > 0) polvo.Emit(1);
                    break;
                case Fase.Aparcada:
                    Sonar(1, 0f, GestorSonido.Sonido.Frenazo);
                    Sonar(2, 0.4f, GestorSonido.Sonido.Portazo);
                    break;
                case Fase.Saliendo:
                    Sonar(1, Cerrar - 0.27f, GestorSonido.Sonido.Portazo);
                    Sonar(2, entrada * 0.68f, GestorSonido.Sonido.Persiana);
                    if (t > Cerrar && t < Cerrar + 0.5f && polvo && Time.timeScale > 0) polvo.Emit(1);
                    break;
            }
            // motor: el tono sube con la velocidad y al acelerar
            if (!motor || !motor.isActiveAndEnabled) return;
            var gs = GestorSonido.Instancia;
            if (!motor.clip && gs) motor.clip = gs.ClipDe(GestorSonido.Sonido.Motor);
            bool on = MotorEnMarcha && Time.timeScale > 0;
            motor.volume = Mathf.MoveTowards(motor.volume, on && gs ? gs.volumenEfectos * 0.55f : 0f, Time.unscaledDeltaTime * 2f);
            motor.pitch = Mathf.Lerp(motor.pitch, 0.85f + Mathf.Abs(vel) * 0.09f + Mathf.Clamp(ace, 0, 5) * 0.07f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            if (on && !motor.isPlaying && motor.clip) motor.Play();
            else if (!on && motor.isPlaying && motor.volume < 0.01f) motor.Stop();
        }

        // ------------------------------------------------------------------ cámara de seguridad del muelle (ventanita del HUD)
        Camera camMuelle;
        RenderTexture imagen;
        Light foco;
        float siguienteToma;
        /// <summary>Lo que ve la cámara del muelle, o null si ahora no hay nada que enseñar.</summary>
        public Texture Imagen { get; private set; }

        void Camara()
        {
            bool momento = cine || Estado == Fase.Llegando && t > Espera - 1.6f || Estado == Fase.Aparcada && t < 2.2f && carga.Count > 0;
            var j = Jugador.Local;
            // de cerca ya se ve; y con dos jugadores en la pantalla no hay sitio
            if (!momento || !cine && (!j || JugadoresLocales.Segundo || (j.transform.position - transform.position).sqrMagnitude < 6f * 6f))
            {
                Imagen = null;
                if (imagen && !momento) { imagen.Release(); Destroy(imagen); imagen = null; }
                return;
            }
            if (!camMuelle)
            {
                camMuelle = new GameObject("Cámara del muelle").AddComponent<Camera>();
                camMuelle.transform.SetParent(transform, false);
                camMuelle.transform.localPosition = new Vector3(2.1f, 2.75f, 1.9f);
                camMuelle.transform.LookAt(transform.TransformPoint(new Vector3(0.1f, 0.75f, -3f)));
                camMuelle.enabled = false;   // se dispara a mano, pocas veces por segundo
                foco = new GameObject("Foco").AddComponent<Light>();
                foco.transform.SetParent(camMuelle.transform, false);
                foco.type = LightType.Point; foco.range = 16f; foco.intensity = 1.5f; foco.color = new Color(1f, 0.96f, 0.88f);
                foco.shadows = LightShadows.None; foco.renderMode = LightRenderMode.ForcePixel; foco.enabled = false;
                camMuelle.fieldOfView = 58; camMuelle.nearClipPlane = 0.1f; camMuelle.farClipPlane = 30f;
                camMuelle.clearFlags = CameraClearFlags.SolidColor; camMuelle.backgroundColor = new Color(0.05f, 0.06f, 0.1f);
            }
            int anchoImg = cine ? 1280 : 448;
            if (imagen && imagen.width != anchoImg) { imagen.Release(); Destroy(imagen); imagen = null; }
            if (!imagen) imagen = new RenderTexture(anchoImg, anchoImg * 9 / 16, 16) { name = "Cámara del muelle" };
            if (cine) MoverCamaraCine();
            else if (camaraMovida) { camaraMovida = false; camMuelle.transform.localPosition = new Vector3(2.1f, 2.75f, 1.9f); camMuelle.transform.LookAt(transform.TransformPoint(new Vector3(0.1f, 0.75f, -3f))); camMuelle.fieldOfView = 58; }
            if (cine || Time.unscaledTime >= siguienteToma)
            {
                siguienteToma = Time.unscaledTime + 1f / 15f;
                camMuelle.targetTexture = imagen;
                // barata: sin sombras ni luces por píxel
                float sombra = QualitySettings.shadowDistance; int luces = QualitySettings.pixelLightCount;
                QualitySettings.shadowDistance = 0; QualitySettings.pixelLightCount = 0;
                foco.enabled = true;    // el foco de la propia cámara: solo alumbra en su imagen
                camMuelle.Render();
                foco.enabled = false;
                QualitySettings.shadowDistance = sombra; QualitySettings.pixelLightCount = luces;
            }
            Imagen = imagen;
        }

        bool camaraMovida;
        /// <summary>En el cine no es una cámara fija: baja a ras de suelo mientras entra y luego rodea las puertas.</summary>
        void MoverCamaraCine()
        {
            camaraMovida = true;
            float u = Estado == Fase.Llegando ? Mathf.Clamp01((t - Espera) / entrada) : 1f, v = Estado == Fase.Llegando ? 0 : Estado == Fase.Aparcada ? Mathf.Clamp01(t / 3.2f) : 1f;
            var a = Vector3.Lerp(new Vector3(-1.1f, 0.5f, 2.8f), new Vector3(-0.8f, 0.9f, 2.9f), Suave(u));
            var b = Vector3.Lerp(a, new Vector3(1.7f, 1.75f, 2.4f), Suave(v));
            camMuelle.transform.localPosition = b;
            camMuelle.transform.LookAt(transform.TransformPoint(Vector3.Lerp(new Vector3(0, 1.1f, -5f), new Vector3(0, 1.1f, -1.6f), Suave(Mathf.Max(u * 0.7f, v)))));
            camMuelle.fieldOfView = Mathf.Lerp(46, 56, Suave(v));
        }

        static float Suave(float x) => x * x * (3f - 2f * x);
    }
}
