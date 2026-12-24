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
        [Tooltip("Los golpes son puñetazos (Albert): suenan. Si no, solo saltan unas chispas de lo que está arreglando")]
        public bool punos = true;
        [Tooltip("Todas las chispas salen de la mano derecha")]
        public bool soloDerecha;
        [Tooltip("Separación de las manos al sujetar algo (metros)")]
        public float separacionManos = 0.12f;

        Animator anim;
        Transform cabeza, pecho, cadera, columna;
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
            if (cabeza) escalaCabeza = cabeza.localScale;
            pecho = Hueso("Spine2");
            cadera = Hueso("Hips"); columna = Hueso("Spine");
            for (int i = 0; i < 3; i++) coleta[i] = Hueso("Coleta" + (i + 1));
            PrepararHuesos();
            // los giros de más se suman a la pose del Animator: tiene que reponerla en cada fotograma
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (jugador && !Opciones.EsGraficaIntegrada)
            {
                relleno = new GameObject("Rebote del taller").AddComponent<Light>();
                relleno.transform.SetParent(transform, false);
                relleno.type = LightType.Point;
                relleno.range = 4.4f;
                relleno.shadows = LightShadows.None;
            }
        }

        // ---- cabeza: en primera persona se esconde la propia (si no, asoma la nariz o se ve por dentro) ----
        Vector3 escalaCabeza = Vector3.one;
        void EsconderCabeza()
        {
            if (cabeza && jugador) cabeza.localScale = jugador.CabezaOculta ? escalaCabeza * 0.001f : escalaCabeza;
        }

        // ---- peso del cuerpo: se vence hacia dentro en las curvas, hacia delante al arrancar y hacia atrás al frenar ----
        Vector3 velPeso, posPeso;
        float ladeo, empuje;
        bool pesoListo;
        void PesoDelCuerpo()
        {
            var raiz = jugador.transform;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            var v = pesoListo ? (raiz.position - posPeso) / dt : Vector3.zero;
            posPeso = raiz.position; v.y = 0;
            if (!pesoListo || v.sqrMagnitude > 200f) { pesoListo = true; velPeso = Vector3.zero; return; }   // recién aparecido o teletransportado
            var antes = velPeso;
            velPeso = Vector3.Lerp(velPeso, v, 1f - Mathf.Exp(-12f * dt));
            var a = (velPeso - antes) / dt;
            bool suelto = !jugador.Trabajando && !jugador.Celebrando && jugador.Baile == 0 && jugador.Aturdido <= 0 && !jugador.Resbalando;
            float carga = jugador.ConCarrito ? 0.4f : jugador.EnMano ? 0.7f : 1f;   // cargado se mueve más tieso
            float k = 1f - Mathf.Exp(-9f * dt);
            ladeo = Mathf.Lerp(ladeo, suelto ? Mathf.Clamp(Vector3.Dot(a, raiz.right) * 0.45f, -9f, 9f) * carga : 0, k);
            empuje = Mathf.Lerp(empuje, suelto ? Mathf.Clamp(Vector3.Dot(a, raiz.forward) * 0.35f, -8f, 7f) * carga : 0, k);
            if (jugador.CabezaOculta || !cadera || (Mathf.Abs(ladeo) < 0.05f && Mathf.Abs(empuje) < 0.05f)) return;
            // sobre la cadera y con el pecho compensando, para que las piernas sigan plantadas
            var giro = Quaternion.AngleAxis(-ladeo, raiz.forward) * Quaternion.AngleAxis(empuje, raiz.right);
            if (columna) columna.rotation = giro * columna.rotation;
            if (cabeza) cabeza.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(giro), 0.6f) * cabeza.rotation;   // la cabeza se queda mirando al frente
        }

        // ---- coleta de Raúl: un muelle. Se queda atrás al arrancar o girar y se pasa un poco al frenar ----
        readonly Transform[] coleta = new Transform[3];
        Vector3 posColeta, velColeta;
        Vector2 angColeta, giroColeta;
        bool coletaLista;
        void MoverColeta()
        {
            if (!coleta[0] || !cabeza) return;
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            if (dt <= 0) return;
            var v = coletaLista ? (coleta[0].position - posColeta) / dt : Vector3.zero;
            posColeta = coleta[0].position;
            if (!coletaLista || v.sqrMagnitude > 250f) { coletaLista = true; velColeta = v.sqrMagnitude > 250f ? Vector3.zero : v; angColeta = giroColeta = Vector2.zero; return; }
            var a = Vector3.ClampMagnitude((v - velColeta) / dt, 60f); velColeta = Vector3.Lerp(velColeta, v, 1f - Mathf.Exp(-25f * dt));
            var fuerza = new Vector2(Vector3.Dot(a, transform.forward) * 9f + Vector3.Dot(v, transform.forward) * 26f, Vector3.Dot(a, transform.right) * 9f + Vector3.Dot(v, transform.right) * 26f);
            giroColeta += (fuerza - angColeta * 140f - giroColeta * 13f) * dt;
            angColeta += giroColeta * dt;
            angColeta = new Vector2(Mathf.Clamp(angColeta.x, -8f, 38f), Mathf.Clamp(angColeta.y, -30f, 30f));   // hacia delante la para la nuca
            for (int i = 0; i < 3; i++)
                coleta[i].rotation = Quaternion.AngleAxis(angColeta.x * (0.5f + 0.2f * i), transform.right) * Quaternion.AngleAxis(-angColeta.y * (0.5f + 0.2f * i), transform.forward) * coleta[i].rotation;
        }

        // ---- reponer la pose: aquí todo son giros que se SUMAN a la animación. Si una animación no mueve un hueso (los dedos
        // de Raúl no salen en ninguna), nadie lo devolvía a su sitio y el giro se acumulaba en cada fotograma: dedos dando vueltas ----
        Transform[] huesos;
        Quaternion[] pose, puesto;   // la de la animación (o la de reposo) y la que dejamos nosotros
        int[] sinAnimar;             // fotogramas seguidos en los que la animación no lo ha tocado
        int primerDedo;

        void PrepararHuesos()
        {
            var l = new System.Collections.Generic.List<Transform>();
            void Mete(Transform t) { if (t && !l.Contains(t)) l.Add(t); }
            foreach (var t in brazoIzq) Mete(t);
            foreach (var t in brazoDer) Mete(t);
            Mete(cabeza); Mete(pecho); Mete(columna);
            if (piernaIzq != null) foreach (var t in piernaIzq) Mete(t);
            if (piernaDer != null) foreach (var t in piernaDer) Mete(t);
            foreach (var t in coleta) Mete(t);
            primerDedo = l.Count;
            foreach (var d in dedosAgarre) l.Add(d.hueso);
            huesos = l.ToArray();
            pose = new Quaternion[huesos.Length]; puesto = new Quaternion[huesos.Length]; sinAnimar = new int[huesos.Length];
            for (int i = 0; i < huesos.Length; i++) pose[i] = puesto[i] = huesos[i].localRotation;
        }

        void ReponerPose()
        {
            for (int i = 0; i < huesos.Length; i++)
            {
                if (!huesos[i]) continue;
                var q = huesos[i].localRotation;
                if (q.Equals(puesto[i])) { sinAnimar[i]++; huesos[i].localRotation = pose[i]; }
                else { sinAnimar[i] = 0; pose[i] = q; }
            }
        }

        void GuardarPose()
        {
            for (int i = 0; i < huesos.Length; i++) if (huesos[i]) puesto[i] = huesos[i].localRotation;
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
            esRaul = modelos && name.Contains("Poxe");   // solo el modelo antiguo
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
            ReponerPose();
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
            if (jugador && anim.isActiveAndEnabled) PesoDelCuerpo();
            Marcha();
            MoverColeta();
            ManosQueSujetan();
            Dedos();
            GuardarPose();
            ComprobarGolpes();
            EsconderCabeza();
        }

        // ------------------------------------------------------------------ manos que sujetan (IK propio)
        void ManosQueSujetan()
        {
            bool rocia = jugador && jugador.Trabajando && !jugador.ConCarrito && jugador.EnMano && jugador.EnMano.EsExtintor;   // apagando un fuego no se suelta el extintor
            bool libre = jugador && (!jugador.Trabajando || rocia) && !jugador.Celebrando && jugador.Baile == 0;
            bool empujaCarro = libre && jugador.ConCarrito;
            bool sujetaPieza = libre && !jugador.ConCarrito && jugador.mano && jugador.EnMano;
            bool sujeta = empujaCarro || sujetaPieza;

            if (sujeta && !sujetabaAntes) pulsoAgarre = 1f;   // impulso visual al agarrar pieza o carrito
            sujetabaAntes = sujeta;
            if (pulsoAgarre > 0f) pulsoAgarre = Mathf.Max(0f, pulsoAgarre - Time.deltaTime * 3.2f);

            pesoIK = Mathf.MoveTowards(pesoIK, sujeta ? 1f : 0f, Time.deltaTime * 8f);   // entra y sale suave
            if (!libre) pesoIK = 0;   // al reparar o bailar mandan las manos de la animación
            if (pesoIK <= 0.001f) return;
            var cuerpo = jugador.transform;
            if (!sujeta)
            {
                // acaba de soltar: los brazos vuelven poco a poco desde donde estaban, sin salto
                for (int lado = 0; lado < 2; lado++)
                {
                    var brazo = lado == 0 ? brazoIzq : brazoDer;
                    if (brazo[0] && brazo[1] && brazo[2])
                        DosHuesos(brazo[0], brazo[1], brazo[2], cuerpo.TransformPoint(ultimoObjetivo[lado]), cuerpo.TransformPoint(ultimaPista[lado]), Mathf.SmoothStep(0, 1, pesoIK));
                }
                return;
            }
            var delante = Vector3.ProjectOnPlane(cuerpo.forward, Vector3.up).normalized;

            if (empujaCarro)
            {
                // el cuerpo se echa hacia delante para empujar (la cabeza sigue mirando al frente)
                if (pecho) pecho.rotation = Quaternion.AngleAxis(9f * pesoIK, cuerpo.right) * pecho.rotation;
                if (cabeza) cabeza.rotation = Quaternion.AngleAxis(-9f * pesoIK, cuerpo.right) * cabeza.rotation;
                // Manos apoyadas y agarrando el manillar del carrito (carro local z=0.78, asa y=1.0 z=-0.3 -> z=0.48)
                for (int lado = 0; lado < 2; lado++)
                {
                    var brazo = lado == 0 ? brazoIzq : brazoDer;
                    float s = lado == 0 ? -1f : 1f;
                    if (brazo[0] == null || brazo[1] == null || brazo[2] == null) continue;
                    var objetivo = cuerpo.TransformPoint(new Vector3(s * 0.24f, 0.98f, 0.48f));
                    var pista = brazo[0].position + cuerpo.right * (s * 0.30f) - Vector3.up * 0.35f - delante * 0.08f;
                    DosHuesos(brazo[0], brazo[1], brazo[2], objetivo, pista, pesoIK);
                    OrientarMano(lado, (delante - Vector3.up * 0.25f).normalized, (Vector3.down - delante * 0.25f).normalized, pesoIK);   // palmas sobre el asa
                    Recordar(lado, objetivo, pista);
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
                    Medir(jugador.EnMano);
                    var centro = jugador.mano.TransformPoint(centroPieza) + delante * alcanceExtra;
                    float fondo = Vector3.Dot(centro - brazo[0].position, delante);
                    if (fondo < 0.28f) centro += delante * (0.28f - fondo);
                    // el objetivo es la muñeca: la palma queda más adelante, tocando el lado de la pieza
                    var objetivo = centro + cuerpo.right * (s * (medioAncho + 0.03f + aperturaExtra)) - delante * 0.07f - Vector3.up * 0.03f;
                    // el codo hacia fuera y hacia abajo, como cuando se lleva algo de verdad
                    var pista = brazo[0].position + cuerpo.right * (s * 0.35f) - Vector3.up * 0.35f - delante * 0.05f;
                    DosHuesos(brazo[0], brazo[1], brazo[2], objetivo, pista, pesoIK);
                    OrientarMano(lado, (delante - cuerpo.right * (s * 0.35f)).normalized, (Vector3.up * 0.55f - cuerpo.right * s).normalized, pesoIK);
                    Recordar(lado, objetivo, pista);
                }
            }
        }

        readonly Vector3[] ultimoObjetivo = new Vector3[2], ultimaPista = new Vector3[2];
        void Recordar(int lado, Vector3 objetivo, Vector3 pista)
        {
            ultimoObjetivo[lado] = jugador.transform.InverseTransformPoint(objetivo);
            ultimaPista[lado] = jugador.transform.InverseTransformPoint(pista);
        }

        /// <summary>Dedos: se abren al alcanzar la pieza y luego la envuelven. Sin nada en las manos, un poco curvados (no tiesos).</summary>
        void Dedos()
        {
            bool empujaCarro = jugador && jugador.ConCarrito;
            float factorCierre = pulsoAgarre > 0.5f
                ? Mathf.Lerp(1f, -0.35f, (pulsoAgarre - 0.5f) * 2f)
                : (empujaCarro ? 1.1f : 1f);
            // ¿la animación mueve los dedos? Se mira un momento al empezar; si no, en reposo quedaban rectos como palos
            if (fotogramas < 40)
            {
                fotogramas++;
                int quietos = 0;
                for (int i = primerDedo; i < huesos.Length; i++) if (sinAnimar[i] >= fotogramas - 1) quietos++;
                dedosSinAnimar = fotogramas >= 40 && quietos > (huesos.Length - primerDedo) / 2;
            }
            float reposo = dedosSinAnimar ? (jugador && jugador.Trabajando ? 0.6f : 0.3f) : 0f;
            float k = Mathf.Lerp(reposo, factorCierre * 0.62f, pesoIK);   // la pieza abulta: el puño no se cierra entero
            if (Mathf.Abs(k) < 0.001f) return;
            for (int lado = 0; lado < 2; lado++)
            {
                if (!Palma(lado, out var dedos, out var palma, out var ancho)) continue;
                var eje = Vector3.Cross(dedos, palma);   // la bisagra de los nudillos, medida en la mano (cada esqueleto trae sus ejes)
                for (int i = lado * dedosAgarre.Count / 2; i < (lado + 1) * dedosAgarre.Count / 2; i++)
                {
                    var (hueso, ang) = dedosAgarre[i];
                    if (!hueso) continue;
                    var e = eje;
                    if (hueso.name.Contains("Thumb") && hueso.childCount > 0)
                        e = Vector3.Cross((hueso.GetChild(0).position - hueso.position).normalized, (palma - ancho * 0.7f).normalized).normalized;   // el pulgar cierra hacia los otros dedos
                    hueso.rotation = Quaternion.AngleAxis(ang * k, e) * hueso.rotation;
                }
            }
        }
        int fotogramas; bool dedosSinAnimar;

        Transform[,] nudillos;   // por mano: índice, corazón, meñique
        /// <summary>Hacia dónde apuntan los dedos y mira la palma ahora mismo (y el ancho de la mano, del meñique al índice).</summary>
        bool Palma(int lado, out Vector3 dedos, out Vector3 palma, out Vector3 ancho)
        {
            if (nudillos == null)
            {
                nudillos = new Transform[2, 3];
                for (int l = 0; l < 2; l++)
                {
                    string n = l == 0 ? "LeftHand" : "RightHand";
                    nudillos[l, 0] = Hueso(n + "Index1"); nudillos[l, 1] = Hueso(n + "Middle1"); nudillos[l, 2] = Hueso(n + "Pinky1");
                }
            }
            dedos = palma = ancho = Vector3.zero;
            var mano = (lado == 0 ? brazoIzq : brazoDer)[2];
            if (!mano || !nudillos[lado, 0] || !nudillos[lado, 1] || !nudillos[lado, 2]) return false;
            dedos = (nudillos[lado, 1].position - mano.position).normalized;
            ancho = Vector3.ProjectOnPlane(nudillos[lado, 0].position - nudillos[lado, 2].position, dedos).normalized;
            palma = Vector3.Cross(dedos, ancho) * (lado == 0 ? -1f : 1f);
            return palma.sqrMagnitude > 0.5f;
        }

        /// <summary>Gira la muñeca para que la palma mire a la pieza, sin pasarse de lo que gira una muñeca.</summary>
        void OrientarMano(int lado, Vector3 haciaDedos, Vector3 haciaPalma, float peso)
        {
            if (!Palma(lado, out var dedos, out var palma, out _)) return;
            var giro = Quaternion.LookRotation(haciaDedos, haciaPalma) * Quaternion.Inverse(Quaternion.LookRotation(dedos, palma));
            giro = Quaternion.RotateTowards(Quaternion.identity, giro, 75f);
            var brazo = lado == 0 ? brazoIzq : brazoDer;
            // parte del giro sobre su eje lo hace el antebrazo, como de verdad: todo en la muñeca la retorcía
            var ejeBrazo = (brazo[2].position - brazo[1].position).normalized;
            var antes = brazo[2].rotation;
            var v = new Vector3(giro.x, giro.y, giro.z); var p = Vector3.Project(v, ejeBrazo);
            var torsion = new Quaternion(p.x, p.y, p.z, giro.w).normalized;
            brazo[1].rotation = Quaternion.Slerp(Quaternion.identity, torsion, 0.5f * peso) * brazo[1].rotation;
            brazo[2].rotation = Quaternion.Slerp(Quaternion.identity, giro, peso) * antes;
        }

        // ---- tamaño de lo que se lleva, medido al cogerlo: las manos van a sus lados ----
        Objeto medido; Vector3 centroPieza; float medioAncho = 0.12f;
        void Medir(Objeto o)
        {
            if (medido == o) return;
            medido = o; centroPieza = Vector3.zero; medioAncho = separacionManos;
            var m = jugador.mano; bool hay = false; var min = Vector3.zero; var max = Vector3.zero;
            foreach (var mf in o.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh || mf.GetComponent<TextMesh>() || CartelIcono.Es(mf)) continue;
                var c = mf.sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    var q = c.center + Vector3.Scale(c.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1));
                    q = m.InverseTransformPoint(mf.transform.TransformPoint(q));
                    if (!hay) { min = max = q; hay = true; } else { min = Vector3.Min(min, q); max = Vector3.Max(max, q); }
                }
            }
            if (!hay) return;
            medioAncho = Mathf.Clamp((max.x - min.x) * 0.5f, 0.07f, 0.24f);
            // por debajo de la mitad: se sujeta, no se cuelga
            centroPieza = new Vector3((min.x + max.x) * 0.5f, Mathf.Lerp(min.y, max.y, 0.3f), (min.z + max.z) * 0.5f);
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
                    if (cruza) Golpe(i % 2 == 0 && !soloDerecha ? brazoIzq[2] : brazoDer[2]);
                }
            ultimoT = t;
        }

        void Golpe(Transform hueso)
        {
            var donde = hueso ? hueso.position + transform.forward * 0.08f : transform.position + Vector3.up * 1.1f;
            GestorSonido.Instancia?.TocarLocal(punos ? GestorSonido.Sonido.Golpe : GestorSonido.Sonido.Chispa, donde);   // cada ordenador lo oye a su ritmo (la animación va en todos)
            if (!chispas) chispas = CrearChispas();
            chispas.transform.position = donde;
            chispas.Emit(punos ? 14 : 7);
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
