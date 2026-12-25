using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// La otra cara de Recursos Rumanos: con el turno superado, el equipo revienta la puerta, le da un extintorazo al de personal
    /// y lo cubre de espuma. El despacho por dentro es un decorado aparte, lejos de la sala, así que el mapa no se toca.
    /// Con una estrella la puerta aguanta dos golpes, con dos aguanta uno y con tres cae a la primera.
    /// </summary>
    public partial class RecursosRumanos
    {
        bool victoria;
        static readonly Vector3 Plato = new Vector3(520, 0, -260);   // la puerta del decorado; el despacho queda hacia +X
        const float VDentro = 3.0f, VPuerta = 5.3f, EntreGolpes = 0.95f, Impacto = 0.5f, ImpactoCabeza = 0.76f;
        const float Largo = 5.6f, Medio = 2.7f;   // tamaño del despacho

        int golpesPuerta = 1;
        float VAbierta => VPuerta + Impacto + (golpesPuerta - 1) * EntreGolpes;
        float VEntra => VAbierta + 1.0f;
        float VClonc => VEntra + 1.05f;           // el extintorazo (la cámara lenta va aparte)
        float VEspuma => VClonc + 2.5f;
        float VPose => VEspuma + 2.7f;
        float VFinal => VPose + 3.6f;

        class Trozo { public Transform t; public Vector3 v, giro; public bool papel; public float fase, suelo; }
        readonly List<Trozo> trozos = new List<Trozo>();
        readonly List<Transform> espumas = new List<Transform>(), estrellitas = new List<Transform>();
        readonly List<(Doble d, Transform ext, ParticleSystem chorro, ParticleSystem nube)> extintores = new List<(Doble, Transform, ParticleSystem, ParticleSystem)>();
        Transform plato, puertaPlato;
        ParticleSystem polvo, astillas, confeti;
        float ritmo = 1, eTrabajo, fogonazo, sigPaso;
        Vector3 giroPuerta, velPuerta;
        bool puertaVuela;
        int golpeActual, vPaso, estrellasVistas;
        AudioSource silbido;

        Vector3 P(float x, float y, float z) => Plato + new Vector3(x, y, z);
        static float Suave(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        void EmpezarVictoria()
        {
            victoria = true; t = 0; vPaso = 0; golpeActual = 0; estrellasVistas = 0; acabada = false; ritmo = 1; puertaVuela = false; fogonazo = 0; sigPaso = 0; temblor = 0;
            golpesPuerta = 4 - Mathf.Clamp(GestorPartida.Instancia.EstrellasFinales, 1, 3);
        }

        // ------------------------------------------------------------------ guion
        void GuionVictoria()
        {
            float dt = Time.deltaTime;
            if (vPaso == 0) { MontarVictoria(); vPaso = 1; }
            if (dobles.Count == 0) { acabada = true; return; }
            var heroe = dobles[0];

            // cámara lenta: el paseo, y el golpe en la cabeza
            ritmo = t < VDentro ? 0.62f : t >= VClonc && t < VClonc + 0.42f ? 0.14f : 1f;
            foreach (var d in dobles) if (d.a) d.a.speed = ritmo;
            foreach (var p in new[] { polvo, astillas, confeti }) if (p) { var m = p.main; m.simulationSpeed = ritmo; }

            if (t < VDentro)
            {
                foreach (var d in dobles) d.t.position += Vector3.right * (1.08f * ritmo * dt);
                Zancadas(0.62f, 0.5f);
            }
            if (vPaso == 1 && t >= VDentro) { vPaso = 2; EntrarEnPlato(); }
            if (vPaso == 2) Zancadas(0.46f, 1f);

            // golpes a la puerta
            if (vPaso == 2 && golpeActual < golpesPuerta)
            {
                float cuando = VPuerta + golpeActual * EntreGolpes;
                if (t >= cuando && gestoGolpe == golpeActual) { gestoGolpe++; Gesto(heroe, "Esc_Ariete", 0.05f); }
                if (t >= cuando + Impacto)
                {
                    golpeActual++;
                    temblor = 0.8f; Sonar(GestorSonido.Sonido.Portazo);
                    Soplar(polvo, P(0.1f, 1.2f, 0), 14); Soplar(astillas, P(0.1f, 1.1f, 0), 10);
                    giroPuerta = new Vector3(0, 0, -5f);
                    if (golpeActual >= golpesPuerta) ReventarPuerta();
                }
            }
            if (vPaso == 2 && puertaVuela)
            {
                vPaso = 3; actor.Poner(DePersonal.Gesto.Susto);
                foreach (var d in dobles.Skip(1)) Gesto(d, "Esc_Decidido", 0.2f);
            }
            if (vPaso == 3 && t >= VEntra - 0.42f) { vPaso = 4; Gesto(heroe, "Esc_Hombro", 0.15f); }
            if (vPaso == 4)
            {
                // entra a zancadas hasta la mesa; los demás asoman por la puerta
                heroe.t.position = Vector3.Lerp(P(-0.65f, 0, 0), P(2.2f, 0, 0), Suave(VEntra - 0.5f, VEntra + 0.3f, t));
                actor.Llevar(Vector3.Lerp(P(3.6f, 0, 0), P(3.45f, 0, 0), Suave(VAbierta + 0.7f, VEntra, t)), Vector3.left);
                if (t >= VClonc - ImpactoCabeza) { vPaso = 5; Gesto(heroe, "Esc_Golpe", 0.08f); }
            }
            for (int i = 1; i < dobles.Count && t > VEntra && t < VEspuma; i++)
                dobles[i].t.position = Vector3.MoveTowards(dobles[i].t.position, P(0.45f + 0.55f * ((i - 1) % 2), 0, 0.85f + 0.5f * ((i - 1) / 2)), 1.5f * dt);
            if (vPaso == 5)
            {
                heroe.t.position = P(2.2f, 0, 0);
                if (t >= VClonc)
                {
                    vPaso = 6; temblor = 1; fogonazo = 1;
                    Sonar(GestorSonido.Sonido.Clonc);
                    actor.Poner(DePersonal.Gesto.Aplastado);
                    Soplar(astillas, actor.Cabeza + Vector3.up * 0.2f, 6);
                    for (int i = 0; i < 5; i++) estrellitas.Add(Estrellita(plato));
                }
            }
            if (vPaso == 6 && t >= VClonc + 0.5f) { vPaso = 7; actor.Poner(DePersonal.Gesto.Mareado); }
            if (vPaso == 7)
            {
                // da la vuelta a la mesa haciendo eses y se cae redondo
                float k = Mathf.InverseLerp(VClonc + 0.5f, VClonc + 1.75f, t);
                var a = P(3.45f, 0, 0); var b = P(3.45f, 0, -1.35f); var c = P(2.35f, 0, -1.65f);
                var p = Vector3.Lerp(Vector3.Lerp(a, b, k), Vector3.Lerp(b, c, k), k) + Vector3.forward * (Mathf.Sin(t * 9f) * 0.07f * k);
                actor.Llevar(p, Vector3.Slerp(Vector3.left, DeCaido, k));
                if (k >= 1) { vPaso = 8; actor.Poner(DePersonal.Gesto.Caido); }
            }
            if (vPaso == 8 && t >= VClonc + 2.12f) { vPaso = 9; Sonar(GestorSonido.Sonido.Golpe); temblor = 0.5f; Soplar(polvo, actor.transform.position + Vector3.up * 0.1f, 12); }
            if (vPaso == 9 && t >= VEspuma) { vPaso = 10; ColocarEspuma(); }
            if (vPaso == 10)
            {
                CrecerEspuma(Mathf.InverseLerp(VEspuma + 0.15f, VPose - 0.3f, t));
                if (t >= VPose) { vPaso = 11; Posar(); }
            }
            if (vPaso == 11)
            {
                int est = GestorPartida.Instancia.EstrellasFinales;
                while (estrellasVistas < est && t >= VPose + 0.75f + estrellasVistas * 0.45f)
                {
                    estrellasVistas++; temblor = 0.45f; Sonar(GestorSonido.Sonido.Logro);
                    Soplar(confeti, P(2.4f, 2.5f, 0), est == 3 ? 90 : 45);
                }
                if (t >= VFinal) { vPaso = 12; acabada = true; }
            }

            if (silbido) silbido.volume = Mathf.MoveTowards(silbido.volume, vPaso == 10 ? Opciones.VolumenEfectos * 0.4f : 0, dt * 2f);
            fogonazo = Mathf.MoveTowards(fogonazo, 0, dt * 3.2f);
            MoverPuerta(dt * ritmo); MoverTrozos(dt * ritmo); MoverEstrellitas();
        }
        int gestoGolpe;
        static readonly Vector3 DeCaido = new Vector3(-1f, 0, 0.12f);   // cae hacia atrás: la cabeza queda hacia el fondo
        Vector3 Centro => actor.transform.position - actor.transform.forward * 0.75f;

        void Zancadas(float cada, float volumen)
        {
            if (t < sigPaso || t > VPuerta) return;
            sigPaso = t + cada;
            Sonar(volumen > 0.7f ? GestorSonido.Sonido.Golpe : GestorSonido.Sonido.Paso);
        }

        void Gesto(Doble d, string estado, float mezcla)
        {
            if (!d.a) return;
            int h = Animator.StringToHash(estado);
            if (d.a.HasState(0, h)) d.a.CrossFadeInFixedTime(h, mezcla, 0, 0f);
        }

        static void Soplar(ParticleSystem p, Vector3 donde, int n) { if (!p) return; p.transform.position = donde; p.Emit(n); }

        // ------------------------------------------------------------------ montaje
        void MontarVictoria()
        {
            HacerDobles();
            // delante va el mejor del turno
            var orden = dobles.OrderByDescending(d => d.reparaciones).ToList();
            dobles.Clear(); dobles.AddRange(orden);
            CrearPlato();
            for (int i = 0; i < dobles.Count; i++)
            {
                var d = dobles[i];
                int fila = (i + 1) / 2; float lado = i == 0 ? 0 : i % 2 == 0 ? 1 : -1;
                d.t.SetPositionAndRotation(new Vector3(10.7f - fila * 0.62f, 0, Mathf.Clamp(-2.6f + lado * (0.3f + 0.42f * fila), -4.3f, -1.1f)), Quaternion.Euler(0, 90, 0));
                PonerExtintor(d);
                if (d.a.HasState(0, Animator.StringToHash("Esc_Hombro"))) d.a.Play(i == 0 ? "Esc_Hombro" : "Esc_Decidido", 0, i * 0.17f);
                else d.a.SetFloat("Velocidad", 2f);
                if (i > 0) extintores[i].ext.gameObject.SetActive(false);   // de camino solo se ve el del primero
            }
            var luz = NuevaLuz(null, new Vector3(12.6f, 2.5f, -2.0f), 6.5f, 1.35f, new Color(1f, 0.93f, 0.82f)); foco = luz.gameObject;
        }

        static Light NuevaLuz(Transform padre, Vector3 donde, float alcance, float fuerza, Color c)
        {
            var l = new GameObject("Foco").AddComponent<Light>();
            if (padre) l.transform.SetParent(padre, false);
            l.transform.position = donde; l.type = LightType.Point; l.range = alcance; l.intensity = fuerza; l.color = c; l.shadows = LightShadows.None;
            return l;
        }

        GameObject Caja(Vector3 centro, Vector3 tam, Color c, Transform padre = null)
        {
            var go = Paleta.Forma(PrimitiveType.Cube, padre ? padre : plato, Vector3.zero, tam, c);
            go.transform.position = Plato + centro;
            return go;
        }

        /// <summary>El despacho por dentro: paredes, mesa, archivadores, cuadros y la puerta (la misma hoja que hay en la sala).</summary>
        void CrearPlato()
        {
            plato = new GameObject("Despacho de Recursos Rumanos").transform;
            plato.position = Plato;
            Color pared = new Color(0.80f, 0.74f, 0.62f), zocalo = new Color(0.35f, 0.21f, 0.13f), moqueta = new Color(0.36f, 0.13f, 0.12f), madera = new Color(0.42f, 0.26f, 0.15f);
            Caja(new Vector3(Largo / 2 - 1.2f, -0.05f, 0), new Vector3(Largo + 3f, 0.1f, Medio * 2 + 0.4f), moqueta);
            Caja(new Vector3(Largo / 2, 3.05f, 0), new Vector3(Largo + 0.4f, 0.1f, Medio * 2 + 0.4f), new Color(0.86f, 0.84f, 0.78f));
            Caja(new Vector3(Largo + 0.05f, 1.5f, 0), new Vector3(0.1f, 3f, Medio * 2 + 0.2f), pared);
            for (int s = -1; s <= 1; s += 2)
            {
                Caja(new Vector3(Largo / 2, 1.5f, s * (Medio + 0.05f)), new Vector3(Largo, 3f, 0.1f), pared);
                Caja(new Vector3(Largo / 2, 0.45f, s * (Medio - 0.015f)), new Vector3(Largo, 0.9f, 0.03f), zocalo);
                Caja(new Vector3(-0.05f, 1.5f, s * (Medio + 0.72f) / 2), new Vector3(0.12f, 3f, Medio - 0.72f), pared);
                Caja(new Vector3(-0.02f, 1.07f, s * 0.75f), new Vector3(0.2f, 2.14f, 0.1f), zocalo);   // marco
                Caja(new Vector3(-1.4f, 1.5f, s * 1.5f), new Vector3(2.6f, 3f, 0.08f), new Color(0.24f, 0.40f, 0.46f));   // el pasillo que se ve por la puerta
            }
            Caja(new Vector3(-0.05f, 2.6f, 0), new Vector3(0.12f, 0.92f, 1.44f), pared);
            Caja(new Vector3(-0.02f, 2.16f, 0), new Vector3(0.2f, 0.1f, 1.6f), zocalo);
            Caja(new Vector3(-2.7f, 1.5f, 0), new Vector3(0.08f, 3f, 3f), new Color(0.20f, 0.34f, 0.40f));
            Caja(new Vector3(-1.4f, 3.0f, 0), new Vector3(2.7f, 0.08f, 3f), new Color(0.5f, 0.55f, 0.56f));

            // la mesa, de lado a la puerta, con el sello, los despidos por firmar y la lámpara
            Paleta.Prop("Prop_Escritorio", plato, new Vector3(2.95f, 0, 0), 90);
            Paleta.Prop("Prop_SillaOficina", plato, new Vector3(3.75f, 0, 0.05f), -90);
            Paleta.Prop("Prop_Planta", plato, new Vector3(5.1f, 0, 2.2f), 0, 1.2f);
            Paleta.Prop("Prop_ArmarioAlto", plato, new Vector3(5.2f, 0, -1.75f), 90, 2.3f);
            Paleta.Prop("Prop_CajaArchivo", plato, new Vector3(4.6f, 0, 2.3f), 20);
            Paleta.Prop("Prop_CajaArchivo", plato, new Vector3(4.6f, 0.3f, 2.3f), 5);
            Color papel = new Color(0.95f, 0.94f, 0.9f), rojo = new Color(0.75f, 0.14f, 0.12f);
            for (int i = 0; i < 6; i++) Caja(new Vector3(2.93f, 0.752f + i * 0.012f, 0.46f), new Vector3(0.21f, 0.01f, 0.3f), papel).transform.rotation = Quaternion.Euler(0, 90 + i * 7f - 18f, 0);
            Caja(new Vector3(3.05f, 0.748f, 0.02f), new Vector3(0.3f, 0.006f, 0.21f), papel);
            Caja(new Vector3(2.95f, 0.78f, -0.42f), new Vector3(0.07f, 0.06f, 0.07f), rojo); Caja(new Vector3(2.95f, 0.85f, -0.42f), new Vector3(0.03f, 0.09f, 0.03f), madera);
            // en la pared del fondo: el lema de la casa y un cuadro con el organigrama
            Letrero(new Vector3(Largo - 0.02f, 2.15f, 0.35f), Quaternion.Euler(0, 90, 0), "RECURSOS\nRUMANOS", 0.03f, new Color(0.35f, 0.08f, 0.07f));
            Caja(new Vector3(Largo - 0.02f, 1.75f, -0.75f), new Vector3(0.04f, 0.7f, 0.55f), zocalo); Caja(new Vector3(Largo - 0.045f, 1.75f, -0.75f), new Vector3(0.02f, 0.6f, 0.45f), papel);
            for (int i = 0; i < 3; i++) Caja(new Vector3(Largo - 0.06f, 1.92f - i * 0.17f, -0.75f + (i == 1 ? 0.08f : 0)), new Vector3(0.01f, 0.09f, 0.3f - i * 0.08f), rojo);

            NuevaLuz(plato, P(2.4f, 2.75f, 0.2f), 8f, 1.5f, new Color(1f, 0.90f, 0.74f));
            NuevaLuz(plato, P(0.9f, 2.2f, 1.6f), 5f, 0.8f, new Color(0.75f, 0.88f, 1f));
            NuevaLuz(plato, P(-1.3f, 2.4f, 0), 3.5f, 1.4f, new Color(0.8f, 0.93f, 1f));

            // la hoja: gira y vuela por su centro
            puertaPlato = new GameObject("Puerta").transform; puertaPlato.SetParent(plato, false); puertaPlato.position = P(0, 1.06f, 0);
            bool copiada = false;
            if (hoja && hoja.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
            {
                var c = new GameObject("Hoja"); c.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                c.AddComponent<MeshRenderer>().sharedMaterials = hoja.GetComponent<Renderer>().sharedMaterials;
                c.transform.rotation = cerrada; c.transform.localScale = hoja.lossyScale;
                c.transform.position = puertaPlato.position; c.transform.position += puertaPlato.position - c.GetComponent<Renderer>().bounds.center;
                c.transform.SetParent(puertaPlato, true); copiada = true;
            }
            if (!copiada) { var g = Paleta.Forma(PrimitiveType.Cube, puertaPlato, Vector3.zero, new Vector3(0.07f, 2.08f, 1.32f), madera); g.name = "Hoja"; }

            polvo = Rafaga("Polvo", new Color(0.86f, 0.8f, 0.7f, 0.55f), 0.18f, 0.5f, 1.6f, -0.02f, 0.9f, ParticleSystemRenderMode.Billboard);
            astillas = Rafaga("Astillas", new Color(0.55f, 0.36f, 0.2f), 0.03f, 0.09f, 5.5f, 1.4f, 1.1f, ParticleSystemRenderMode.Stretch);
            confeti = Rafaga("Confeti", Color.white, 0.05f, 0.1f, 2.6f, 0.28f, 4.5f, ParticleSystemRenderMode.Billboard);
            var mc = confeti.main; var gr = new Gradient { mode = GradientMode.Fixed };
            gr.SetKeys(new[] { new GradientColorKey(Tema.Acento, 0.25f), new GradientColorKey(Tema.Peligro, 0.5f), new GradientColorKey(Tema.Info, 0.75f), new GradientColorKey(Tema.Ok, 1f) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            mc.startColor = new ParticleSystem.MinMaxGradient(gr) { mode = ParticleSystemGradientMode.RandomColor };
            var fc = confeti.shape; fc.radius = 1.6f;
            var rc = confeti.rotationOverLifetime; rc.enabled = true; rc.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

            actor = new GameObject("De personal").AddComponent<DePersonal>();
            actor.transform.SetPositionAndRotation(P(3.6f, 0, 0), Quaternion.Euler(0, -90, 0));
            actor.Poner(DePersonal.Gesto.Firmar);
        }

        void Letrero(Vector3 donde, Quaternion giro, string texto, float tam, Color c)
        {
            var sh = Resources.Load<Shader>("Shaders/TextoPintado"); var f = Tema.Fuente ? Tema.Fuente : Paleta.Fuente;
            if (!sh || !f) return;
            var go = new GameObject("Placa"); go.transform.SetParent(plato, false); go.transform.localPosition = donde; go.transform.rotation = giro;
            var tm = go.AddComponent<TextMesh>();
            tm.font = f; tm.fontStyle = FontStyle.Bold; tm.fontSize = 96; tm.characterSize = tam; tm.lineSpacing = 0.85f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c; tm.text = texto;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = new Material(sh) { mainTexture = f.material.mainTexture }; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        ParticleSystem Rafaga(string nombre, Color c, float min, float max, float vel, float peso, float vida, ParticleSystemRenderMode modo)
        {
            var go = new GameObject(nombre); go.transform.SetParent(plato, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 500;
            m.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.6f, vida); m.startSpeed = new ParticleSystem.MinMaxCurve(vel * 0.3f, vel); m.startSize = new ParticleSystem.MinMaxCurve(min, max);
            m.startColor = c; m.gravityModifier = peso; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var e = ps.emission; e.enabled = false;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.35f;
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.65f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Ambiente.MaterialParticulas; r.renderMode = modo;
            if (modo == ParticleSystemRenderMode.Stretch) { r.velocityScale = 0.02f; r.lengthScale = 2.5f; }
            return ps;
        }

        void PonerExtintor(Doble d)
        {
            var e = new GameObject("Extintor de " + d.nombre).transform; e.SetParent(plato, false);
            if (!Objeto.MaquetaExtintor(e))
            {
                var rojo = new Color(0.82f, 0.12f, 0.1f);
                Paleta.Forma(PrimitiveType.Cylinder, e, new Vector3(0, 0.22f, 0), new Vector3(0.16f, 0.22f, 0.16f), rojo);
                Paleta.Forma(PrimitiveType.Sphere, e, new Vector3(0, 0.44f, 0), new Vector3(0.16f, 0.12f, 0.16f), rojo);
                Paleta.Forma(PrimitiveType.Cylinder, e, new Vector3(0, 0.51f, 0), new Vector3(0.05f, 0.03f, 0.05f), Color.black);
            }
            var ch = Ambiente.ChorroCO2(e); var nu = Ambiente.NubeCO2(e);
            extintores.Add((d, e, ch, nu));
        }

        // ------------------------------------------------------------------ cambios de sitio
        // en el pasillo, detrás del primero: un sitio para cada uno de los seis
        static readonly Vector2[] SitiosPasillo = { new Vector2(-0.95f, 0), new Vector2(-1.55f, -0.5f), new Vector2(-1.55f, 0.5f), new Vector2(-1.85f, -0.95f), new Vector2(-1.85f, 0.95f), new Vector2(-2.15f, 0) };

        /// <summary>Corte al despacho: el equipo se queda al otro lado de la puerta cerrada.</summary>
        void EntrarEnPlato()
        {
            gestoGolpe = 0;
            for (int i = 0; i < dobles.Count; i++)
            {
                var d = dobles[i];
                var s = SitiosPasillo[Mathf.Min(i, SitiosPasillo.Length - 1)];
                d.t.SetPositionAndRotation(P(s.x, 0, s.y), Quaternion.Euler(0, 90, 0));
                if (i > 0) Gesto(d, "Moverse", 0); else Gesto(d, "Esc_Hombro", 0);
                d.a.SetFloat("Velocidad", 0);
            }
        }

        void ReventarPuerta()
        {
            puertaVuela = true; temblor = 1.3f; fogonazo = 0.5f;
            velPuerta = new Vector3(5.6f, 2.6f, 2.1f); giroPuerta = new Vector3(70, 60, -240);
            Sonar(GestorSonido.Sonido.Madera);
            Soplar(polvo, P(0.1f, 1.1f, 0), 60); Soplar(astillas, P(0.1f, 1.1f, 0), 70);
            Color madera = new Color(0.45f, 0.28f, 0.16f);
            for (int i = 0; i < 16; i++)
                Soltar(Caja(new Vector3(0.05f, Random.Range(0.3f, 1.9f), Random.Range(-0.6f, 0.6f)), new Vector3(Random.Range(0.02f, 0.05f), Random.Range(0.03f, 0.08f), Random.Range(0.12f, 0.34f)), madera).transform,
                    new Vector3(Random.Range(1.5f, 5f), Random.Range(0.5f, 3.5f), Random.Range(-1.5f, 1.5f)), false);
            if (GestorPartida.Instancia.EstrellasFinales == 3) Soplar(confeti, P(1.2f, 2.3f, 0), 80);
            // los despidos salen volando de la mesa
            for (int i = 0; i < 26; i++)
            {
                var h = Caja(new Vector3(2.9f + Random.Range(-0.2f, 0.2f), 0.85f + i * 0.004f, Random.Range(-0.5f, 0.6f)), new Vector3(0.21f, 0.004f, 0.3f), new Color(0.96f, 0.95f, 0.91f));
                Paleta.Forma(PrimitiveType.Cube, h.transform, new Vector3(0, 0.7f, 0.25f), new Vector3(0.7f, 0.6f, 0.12f), new Color(0.78f, 0.16f, 0.13f));
                Soltar(h.transform, new Vector3(Random.Range(-0.4f, 1.8f), Random.Range(2.2f, 4.4f), Random.Range(-1.5f, 1.5f)), true);
            }
        }

        void Soltar(Transform x, Vector3 v, bool papel)
            => trozos.Add(new Trozo { t = x, v = v, papel = papel, giro = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * (papel ? 160 : 620), fase = Random.value * 7f, suelo = 0.012f + Random.value * 0.02f });

        void MoverPuerta(float dt)
        {
            if (!puertaPlato || vPaso >= 11) return;
            if (!puertaVuela)
            {
                // aguanta: se comba hacia dentro y vuelve
                giroPuerta.z = Mathf.Lerp(giroPuerta.z, 0, 1 - Mathf.Exp(-14f * dt));
                puertaPlato.rotation = Quaternion.Euler(0, 0, giroPuerta.z); puertaPlato.position = P(-giroPuerta.z * 0.012f, 1.06f, 0);
                return;
            }
            var p = puertaPlato.position + velPuerta * dt; velPuerta.y -= 9f * dt;
            float bajo = Mathf.Lerp(0.09f, 1.02f, Mathf.Abs(puertaPlato.up.y));
            puertaPlato.Rotate(giroPuerta * dt, Space.World);
            if (p.y < Plato.y + bajo && velPuerta.y < 0)
            {
                p.y = Plato.y + bajo; velPuerta = new Vector3(velPuerta.x * 0.45f, velPuerta.y < -1.5f ? -velPuerta.y * 0.25f : 0, velPuerta.z * 0.5f); giroPuerta *= 0.35f;
                // acaba tumbada en el suelo
                puertaPlato.rotation = Quaternion.Slerp(puertaPlato.rotation, Quaternion.Euler(0, puertaPlato.eulerAngles.y, 90), 1 - Mathf.Exp(-12f * dt));
            }
            p.x = Mathf.Min(p.x, Plato.x + Largo - 0.75f); p.z = Mathf.Clamp(p.z, Plato.z - 2f, Plato.z + 1.95f);
            puertaPlato.position = p;
        }

        void MoverTrozos(float dt)
        {
            foreach (var x in trozos)
            {
                if (!x.t || x.fase < 0) continue;
                if (x.papel)
                {
                    x.v = Vector3.Lerp(x.v, new Vector3(Mathf.Sin(t * 2.3f + x.fase) * 0.7f, -0.62f, Mathf.Cos(t * 1.9f + x.fase) * 0.7f), 1 - Mathf.Exp(-1.6f * dt));
                    x.t.Rotate(x.giro * dt, Space.Self);
                }
                else { x.v += Vector3.down * 9.8f * dt; x.t.Rotate(x.giro * dt, Space.World); }
                var p = x.t.position + x.v * dt;
                p.x = Mathf.Clamp(p.x, Plato.x - 2.4f, Plato.x + Largo - 0.1f); p.z = Mathf.Clamp(p.z, Plato.z - Medio + 0.1f, Plato.z + Medio - 0.1f); p.y = Mathf.Min(p.y, 2.95f);
                if (p.y < x.suelo) { p.y = x.suelo; x.fase = -1; x.t.rotation = Quaternion.Euler(0, x.t.eulerAngles.y, 0); }   // en el suelo se queda
                x.t.position = p;
            }
        }

        // ------------------------------------------------------------------ estrellitas, espuma y pose
        static Mesh mallaEstrella;
        static Transform Estrellita(Transform padre)
        {
            if (!mallaEstrella)
            {
                var v = new Vector3[22]; var tr = new List<int>();
                for (int c = 0; c < 2; c++)
                {
                    int b = c * 11; v[b] = new Vector3(0, 0, c == 0 ? -0.35f : 0.35f);
                    for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5, r = i % 2 == 0 ? 1 : 0.45f; v[b + 1 + i] = new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0); }
                    for (int i = 0; i < 10; i++) { int p = b + 1 + i, q = b + 1 + (i + 1) % 10; if (c == 0) tr.AddRange(new[] { b, p, q }); else tr.AddRange(new[] { b, q, p }); }
                }
                mallaEstrella = new Mesh { name = "Estrellita", vertices = v, triangles = tr.ToArray() }; mallaEstrella.RecalculateNormals();
            }
            var go = new GameObject("Estrellita"); go.transform.SetParent(padre, false); go.transform.localScale = Vector3.one * 0.065f;
            go.AddComponent<MeshFilter>().sharedMesh = mallaEstrella; go.AddComponent<MeshRenderer>().sharedMaterial = Paleta.Luz(new Color(1f, 0.82f, 0.2f), 1.5f);
            return go.transform;
        }

        void MoverEstrellitas()
        {
            if (!actor || estrellitas.Count == 0) return;
            var c = actor.Cabeza + Vector3.up * 0.26f; float k = Mathf.Clamp01((t - VClonc) * 5f);
            for (int i = 0; i < estrellitas.Count; i++)
            {
                float a = t * 4.6f + i * Mathf.PI * 2 / estrellitas.Count;
                estrellitas[i].position = c + new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a * 2 + i) * 0.035f, Mathf.Sin(a) * 0.3f) * k;
                estrellitas[i].rotation = Quaternion.Euler(0, a * 120f, 0);
                estrellitas[i].localScale = Vector3.one * (0.065f * k * (1 - Suave(VEspuma + 0.7f, VEspuma + 1.4f, t)));
            }
        }

        void ColocarEspuma()
        {
            var centro = Centro; int n = dobles.Count;
            for (int i = 0; i < n; i++)
            {
                // en media luna alrededor del caído, por el lado de la puerta
                float a = n == 1 ? 0.5f : i / (n - 1f); var dir = Quaternion.Euler(0, Mathf.Lerp(-18f, 62f, a), 0) * Vector3.left;
                var p = centro + dir * (1.3f + (n > 3 ? 0.7f * (i % 2) : 0));
                p.x = Mathf.Clamp(p.x, Plato.x + 0.45f, Plato.x + 2.4f); p.z = Mathf.Clamp(p.z, Plato.z - Medio + 0.45f, Plato.z + Medio - 0.4f);
                var d = dobles[i]; d.t.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(centro - p, Vector3.up)));
                extintores[i].ext.gameObject.SetActive(true);
                // Albert, si puede elegir, a puñetazos
                bool punos = d.personaje == Personajes.Albert && i > 0;
                d.rocia = !punos;
                if (punos) { extintores[i].ext.gameObject.SetActive(false); d.a.SetBool("Trabajando", true); Gesto(d, "Trabajando", 0.1f); } else Gesto(d, "Esc_Espuma", 0.1f);
            }
            for (int i = 0; i < 46; i++)
            {
                float k = Mathf.Sqrt(Random.value), an = Random.value * Mathf.PI * 2;
                var e = Paleta.Forma(PrimitiveType.Sphere, plato, Vector3.zero, Vector3.zero, new Color(0.95f, 0.97f, 1f)).transform;
                e.position = centro + new Vector3(Mathf.Cos(an) * k * 0.75f, 0.04f + (1 - k) * 0.36f, Mathf.Sin(an) * k * 0.75f);
                e.name = Random.Range(0.26f, 0.5f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                espumas.Add(e);
            }
            if (!silbido)
            {
                silbido = plato.gameObject.AddComponent<AudioSource>(); silbido.clip = ChorroExtintor.ClipSilbido; silbido.loop = true; silbido.volume = 0; silbido.spatialBlend = 0; silbido.Play();
            }
        }

        void CrecerEspuma(float k)
        {
            for (int i = 0; i < espumas.Count; i++)
            {
                float q = Mathf.Clamp01(k * 1.7f - i * 0.7f / espumas.Count);
                float tam = float.Parse(espumas[i].name, System.Globalization.CultureInfo.InvariantCulture);
                espumas[i].localScale = Vector3.one * (tam * Mathf.SmoothStep(0, 1, q) * (1 + 0.04f * Mathf.Sin(t * 3f + i)));
            }
        }

        // foto de equipo: hacia el fondo y hacia el lado, desde el centro
        static readonly Vector2[] SitiosFoto = { new Vector2(0, 0), new Vector2(0.16f, -0.8f), new Vector2(0.16f, 0.8f), new Vector2(0.48f, -0.4f), new Vector2(0.48f, 0.4f), new Vector2(0.48f, -1.2f) };

        void Posar()
        {
            CrecerEspuma(1);
            int n = dobles.Count;
            for (int i = 0; i < n; i++)
            {
                // el mejor en el centro, los dos siguientes a los lados y el resto asomando por detrás, mirando a la cámara (que está en la puerta)
                var s = SitiosFoto[Mathf.Min(i, SitiosFoto.Length - 1)]; var d = dobles[i];
                d.t.SetPositionAndRotation(P(2.0f + s.x, 0, 0.35f + s.y + (n > 5 ? 0.2f : 0)), Quaternion.Euler(0, -90 - s.y * 8.75f, 0));
                d.rocia = false; d.a.SetBool("Trabajando", false); d.a.SetBool("Celebrando", true); Gesto(d, "Celebrar", 0.12f);
                extintores[i].ext.gameObject.SetActive(false);
            }
            // el extintor, de pie en el suelo delante de todos
            var e = extintores[0].ext; e.gameObject.SetActive(true); e.SetPositionAndRotation(P(1.35f, 0, 0.95f), Quaternion.Euler(0, 40, 0));
            // el caído y su montón de espuma, a un lado del plano
            var mueve = P(1.7f, 0, -1.65f) - actor.transform.position;
            actor.Llevar(actor.transform.position + mueve, actor.transform.forward); foreach (var x in espumas) x.position += mueve;
            if (puertaPlato) puertaPlato.SetPositionAndRotation(P(4.3f, 1.0f, 1.35f), Quaternion.Euler(0, 24, 16));   // apoyada al fondo
        }

        void SaltarVictoria()
        {
            if (vPaso < 1) { MontarVictoria(); vPaso = 1; }
            if (vPaso < 2) EntrarEnPlato();
            if (!puertaVuela) { puertaVuela = true; foreach (var x in trozos) if (x.t) Destroy(x.t.gameObject); trozos.Clear(); }
            if (vPaso < 10) { actor.Poner(DePersonal.Gesto.Caido, true); actor.Llevar(P(2.35f, 0, -1.65f), DeCaido); ColocarEspuma(); }
            if (vPaso < 11) Posar();
            foreach (var x in estrellitas) x.localScale = Vector3.zero;
            foreach (var d in dobles) if (d.a) d.a.speed = 1;
            estrellasVistas = 3; vPaso = 12; t = VFinal; acabada = true; temblor = fogonazo = 0; ritmo = 1;
            if (silbido) silbido.volume = 0;
        }

        void RestaurarVictoria()
        {
            if (plato) Destroy(plato.gameObject);
            plato = puertaPlato = null; silbido = null; polvo = astillas = confeti = null;
            trozos.Clear(); espumas.Clear(); estrellitas.Clear(); extintores.Clear(); victoria = false;
        }

        // ------------------------------------------------------------------ extintores en las manos y cámara (después de la animación)
        void ExtintoresEnMano()
        {
            if (vPaso >= 11) return;
            foreach (var (d, ext, chorro, nube) in extintores)
            {
                if (!ext || !ext.gameObject.activeSelf || !d.manoIzq || !d.manoDer) continue;
                Vector3 i = d.manoIzq.position, r = d.manoDer.position, f = d.t.forward, arriba, sitio;
                if (d.rocia) { arriba = Vector3.up; sitio = i + f * 0.05f - Vector3.up * 0.12f; }
                else if (vPaso >= 2 && vPaso <= 3 && gestoGolpe > 0 || vPaso >= 5 && d == dobles[0]) { arriba = (r - i).normalized; sitio = (i + r) * 0.5f - arriba * 0.27f; }   // entre las dos manos, con el culo por delante
                else { arriba = (Vector3.up * 0.55f - f * 0.85f).normalized; sitio = r - arriba * 0.1f + Vector3.up * 0.05f; }   // al hombro
                if (arriba.sqrMagnitude < 0.1f) arriba = Vector3.up;
                ext.SetPositionAndRotation(sitio, Quaternion.LookRotation(Vector3.ProjectOnPlane(f, arriba).sqrMagnitude > 0.01f ? Vector3.ProjectOnPlane(f, arriba) : Vector3.up, arriba));
                bool sale = d.rocia && vPaso == 10 && t > VEspuma + 0.15f && t < VPose - 0.25f;
                var e1 = chorro.emission; e1.rateOverTime = sale ? 130 : 0; var e2 = nube.emission; e2.rateOverTime = sale ? 16 : 0;
                if (!sale) continue;
                var meta = Centro + Vector3.up * 0.25f + d.t.right * (Mathf.Sin(t * 5.2f + d.personaje) * 0.35f);
                chorro.transform.SetPositionAndRotation(r + f * 0.1f, Quaternion.LookRotation(meta - r)); nube.transform.position = r + f * 0.12f;
            }
        }

        void CamaraVictoria(out Vector3 p, out Vector3 m, out float fov)
        {
            if (t < VDentro)
            {
                // de frente y baja, andando hacia atrás delante de ellos
                float x = dobles.Count > 0 && vPaso < 2 ? dobles[0].t.position.x : 12f, k = t / VDentro;
                p = new Vector3(x + Mathf.Lerp(2.0f, 1.55f, k), Mathf.Lerp(0.55f, 0.8f, k), -2.6f + Mathf.Lerp(0.75f, 0.35f, k)); m = new Vector3(x - 0.2f, 1.12f, -2.6f); fov = 50;
            }
            else if (t < VPuerta - 0.25f)
            {
                // él firma tan tranquilo; los pasos se acercan y levanta la vista
                float k = Mathf.InverseLerp(VDentro, VPuerta, t);
                p = Vector3.Lerp(P(1.65f, 1.35f, 0.95f), P(1.95f, 1.25f, 0.6f), k); m = P(3.45f, 1.02f, 0); fov = 44;
            }
            else if (t < VEntra - 0.05f)
            {
                // desde detrás de la mesa, mirando a la puerta
                p = P(4.75f, 1.62f, -0.95f); m = P(0.2f, 1.12f, 0.1f); fov = 52;
            }
            else if (t < VClonc + 0.42f)
            {
                float k = Suave(VEntra, VClonc, t);
                p = Vector3.Lerp(P(2.6f, 1.25f, 2.45f), P(2.75f, 1.4f, 2.0f), k); m = Vector3.Lerp(P(2.4f, 1.25f, 0), P(2.8f, 1.45f, 0), k); fov = Mathf.Lerp(56, 46, k);
            }
            else if (t < VEspuma)
            {
                float k = Suave(VClonc + 0.42f, VEspuma, t);
                p = Vector3.Lerp(P(0.95f, 1.7f, -1.2f), P(0.75f, 1.9f, -1.0f), k); m = Vector3.Lerp(P(3.3f, 1.15f, -0.5f), P(2.7f, 0.4f, -1.6f), k); fov = 52;
            }
            else if (t < VPose)
            {
                float k = Suave(VEspuma, VPose, t);
                p = Vector3.Lerp(P(4.5f, 2.35f, -0.6f), P(4.3f, 2.1f, -1.2f), k); m = P(1.85f, 0.55f, -1.2f); fov = 54;
            }
            else
            {
                float k = Suave(VPose, VPose + 5f, t);
                p = Vector3.Lerp(P(-0.05f, 1.05f, 0.1f), P(-0.45f, 1.2f, 0.1f), k); m = P(2.2f, 1.24f, 0.1f);   // algo por encima, para que el cartel y las estrellas no caigan en las caras
                m += Vector3.forward * (0.95f * Suave(VFinal, VFinal + 0.9f, t));   // con los resultados delante, el equipo queda a la derecha
                fov = 54;
            }
        }

        // ------------------------------------------------------------------ rótulos
        void DibujarVictoria(float W, float H, float franja)
        {
            var gp = GestorPartida.Instancia;
            if (fogonazo > 0) Tema.Caja(new Rect(0, 0, W, H), new Color(1, 1, 1, fogonazo * 0.55f), 0);
            if (t < 2.6f)
            {
                float a = Suave(0.25f, 0.6f, t) * Suave(2.6f, 2.2f, t);
                Letra(new Rect(0, H - franja + 6, W, franja - 12), "Turno superado. Queda una cosa pendiente.", 32, Tema.ConAlfa(Tema.Tinta, a));
            }
            string frase = t > VDentro + 0.3f && t < VPuerta - 0.9f ? "«Despedido… despedido… este también…»" : t > VPuerta - 0.7f && t < VPuerta + 0.35f ? "«¿Quién anda ahí?»" : t > VAbierta + 0.25f && t < VClonc - 0.3f ? "«¡Tenéis que pedir cita!»" : "";
            if (frase != "")
            {
                Letra(new Rect(W / 2 - 700, H - franja + 8, 1400, 28), "Recursos Rumanos", 20, Tema.Acento);
                Letra(new Rect(W / 2 - 700, H - franja + 36, 1400, franja - 48), frase, 32, Tema.Tinta);
            }
            // el golpe, a lo tebeo
            float c = t - VClonc;
            if (c > 0 && c < 0.85f) Onomatopeya(new Vector2(W * 0.63f, H * 0.3f), "¡CLONC!", 150, -10f, Mathf.Lerp(0.3f, 1f, 1 - Mathf.Pow(1 - Mathf.Clamp01(c / 0.1f), 3)) * (1 + 0.05f * c), Suave(0.85f, 0.65f, c));
            for (int i = 0; i < golpesPuerta; i++)
            {
                float g = t - (VPuerta + Impacto + i * EntreGolpes);
                if (g > 0 && g < 0.5f) Onomatopeya(new Vector2(W * (i % 2 == 0 ? 0.32f : 0.66f), H * 0.36f), i == golpesPuerta - 1 ? "¡CRAAAC!" : "¡PUM!", i == golpesPuerta - 1 ? 130 : 96, i % 2 == 0 ? -8 : 7, Mathf.Lerp(0.4f, 1, Mathf.Clamp01(g / 0.08f)), Suave(0.5f, 0.35f, g));
            }
            if (t < VPose + 0.2f) return;

            // el cartel y las estrellas, que caen de una en una
            float k = Suave(VPose + 0.2f, VPose + 0.5f, t), esc = Mathf.Lerp(1.7f, 1f, k);
            var antes = GUI.matrix;
            GUI.matrix = antes * Matrix4x4.TRS(new Vector3(W / 2, H * 0.2f, 0), Quaternion.Euler(0, 0, -2.5f), Vector3.one * esc);
            GUI.color = new Color(1, 1, 1, k);
            Tema.Placa(new Rect(-520, -62, 1040, 124), Tema.Hex(0x215473), true);
            Letra(new Rect(-490, -54, 980, 108), "JORNADA SUPERADA", 84, Tema.ConAlfa(Tema.Crema, k));
            GUI.color = Color.white; GUI.matrix = antes;
            for (int i = 0; i < 3; i++)
            {
                float e = t - (VPose + 0.75f + i * 0.45f); bool ganada = i < gp.EstrellasFinales;
                var centro = new Vector2(W / 2 + (i - 1) * 130, H * 0.2f + 130 + (i == 1 ? 14 : 0));
                Letra(new Rect(centro.x - 70, centro.y - 70, 140, 140), "★", 100, Tema.ConAlfa(Tema.Hex(0x0A1B23), 0.75f * k), TextAnchor.MiddleCenter, false, false);
                if (!ganada || e < -0.18f) continue;
                float q = Mathf.Clamp01((e + 0.18f) / 0.18f), s = Mathf.Lerp(3.2f, 1f, q * q) * (e > 0 ? 1 + 0.18f * Mathf.Exp(-7 * e) * Mathf.Cos(e * 20) : 1);
                GUI.matrix = antes * Matrix4x4.TRS(new Vector3(centro.x, centro.y - (1 - q) * 160, 0), Quaternion.Euler(0, 0, (1 - q) * 70), Vector3.one * s);
                Letra(new Rect(-70, -70, 140, 140), "★", 100, Tema.ConAlfa(Tema.Hex(0xF3B93B), q), TextAnchor.MiddleCenter, true, false);
                GUI.matrix = antes;
            }
            if (dobles.Count > 1)
            {
                float a = Suave(VPose + 1.2f, VPose + 1.5f, t);
                Letra(new Rect(W / 2 - 700, H - franja + 8, 1400, 28), "El mejor del turno", 20, Tema.ConAlfa(Tema.Acento, a));
                Letra(new Rect(W / 2 - 700, H - franja + 36, 1400, franja - 48), $"{dobles[0].nombre} · Reparaciones: {dobles[0].reparaciones}", 32, Tema.ConAlfa(Tema.Tinta, a));
            }
        }

        void Onomatopeya(Vector2 c, string s, int tam, float giro, float esc, float alfa)
        {
            var antes = GUI.matrix;
            GUI.matrix = antes * Matrix4x4.TRS(new Vector3(c.x, c.y, 0), Quaternion.Euler(0, 0, giro), Vector3.one * esc);
            var r = new Rect(-450, -110, 900, 220);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Letra(new Rect(r.x + Mathf.Cos(a) * 7, r.y + Mathf.Sin(a) * 7, r.width, r.height), s, tam, new Color(0.35f, 0.05f, 0.04f, alfa), TextAnchor.MiddleCenter, false); }
            Letra(r, s, tam, Tema.ConAlfa(Tema.Hex(0xFFD23F), alfa), TextAnchor.MiddleCenter, false);
            GUI.matrix = antes;
        }
    }
}
