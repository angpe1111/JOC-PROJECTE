using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Va en cada modelo de personaje (junto a su Animator). Los personajes se importan como Generic:
    /// Unity reproduce las animaciones tal cual se hicieron en Blender (sin convertirlas a "músculos",
    /// que es lo que retorcía hombros y estiraba las mangas). Por eso aquí:
    /// - las manos sujetan lo que lleva el jugador con un IK propio de dos huesos (hombro-codo-mano), después de la animación;
    /// - golpes con sonido y chispas en los momentos exactos de la animación de reparar (Albert).
    /// Los huesos se buscan por nombre (nombres de Mixamo: "mixamorig:LeftArm"...).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CuerpoJugador : MonoBehaviour
    {
        [Tooltip("Momentos (0 a 1) de la animación de reparar en los que un puño golpea; se alternan izquierda y derecha")]
        public float[] golpes = new float[0];
        [Tooltip("Separación de las manos al sujetar algo (metros)")]
        public float separacionManos = 0.12f;

        Animator anim;
        Transform cabeza, pecho;
        float mirada, inclinacion, respiracion;
        Light relleno;
        Jugador jugador;
        float ultimoT = -1, pesoIK, pulsoAgarre;
        bool sujetabaAntes;
        ParticleSystem chispas;
        Transform[] brazoIzq, brazoDer;   // brazo, antebrazo, mano
        readonly System.Collections.Generic.List<(Transform hueso, float angX)> dedosAgarre = new System.Collections.Generic.List<(Transform, float)>();

        void Awake()
        {
            anim = GetComponent<Animator>();
            jugador = GetComponentInParent<Jugador>();
            brazoIzq = new[] { Hueso("LeftArm"), Hueso("LeftForeArm"), Hueso("LeftHand") };
            brazoDer = new[] { Hueso("RightArm"), Hueso("RightForeArm"), Hueso("RightHand") };
            PrepararMarcha();
            CachearDedos();
            cabeza = Hueso("Head");
            pecho = Hueso("Spine2");
            if (jugador && !Opciones.EsGraficaIntegrada)
            {
                relleno = new GameObject("Rebote del taller").AddComponent<Light>();
                relleno.transform.SetParent(transform, false);
                relleno.type = LightType.Point;
                relleno.range = 4.4f;
                relleno.shadows = LightShadows.None;
            }
        }

        void CachearDedos()
        {
            dedosAgarre.Clear();
            string[] lados = { "Left", "Right" };
            (string dedo, float[] angs)[] mapa = {
                ("Index",  new[] { 46f, 60f, 42f }),
                ("Middle", new[] { 50f, 64f, 46f }),
                ("Ring",   new[] { 54f, 68f, 48f }),
                ("Pinky",  new[] { 58f, 70f, 50f }),
                ("Thumb",  new[] { 30f, 36f, 24f }),
            };
            foreach (var lado in lados)
                foreach (var (dedo, angs) in mapa)
                    for (int i = 0; i < 3; i++)
                    {
                        var h = Hueso($"{lado}Hand{dedo}{i + 1}");
                        if (h) dedosAgarre.Add((h, angs[i]));
                    }
        }

        /// <summary>Hueso por nombre ("Head", "LeftHand"...), con o sin el prefijo de Mixamo.</summary>
        public Transform Hueso(string nombre)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == nombre || t.name.EndsWith(":" + nombre)) return t;
            return null;
        }

        // Raúl: los clips originales apenas desplazan los pies en el eje de avance.
        // Aplicar la zancada después del Animator y antes del agarre de objetos.
        Transform[] piernaIzq, piernaDer;
        float fasePaso, pesoPaso, velocidadSuave;
        bool esRaul;

        void PrepararMarcha()
        {
            var modelos = GetComponentInParent<ModelosJugador>();
            esRaul = modelos && modelos.modelos.Length > 0 && modelos.modelos[0] == anim;
            if (!esRaul) return;
            piernaIzq = new[] { Hueso("LeftUpLeg"), Hueso("LeftLeg"), Hueso("LeftFoot") };
            piernaDer = new[] { Hueso("RightUpLeg"), Hueso("RightLeg"), Hueso("RightFoot") };
            // El Animator debe reponer la pose antes de los ajustes aditivos de cada fotograma.
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        void Marcha()
        {
            if (!esRaul || !jugador || !anim.isActiveAndEnabled) return;
            var j = jugador;
            var estado = anim.GetCurrentAnimatorStateInfo(0);
            if ((!estado.IsName("Moverse") && !estado.IsName("Moverse llevando")) ||
                j.Trabajando || j.Celebrando || j.Aturdido > 0 || j.Resbalando ||
                j.Baile != 0 || anim.GetBool("EnElAire"))
            {
                pesoPaso = velocidadSuave = 0;
                return;
            }
            float dt = Time.deltaTime;
            float v = Mathf.Clamp(j.VelocidadActual,0,11);
            velocidadSuave = Mathf.Lerp(velocidadSuave,v,1-Mathf.Exp(-16*dt));
            float carrera = Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.6f,7.4f,velocidadSuave));
            pesoPaso = Mathf.MoveTowards(pesoPaso, Mathf.InverseLerp(.08f,1.3f,v), dt*7);
            if (pesoPaso <= 0) { fasePaso = 0; return; }
            float pasos = Jugador.PasosPorSegundo(velocidadSuave);
            fasePaso = Mathf.Repeat(fasePaso + dt*pasos*.5f,1);
            float amplitud = Mathf.Lerp(.15f,.34f,Mathf.InverseLerp(0,4.6f,velocidadSuave)) + .12f*carrera;
            Zancada(piernaIzq,brazoIzq,fasePaso,amplitud,carrera);
            Zancada(piernaDer,brazoDer,Mathf.Repeat(fasePaso+.5f,1),amplitud,carrera);
        }

        void Zancada(Transform[] pierna, Transform[] brazo, float fase, float amplitud, float carrera)
        {
            if (!pierna[0] || !pierna[1] || !pierna[2]) return;
            var raiz = jugador.transform;
            float onda = Mathf.Cos(fase*Mathf.PI*2);
            float vuelo = Mathf.Max(0,-Mathf.Sin(fase*Mathf.PI*2));
            var pie = pierna[2];
            var rot = pie.rotation;
            Vector3 meta = raiz.InverseTransformPoint(pierna[0].position);
            meta.z = amplitud*onda;
            meta.y = .105f + vuelo*vuelo*Mathf.Lerp(.145f,.325f,carrera);
            DosHuesos(pierna[0],pierna[1],pie,raiz.TransformPoint(meta),pierna[0].position+raiz.forward,pesoPaso);
            pie.rotation = Quaternion.AngleAxis(vuelo*(13+16*carrera)*pesoPaso,raiz.right)*rot;
            if (jugador.ConCarrito || jugador.EnMano || !brazo[0] || !brazo[1]) return;
            brazo[0].rotation = Quaternion.AngleAxis(onda*(18+13*carrera)*pesoPaso,raiz.right)*brazo[0].rotation;
            brazo[1].rotation = Quaternion.AngleAxis(-(10+25*carrera)*pesoPaso,raiz.right)*brazo[1].rotation;
        }

        void LateUpdate()
        {
            if (jugador)
            {
                var j = jugador;
                if (relleno)
                {
                    relleno.enabled = QualitySettings.GetQualityLevel() >= 2 && j.EsPropio &&
                        !(GestorEnergia.Instancia && GestorEnergia.Instancia.Apagon);
                    relleno.transform.position = j.transform.position + Vector3.up * 2.45f
                        + j.transform.right * 0.7f + j.transform.forward * 0.85f;
                    relleno.color = Color.Lerp(relleno.color, j.Trabajando ?
                        new Color(0.38f,0.85f,1f) : new Color(1f,0.84f,0.65f), 1f-Mathf.Exp(-9f*Time.deltaTime));
                    relleno.intensity = j.Trabajando ? 1.65f : 1.05f;
                }
                // El Animator repone la pose antes de aplicar estos offsets en espacio mundo.
                if (anim.isActiveAndEnabled && anim.cullingMode == AnimatorCullingMode.AlwaysAnimate &&
                    !j.Trabajando && !j.Celebrando && j.Baile == 0 && j.Aturdido <= 0 && !j.Resbalando &&
                    !(j.primeraPersona && j.EsPropio))
                {
                    float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
                    float giro = 0;
                    if (j.Mirando)
                    {
                        Vector3 hacia = j.Mirando.transform.position - j.transform.position;
                        hacia.y = 0;
                        giro = Mathf.Clamp(Vector3.SignedAngle(j.transform.forward, hacia, Vector3.up), -26f, 26f);
                    }
                    mirada = Mathf.Lerp(mirada, giro, k);
                    inclinacion = Mathf.Lerp(inclinacion, Mathf.InverseLerp(3,7,j.VelocidadActual)*5f,k);
                    respiracion += Time.deltaTime * 2.8f;
                    if (pecho) pecho.rotation = Quaternion.AngleAxis(inclinacion + 0.85f*Mathf.Sin(respiracion),j.transform.right)*pecho.rotation;
                    if (cabeza) cabeza.rotation = Quaternion.AngleAxis(mirada,Vector3.up)*cabeza.rotation;
                }
            }
            Marcha();
            ManosQueSujetan();
            ComprobarGolpes();
        }

        // ------------------------------------------------------------------ manos que sujetan (IK propio)
        void ManosQueSujetan()
        {
            bool libre = jugador && !jugador.Trabajando && !jugador.Celebrando && jugador.Baile == 0;
            bool empujaCarro = libre && jugador.ConCarrito;
            bool sujetaPieza = libre && !jugador.ConCarrito && jugador.mano && jugador.EnMano;
            bool sujeta = empujaCarro || sujetaPieza;

            if (sujeta && !sujetabaAntes) pulsoAgarre = 1f;   // impulso visual al agarrar pieza o carrito
            sujetabaAntes = sujeta;
            if (pulsoAgarre > 0f) pulsoAgarre = Mathf.Max(0f, pulsoAgarre - Time.deltaTime * 3.2f);

            pesoIK = Mathf.MoveTowards(pesoIK, sujeta ? 1f : 0f, Time.deltaTime * 8f);   // entra y sale suave
            if (pesoIK <= 0.001f || !sujeta) return;
            var cuerpo = jugador.transform;
            var delante = Vector3.ProjectOnPlane(cuerpo.forward, Vector3.up).normalized;

            if (empujaCarro)
            {
                // Manos apoyadas y agarrando el manillar del carrito (carro local z=0.85, asa y=1.0 z=-0.3 -> z=0.55)
                for (int lado = 0; lado < 2; lado++)
                {
                    var brazo = lado == 0 ? brazoIzq : brazoDer;
                    float s = lado == 0 ? -1f : 1f;
                    if (brazo[0] == null || brazo[1] == null || brazo[2] == null) continue;
                    var objetivo = cuerpo.TransformPoint(new Vector3(s * 0.24f, 0.96f, 0.55f));
                    var pista = brazo[0].position + cuerpo.right * (s * 0.30f) - Vector3.up * 0.35f - delante * 0.08f;
                    DosHuesos(brazo[0], brazo[1], brazo[2], objetivo, pista, pesoIK);
                }
            }
            else
            {
                // Durante el primer tramo del agarre, las manos se adelantan ligeramente y se abren antes de cerrar sobre la pieza
                float alcanceExtra = Mathf.Sin(pulsoAgarre * Mathf.PI) * 0.09f;
                float aperturaExtra = pulsoAgarre > 0.5f ? (pulsoAgarre - 0.5f) * 2f * 0.06f : 0f;

                for (int lado = 0; lado < 2; lado++)
                {
                    var brazo = lado == 0 ? brazoIzq : brazoDer;
                    float s = lado == 0 ? -1f : 1f;
                    if (brazo[0] == null || brazo[1] == null || brazo[2] == null) continue;
                    // cada mano a un lado de la pieza y siempre por delante del pecho
                    var centro = jugador.EnMano.transform.position + delante * alcanceExtra;
                    float fondo = Vector3.Dot(centro - brazo[0].position, delante);
                    if (fondo < 0.28f) centro += delante * (0.28f - fondo);
                    var objetivo = centro + cuerpo.right * (s * (separacionManos + aperturaExtra));
                    // el codo hacia fuera y hacia abajo, como cuando se lleva algo de verdad
                    var pista = brazo[0].position + cuerpo.right * (s * 0.35f) - Vector3.up * 0.35f - delante * 0.05f;
                    DosHuesos(brazo[0], brazo[1], brazo[2], objetivo, pista, pesoIK);
                }
            }

            // Articular los dedos: primero se abren al alcanzar, luego envuelven firmemente la pieza o el manillar
            float factorCierre = pulsoAgarre > 0.5f
                ? Mathf.Lerp(1f, -0.35f, (pulsoAgarre - 0.5f) * 2f)
                : (empujaCarro ? 1.1f : 1f);
            float k = pesoIK * factorCierre;
            for (int i = 0; i < dedosAgarre.Count; i++)
            {
                var (hueso, angX) = dedosAgarre[i];
                if (!hueso) continue;
                hueso.localRotation = hueso.localRotation * Quaternion.Euler(angX * k, 0f, 0f);
            }
        }

        /// <summary>IK de dos huesos: coloca la mano en el objetivo doblando el codo hacia la pista. No estira los huesos.</summary>
        static void DosHuesos(Transform a, Transform b, Transform c, Vector3 objetivo, Vector3 pista, float peso)
        {
            float la = Vector3.Distance(a.position, b.position), lb = Vector3.Distance(b.position, c.position);
            var meta = Vector3.Lerp(c.position, objetivo, peso);
            var haciaMeta = meta - a.position;
            float d = Mathf.Clamp(haciaMeta.magnitude, Mathf.Abs(la - lb) + 0.001f, (la + lb) * 0.98f);   // nunca recto del todo: el codo no se da la vuelta
            var dir = haciaMeta.normalized;
            meta = a.position + dir * d;
            var lado = Vector3.ProjectOnPlane(pista - a.position, dir);
            if (lado.sqrMagnitude < 1e-6f) lado = Vector3.ProjectOnPlane(Vector3.down, dir);
            lado.Normalize();
            float cosA = Mathf.Clamp((la * la + d * d - lb * lb) / (2 * la * d), -1f, 1f);
            float angA = Mathf.Acos(cosA);
            var codo = a.position + (dir * Mathf.Cos(angA) + lado * Mathf.Sin(angA)) * la;
            a.rotation = Quaternion.FromToRotation(b.position - a.position, codo - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, meta - b.position) * b.rotation;
        }

        // ------------------------------------------------------------------ golpes con efectos
        void ComprobarGolpes()
        {
            if (golpes.Length == 0 || !jugador || !jugador.Trabajando) { ultimoT = -1; return; }
            var info = anim.GetCurrentAnimatorStateInfo(0);
            if (!info.IsName("Trabajando")) { ultimoT = -1; return; }
            float t = info.normalizedTime % 1f;
            if (ultimoT >= 0)
                for (int i = 0; i < golpes.Length; i++)
                {
                    float g = golpes[i];
                    bool cruza = ultimoT <= t ? (ultimoT < g && g <= t) : (g > ultimoT || g <= t);   // también al dar la vuelta
                    if (cruza) Golpe(i % 2 == 0 ? brazoIzq[2] : brazoDer[2]);
                }
            ultimoT = t;
        }

        void Golpe(Transform hueso)
        {
            var donde = hueso ? hueso.position + transform.forward * 0.08f : transform.position + Vector3.up * 1.1f;
            GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Golpe, donde);   // cada ordenador lo oye a su ritmo (la animación va en todos)
            if (!chispas) chispas = CrearChispas();
            chispas.transform.position = donde;
            chispas.Emit(14);
        }

        ParticleSystem CrearChispas()
        {
            var go = new GameObject("Chispas de golpe");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.5f), new Color(1f, 0.55f, 0.1f));
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var em = ps.emission; em.enabled = false;
            var forma = ps.shape; forma.shapeType = ParticleSystemShapeType.Sphere; forma.radius = 0.03f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Ambiente.MaterialParticulas;
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1.5f;
            return ps;
        }
    }
}
