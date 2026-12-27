using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// La segunda mitad del despido: la puerta de atrás, de noche y lloviendo. Salen volando de uno en uno hasta las bolsas de basura,
    /// les tiran la caja con sus cosas, portazo, y acaban sentados bajo la lluvia. Es un decorado aparte, lejos de la sala: el mapa no se toca.
    /// </summary>
    public partial class RecursosRumanos
    {
        static readonly Vector3 Calle = new Vector3(520, 0, -330);   // la puerta; la fachada va por X y la calle queda hacia -Z
        const float Acera = 0.12f, Rellano = 0.42f, Asiento = 0.56f;

        Transform hojaCalle, cajaCosas;
        ParticleSystem gotas, salpicones;
        AudioSource ruidoLluvia;
        Light fPuerta, fFarol, fNoche, fBanco;
        float abreCalle, rayo;

        // dónde cae cada uno en el montón, y hacia dónde se queda mirando
        static readonly Vector4[] Caidas =
        {
            new Vector4(2.15f, 0.42f, -2.55f, 118), new Vector4(3.2f, 0.46f, -2.25f, 62), new Vector4(2.6f, 0.74f, -2.0f, 168),
            new Vector4(3.75f, 0.4f, -2.75f, 20), new Vector4(1.85f, 0.62f, -1.75f, 205), new Vector4(2.85f, 0.98f, -2.45f, 95)
        };
        static Vector4 Caida(int i) => Caidas[Mathf.Min(i, Caidas.Length - 1)];

        // ------------------------------------------------------------------ decorado
        static Texture2D ladrillos;
        /// <summary>Pared de ladrillo pintada a mano: ocho hiladas a rompejuntas, cada ladrillo de su tono.</summary>
        static Texture2D Ladrillos()
        {
            if (ladrillos) return ladrillos;
            const int N = 256, Fila = 32, Largo = 64;
            ladrillos = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "Ladrillos", anisoLevel = 4 };
            var azar = new System.Random(9); var tono = new float[8, 4]; var px = new Color[N * N];
            for (int f = 0; f < 8; f++) for (int c = 0; c < 4; c++) tono[f, c] = 0.72f + 0.5f * (float)azar.NextDouble();
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int f = y / Fila, xx = (x + (f % 2) * Largo / 2) % N, c = xx / Largo, u = xx % Largo, v = y % Fila;
                    float borde = Mathf.Min(Mathf.Min(u, Largo - 1 - u), Mathf.Min(v, Fila - 1 - v)), dentro = Mathf.Clamp01((borde - 1.2f) / 1.6f);
                    float mancha = 0.86f + 0.28f * Mathf.PerlinNoise(x * 0.11f, y * 0.11f) + 0.06f * ((float)azar.NextDouble() - 0.5f), luz = v > Fila - 6 ? 1.12f : v < 5 ? 0.86f : 1;
                    px[y * N + x] = Color.Lerp(new Color(0.17f, 0.16f, 0.16f), new Color(0.46f, 0.25f, 0.19f) * (tono[f, c] * mancha * luz), dentro);
                }
            ladrillos.SetPixels(px); ladrillos.Apply(true, true);
            return ladrillos;
        }

        void Fachada(float x0, float x1, float y0, float y1)
        {
            var r = Muro(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0.1f), new Vector3(x1 - x0, y1 - y0, 0.2f), Color.white);
            var m = Pulido(new Color(0.94f, 0.94f, 0.94f), 0.34f);
            m.mainTexture = Ladrillos(); m.mainTextureScale = new Vector2((x1 - x0) / 1.3f, (y1 - y0) / 1.3f); m.mainTextureOffset = new Vector2(x0 / 1.3f, y0 / 1.3f);
            r.sharedMaterial = m;
        }

        void Bolsa(float x, float y, float z, float s, Material m)
        {
            var azar = new System.Random((int)(x * 97 + z * 31 + y * 53)); float g = (float)azar.NextDouble();
            Vestir(Pieza(PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(0.66f + 0.12f * g, 0.5f, 0.62f) * s, Color.black, Quaternion.Euler(g * 14 - 7, g * 360, 0)), m);
            Vestir(Pieza(PrimitiveType.Sphere, new Vector3(x + 0.05f * s, y + 0.25f * s, z), new Vector3(0.13f, 0.17f, 0.13f) * s, Color.black, Quaternion.Euler(18, g * 360, 0)), m);
        }

        void CrearCalle()
        {
            if (plato) return;
            origen = Calle;
            plato = new GameObject("Callejón").transform; plato.position = origen;
            Color hormigon = new Color(0.34f, 0.35f, 0.38f), chapa = new Color(0.21f, 0.27f, 0.29f), madera = new Color(0.46f, 0.32f, 0.2f);
            // suelo mojado
            Vestir(Muro(new Vector3(0, -0.05f, -5.5f), new Vector3(22, 0.1f, 9), hormigon).gameObject, Pulido(new Color(0.075f, 0.08f, 0.095f), 0.74f));
            Vestir(Caja(new Vector3(0, Acera / 2, -1.1f), new Vector3(20, Acera, 2.2f), hormigon), Pulido(hormigon * 0.72f, 0.6f));
            var charco = Pulido(new Color(0.035f, 0.045f, 0.065f), 0.96f);
            foreach (var c in new[] { new Vector4(-1.2f, -3.6f, 2.2f, 0.9f), new Vector4(0.9f, -4.9f, 1.7f, 0.8f), new Vector4(-3.9f, -3.1f, 1.9f, 0.7f), new Vector4(4.4f, -4.3f, 2.0f, 1.0f), new Vector4(-5.6f, -4.9f, 1.5f, 0.8f), new Vector4(1.0f, -3.0f, 0.8f, 0.5f) })
                Vestir(Pieza(PrimitiveType.Cylinder, new Vector3(c.x, 0.002f, c.y), new Vector3(c.z, 0.002f, c.w), Color.black, Quaternion.Euler(0, c.x * 40, 0)), charco);
            // fachada con el hueco de la puerta
            Fachada(-9, -0.66f, 0, 7); Fachada(0.66f, 9, 0, 7); Fachada(-0.66f, 0.66f, Rellano + 2.12f, 7);
            Caja(new Vector3(0, 0.2f, -0.02f), new Vector3(20, 0.4f, 0.06f), hormigon * 0.6f);
            foreach (float x in new[] { -6.6f, 5.6f }) Pieza(PrimitiveType.Cylinder, new Vector3(x, 3.5f, -0.1f), new Vector3(0.13f, 3.5f, 0.13f), chapa);   // bajantes
            for (int i = 0; i < 2; i++)   // ventanas apagadas, con su reja
            {
                float x = i == 0 ? -3.4f : 3.6f;
                Vestir(Caja(new Vector3(x, 3.35f, -0.01f), new Vector3(1.5f, 1.0f, 0.05f), Color.black), charco);
                for (int k = 0; k < 6; k++) Pieza(PrimitiveType.Cylinder, new Vector3(x - 0.65f + k * 0.26f, 3.35f, -0.08f), new Vector3(0.03f, 0.52f, 0.03f), chapa);
                Caja(new Vector3(x, 2.82f, -0.08f), new Vector3(1.7f, 0.08f, 0.2f), hormigon);
            }
            // el rellano, el marco y el pasillo de dentro, con luz
            Caja(new Vector3(0, Rellano / 2, -0.62f), new Vector3(1.9f, Rellano, 1.24f), hormigon); Caja(new Vector3(0, 0.18f, -1.42f), new Vector3(1.9f, 0.13f, 0.36f), hormigon);
            foreach (float x in new[] { -0.68f, 0.68f }) Caja(new Vector3(x, Rellano + 1.06f, -0.03f), new Vector3(0.1f, 2.2f, 0.16f), chapa * 0.7f);
            Caja(new Vector3(0, Rellano + 2.15f, -0.03f), new Vector3(1.46f, 0.1f, 0.16f), chapa * 0.7f);
            var crema = new Color(0.86f, 0.78f, 0.6f);
            Muro(new Vector3(0, Rellano - 0.05f, 1.6f), new Vector3(3.2f, 0.1f, 2.9f), new Color(0.4f, 0.3f, 0.24f));
            Vestir(Muro(new Vector3(0, 1.7f, 2.95f), new Vector3(3.2f, 2.8f, 0.1f), crema).gameObject, Emite(crema, 1.1f));
            foreach (float x in new[] { -1.55f, 1.55f }) Muro(new Vector3(x, 1.7f, 1.6f), new Vector3(0.1f, 2.8f, 2.9f), crema);
            Muro(new Vector3(0, 3.0f, 1.6f), new Vector3(3.2f, 0.1f, 2.9f), crema);
            // la hoja, de chapa
            hojaCalle = new GameObject("Hoja").transform; hojaCalle.SetParent(plato, false); hojaCalle.localPosition = new Vector3(-0.62f, Rellano, -0.05f);
            void EnHoja(Vector3 p, Vector3 s, Material m) => Vestir(Paleta.Forma(PrimitiveType.Cube, hojaCalle, p, s, chapa), m);
            var pintada = Pulido(new Color(0.24f, 0.33f, 0.36f), 0.58f, 0.35f); var acero = Pulido(new Color(0.55f, 0.57f, 0.6f), 0.7f, 0.6f);
            EnHoja(new Vector3(0.62f, 1.05f, 0), new Vector3(1.22f, 2.08f, 0.06f), pintada);
            EnHoja(new Vector3(0.62f, 0.2f, -0.035f), new Vector3(1.12f, 0.3f, 0.02f), acero); EnHoja(new Vector3(0.62f, 1.0f, -0.075f), new Vector3(1.0f, 0.06f, 0.05f), acero);
            // el rótulo
            Caja(new Vector3(1.85f, 2.28f, -0.04f), new Vector3(1.62f, 0.78f, 0.06f), new Color(0.9f, 0.9f, 0.86f));
            Letrero(new Vector3(1.85f, 2.35f, -0.078f), Quaternion.identity, "RECURSOS\nRUMANOS", 0.0205f, new Color(0.07f, 0.12f, 0.24f));
            for (int i = 0; i < 3; i++) Caja(new Vector3(1.35f + i * 0.5f, 1.97f, -0.075f), new Vector3(0.5f, 0.07f, 0.02f), new[] { new Color(0.1f, 0.25f, 0.6f), new Color(0.95f, 0.78f, 0.15f), new Color(0.78f, 0.12f, 0.14f) }[i]);
            // el farol
            Caja(new Vector3(0, 3.1f, -0.3f), new Vector3(0.06f, 0.06f, 0.6f), chapa); Pieza(PrimitiveType.Cylinder, new Vector3(0, 3.05f, -0.62f), new Vector3(0.46f, 0.06f, 0.46f), chapa);
            Vestir(Pieza(PrimitiveType.Sphere, new Vector3(0, 2.96f, -0.62f), Vector3.one * 0.19f, Color.white), Emite(new Color(1f, 0.82f, 0.5f), 4.5f));

            // el montón de basura y el contenedor
            var plastico = Pulido(new Color(0.045f, 0.045f, 0.055f), 0.72f); var gris = Pulido(new Color(0.12f, 0.13f, 0.17f), 0.68f);
            foreach (var b in new[] { new Vector4(2.0f, 0.24f, -2.7f, 1), new Vector4(2.75f, 0.24f, -2.95f, 1.05f), new Vector4(3.45f, 0.24f, -2.75f, 1), new Vector4(1.75f, 0.36f, -1.9f, 1), new Vector4(2.5f, 0.38f, -2.15f, 1.15f), new Vector4(3.3f, 0.38f, -2.05f, 1.1f), new Vector4(4.05f, 0.24f, -2.5f, 0.95f), new Vector4(2.3f, 0.56f, -1.55f, 1), new Vector4(3.0f, 0.6f, -1.5f, 1.05f), new Vector4(3.7f, 0.42f, -1.6f, 1) })
                Bolsa(b.x, b.y, b.z, b.w, (int)(b.x * 10) % 3 == 0 ? gris : plastico);
            Paleta.Prop("Prop_CajaCarton", plato, new Vector3(1.35f, Acera, -1.45f), 24, 0.42f); Paleta.Prop("Prop_CajaCarton", plato, new Vector3(4.3f, 0, -3.3f), -35, 0.36f); Paleta.Prop("Prop_CajaCarton", plato, new Vector3(1.42f, Acera + 0.42f, -1.4f), 60, 0.3f);
            var verde = Pulido(new Color(0.1f, 0.3f, 0.2f), 0.5f, 0.1f);
            Vestir(Caja(new Vector3(5.55f, 0.78f, -1.05f), new Vector3(1.9f, 1.1f, 1.1f), Color.green), verde); Vestir(Caja(new Vector3(5.55f, 1.37f, -1.05f), new Vector3(2.0f, 0.08f, 1.2f), Color.green), verde);
            var tapa = Caja(new Vector3(5.55f, 1.8f, -0.42f), new Vector3(1.95f, 0.06f, 1.0f), Color.green); tapa.transform.rotation = Quaternion.Euler(-68, 0, 0); Vestir(tapa, verde);

            // el banco: un tablón sobre tres bloques de hormigón
            Vestir(Caja(new Vector3(-3.4f, Asiento - 0.035f, -0.68f), new Vector3(4.3f, 0.07f, 0.52f), madera), Pulido(madera * 0.75f, 0.45f));
            foreach (float x in new[] { -5.25f, -3.4f, -1.55f }) Caja(new Vector3(x, (Acera + Asiento - 0.07f) / 2, -0.66f), new Vector3(0.2f, Asiento - 0.07f - Acera, 0.4f), hormigon * 0.75f);

            // la caja con sus cosas: la planta, el teclado y la taza
            cajaCosas = new GameObject("Sus cosas").transform; cajaCosas.SetParent(plato, false);
            var ct = new Color(0.62f, 0.45f, 0.28f);
            Paleta.Forma(PrimitiveType.Cube, cajaCosas, new Vector3(0, 0.02f, 0), new Vector3(0.52f, 0.03f, 0.38f), ct);
            foreach (float s in new[] { -1f, 1f })
            {
                Paleta.Forma(PrimitiveType.Cube, cajaCosas, new Vector3(0, 0.15f, 0.18f * s), new Vector3(0.52f, 0.28f, 0.02f), ct); Paleta.Forma(PrimitiveType.Cube, cajaCosas, new Vector3(0.25f * s, 0.15f, 0), new Vector3(0.02f, 0.28f, 0.36f), ct);
                Paleta.Forma(PrimitiveType.Cube, cajaCosas, new Vector3(0, 0.3f, 0.24f * s), new Vector3(0.5f, 0.015f, 0.14f), ct * 0.9f).transform.localRotation = Quaternion.Euler(28 * s, 0, 0);
            }
            Paleta.Prop("Prop_Planta", cajaCosas, new Vector3(-0.12f, 0.05f, 0.02f), 40, 0.55f);
            var tec = Paleta.Prop("Prop_Teclado", cajaCosas, new Vector3(0.12f, 0.2f, -0.05f), 80); if (tec) tec.transform.localRotation = Quaternion.Euler(0, 80, 62);
            cajaCosas.position = P(0, -5, 0);

            // lluvia: finas, deprisa y un poco de lado; y lo que salpica en el suelo
            gotas = Rafaga("Lluvia", new Color(0.68f, 0.78f, 0.95f, 0.3f), 0.012f, 0.022f, 0, 0, 0.62f, ParticleSystemRenderMode.Stretch);
            var m = gotas.main; m.loop = true; m.maxParticles = 1500; m.startSpeed = 0; m.startRotation = 0; m.startLifetime = 0.62f;
            var v = gotas.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = -1.3f; v.y = -13f; v.z = 0.5f;
            var sh = gotas.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(18, 0.1f, 9);
            gotas.transform.position = P(0.4f, 7.2f, -4.4f);
            var rg = gotas.GetComponent<ParticleSystemRenderer>(); rg.velocityScale = 0.035f; rg.lengthScale = 1f; rg.shadowCastingMode = ShadowCastingMode.Off;
            salpicones = Rafaga("Salpicones", new Color(0.75f, 0.85f, 1f, 0.5f), 0.02f, 0.045f, 0.9f, 0.9f, 0.22f, ParticleSystemRenderMode.Billboard);
            var ms = salpicones.main; ms.loop = true; ms.maxParticles = 700; var ss = salpicones.shape; ss.shapeType = ParticleSystemShapeType.Box; ss.scale = new Vector3(14, 0.01f, 6.5f);
            salpicones.transform.position = P(0, 0.02f, -4.2f); salpicones.transform.rotation = Quaternion.Euler(-90, 0, 0); ss.scale = new Vector3(14, 6.5f, 0.01f);

            fPuerta = Foco(plato, P(0, 2.5f, 2.4f), P(0.15f, 0, -2.7f), 66, 0.01f, new Color(1f, 0.82f, 0.55f), true);
            fFarol = Foco(plato, P(0, 2.85f, -0.7f), P(0.7f, 0, -2.0f), 128, 0.95f, new Color(1f, 0.79f, 0.48f), true);
            fNoche = Foco(plato, P(-7, 6.2f, -6.5f), P(0.8f, 0.6f, -1.6f), 62, 0.5f, new Color(0.5f, 0.68f, 1f), !Modesto);
            fBanco = Foco(plato, P(6.8f, 3.6f, -0.9f), P(2.9f, 0.5f, -2.1f), 70, 0.7f, new Color(1f, 0.6f, 0.32f));

            var gs = GestorSonido.Instancia; var clip = gs ? gs.DeCine(GestorSonido.Sonido.Lluvia) : null;
            if (clip) { ruidoLluvia = plato.gameObject.AddComponent<AudioSource>(); ruidoLluvia.clip = clip; ruidoLluvia.loop = true; ruidoLluvia.volume = 0; ruidoLluvia.spatialBlend = 0; ruidoLluvia.Play(); }
            abreCalle = 0; rayo = 0;
        }

        // ------------------------------------------------------------------ guion
        void PistasCalle()
        {
            Pista(TCalle, EnLaCalle);
            Pista(TCalle + 0.42f, () => { Sonar(GestorSonido.Sonido.Portazo); temblor = Mathf.Max(temblor, 0.35f); });
            for (int i = 0; i < cuantos; i++)
            {
                int n = i;
                Pista(TPatada(i), () => { Sonar(GestorSonido.Sonido.Golpe); Sonar(GestorSonido.Sonido.Zas); Golpetazo(0.4f, 0, 0.03f); if (n < dobles.Count) { dobles[n].volando = true; dobles[n].a.speed = 1.7f; Gesto(dobles[n], "Patinar", 0.05f); } });
                Pista(TPatada(i) + Vuelo, () => Aterrizar(n));
            }
            Pista(TCaja + 0.48f, () => Sonar(GestorSonido.Sonido.Zas));
            Pista(TCaja + 1.02f, () => { Sonar(GestorSonido.Sonido.Madera); Golpetazo(0.35f); Salpicar(P(1.25f, 0.05f, -3.0f), 26); });
            Pista(TPortazo, () => { Sonar(GestorSonido.Sonido.Portazo); Sonar(GestorSonido.Sonido.Bum); Golpetazo(0.9f, 0.03f); });
            Pista(TSello - 0.1f, () => { rayo = 1; fogonazo = 0.5f; Sonar(GestorSonido.Sonido.Trueno); });
            Pista(TSello, () => { Sonar(GestorSonido.Sonido.Golpe); Golpetazo(1f, 0.035f); });
            Pista(TSello + 0.32f, () => rayo = Mathf.Max(rayo, 0.7f));
            Pista(TBanco, AlBanco);
            Pista(TBanco + 0.35f, () => Sonar(GestorSonido.Sonido.Trombon));
            Pista(TFinal, () => acabada = true);
        }

        void EnLaCalle()
        {
            foreach (var f in focos) if (f) f.enabled = false;
            actor.habla = false; actor.mira = null; actor.ceno = 1; actor.Poner(DePersonal.Gesto.Nada);
            actor.Llevar(P(0, Rellano, 0.75f), Vector3.back);
            for (int i = 0; i < dobles.Count; i++)
            {
                dobles[i].t.SetPositionAndRotation(P(1.15f, Rellano, 1.2f + i * 0.35f), Quaternion.Euler(0, 180, 0));   // esperan dentro, detrás de la pared
                Gesto(dobles[i], "Moverse", 0); dobles[i].a.SetFloat("Velocidad", 0);
            }
            var e = gotas.emission; e.enabled = true; e.rateOverTime = Modesto ? 500 : 1500; gotas.Simulate(0.7f, true, true); gotas.Play();
            salpicones.Play(); var es = salpicones.emission; es.enabled = true; es.rateOverTime = Modesto ? 90 : 320;
        }

        void Salpicar(Vector3 p, int n)
        {
            var e = new ParticleSystem.EmitParams { startLifetime = 0.4f };
            for (int i = 0; i < n; i++)
            {
                var d = Random.insideUnitCircle.normalized; e.position = p + new Vector3(d.x, 0, d.y) * 0.25f; e.startSize = Random.Range(0.03f, 0.08f);
                e.velocity = new Vector3(d.x * Random.Range(0.6f, 2.4f), Random.Range(1f, 3f), d.y * Random.Range(0.6f, 2.4f)); salpicones.Emit(e, 1);
            }
        }

        void Aterrizar(int i)
        {
            if (i >= dobles.Count) return;
            var d = dobles[i]; var c = Caida(i);
            d.volando = false; d.sentado = false;
            Congelar(d, "Baile 4", 0.12f + 0.13f * i % 0.5f);
            d.t.SetPositionAndRotation(P(c.x, c.y, c.z), Quaternion.Euler(0, c.w, 0));
            Sonar(i % 2 == 0 ? GestorSonido.Sonido.Golpe : GestorSonido.Sonido.Madera); Golpetazo(0.55f, 0, 0.02f);
            Salpicar(P(c.x, c.y, c.z), 22);
        }

        void AlBanco()
        {
            for (int i = 0; i < dobles.Count; i++)
            {
                var d = dobles[i]; d.a.speed = 1; d.volando = false; d.sentado = true;
                Gesto(d, "Moverse", 0); d.a.SetFloat("Velocidad", 0);
                d.t.SetPositionAndRotation(P(-3.4f + (i - (dobles.Count - 1) / 2f) * 0.68f, 0, -0.62f), Quaternion.Euler(0, 180 + (i % 3 - 1) * 7, 0));
            }
            actor.Llevar(P(0, Rellano, 6), Vector3.back);
            cajaCosas.SetPositionAndRotation(P(-3.4f + (dobles.Count / 2f + 0.35f) * 0.68f, Acera, -1.25f), Quaternion.Euler(0, 24, 0));
            // la luz del farol ya no llega tan lejos: otra para ellos, de lado
            fBanco.transform.SetPositionAndRotation(P(-0.6f, 3.3f, -2.6f), Quaternion.LookRotation(P(-3.5f, 0.7f, -0.8f) - P(-0.6f, 3.3f, -2.6f)));
            fBanco.color = new Color(1f, 0.8f, 0.52f); fBanco.spotAngle = 74; Nivel(fBanco, 0.85f);
        }

        void SaltarDespido()
        {
            CrearCalle();
            if (!actor) AlDespacho();
            EnLaCalle(); AlBanco();
            abreCalle = rayo = 0; t = TFinal;
        }

        void MoverCalle()
        {
            float dt = Time.deltaTime;
            rayo = Mathf.MoveTowards(rayo, 0, dt * 3.5f); float r = rayo * rayo;
            PonerCielo(new Color(0.10f, 0.13f, 0.2f) + new Color(0.7f, 0.8f, 1f) * r, new Color(0.075f, 0.09f, 0.13f) + new Color(0.45f, 0.52f, 0.7f) * r, new Color(0.04f, 0.045f, 0.06f), new Color(0.03f, 0.04f, 0.065f));
            Lente.Saturacion = 0.95f; Lente.Exposicion = 1.12f; Lente.Vineta = 0.12f; Lente.Grano = 0.055f;
            Lente.Sombras = new Color(-0.02f, 0.005f, 0.05f); Lente.Luces = new Color(0.035f, 0.01f, -0.03f);
            Lente.Sol = P(0, 2.96f, -0.62f); Lente.ColorRayos = new Color(1f, 0.8f, 0.5f); Lente.Rayos = 0.55f;
            negro = 1 - Suave(TCalle, TCalle + 0.2f, t);
            if (ruidoLluvia) ruidoLluvia.volume = Mathf.MoveTowards(ruidoLluvia.volume, Opciones.VolumenEfectos * (acabada ? 0.16f : 0.4f), dt * 0.8f);

            bool abierta = t > TCalle + 0.38f && t < TPortazo - 0.1f;
            abreCalle = Mathf.MoveTowards(abreCalle, abierta ? 1 : 0, dt * 9f);
            hojaCalle.localRotation = Quaternion.Euler(0, 106 * Mathf.SmoothStep(0, 1, abreCalle), 0);
            Nivel(fPuerta, 1.7f * abreCalle);
            Nivel(fNoche, 0.5f + 1.6f * r);
            if (t >= TBanco) return;

            // los echa de uno en uno
            if (t < TCaja - 0.1f)
            {
                actor.IrA(P(0, Rellano, 0.72f), Vector3.back, DePersonal.Gesto.Nada);
                for (int i = 0; i < dobles.Count; i++)
                {
                    float k = t - TPatada(i);
                    if (k > -0.24f && k < 0.2f) actor.Patada(Mathf.InverseLerp(-0.24f, 0f, k) * Mathf.InverseLerp(0.2f, 0.05f, k));
                }
            }
            else if (t < TCaja + 0.8f) actor.IrA(P(0, Rellano, -0.05f), new Vector3(0.35f, 0, -1), DePersonal.Gesto.Lanzar, 5f);
            else if (t < TPortazo - 0.42f) actor.IrA(P(0, Rellano, -0.3f), Vector3.back, DePersonal.Gesto.Sacudirse, 2f);
            else actor.IrA(P(0, Rellano, 1.6f), Vector3.forward, DePersonal.Gesto.Nada, 4f);

            for (int i = 0; i < dobles.Count; i++)
            {
                var d = dobles[i]; float k = (t - TPatada(i)) / Vuelo;
                var sale = P(0.08f, Rellano, 0.12f);
                if (k < 0)
                {
                    // da un paso y se pone delante de la puerta, a tiro
                    float q = Suave(-0.44f, -0.16f, t - TPatada(i));
                    if (q > 0) { d.t.position = Vector3.Lerp(P(1.15f, Rellano, 0.35f), sale, q); d.a.SetFloat("Velocidad", q < 1 ? 2f : 0); }
                }
                else if (d.volando)
                {
                    // vuela dando vueltas alrededor de su centro, y no de los pies, hasta quedar boca abajo
                    var c = Caida(i); var meta = P(c.x, c.y, c.z); k = Mathf.Min(1, k);
                    var p = Vector3.Lerp(sale, meta, k) + Vector3.up * (4f * (0.95f + 0.16f * (i % 3)) * k * (1 - k));
                    var rumbo = Quaternion.Slerp(Quaternion.LookRotation(Vector3.ProjectOnPlane(meta - sale, Vector3.up)), Quaternion.Euler(0, c.w, 0), k * k);
                    var giro = rumbo * Quaternion.AngleAxis(450f * Mathf.Pow(k, 0.85f), Vector3.right); float medio = 0.8f * d.t.localScale.y;
                    d.t.SetPositionAndRotation(p + Vector3.up * (medio * (1 - k)) - giro * Vector3.up * medio, giro);
                }
            }

            // y detrás, la caja
            float v = (t - TCaja - 0.5f) / 0.52f;
            if (t < TCaja) cajaCosas.position = P(0, -5, 0);
            else if (v < 0) cajaCosas.SetPositionAndRotation(actor.Manos + Vector3.down * 0.05f, Quaternion.Euler(0, 200, 0));
            else
            {
                v = Mathf.Min(1, v); if (v < 0.05f) salidaCaja = cajaCosas.position;
                cajaCosas.SetPositionAndRotation(Vector3.Lerp(salidaCaja, P(1.25f, 0.01f, -3.0f), v) + Vector3.up * (0.7f * 4 * v * (1 - v)), Quaternion.Euler(360 * v, 200 + 90 * v, 0));
            }
        }
        Vector3 salidaCaja;

        void CuerposCalle()
        {
            for (int i = 0; i < dobles.Count; i++)
            {
                var d = dobles[i];
                if (!d.sentado || !d.piernaIzq[0]) continue;
                var p = d.t.position; p.y += origen.y + Asiento + 0.1f * d.t.localScale.y - d.piernaIzq[0].position.y; d.t.position = p;   // las caderas, a la altura del tablón
                Sentar(d, i);
            }
        }

        Plano PlanoCalle()
        {
            if (t < TCaja - 0.05f)
            {
                float k = Suave(TCalle, TCaja, t);
                return Plano.Entre(new Plano(P(0.3f, 1.05f, -7.6f), P(0.95f, 1.62f, 0), 4.3f, 0.002f, 0.7f), new Plano(P(1.0f, 0.85f, -7.0f), P(1.7f, 1.5f, 0), 3.95f, 0.003f, 0.8f), k);
            }
            if (t < TBanco)
            {
                float k = Suave(TCaja, TBanco, t);
                return Plano.Entre(new Plano(P(1.0f, 0.62f, -4.6f), P(0.55f, 1.72f, 0), 3.25f, 0.006f, 0.8f), new Plano(P(0.75f, 0.7f, -4.2f), P(0.6f, 1.78f, 0), 3.0f, 0.006f, 0.8f), k);
            }
            {
                // la cámara se aleja despacio; al salir los resultados, el equipo queda a la derecha
                float k = Mathf.InverseLerp(TBanco, TBanco + 7, t), aparta = (1.35f - 0.14f * Mathf.Max(0, dobles.Count - 4)) * Suave(TFinal, TFinal + 0.9f, t), ancho = Mathf.Max(0, dobles.Count - 4) * 0.34f;
                k = 1 - (1 - k) * (1 - k);
                return new Plano(P(-3.0f - aparta * 0.6f, 0.95f, Mathf.Lerp(-3.7f, -4.9f, k) - ancho), P(-3.25f - aparta, 0.92f, -0.75f), Mathf.Lerp(1.75f, 2.3f, k) + ancho * 0.6f, 0.008f, 0.5f);
            }
        }

        void RestaurarCalle()
        {
            hojaCalle = cajaCosas = null; gotas = salpicones = null; ruidoLluvia = null; fPuerta = fFarol = fNoche = fBanco = null; fDentro = fActor = fFila = fContra = null;
            blanco = fogonazo = 0; pistas.Clear(); pista = 0;
        }
    }
}
