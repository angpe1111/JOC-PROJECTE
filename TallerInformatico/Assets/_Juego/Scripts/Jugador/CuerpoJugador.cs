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
            CachearDedos();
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

        void LateUpdate()
        {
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
                foreach (var (brazo, s) in new[] { (brazoIzq, -1f), (brazoDer, 1f) })
                {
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

                foreach (var (brazo, s) in new[] { (brazoIzq, -1f), (brazoDer, 1f) })
                {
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
