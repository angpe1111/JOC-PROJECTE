using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// La otra cara de Recursos Rumanos: con el turno superado, el equipo revienta la puerta, el mejor del turno salta sobre la mesa,
    /// le da un extintorazo al de personal y entre todos lo cubren de espuma. El despacho y su pasillo son un decorado aparte, lejos de la sala.
    /// Con una estrella la puerta aguanta dos golpes, con dos aguanta uno y con tres cae a la primera.
    /// </summary>
    public partial class RecursosRumanos
    {
        bool victoria;
        static readonly Vector3 Plato = new Vector3(520, 0, -260);   // la puerta del decorado; el despacho queda hacia +X y el pasillo hacia -X
        const float Largo = 5.6f, Medio = 2.7f, Alto = 3.6f, Fondo = -12.4f, Ancho = 1.5f;   // tamaño del despacho y del pasillo

        // el guion, en segundos
        const float VDentro = 3.1f, VTaza = VDentro + 1.3f, VMira = VTaza + 0.85f, VPuerta = VMira + 0.95f, EntreGolpes = 1.05f, Impacto = 0.5f;
        int golpesPuerta = 1;
        float VAbierta => VPuerta + Impacto + (golpesPuerta - 1) * EntreGolpes;
        float VCita => VAbierta + 1.25f;     // «¡Tenéis que pedir cita!»
        float VEntra => VCita + 0.85f;       // carrera
        float VSalto => VEntra + 0.42f;      // y salto a la mesa, con la cámara dando la vuelta
        float VClonc => VSalto + 1.4f;
        float VMareo => VClonc + 0.62f;
        float VCae => VMareo + 1.2f;
        float VEspuma => VCae + 0.85f;       // lo que ve él desde el suelo
        float VMonton => VEspuma + 1.35f;    // la bandera blanca
        float VPose => VMonton + 1.4f;       // la foto del equipo
        float VFinal => VPose + 4.0f;

        class Trozo { public Transform t; public Vector3 v, giro; public bool papel; public float fase, suelo; }
        readonly List<Trozo> trozos = new List<Trozo>();
        readonly List<Transform> estrellitas = new List<Transform>(), sobreMesa = new List<Transform>();
        readonly List<(Transform t, float tam)> espumas = new List<(Transform, float)>();
        readonly List<(Doble d, Transform ext, ParticleSystem chorro, ParticleSystem nube)> extintores = new List<(Doble, Transform, ParticleSystem, ParticleSystem)>();
        readonly List<Renderer> paredCerca = new List<Renderer>();
        Transform puertaPlato, silla, ondaCafe, ondaCafe2;
        ParticleSystem polvo, astillas, confeti;
        Light vFondo, vPasillo, vHeroe, vMesa, vPersiana, vLampara, vContra, vFoto; Renderer tubo;
        float ritmo = 1, pisada = -9;
        Vector3 giroPuerta, velPuerta;
        bool puertaVuela, posando;
        int bailaMvp;
        AudioSource silbido, musicaPaseo, himno; AudioLowPassFilter tabique;

        // ------------------------------------------------------------------ guion
        void EmpezarVictoria()
        {
            victoria = true; t = 0; acabada = false; ritmo = 1; puertaVuela = posando = false; pisada = -9; giroPuerta = velPuerta = Vector3.zero; bailaMvp = 0; pistas.Clear();
            golpesPuerta = 4 - Mathf.Clamp(EstrellasGuion, 1, 3);
            Preparar(); negro = 1;
            GestorSonido.Instancia?.PrepararCine(GestorSonido.Sonido.Pisada, GestorSonido.Sonido.Tension, GestorSonido.Sonido.Bum, GestorSonido.Sonido.Zas, GestorSonido.Sonido.Foto);
            MontarVictoria();
            if (dobles.Count == 0) return;
            var heroe = dobles[0];

            Pista(0.05f, () => { if (musicaPaseo) musicaPaseo.Play(); });
            Pista(VDentro, EntrarEnPlato);
            for (int i = 0; i < 3; i++) Pista(VDentro + DePersonal.PrimerSello + i * DePersonal.CadaSello, () => Sonar(GestorSonido.Sonido.Golpe));
            foreach (float x in new[] { VTaza + 0.1f, VTaza + 0.48f, VMira + 0.08f, VMira + 0.5f }) Pista(x, () => { pisada = t; Sonar(GestorSonido.Sonido.Pisada); temblor = Mathf.Max(temblor, 0.26f); });
            Pista(VMira + 0.1f, () => { actor.habla = true; actor.sorpresa = 0.45f; });
            Pista(VMira + 0.72f, () => actor.habla = false);
            Pista(VPuerta + Impacto - 0.87f, () => Sonar(GestorSonido.Sonido.Tension));
            for (int i = 0; i < golpesPuerta; i++)
            {
                int n = i; float cuando = VPuerta + i * EntreGolpes;
                Pista(cuando, () => Gesto(heroe, "Esc_Ariete", 0.05f));
                Pista(cuando + Impacto, () =>
                {
                    Sonar(GestorSonido.Sonido.Portazo); Golpetazo(0.85f, 0.05f, 0.05f); actor.sorpresa = 1;
                    Soplar(polvo, P(0.15f, 1.2f, 0), 9); Soplar(astillas, P(0.1f, 1.1f, 0), 12);
                    giroPuerta = new Vector3(0, 0, -6f);
                    if (n == golpesPuerta - 1) ReventarPuerta();
                });
            }
            Pista(VAbierta + 0.45f, () => { foreach (var d in dobles) Gesto(d, "Esc_Decidido", 0.25f); });
            Pista(VCita + 0.05f, () => actor.habla = true);
            Pista(VCita + 0.7f, () => actor.habla = false);
            Pista(VEntra, () =>
            {
                Ver(paredCerca, false);
                foreach (var d in dobles) { Gesto(d, "Moverse", 0.1f); d.a.SetFloat("Velocidad", 3f); }
                actor.Poner(DePersonal.Gesto.Cubrirse); if (silla) silla.position = P(4.35f, 0, 0.5f);
            });
            Pista(VSalto, () => { Sonar(GestorSonido.Sonido.Zas); heroe.a.SetFloat("Velocidad", 0); Gesto(heroe, "Moverse", 0.05f); });
            Pista(VClonc - 0.88f, () => Sonar(GestorSonido.Sonido.Tension));
            Pista(VClonc - 0.2f, () => Sonar(GestorSonido.Sonido.Zas));
            Pista(VClonc, () =>
            {
                Sonar(GestorSonido.Sonido.Clonc); Sonar(GestorSonido.Sonido.Bum); Golpetazo(1.15f, 0.11f, 0.1f); fogonazo = 0.3f;
                actor.Poner(DePersonal.Gesto.Aplastado); Soplar(astillas, actor.Cabeza + Vector3.up * 0.2f, 8); Soplar(polvo, actor.Cabeza + Vector3.up * 0.15f, 5);
                for (int i = 0; i < 5; i++) estrellitas.Add(Estrellita(plato));
            });
            Pista(VMareo, () => { actor.Poner(DePersonal.Gesto.Mareado); Gesto(heroe, "Esc_Hombro", 0.3f); });
            Pista(VCae, () => actor.Poner(DePersonal.Gesto.Caido));
            Pista(VCae + 0.36f, () => { Sonar(GestorSonido.Sonido.Golpe); Sonar(GestorSonido.Sonido.Bum); Golpetazo(0.75f); Soplar(polvo, actor.transform.position + new Vector3(0.7f, 0.1f, 0), 10); });
            Pista(VEspuma, Rodearlo);
            Pista(VMonton, SacarBandera);
            Pista(VPose, () => { Sonar(GestorSonido.Sonido.Foto); fogonazo = 0.45f; Posar(); Himno(Redoble); });
            Pista(VPose + 0.75f, () => EmpezarBaile(0.2f));
            int est = EstrellasGuion;
            for (int i = 0; i < est; i++) Pista(VPose + 0.75f + i * 0.45f, () => { temblor = Mathf.Max(temblor, 0.35f); Sonar(GestorSonido.Sonido.Logro); Soplar(confeti, P(2.2f, 2.9f, 0.1f), est == 3 ? 90 : 45); });
            Pista(VFinal, () => acabada = true);
            Pista(VFinal + 7f, () => { bailaMvp = 0; Gesto(heroe, "Celebrar", 0.3f); });   // con los resultados delante, la música no se queda para siempre
            OrdenarPistas();
        }

        // la música de la victoria: 120 pulsos por minuto, y acaba con el redoble que la vuelve a empezar
        const float Redoble = 0.75f, Pulso = 120f;
        /// <summary>Hay victoria en marcha con su música: los bailes no ponen la suya encima.</summary>
        public static bool ConHimno => Instancia && Instancia.himno;
        void Himno(float antes)
        {
            if (!himno || himno.isPlaying) return;
            himno.time = antes > 0 ? himno.clip.length - antes : 0; himno.Play();
        }
        /// <summary>Lo que hay que acelerar o frenar cada baile para que vaya con esa música (sus pulsos por minuto están en Arte/Musica).</summary>
        static float Compas(int baile)
        {
            switch (baile) { case 1: return Pulso / 127.7f; case 2: return Pulso / 105.9f; case 3: return Pulso / 142.6f; case 6: return Pulso / 154.8f; case 9: return Pulso / 144f; case 10: return Pulso / 135.8f; case 11: return Pulso / 130.9f; default: return 1; }
        }
        /// <summary>El mejor del turno se marca un baile. Sale el mismo en todos los ordenadores.</summary>
        void EmpezarBaile(float mezcla)
        {
            var d = dobles[0]; int h = GestorPartida.Instancia.Puntos; foreach (char c in d.nombre) h = h * 31 + c;
            var pueden = new[] { 1, 2, 3, 5, 6, 9, 10, 11 }.Where(n => d.a.HasState(0, Animator.StringToHash(Bailes.Estado(n)))).ToArray();
            if (pueden.Length == 0) return;
            bailaMvp = pueden[(h & 0x7fffffff) % pueden.Length];
            d.a.SetBool("Celebrando", false); Gesto(d, Bailes.Estado(bailaMvp), mezcla);
        }

        void MoverVictoria()
        {
            if (dobles.Count == 0) { acabada = true; return; }
            float dt = Time.deltaTime; var heroe = dobles[0];
            fondoMusica = Mathf.MoveTowards(fondoMusica, t > VPose && !himno ? 1 : 0, dt * 1.5f);

            // cámara lenta: el paseo, la puerta por los aires, el salto y el golpe en la cabeza
            float c = t - VClonc;
            ritmo = t < VDentro ? 0.62f : t >= VAbierta && t < VAbierta + 1.05f ? 0.27f : t > VSalto + 0.24f && t < VSalto + 1.14f ? 0.1f : c >= 0 && c < 0.09f ? 0.02f : c >= 0 && c < 0.45f ? 0.35f : 1f;
            foreach (var d in dobles) if (d.a) d.a.speed = d == heroe && bailaMvp > 0 ? ritmo * Compas(bailaMvp) : ritmo;
            actor.ritmo = t < VDentro ? 1 : ritmo;
            foreach (var p in new[] { polvo, astillas, confeti }) if (p) { var m = p.main; m.simulationSpeed = ritmo; }

            if (t < VDentro) foreach (var d in dobles) d.t.position += Vector3.right * (1.08f * ritmo * dt);
            else if (t < VEntra)
            {
                // golpes a la puerta: se echa atrás y carga
                float s = t - VPuerta, x = -1.32f; int n = Mathf.Clamp(Mathf.FloorToInt(s / EntreGolpes), 0, golpesPuerta - 1); s -= n * EntreGolpes;
                if (s > 0) x += s < 0.28f ? -0.24f * Suave(0, 0.28f, s) : s < Impacto ? Mathf.Lerp(-0.24f, 0.4f, Mathf.Pow((s - 0.28f) / (Impacto - 0.28f), 2)) : n == golpesPuerta - 1 ? 0.4f : 0.4f * Suave(Impacto + 0.45f, Impacto + 0.08f, s);
                heroe.t.position = P(x, 0, 0);
                actor.mira = t < VMira - 0.2f ? P(3.0f, 0.8f, 0.04f) : P(0, 1.35f, 0);
            }
            else if (t < VMareo + 0.4f) Asalto(heroe, dt);

            if (t >= VMareo && t < VCae)
            {
                // da la vuelta a la mesa haciendo eses
                float k = Mathf.InverseLerp(VMareo, VCae, t); var a = P(3.55f, 0, 0); var b = P(3.6f, 0, -1.45f); var e = P(2.35f, 0, -1.65f);
                actor.Llevar(Vector3.Lerp(Vector3.Lerp(a, b, k), Vector3.Lerp(b, e, k), k) + Vector3.forward * (Mathf.Sin(t * 9f) * 0.07f * k), Vector3.Slerp(Vector3.left, DeCaido, k));
            }
            if (t >= VEspuma && t < VPose) Rociada();
            if (silbido) silbido.volume = Mathf.MoveTowards(silbido.volume, t > VEspuma && t < VMonton + 0.25f ? Opciones.VolumenEfectos * 0.4f : 0, dt * 2f);
            if (musicaPaseo) { musicaPaseo.volume = Opciones.VolumenMusica * (t < VDentro ? 0.75f : 0.5f); tabique.cutoffFrequency = t < VDentro ? 22000 : 420; }   // desde el despacho se oye a través de la pared

            if (himno) himno.volume = Opciones.VolumenMusica * Mathf.Lerp(0.9f, 0.5f, Suave(VFinal, VFinal + 2.5f, t));   // con los resultados delante, más floja

            MoverMesa(); MoverPuerta(dt * ritmo); MoverTrozos(dt * ritmo); MoverEstrellitas(); LuzVictoria();
        }

        /// <summary>Entra corriendo, salta sobre la mesa con el extintor en alto y le da en toda la cabeza. Los demás van detrás.</summary>
        void Asalto(Doble heroe, float dt)
        {
            float s = t - VSalto;
            if (s < 0) heroe.t.position = Vector3.Lerp(P(-0.92f, 0, 0), P(1.35f, 0, 0), Mathf.InverseLerp(VEntra, VSalto, t));
            else
            {
                float u = s < 0.24f ? 0.45f * (1 - Mathf.Pow(1 - s / 0.24f, 1.7f)) : s < 1.14f ? Mathf.Lerp(0.45f, 0.56f, (s - 0.24f) / 0.9f) : Mathf.Lerp(0.56f, 1, Mathf.Pow(Mathf.Clamp01((s - 1.14f) / 0.26f), 1.4f));
                heroe.t.position = Vector3.Lerp(P(1.35f, 0, 0), P(2.72f, 0.755f, 0), u) + Vector3.up * (4 * 0.6f * u * (1 - u));
            }
            heroe.t.rotation = Quaternion.Euler(0, 90, 0);
            if (t < VClonc) actor.Llevar(P(Mathf.Lerp(3.6f, 3.66f, Suave(VEntra, VSalto, t)), 0, 0), Vector3.left);
            actor.mira = heroe.Ojos;
            for (int i = 1; i < dobles.Count; i++)
            {
                var d = dobles[i]; var z = SitiosDentro[Mathf.Min(i - 1, SitiosDentro.Length - 1)]; var meta = P(z.x, 0, z.y); var va = meta - d.t.position;
                if (d.t.position.x < origen.x + 0.15f && Mathf.Abs(d.t.position.z - origen.z) > 0.35f) va = P(0.2f, 0, 0) - d.t.position;   // por el hueco de la puerta
                float paso = 3.1f * Mathf.Max(ritmo, 0.25f) * dt; if (va.magnitude < 0.03f) { d.a.SetFloat("Velocidad", 0); d.t.rotation = Quaternion.Slerp(d.t.rotation, Quaternion.LookRotation(P(3.6f, 0, 0) - d.t.position), dt * 8); continue; }
                d.t.position += Vector3.ClampMagnitude(va, paso); d.t.rotation = Quaternion.Slerp(d.t.rotation, Quaternion.LookRotation(va), dt * 10);
            }
        }
        static readonly Vector2[] SitiosDentro = { new Vector2(1.35f, 1.15f), new Vector2(0.75f, 1.65f), new Vector2(0.55f, 0.85f), new Vector2(1.75f, 1.9f), new Vector2(0.4f, -0.7f) };
        static readonly Vector3 DeCaido = new Vector3(-1f, 0, 0.12f);   // cae hacia atrás: la cabeza queda hacia el fondo
        Vector3 Centro => actor.transform.position - actor.transform.forward * 0.75f;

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
                var d = dobles[i]; var s = Cuña[Mathf.Min(i, Cuña.Length - 1)];
                d.t.SetPositionAndRotation(P(-7.9f + s.x, 0, s.y), Quaternion.Euler(0, 90, 0));
                PonerExtintor(d);
                if (d.a.HasState(0, Animator.StringToHash("Esc_Hombro"))) d.a.Play(i == 0 ? "Esc_Hombro" : "Esc_Decidido", 0, i * 0.17f);
                else d.a.SetFloat("Velocidad", 2f);
                if (i > 0) extintores[i].ext.gameObject.SetActive(false);   // de camino solo se ve el del primero
            }
            musicaPaseo = Cancion("Paseo", false); himno = Cancion("Victoria", true);
            if (musicaPaseo) tabique = musicaPaseo.gameObject.AddComponent<AudioLowPassFilter>();
        }
        /// <summary>Las dos músicas de esta escena (Resources/Cine). Las partituras están en Arte/Musica/TemasE.cs.</summary>
        AudioSource Cancion(string nombre, bool bucle)
        {
            var clip = Resources.Load<AudioClip>("Cine/" + nombre);
            if (!clip) return null;
            var go = new GameObject("Música: " + nombre); go.transform.SetParent(plato, false);
            var a = go.AddComponent<AudioSource>(); a.clip = clip; a.loop = bucle; a.playOnAwake = false; a.spatialBlend = 0; a.volume = 0; a.priority = 16;
            return a;
        }
        // en el pasillo, en cuña: el primero delante y los demás abriéndose a los lados
        static readonly Vector2[] Cuña = { new Vector2(0, 0), new Vector2(-0.62f, -0.56f), new Vector2(-0.62f, 0.56f), new Vector2(-1.3f, -1.05f), new Vector2(-1.3f, 1.05f), new Vector2(-1.75f, 0.1f) };

        /// <summary>El despacho y el pasillo: paredes, mesa, archivadores, cuadros y la puerta (la misma hoja que hay en la sala).</summary>
        void CrearPlato()
        {
            origen = Plato;
            plato = new GameObject("Despacho de Recursos Rumanos").transform; plato.position = origen;
            Color pared = new Color(0.80f, 0.74f, 0.62f), zocalo = new Color(0.35f, 0.21f, 0.13f), moqueta = new Color(0.36f, 0.13f, 0.12f), madera = new Color(0.42f, 0.26f, 0.15f);
            Muro(new Vector3(Largo / 2, -0.05f, 0), new Vector3(Largo + 0.2f, 0.1f, Medio * 2 + 0.2f), moqueta);
            Muro(new Vector3(Largo / 2, Alto + 0.05f, 0), new Vector3(Largo + 0.2f, 0.1f, Medio * 2 + 0.2f), new Color(0.7f, 0.67f, 0.6f));
            Muro(new Vector3(Largo + 0.05f, Alto / 2, 0), new Vector3(0.1f, Alto, Medio * 2 + 0.2f), pared); Muro(new Vector3(Largo - 0.015f, 0.45f, 0), new Vector3(0.03f, 0.9f, Medio * 2), zocalo);
            for (int s = -1; s <= 1; s += 2)
            {
                var a = Muro(new Vector3(Largo / 2, Alto / 2, s * (Medio + 0.05f)), new Vector3(Largo, Alto, 0.1f), pared); var b = Muro(new Vector3(Largo / 2, 0.45f, s * (Medio - 0.015f)), new Vector3(Largo, 0.9f, 0.03f), zocalo);
                if (s < 0) { paredCerca.Add(a); paredCerca.Add(b); }
                // la pared de la puerta sí da sombra: es la que recorta la luz del pasillo
                Caja(new Vector3(-0.05f, Alto / 2, s * (Medio + 0.7f) / 2), new Vector3(0.12f, Alto, Medio - 0.7f), pared); Caja(new Vector3(0.02f, 0.45f, s * (Medio + 0.8f) / 2), new Vector3(0.03f, 0.9f, Medio - 0.8f), zocalo);
                Caja(new Vector3(-0.02f, 1.07f, s * 0.75f), new Vector3(0.2f, 2.14f, 0.1f), zocalo);
            }
            Caja(new Vector3(-0.05f, (Alto + 2.14f) / 2, 0), new Vector3(0.12f, Alto - 2.14f, 1.42f), pared); Caja(new Vector3(-0.02f, 2.16f, 0), new Vector3(0.2f, 0.1f, 1.6f), zocalo);

            // el pasillo: suelo encerado, tubos en el techo y al fondo la calle, a pleno sol
            Color azul = new Color(0.17f, 0.30f, 0.36f), claro = new Color(0.47f, 0.54f, 0.56f), marco = new Color(0.12f, 0.16f, 0.19f); float medioP = (Fondo - 0.11f) / 2, largoP = -Fondo - 0.11f;
            Vestir(Muro(new Vector3(medioP, -0.05f, 0), new Vector3(largoP, 0.1f, Ancho * 2), azul).gameObject, Pulido(new Color(0.2f, 0.24f, 0.27f), 0.83f));
            Muro(new Vector3(medioP, 3.03f, 0), new Vector3(largoP, 0.06f, Ancho * 2), claro * 0.75f);
            for (int s = -1; s <= 1; s += 2)
            {
                Muro(new Vector3(medioP, 1.5f, s * (Ancho + 0.04f)), new Vector3(largoP, 3.06f, 0.08f), claro); Muro(new Vector3(medioP, 0.5f, s * (Ancho - 0.01f)), new Vector3(largoP, 1.0f, 0.02f), azul);
                Muro(new Vector3(medioP, 1.02f, s * (Ancho - 0.02f)), new Vector3(largoP, 0.05f, 0.03f), Tema.Acento * 0.8f);
                for (int i = 0; i < 3; i++)   // puertas de otros despachos
                {
                    float x = -3.3f - i * 3.1f + s * 0.5f;
                    Muro(new Vector3(x, 1.07f, s * (Ancho - 0.03f)), new Vector3(1.06f, 2.14f, 0.05f), marco); Muro(new Vector3(x, 1.04f, s * (Ancho - 0.06f)), new Vector3(0.9f, 2.02f, 0.03f), madera * 0.8f);
                    Vestir(Muro(new Vector3(x, 1.55f, s * (Ancho - 0.08f)), new Vector3(0.46f, 0.5f, 0.01f), claro).gameObject, Emite(new Color(0.5f, 0.68f, 0.78f), i == 1 ? 0.45f : 0.2f));
                }
            }
            var tubos = Emite(new Color(0.85f, 0.95f, 1f), 1.25f);
            for (int i = 0; i < 5; i++) { var x = Muro(new Vector3(-1.3f - i * 2.4f, 2.97f, 0), new Vector3(1.25f, 0.05f, 0.16f), Color.white); x.sharedMaterial = tubos; if (i == 2) tubo = x; }
            Vestir(Muro(new Vector3(Fondo, 1.3f, 0), new Vector3(0.06f, 2.6f, 2.5f), Color.white).gameObject, Emite(new Color(0.62f, 0.78f, 0.92f), 1.15f));
            Muro(new Vector3(Fondo, 2.85f, 0), new Vector3(0.1f, 0.5f, 3), claro * 0.6f);
            foreach (float z in new[] { -1.37f, 0f, 1.37f }) Muro(new Vector3(Fondo + 0.06f, 1.3f, z), new Vector3(0.08f, 2.6f, z == 0 ? 0.1f : 0.26f), marco); Muro(new Vector3(Fondo + 0.06f, 1.0f, 0), new Vector3(0.08f, 0.07f, 2.6f), marco);

            // la mesa, de lado a la puerta, con todo lo de firmar despidos
            Paleta.Prop("Prop_Escritorio", plato, new Vector3(2.95f, 0, 0), 90);
            var sil = Paleta.Prop("Prop_SillaOficina", plato, new Vector3(3.78f, 0, 0.05f), -90); silla = sil ? sil.transform : null;
            Paleta.Prop("Prop_Planta", plato, new Vector3(5.1f, 0, 2.2f), 0, 1.25f);
            Paleta.Prop("Prop_ArmarioAlto", plato, new Vector3(3.55f, 0, 2.42f), 180, 2.3f);
            Paleta.Prop("Prop_CajaArchivo", plato, new Vector3(2.55f, 0, 2.35f), 20); Paleta.Prop("Prop_CajaArchivo", plato, new Vector3(2.58f, 0.3f, 2.35f), 5); Paleta.Prop("Prop_CajaArchivo", plato, new Vector3(5.15f, 0, -2.25f), 12);
            Color papel = new Color(0.95f, 0.94f, 0.9f), rojo = new Color(0.75f, 0.14f, 0.12f), oro = new Color(0.72f, 0.55f, 0.24f);
            for (int i = 0; i < 9; i++) sobreMesa.Add(Caja(new Vector3(2.93f, 0.752f + i * 0.012f, 0.42f), new Vector3(0.21f, 0.01f, 0.3f), papel).transform);
            for (int i = 0; i < 9; i++) sobreMesa[i].rotation = Quaternion.Euler(0, 90 + i * 7f - 30f, 0);
            sobreMesa.Add(Caja(new Vector3(3.08f, 0.756f, 0.02f), new Vector3(0.21f, 0.008f, 0.3f), papel).transform); sobreMesa.Add(Caja(new Vector3(3.1f, 0.761f, 0.08f), new Vector3(0.1f, 0.003f, 0.16f), rojo).transform);
            for (int i = 0; i < 4; i++) sobreMesa.Add(Caja(new Vector3(2.98f, 0.758f, -0.06f - i * 0.026f), new Vector3(0.12f, 0.003f, 0.008f), new Color(0.35f, 0.35f, 0.38f)).transform);
            // la taza, con el café hasta arriba
            var loza = Pulido(new Color(0.93f, 0.92f, 0.88f), 0.72f); var cafe = Pulido(new Color(0.14f, 0.07f, 0.04f), 0.9f); var cafeClaro = Pulido(new Color(0.42f, 0.26f, 0.16f), 0.9f); var taza = new Vector3(2.8f, 0.75f, -0.36f);
            Transform Redondo(float y, float d, float h, Material m) { var g = Pieza(PrimitiveType.Cylinder, taza + Vector3.up * y, new Vector3(d, h / 2, d), Color.white); Vestir(g, m); return g.transform; }
            Redondo(0.05f, 0.092f, 0.1f, loza); Redondo(0.0985f, 0.08f, 0.004f, cafe);
            ondaCafe = Redondo(0.0995f, 0.02f, 0.0035f, cafeClaro); ondaCafe2 = Redondo(0.1f, 0.016f, 0.0036f, cafe);
            Vestir(Caja(taza + new Vector3(0, 0.075f, -0.06f), new Vector3(0.014f, 0.012f, 0.035f), papel), loza); Vestir(Caja(taza + new Vector3(0, 0.028f, -0.06f), new Vector3(0.014f, 0.012f, 0.035f), papel), loza); Vestir(Caja(taza + new Vector3(0, 0.052f, -0.075f), new Vector3(0.014f, 0.058f, 0.012f), papel), loza);
            Caja(taza + new Vector3(-0.047f, 0.05f, 0), new Vector3(0.002f, 0.045f, 0.04f), rojo);
            // el flexo
            Pieza(PrimitiveType.Cylinder, new Vector3(3.12f, 0.76f, 0.62f), new Vector3(0.14f, 0.012f, 0.14f), marco); Pieza(PrimitiveType.Cylinder, new Vector3(3.12f, 0.95f, 0.62f), new Vector3(0.022f, 0.19f, 0.022f), oro);
            Vestir(Pieza(PrimitiveType.Cylinder, new Vector3(3.1f, 1.16f, 0.6f), new Vector3(0.24f, 0.07f, 0.24f), oro, Quaternion.Euler(0, 0, 12)), Emite(new Color(0.95f, 0.66f, 0.3f), 0.95f));
            // en la pared del fondo: el nombre de la casa y el empleado del mes, que siempre es él
            Letrero(new Vector3(Largo - 0.02f, 2.35f, 0.35f), Quaternion.Euler(0, 90, 0), "RECURSOS\nRUMANOS", 0.03f, new Color(0.35f, 0.08f, 0.07f));
            for (int i = 0; i < 3; i++)
            {
                float z = -0.95f - i * 0.62f; var c = new Vector3(Largo - 0.03f, 1.85f, z);
                Caja(c, new Vector3(0.05f, 0.66f, 0.5f), oro); Caja(c + Vector3.left * 0.02f, new Vector3(0.03f, 0.56f, 0.4f), new Color(0.32f, 0.44f, 0.5f)); var cara = new Color(0.9f, 0.72f, 0.6f);
                Pieza(PrimitiveType.Sphere, c + new Vector3(-0.035f, -0.17f, 0), new Vector3(0.03f, 0.26f, 0.32f), new Color(0.12f, 0.13f, 0.18f)); Pieza(PrimitiveType.Sphere, c + new Vector3(-0.045f, 0.05f, 0), new Vector3(0.03f, 0.24f, 0.21f), cara);
                foreach (float s in new[] { -1f, 1f }) { Caja(c + new Vector3(-0.06f, 0.07f, 0.045f * s), new Vector3(0.012f, 0.03f, 0.028f), Color.black); Caja(c + new Vector3(-0.06f, 0.1f, 0.045f * s), new Vector3(0.012f, 0.01f, 0.05f), Color.black).transform.rotation = Quaternion.Euler(20 * s, 0, 0); }
            }

            // focos: el contraluz del pasillo, la mesa con la persiana, y los de cada momento
            vFondo = Foco(plato, P(Fondo + 0.5f, 2.35f, 0.1f), P(-5.2f, 0.5f, 0), 56, 1.7f, new Color(0.8f, 0.92f, 1f), true);
            vPasillo = Foco(plato, P(-3.7f, 2.75f, 0.35f), P(1.5f, 0.15f, -0.05f), 70, 0.01f, new Color(0.78f, 0.91f, 1f), true);
            vHeroe = Foco(plato, P(-4.5f, 2.7f, 1.1f), P(-6.5f, 1.2f, 0), 50, 0.2f, new Color(1f, 0.93f, 0.84f));
            vMesa = Foco(plato, P(1.55f, 3.35f, -1.9f), P(3.5f, 1.1f, 0), 66, 0.95f, new Color(1f, 0.88f, 0.68f), true);
            vPersiana = Foco(plato, P(1.1f, 2.75f, 1.75f), P(5.6f, 1.65f, -1.35f), 46, 1.15f, new Color(1f, 0.78f, 0.5f), false, Persiana());
            vLampara = Bombilla(plato, P(3.06f, 1.08f, 0.52f), 0.75f, 0.42f, new Color(1f, 0.72f, 0.4f));
            vContra = Foco(plato, P(5.35f, 3.4f, 1.9f), P(2.7f, 1.3f, 0), 72, 0.55f, new Color(0.6f, 0.78f, 1f));
            vFoto = Foco(plato, P(-0.35f, 2.05f, 0.6f), P(2.1f, 1.1f, 0.15f), 82, 0.01f, new Color(1f, 0.94f, 0.86f), true);
            if (Modesto) { vPersiana.enabled = false; vContra.enabled = false; }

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

            polvo = Rafaga("Polvo", new Color(0.88f, 0.84f, 0.78f, 0.2f), 0.35f, 0.9f, 2.6f, -0.015f, 1.5f, ParticleSystemRenderMode.Billboard, 2.4f); polvo.GetComponent<ParticleSystemRenderer>().sharedMaterial = Humo();
            astillas = Rafaga("Astillas", new Color(0.55f, 0.36f, 0.2f), 0.03f, 0.08f, 5.5f, 1.4f, 1.1f, ParticleSystemRenderMode.Stretch);
            confeti = Rafaga("Confeti", Color.white, 0.035f, 0.07f, 2.2f, 0.16f, 5f, ParticleSystemRenderMode.Billboard);
            var mc = confeti.main; var gr = new Gradient { mode = GradientMode.Fixed };
            gr.SetKeys(new[] { new GradientColorKey(Tema.Acento, 0.25f), new GradientColorKey(Tema.Peligro, 0.5f), new GradientColorKey(Tema.Info, 0.75f), new GradientColorKey(Tema.Ok, 1f) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            mc.startColor = new ParticleSystem.MinMaxGradient(gr) { mode = ParticleSystemGradientMode.RandomColor };
            var fc = confeti.shape; fc.radius = 1.5f; confeti.GetComponent<ParticleSystemRenderer>().sharedMaterial = Papelillo();
            var rc = confeti.rotationOverLifetime; rc.enabled = true; rc.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

            actor = new GameObject("De personal").AddComponent<DePersonal>();
            actor.transform.SetPositionAndRotation(P(3.6f, 0, 0), Quaternion.Euler(0, -90, 0));
            actor.Poner(DePersonal.Gesto.Sellar); actor.ceno = 0.7f; actor.mira = P(3.0f, 0.8f, 0.05f);
        }

        static Texture2D humo;
        /// <summary>El material de las partículas con una nube blanda en vez del disco.</summary>
        Material Humo()
        {
            if (!humo)
            {
                const int N = 64; humo = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Humo" }; var px = new Color[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = Vector2.Distance(new Vector2(x, y), Vector2.one * (N - 1) / 2) / (N / 2f), n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.6f + Mathf.PerlinNoise(9 + x * 0.27f, y * 0.27f) * 0.4f; px[y * N + x] = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - r)) * Mathf.Clamp01(0.35f + n)); }
                humo.SetPixels(px); humo.Apply(true, true);
            }
            var m = new Material(Ambiente.MaterialParticulas) { mainTexture = humo }; propios.Add(m); return m;
        }
        Material Papelillo() { var m = new Material(Ambiente.MaterialParticulas) { mainTexture = Texture2D.whiteTexture }; propios.Add(m); return m; }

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
        // en el pasillo, delante de la puerta: el que carga en medio y los demás pegados a las paredes
        static readonly Vector2[] SitiosPasillo = { new Vector2(-1.32f, 0), new Vector2(-1.2f, -1.02f), new Vector2(-1.2f, 1.02f), new Vector2(-1.95f, -1.1f), new Vector2(-1.95f, 1.1f), new Vector2(-2.7f, -1.05f) };

        /// <summary>Corte al despacho: el equipo se queda al otro lado de la puerta cerrada.</summary>
        void EntrarEnPlato()
        {
            actor.Poner(DePersonal.Gesto.Sellar); actor.DarSello(true);
            for (int i = 0; i < dobles.Count; i++)
            {
                var d = dobles[i]; var s = SitiosPasillo[Mathf.Min(i, SitiosPasillo.Length - 1)];
                d.t.SetPositionAndRotation(P(s.x, 0, s.y), Quaternion.Euler(0, i == 0 ? 90 : 90 + s.y * 22, 0));
                Gesto(d, "Esc_Decidido", 0, i * 0.3f); d.a.SetFloat("Velocidad", 0);
            }
        }

        void ReventarPuerta()
        {
            puertaVuela = true; Golpetazo(1.35f, 0.08f, 0.04f); fogonazo = 0.22f;
            velPuerta = new Vector3(5.6f, 2.6f, 2.0f); giroPuerta = new Vector3(70, 60, -240);
            Sonar(GestorSonido.Sonido.Madera); Sonar(GestorSonido.Sonido.Bum);
            Soplar(polvo, P(0.2f, 0.9f, 0), 34); Soplar(astillas, P(0.1f, 1.1f, 0), 80);
            actor.Poner(DePersonal.Gesto.Susto); actor.DarSello(false); actor.sorpresa = 1; actor.ceno = 0;
            Color madera = new Color(0.45f, 0.28f, 0.16f);
            for (int i = 0; i < 18; i++)
                Soltar(Caja(new Vector3(0.05f, Random.Range(0.3f, 1.9f), Random.Range(-0.6f, 0.6f)), new Vector3(Random.Range(0.02f, 0.05f), Random.Range(0.03f, 0.08f), Random.Range(0.12f, 0.34f)), madera).transform,
                    new Vector3(Random.Range(1.5f, 6f), Random.Range(0.5f, 3.5f), Random.Range(-1.5f, 1.5f)), false);
            // los despidos salen volando de la mesa
            for (int i = 0; i < 30; i++)
            {
                var h = Caja(new Vector3(2.9f + Random.Range(-0.2f, 0.2f), 0.85f + i * 0.004f, Random.Range(-0.5f, 0.6f)), new Vector3(0.21f, 0.004f, 0.3f), new Color(0.96f, 0.95f, 0.91f));
                Paleta.Forma(PrimitiveType.Cube, h.transform, new Vector3(0, 0.7f, 0.25f), new Vector3(0.7f, 0.6f, 0.12f), new Color(0.78f, 0.16f, 0.13f));
                Soltar(h.transform, new Vector3(Random.Range(-0.6f, 1.6f), Random.Range(2.2f, 4.6f), Random.Range(-1.5f, 1.5f)), true);
            }
        }

        void Soltar(Transform x, Vector3 v, bool papel)
            => trozos.Add(new Trozo { t = x, v = v, papel = papel, giro = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * (papel ? 160 : 620), fase = Random.value * 7f, suelo = 0.012f + Random.value * 0.02f });

        void MoverMesa()
        {
            // con cada pisada, los papeles dan un bote y el café hace ondas
            if (t < VDentro || t > VPuerta) return;
            float s = t - pisada, bote = 0.011f * Mathf.Exp(-9 * s) * Mathf.Abs(Mathf.Sin(s * 38f));
            for (int i = 0; i < sobreMesa.Count; i++) { var p = sobreMesa[i].position; p.y = origen.y + (i < 9 ? 0.752f + i * 0.012f : 0.756f + (i > 9 ? 0.003f : 0)) + bote * (i < 9 ? 1 + i * 0.3f : 1); sobreMesa[i].position = p; }
            float r = Mathf.Clamp01(s / 0.42f), d = Mathf.Lerp(0.008f, 0.078f, r), grueso = 0.011f * (1 - r);
            if (ondaCafe) { ondaCafe.localScale = new Vector3(d, 0.00175f, d); ondaCafe2.localScale = new Vector3(d - grueso, 0.0018f, d - grueso); ondaCafe.gameObject.SetActive(r < 1); ondaCafe2.gameObject.SetActive(r < 1); }
        }

        void MoverPuerta(float dt)
        {
            if (!puertaPlato || posando) return;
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
            if (p.y < origen.y + bajo && velPuerta.y < 0)
            {
                p.y = origen.y + bajo; velPuerta = new Vector3(velPuerta.x * 0.45f, velPuerta.y < -1.5f ? -velPuerta.y * 0.25f : 0, velPuerta.z * 0.5f); giroPuerta *= 0.35f;
                puertaPlato.rotation = Quaternion.Slerp(puertaPlato.rotation, Quaternion.Euler(0, puertaPlato.eulerAngles.y, 90), 1 - Mathf.Exp(-12f * dt));   // acaba tumbada en el suelo
            }
            p.x = Mathf.Min(p.x, origen.x + Largo - 0.75f); p.z = Mathf.Clamp(p.z, origen.z - 2f, origen.z + 1.7f);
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
                p.x = Mathf.Clamp(p.x, origen.x - 2.4f, origen.x + Largo - 0.1f); p.z = Mathf.Clamp(p.z, origen.z - Medio + 0.1f, origen.z + Medio - 0.1f); p.y = Mathf.Min(p.y, Alto - 0.1f);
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
            var c = actor.Coronilla + Vector3.up * 0.1f; float k = Mathf.Clamp01((t - VClonc) * 5f) * (1 - Suave(VEspuma, VEspuma + 0.1f, t));
            for (int i = 0; i < estrellitas.Count; i++)
            {
                float a = t * 4.6f + i * Mathf.PI * 2 / estrellitas.Count;
                estrellitas[i].SetPositionAndRotation(c + new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a * 2 + i) * 0.035f, Mathf.Sin(a) * 0.3f) * k, Quaternion.Euler(0, a * 120f, 0));
                estrellitas[i].localScale = Vector3.one * (0.065f * k);
            }
        }

        // alrededor del caído, dejando sitio a sus piernas y a la mesa (desde los pies, hacia un lado y hacia el otro)
        static readonly Vector2[] SitiosEspuma = { new Vector2(2.25f, -1.6f), new Vector2(3.0f, -2.36f), new Vector2(3.02f, -1.06f), new Vector2(2.3f, -2.32f), new Vector2(2.2f, -0.98f), new Vector2(1.6f, -2.0f) };

        /// <summary>Lo rodean con los extintores: se ve desde donde está él, tumbado en el suelo.</summary>
        void Rodearlo()
        {
            Ver(paredCerca, true);
            actor.Llevar(P(2.35f, 0, -1.65f), DeCaido); actor.Poner(DePersonal.Gesto.Caido, true); actor.mira = null;
            var cara = P(3.85f, 0, -1.8f);
            for (int i = 0; i < dobles.Count; i++)
            {
                var s = SitiosEspuma[Mathf.Min(i, SitiosEspuma.Length - 1)]; var d = dobles[i]; var p = P(s.x, 0, s.y);
                d.t.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(cara - p, Vector3.up))); d.a.SetFloat("Velocidad", 0);
                bool punos = d.personaje == Personajes.Albert && i > 0;   // Albert, si puede elegir, a puñetazos
                d.rocia = !punos; extintores[i].ext.gameObject.SetActive(!punos);
                if (punos) { d.a.SetBool("Trabajando", true); Gesto(d, "Trabajando", 0); } else Gesto(d, "Esc_Espuma", 0, i * 0.13f);
            }
            var blanca = Pulido(new Color(0.96f, 0.98f, 1f), 0.25f); var centro = Centro;
            for (int i = 0; i < 58; i++)
            {
                float k = Mathf.Sqrt(Random.value), an = Random.value * Mathf.PI * 2;
                var e = Paleta.Forma(PrimitiveType.Sphere, plato, Vector3.zero, Vector3.zero, Color.white).transform; Vestir(e.gameObject, blanca);
                e.position = centro + new Vector3(Mathf.Cos(an) * k * 0.95f, 0.05f + (1 - k) * 0.42f, Mathf.Sin(an) * k * 0.62f);
                espumas.Add((e, Random.Range(0.24f, 0.48f)));
            }
            if (silbido) return;
            silbido = plato.gameObject.AddComponent<AudioSource>(); silbido.clip = ChorroExtintor.ClipSilbido; silbido.loop = true; silbido.volume = 0; silbido.spatialBlend = 0; silbido.Play();
        }

        void CrecerEspuma(float k)
        {
            for (int i = 0; i < espumas.Count; i++)
            {
                float q = Mathf.Clamp01(k * 1.7f - i * 0.7f / espumas.Count);
                espumas[i].t.localScale = Vector3.one * (espumas[i].tam * Mathf.SmoothStep(0, 1, q) * (1 + 0.04f * Mathf.Sin(t * 3f + i)));
            }
        }

        void Rociada() => CrecerEspuma(t < VMonton ? 0 : Mathf.Lerp(0.62f, 1f, Suave(VMonton, VMonton + 0.7f, t)));

        void SacarBandera()
        {
            blanco = 1; actor.DarBandera(); actor.Poner(DePersonal.Gesto.Bandera);
            for (int i = 0; i < dobles.Count; i++) { dobles[i].rocia = false; if (dobles[i].personaje != Personajes.Albert || i == 0) Gesto(dobles[i], "Moverse", 0.3f); }
        }

        // foto de equipo: hacia el fondo y hacia el lado, desde el centro
        static readonly Vector2[] SitiosFoto = { new Vector2(-0.12f, 0), new Vector2(0.16f, -0.82f), new Vector2(0.16f, 0.82f), new Vector2(0.5f, -0.42f), new Vector2(0.5f, 0.42f), new Vector2(0.5f, -1.22f) };

        void Posar()
        {
            posando = true; blanco = 0; Ver(paredCerca, true); CrecerEspuma(1);
            int n = dobles.Count;
            for (int i = 0; i < n; i++)
            {
                // el mejor en el centro, los dos siguientes a los lados y el resto asomando por detrás, mirando a la cámara (que está en la puerta)
                var s = SitiosFoto[Mathf.Min(i, SitiosFoto.Length - 1)]; var d = dobles[i];
                d.t.SetPositionAndRotation(P(2.0f + s.x, 0, 0.35f + s.y + (n > 5 ? 0.2f : 0)), Quaternion.Euler(0, -90 - s.y * 8.75f, 0));
                d.rocia = false; d.a.SetFloat("Velocidad", 0); d.a.SetBool("Trabajando", false); d.a.SetBool("Celebrando", true); Gesto(d, "Celebrar", 0, i * 0.21f);
                extintores[i].ext.gameObject.SetActive(false);
            }
            // el extintor, de pie en el suelo delante de todos
            var e = extintores[0].ext; e.gameObject.SetActive(true); e.SetPositionAndRotation(P(1.45f, 0, 1.0f), Quaternion.Euler(0, 40, 0));
            // el caído y su montón de espuma, a un lado del plano, con la bandera en alto
            var mueve = P(1.7f, 0, -1.65f) - actor.transform.position;
            actor.Llevar(actor.transform.position + mueve, actor.transform.forward); foreach (var x in espumas) x.t.position += mueve;
            foreach (var x in estrellitas) x.localScale = Vector3.zero;
            if (puertaPlato) puertaPlato.SetPositionAndRotation(P(4.3f, 1.0f, 1.35f), Quaternion.Euler(0, 24, 16));   // apoyada al fondo
        }

        void SaltarVictoria()
        {
            if (dobles.Count == 0) return;
            if (!puertaVuela) puertaVuela = true;
            foreach (var x in trozos) if (x.t && x.fase >= 0) Destroy(x.t.gameObject);
            trozos.RemoveAll(x => x.fase >= 0);
            if (espumas.Count == 0) Rodearlo();
            actor.DarSello(false); actor.DarBandera(); actor.habla = false; actor.Poner(DePersonal.Gesto.Bandera, true); actor.ritmo = ritmo = 1;
            if (!posando) Posar();
            foreach (var d in dobles) if (d.a) d.a.speed = 1;
            if (bailaMvp == 0) EmpezarBaile(0.1f);
            if (silbido) silbido.volume = 0; if (musicaPaseo) musicaPaseo.Stop(); Himno(0);
            t = VFinal; pista = pistas.FindIndex(p => p.cuando > VFinal); if (pista < 0) pista = pistas.Count;
        }

        void RestaurarVictoria()
        {
            puertaPlato = silla = ondaCafe = ondaCafe2 = null; silbido = musicaPaseo = himno = null; tabique = null; polvo = astillas = confeti = null; tubo = null;
            trozos.Clear(); espumas.Clear(); estrellitas.Clear(); extintores.Clear(); sobreMesa.Clear(); paredCerca.Clear(); victoria = posando = false; bailaMvp = 0;
        }

        // ------------------------------------------------------------------ luz y color de cada momento
        bool EnElPasillo => t < VDentro || Golpeando(out float s) && s < 0.42f;
        bool Golpeando(out float s) { s = t - VPuerta; if (s < 0 || t >= VAbierta) return false; s %= EntreGolpes; return true; }

        void LuzVictoria()
        {
            bool foto = t >= VPose, fuera = EnElPasillo, rota = t >= VAbierta;
            negro = 1 - Suave(0.02f, 0.5f, t);
            Lente.Grano = foto ? 0.03f : 0.045f; Lente.Vineta = foto ? 0.02f : 0.12f; Lente.Saturacion = 1f;
            if (fuera) PonerCielo(new Color(0.12f, 0.155f, 0.2f), new Color(0.085f, 0.11f, 0.145f), new Color(0.06f, 0.075f, 0.09f), new Color(0.3f, 0.38f, 0.43f));
            else if (foto) PonerCielo(new Color(0.36f, 0.35f, 0.36f), new Color(0.29f, 0.27f, 0.26f), new Color(0.2f, 0.16f, 0.14f), new Color(0.3f, 0.28f, 0.26f));
            else PonerCielo(new Color(0.22f, 0.19f, 0.175f), new Color(0.175f, 0.145f, 0.13f), new Color(0.12f, 0.085f, 0.075f), new Color(0.3f, 0.26f, 0.22f));
            Lente.Sombras = fuera ? new Color(-0.02f, 0.005f, 0.045f) : new Color(-0.005f, 0, 0.025f); Lente.Luces = fuera ? new Color(-0.005f, 0.005f, 0.015f) : new Color(0.035f, 0.012f, -0.025f);
            Lente.Exposicion = fuera ? 0.94f : foto ? 0.88f : 0.9f;

            // los rayos: del fondo del pasillo al venir, y por el hueco de la puerta cuando cae
            float r = t < VDentro ? 0.42f : fuera ? 0 : rota && t < VCita ? 0.5f * Suave(VAbierta, VAbierta + 0.12f, t) : t >= VEntra && t < VEspuma ? 0.25f : 0;
            Lente.Rayos = r; Lente.Sol = t < VDentro ? P(Fondo, 1.6f, 0) : P(-2.2f, 1.75f, 0); Lente.ColorRayos = new Color(0.78f, 0.91f, 1f);

            Nivel(vFondo, t < VDentro ? 0.85f : fuera ? 0.35f : 0);
            Nivel(vPasillo, !rota || foto ? 0 : t < VCita ? 1.25f : 0.85f);
            Nivel(vMesa, foto ? 0.3f : fuera ? 0 : rota ? 0.55f : 0.62f);
            Nivel(vPersiana, Modesto || fuera ? 0 : foto ? 0.4f : 0.75f); Nivel(vContra, Modesto || fuera ? 0 : t < VEntra ? 0.35f : 0.62f); Nivel(vFoto, foto ? 0.62f : 0);
            float h = dobles[0].t.position.x - origen.x;
            if (t < VDentro) { Nivel(vHeroe, 0.18f + 0.75f * Suave(VPaseo - 0.02f, VPaseo + 0.02f, t)); vHeroe.transform.position = P(h + 1.9f, 2.45f, 1.05f); vHeroe.transform.LookAt(P(h, 1.25f, 0)); }
            else if (fuera) { Nivel(vHeroe, 0.75f); vHeroe.transform.position = P(-3.3f, 2.7f, 0.5f); vHeroe.transform.LookAt(P(-0.8f, 1.1f, 0)); }
            else Nivel(vHeroe, 0);
            if (tubo) tubo.enabled = Mathf.PerlinNoise(t * 11f, 3) > 0.34f;   // el que siempre falla
        }
        const float VPaseo = 1.45f;   // de las siluetas al primer plano del que va delante

        // ------------------------------------------------------------------ extintores en las manos (después de la animación)
        void CuerposVictoria()
        {
            if (posando) return;
            for (int i = 0; i < extintores.Count; i++)
            {
                var (d, ext, chorro, nube) = extintores[i];
                if (!ext || !ext.gameObject.activeSelf || !d.manoIzq || !d.manoDer || !d.brazoDer[0] || !d.brazoIzq[0]) continue;
                bool primero = i == 0;
                if (d.rocia) Rociar(d, ext, chorro, nube);
                else if (primero && t >= VEntra && t < VMareo) Martillo(d, ext);
                else if (primero && t >= VPuerta - 0.35f && t < VEntra) Ariete(d, ext);
                else if (t >= VMonton) Colgando(d, ext);
                else AlHombro(d, ext);
                if (d.rocia) continue;
                var e1 = chorro.emission; e1.rateOverTime = 0; var e2 = nube.emission; e2.rateOverTime = 0;
            }
        }

        static void Colocar(Transform ext, Vector3 baseExt, Vector3 arriba, Vector3 frente)
        {
            var f = Vector3.ProjectOnPlane(frente, arriba);
            ext.SetPositionAndRotation(baseExt, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.ProjectOnPlane(Vector3.up, arriba), arriba));
        }

        static void AlHombro(Doble d, Transform ext)
        {
            var arriba = (Vector3.up * 0.55f - d.t.forward * 0.85f).normalized;
            Colocar(ext, d.manoDer.position - arriba * 0.1f + Vector3.up * 0.05f, arriba, d.t.forward);
        }
        static void Colgando(Doble d, Transform ext) => Colocar(ext, d.manoDer.position - Vector3.up * 0.5f + d.t.right * 0.04f, Vector3.up, d.t.forward);

        /// <summary>De ariete: tumbado, con el culo por delante; una mano en la válvula y la otra por debajo.</summary>
        void Ariete(Doble d, Transform ext)
        {
            Golpeando(out float s); float k = t < VPuerta || t >= VAbierta + 0.5f ? 0 : s < 0.28f ? -Suave(0, 0.28f, s) : s < Impacto ? Mathf.Lerp(-1, 1, Mathf.Pow((s - 0.28f) / (Impacto - 0.28f), 1.6f)) : Suave(Impacto + 0.4f, Impacto, s);
            if (t >= VAbierta) k = Suave(VAbierta + 0.5f, VAbierta, t);
            var f = d.t.forward; var r = d.t.right; float e = d.t.localScale.y;
            Inclinar(d.pecho, r, 7 + 11 * k); Inclinar(d.cabeza, r, -5);
            var c = d.t.position + Vector3.up * (0.98f * e) + f * (0.3f + 0.16f * k) + r * 0.05f; var fin = c + f * 0.28f;
            Colocar(ext, fin, -f, Vector3.up);
            Alargar(d.brazoDer, fin - f * 0.5f + r * 0.03f, d.brazoDer[0].position + r * 0.5f - f * 0.5f);
            Alargar(d.brazoIzq, fin - f * 0.16f - Vector3.up * 0.07f - r * 0.04f, d.brazoIzq[0].position - r * 0.6f - Vector3.up * 0.3f);
        }

        /// <summary>De maza: cogido por la válvula, atrás del todo en el salto y a la coronilla en el golpe.</summary>
        void Martillo(Doble d, Transform ext)
        {
            float s = t - VSalto, c = t - VClonc, e = d.t.localScale.y; var f = d.t.forward; var r = d.t.right;
            float alza = s < 0 ? Mathf.Lerp(0.45f, 0.85f, Suave(VEntra, VSalto, t)) : c < -0.24f ? Mathf.Lerp(0.85f, 1.04f, Suave(0, 0.35f, s)) : c < 0 ? 1.04f * (1 - Mathf.Pow(1 + c / 0.24f, 2.2f)) : 0.16f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(c / 0.5f));
            float aire = s < 0 ? 0 : Suave(0, 0.2f, s) * (1 - Suave(-0.12f, 0.02f, c));
            // las piernas: la de delante recogida y la otra atrás; al caer, flexionadas
            float cae = Suave(-0.05f, 0.06f, c) * (1 - Suave(0.3f, 0.6f, c));
            Doblar(d.piernaIzq, r, 72 * aire + 34 * cae, 88 * aire + 62 * cae); Doblar(d.piernaDer, r, -22 * aire + 30 * cae, 62 * aire + 58 * cae);
            if (cae > 0 && d.piernaIzq[2]) { float baja = 0.13f * cae * e; d.t.position -= Vector3.up * baja; }
            Inclinar(d.pecho, r, Mathf.Lerp(27, -16, Mathf.Clamp01(alza))); Inclinar(d.cabeza, r, Mathf.Lerp(-6, 20, Mathf.Clamp01(alza)));

            Vector3 Dir(float a) => Quaternion.AngleAxis(-a, r) * f;
            float Angulo(Vector3 v) => Mathf.Atan2(v.y, Vector3.Dot(v, f)) * Mathf.Rad2Deg;
            var hombro = (d.brazoIzq[0].position + d.brazoDer[0].position) / 2; var blanco3 = actor.Coronilla - Vector3.up * 0.015f; var va = blanco3 - hombro; va -= r * Vector3.Dot(va, r);
            const float L = 0.5f; float a0 = Angulo(va) + 4, r0 = Mathf.Clamp(va.magnitude - L, 0.16f, d.alcance * 0.9f);
            var mano0 = hombro + Dir(a0) * r0; float eje0 = Angulo(blanco3 - mano0);
            var mano = hombro + Dir(Mathf.LerpUnclamped(a0, 112, alza)) * Mathf.Lerp(r0, d.alcance * 0.9f, Mathf.Clamp01(alza * 1.6f)); var eje = Dir(Mathf.LerpUnclamped(eje0, 205, alza));
            Colocar(ext, mano + eje * L, -eje, r);
            Alargar(d.brazoDer, mano + r * 0.02f, d.brazoDer[0].position + r * 0.7f + Vector3.up * 0.1f);
            Alargar(d.brazoIzq, mano + eje * 0.1f - r * 0.06f, d.brazoIzq[0].position - r * 0.7f + Vector3.up * 0.1f);
        }

        void Rociar(Doble d, Transform ext, ParticleSystem chorro, ParticleSystem nube)
        {
            Vector3 r = d.manoDer.position, f = d.t.forward;
            Inclinar(d.pecho, d.t.right, 12); Inclinar(d.cabeza, d.t.right, 16); r = d.manoDer.position;
            Colocar(ext, d.manoIzq.position + f * 0.05f - Vector3.up * 0.12f, Vector3.up, f);
            bool sale = t > VEspuma + 0.12f && t < VMonton;
            var e1 = chorro.emission; e1.rateOverTime = sale ? 120 : 0; var e2 = nube.emission; e2.rateOverTime = sale ? 12 : 0;
            if (!sale) return;
            var meta = P(3.78f, 0.35f, -1.8f) + d.t.right * (Mathf.Sin(t * 5.2f + d.personaje) * 0.22f);
            chorro.transform.SetPositionAndRotation(r + f * 0.1f, Quaternion.LookRotation(meta - r)); nube.transform.position = r + f * 0.12f;
        }

        // ------------------------------------------------------------------ cámara
        Plano PlanoVictoria()
        {
            float h = dobles.Count > 0 ? dobles[0].t.position.x - origen.x : 0;
            if (t < VPaseo)
            {
                // a ras de suelo, andando hacia atrás delante de ellos: siluetas contra la luz del fondo
                float k = t / VPaseo;
                return new Plano(P(h + Mathf.Lerp(3.7f, 3.3f, k), 0.26f, Mathf.Lerp(0.95f, 0.8f, k)), P(h - 0.4f, 1.0f, -0.05f), 2.05f, 0.004f, 0.7f, -1.5f);
            }
            if (t < VDentro)
            {
                float k = Mathf.InverseLerp(VPaseo, VDentro, t);
                return new Plano(P(h + Mathf.Lerp(2.35f, 1.95f, k), 1.18f, 0.52f), P(h, 1.27f, 0.02f), Mathf.Lerp(1.28f, 1.08f, k), 0.012f, 0.9f, 1.5f);
            }
            if (t < VTaza)
            {
                float k = Mathf.InverseLerp(VDentro, VTaza, t);
                return new Plano(P(1.35f + 0.14f * k, 1.36f, 1.05f - 0.08f * k), P(3.42f, 1.13f, 0), Mathf.Lerp(1.32f, 1.24f, k), 0.013f, 0.5f);
            }
            if (t < VMira)
            {
                float k = Mathf.InverseLerp(VTaza, VMira, t);
                return new Plano(P(2.33f + 0.03f * k, 0.985f, -0.64f + 0.03f * k), P(2.82f, 0.815f, -0.33f), 0.31f, 0.03f, 0.3f);
            }
            if (t < VPuerta)
            {
                float k = Mathf.InverseLerp(VMira, VPuerta, t);
                return new Plano(P(2.05f + 0.2f * k, 1.36f, 0.5f - 0.08f * k), P(3.62f, 1.41f, 0), Mathf.Lerp(0.72f, 0.56f, k), 0.02f, 0.4f);
            }
            if (Golpeando(out float s) && s < 0.42f)   // el que carga, por detrás
                return new Plano(P(-2.95f + 0.22f * s, 1.42f, 0.5f), P(-0.45f, 1.08f, -0.02f), 2.0f, 0.007f, 1.2f, 2);
            if (t < VCita)
            {
                // desde detrás de la mesa: él a un lado, de espaldas, y la puerta enfrente
                float k = Suave(VAbierta, VCita, t);
                return new Plano(P(4.95f - 0.2f * k, 1.22f, -1.02f + 0.06f * k), P(0.3f, 1.2f, 0.2f), Mathf.Lerp(2.95f, 2.65f, k), 0.0035f, 0.7f);
            }
            if (t < VEntra)
            {
                float k = Mathf.InverseLerp(VCita, VEntra, t);
                return new Plano(P(2.05f + 0.15f * k, 1.22f, -0.62f), P(3.6f, 1.38f, 0), Mathf.Lerp(1.12f, 1.0f, k), 0.014f, 1f, -3);
            }
            if (t < VSalto + 0.24f)
            {
                // de lado, corriendo con él
                float k = Mathf.InverseLerp(VEntra, VSalto + 0.24f, t);
                return new Plano(Vector3.Lerp(P(0.9f, 0.62f, -3.0f), P(1.75f, 0.6f, -2.95f), k), Vector3.Lerp(P(0.35f, 1.0f, 0), P(2.15f, 1.45f, 0), k), Mathf.Lerp(2.1f, 2.35f, k), 0.004f, 1.1f, -2);
            }
            if (t < VClonc - 0.13f)
            {
                // parado en el aire, y la cámara le da la vuelta hasta tenerlo de cara, con la puerta detrás
                float k = Suave(VSalto + 0.24f, VSalto + 1.2f, t), a = Mathf.Lerp(-101, -28, k) * Mathf.Deg2Rad, d = Mathf.Lerp(2.95f, 2.55f, k);
                var c = P(Mathf.Lerp(2.15f, 2.55f, k), Mathf.Lerp(1.45f, 1.5f, k), 0);
                return new Plano(new Vector3(c.x + Mathf.Cos(a) * d, Mathf.Lerp(0.6f, 0.95f, k), c.z + Mathf.Sin(a) * d), c, Mathf.Lerp(2.35f, 2.2f, k), 0.005f, 0.4f, Mathf.Lerp(-2, 5, k));
            }
            if (t < VMareo)
            {
                float k = Mathf.InverseLerp(VClonc, VMareo, t);
                return new Plano(P(2.5f + 0.12f * k, 1.3f, -2.85f + 0.2f * k), P(3.12f, 1.83f, 0), Mathf.Lerp(1.85f, 1.6f, k), 0.008f, 0.8f, -4);
            }
            if (t < VCae - 0.04f)
            {
                // mareada como él
                float k = Mathf.InverseLerp(VMareo, VCae, t); var c = actor.Cabeza;
                return new Plano(P(Mathf.Lerp(1.75f, 0.95f, k), 1.3f, Mathf.Lerp(-1.1f, -1.35f, k)), c + new Vector3(0, -0.1f, 0), 1.15f, 0.011f, 1.4f, 9 * Mathf.Sin(t * 5.4f));
            }
            if (t < VEspuma)
                return new Plano(P(4.8f, 0.2f, -1.28f), P(3.0f, Mathf.Lerp(0.72f, 0.42f, Suave(VCae, VCae + 0.36f, t)), -1.66f), 1.45f, 0.007f, 0.7f, 3);
            if (t < VMonton)
            {
                // lo que ve él: el equipo entero, los extintores, y la espuma que viene
                float k = Mathf.InverseLerp(VEspuma, VMonton, t);
                return new Plano(P(3.95f, 0.38f, -1.71f), P(2.45f, 1.42f, -1.65f), 2.05f - 0.12f * k, 0.004f, 1.6f, 4 * Mathf.Sin(t * 2.2f));
            }
            if (t < VPose)
            {
                float k = Suave(VMonton, VPose, t);
                return new Plano(P(5.0f - 0.18f * k, 0.62f, -0.95f), P(3.3f, 0.62f, -1.68f), Mathf.Lerp(1.5f, 1.32f, k), 0.011f, 0.5f);
            }
            {
                // la foto: algo por encima, para que el cartel y las estrellas no caigan en las caras; con los resultados delante, el equipo queda a la derecha
                float k = Suave(VPose, VPose + 5f, t), a = 0.95f * Suave(VFinal, VFinal + 0.9f, t);
                return new Plano(Vector3.Lerp(P(-0.05f, 1.02f, 0.1f), P(-0.45f, 1.15f, 0.1f), k), P(2.1f, 1.26f, 0.1f + a), Mathf.Lerp(1.8f, 2.08f, k), 0.0045f, 0.35f);
            }
        }

        // ------------------------------------------------------------------ rótulos
        static Texture2D pompa;
        /// <summary>La espuma que le cae en la cara, y a la cámara con él, hasta que no se ve nada.</summary>
        void EspumaEnLaLente(float W, float H)
        {
            float a = t - VEspuma - 0.28f;
            if (a < 0 || t > VMonton + 0.4f) return;
            if (!pompa)
            {
                const int N = 96; pompa = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Pompa" }; var px = new Color[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { var v = new Vector2(x - 47.5f, y - 47.5f) / 47.5f; float r = v.magnitude, s = Mathf.Clamp01(0.5f + (v.y - v.x) * 0.42f); px[y * N + x] = new Color(Mathf.Lerp(0.78f, 1, s), Mathf.Lerp(0.86f, 1, s), Mathf.Lerp(0.95f, 1, s), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.99f, 0.86f, r))); }
                pompa.SetPixels(px); pompa.Apply(false, true);
            }
            float quita = 1 - Suave(VMonton + 0.02f, VMonton + 0.32f, t); var azar = new System.Random(11);
            for (int i = 0; i < 64; i++)
            {
                float x = (float)azar.NextDouble(), y = (float)azar.NextDouble(), tam = Mathf.Lerp(130, 430, (float)azar.NextDouble()), nace = 0.95f * Mathf.Sqrt(i / 64f), k = Mathf.Clamp01((a - nace) / 0.1f);
                if (k <= 0) continue;
                tam *= (0.45f + 0.55f * k) * (1 + 0.35f * (a - nace));
                GUI.DrawTexture(new Rect(x * W - tam / 2, y * H - tam / 2 + 60 * (a - nace), tam, tam), pompa, ScaleMode.StretchToFill, true, 0, new Color(0.74f, 0.77f, 0.8f, k * quita), 0, 0);
            }
            float lleno = Suave(VMonton - 0.22f, VMonton - 0.03f, t) * quita;
            if (lleno > 0) Tema.Caja(new Rect(0, 0, W, H), new Color(0.7f, 0.735f, 0.77f, lleno), 0);
        }

        void DibujarVictoria(float W, float H, float franja)
        {
            if (t < VDentro)
            {
                float a = Suave(0.35f, 0.7f, t) * Suave(VDentro - 0.1f, VDentro - 0.45f, t);
                Letra(new Rect(0, H - franja + 6, W, franja - 12), "Turno superado. Queda una cosa pendiente.", 32, Tema.ConAlfa(Tema.Tinta, a));
            }
            Dice(W, H, franja, t > VDentro + 0.3f && t < VTaza + 0.35f ? "«Despedido… despedido… este también…»" : t > VMira + 0.05f && t < VPuerta + 0.05f ? "«¿Quién anda ahí?»" : t > VCita && t < VEntra + 0.25f ? "«¡Tenéis que pedir cita!»" : "");
            // los golpes, a lo tebeo
            float c = t - VClonc;
            if (c > 0 && c < 0.62f) Onomatopeya(new Vector2(W * 0.27f, H * 0.36f), "¡CLONC!", 150, -10f, Mathf.Lerp(0.3f, 1f, 1 - Mathf.Pow(1 - Mathf.Clamp01(c / 0.1f), 3)) * (1 + 0.05f * c), Suave(0.62f, 0.5f, c));
            for (int i = 0; i < golpesPuerta; i++)
            {
                float g = t - (VPuerta + Impacto + i * EntreGolpes); bool ultimo = i == golpesPuerta - 1;
                if (g > 0 && g < 0.5f) Onomatopeya(new Vector2(W * (i % 2 == 0 ? 0.27f : 0.3f), H * 0.34f), ultimo ? "¡CRAAAC!" : "¡PUM!", ultimo ? 130 : 96, i % 2 == 0 ? -8 : 7, Mathf.Lerp(0.4f, 1, Mathf.Clamp01(g / 0.08f)), Suave(0.5f, 0.35f, g));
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
                float e = t - (VPose + 0.75f + i * 0.45f); bool ganada = i < EstrellasGuion;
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
