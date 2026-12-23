using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// La máquina que se ve encima de una estación de proceso y sus animaciones. Se construye por código al empezar,
    /// sin colisiones: la estación sigue usándose igual.
    /// - Clonadora: la bandeja baja, un lector recorre el disco y los datos saltan del disco maestro al nuevo.
    /// - Grabadora de USB: el USB entra en la ranura, gira el disco con la imagen y la pantalla enseña los datos.
    /// - Crimpadora: gira la bobina, la palanca baja la prensa a golpes y va saliendo el cable con su conector.
    /// Solo pinta lo que ya se sabe en todos los ordenadores (qué hay encima y cuánto lleva), así que en red no manda nada.
    /// </summary>
    public class MaquinaProceso : MonoBehaviour
    {
        static readonly Color Grafito = new Color(0.13f, 0.14f, 0.17f), Negro = new Color(0.04f, 0.04f, 0.05f), Acero = new Color(0.62f, 0.64f, 0.67f),
            Claro = new Color(0.78f, 0.79f, 0.8f), Morado = new Color(0.45f, 0.14f, 0.85f), Rojo = new Color(0.85f, 0.1f, 0.12f),
            Azul = new Color(0.08f, 0.36f, 0.85f), Verde = new Color(0.08f, 0.72f, 0.22f), Ambar = new Color(0.95f, 0.5f, 0.05f), Apagado = new Color(0.1f, 0.12f, 0.14f);

        /// <summary>Donde se apoya la pieza (se mueve con la bandeja, el carro o el plato).</summary>
        public Transform Apoyo { get; private set; }

        TipoEstacion tipo;
        Color acento;
        Transform fijo, movil;
        Renderer[] leds, barras;
        Renderer pantalla, aviso;
        float visto, marcha, fase, brilloFin;
        bool terminadoAntes, primera = true;

        // piezas móviles (cada máquina usa las suyas)
        Transform lector, haz, disco, brazo, prensa, palanca, cableEntra, cableSale, conector;
        Renderer hazR, lucesAct;
        Transform[] aspas, datos;
        ParticleSystem chispas;
        Vector3 apoyoBase;

        public static MaquinaProceso Crear(Transform estacion, TipoEstacion tipo, float alto, Vector3 frente)
        {
            if (tipo == TipoEstacion.Cargar) return null;   // la de cargar no tiene máquina propia
            var go = new GameObject("Máquina " + tipo);
            go.transform.SetParent(estacion, false);
            go.transform.localPosition = new Vector3(0, alto + 0.012f, 0);
            frente.y = 0;
            // -Z de la máquina = el lado del jugador
            go.transform.rotation = Quaternion.LookRotation(frente.sqrMagnitude > 0.01f ? -frente : Vector3.forward);
            var m = go.AddComponent<MaquinaProceso>();
            m.tipo = tipo;
            m.fijo = Grupo(go.transform, "Fijo", Vector3.zero);
            m.movil = Grupo(go.transform, "Móvil", Vector3.zero);
            m.Apoyo = Grupo(m.movil, "Apoyo", Vector3.zero);
            switch (tipo)
            {
                case TipoEstacion.Clonar: m.acento = Morado; m.HacerClonadora(); break;
                case TipoEstacion.GrabarUSB: m.acento = Rojo; m.HacerGrabadora(); break;
                default: m.acento = Azul; m.HacerCrimpadora(); break;
            }
            m.apoyoBase = m.Apoyo.localPosition;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                if (r.bounds.size.magnitude < 0.3f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (Application.isPlaying) StaticBatchingUtility.Combine(m.fijo.gameObject);   // lo que no se mueve, en menos llamadas de dibujo
            m.Actualizar(0, false, false, false, 0);
            return m;
        }

        // ------------------------------------------------------------------ construcción
        static Transform Grupo(Transform padre, string nombre, Vector3 pos)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(padre, false);
            t.localPosition = pos;
            return t;
        }

        static Transform Caja(Transform p, float x, float y, float z, float ax, float ay, float az, Color c) =>
            Paleta.Forma(PrimitiveType.Cube, p, new Vector3(x, y, z), new Vector3(ax, ay, az), c).transform;

        /// <summary>Cilindro de radio y largo dados; eje 0 = X, 1 = Y, 2 = Z.</summary>
        static Transform Cil(Transform p, float x, float y, float z, float radio, float largo, int eje, Color c)
        {
            var t = Paleta.Forma(PrimitiveType.Cylinder, p, new Vector3(x, y, z), new Vector3(radio * 2, largo / 2, radio * 2), c).transform;
            if (eje == 0) t.localRotation = Quaternion.Euler(0, 0, 90); else if (eje == 2) t.localRotation = Quaternion.Euler(90, 0, 0);
            return t;
        }

        static Renderer Brilla(Transform t, Color c, float fuerza = 0.7f)
        {
            var r = t.GetComponent<Renderer>();
            r.sharedMaterial = Paleta.Luz(c, fuerza);
            return r;
        }

        static void Pintar(Renderer r, Color c, bool luz)
        {
            var m = luz ? Paleta.Luz(c, 0.7f) : Paleta.De(c);
            if (r.sharedMaterial != m) r.sharedMaterial = m;
        }

        /// <summary>Fila de luces de progreso, de izquierda a derecha.</summary>
        void FilaLeds(int n, float y, float z, float ancho)
        {
            leds = new Renderer[n];
            for (int i = 0; i < n; i++)
                leds[i] = Caja(movil, -ancho / 2 + ancho * (i + 0.5f) / n, y, z, ancho / n * 0.68f, 0.022f, 0.012f, Apagado).GetComponent<Renderer>();
        }

        /// <summary>Pantalla inclinada con barras que se mueven.</summary>
        void Pantalla(float x, float y, float z, float ancho, float alto, int nBarras)
        {
            var g = Grupo(movil, "Pantalla", new Vector3(x, y, z));
            g.localRotation = Quaternion.Euler(24, 0, 0);
            Caja(g, 0, 0, 0.012f, ancho + 0.04f, alto + 0.04f, 0.024f, Negro);
            pantalla = Brilla(Caja(g, 0, 0, -0.002f, ancho, alto, 0.006f, Negro), new Color(0.03f, 0.08f, 0.16f));
            barras = new Renderer[nBarras];
            for (int i = 0; i < nBarras; i++)
                barras[i] = Brilla(Caja(g, -ancho / 2 + ancho * (i + 0.5f) / nBarras, 0, -0.007f, ancho / nBarras * 0.6f, 0.02f, 0.004f, acento), acento);
            altoPantalla = alto;
        }
        float altoPantalla;

        void HacerClonadora()
        {
            // cuerpo bajo con dos bahías y torre detrás con pantalla y ventiladores
            Caja(fijo, 0, 0.045f, 0, 0.88f, 0.09f, 0.66f, Grafito);
            Caja(fijo, 0, 0.012f, -0.334f, 0.88f, 0.014f, 0.008f, Morado);
            Caja(fijo, 0, 0.2f, 0.25f, 0.88f, 0.22f, 0.16f, Grafito);
            Caja(fijo, 0, 0.315f, 0.25f, 0.9f, 0.014f, 0.18f, Acero);
            for (int l = -1; l <= 1; l += 2)
            {
                Caja(fijo, l * 0.22f, 0.092f, -0.07f, 0.38f, 0.008f, 0.36f, Negro);
                for (int s = -1; s <= 1; s += 2) Caja(fijo, l * 0.22f + s * 0.195f, 0.105f, -0.07f, 0.014f, 0.03f, 0.36f, Acero);
            }
            // disco maestro, siempre puesto en la bahía izquierda
            Caja(fijo, -0.22f, 0.115f, -0.07f, 0.27f, 0.034f, 0.2f, new Color(0.3f, 0.2f, 0.45f));
            Caja(fijo, -0.22f, 0.134f, -0.07f, 0.2f, 0.004f, 0.13f, Claro);
            lucesAct = Brilla(Caja(movil, -0.22f, 0.138f, -0.07f, 0.15f, 0.005f, 0.02f, Morado), Morado);
            // bandeja del disco nuevo
            Apoyo.localPosition = new Vector3(0.22f, 0.135f, -0.07f);
            Caja(Apoyo, 0, -0.008f, 0, 0.34f, 0.014f, 0.32f, new Color(0.3f, 0.32f, 0.36f));
            // lector que recorre el disco
            lector = Grupo(movil, "Lector", new Vector3(0.22f, 0.1f, 0.1f));
            for (int s = -1; s <= 1; s += 2) Caja(lector, s * 0.195f, 0.075f, 0, 0.022f, 0.15f, 0.04f, Acero);
            Caja(lector, 0, 0.165f, 0, 0.42f, 0.022f, 0.035f, Claro);
            hazR = Brilla(haz = Caja(lector, 0, 0.14f, 0, 0.36f, 0.01f, 0.022f, Morado), Morado);
            // datos que saltan de un disco al otro
            datos = new Transform[6];
            for (int i = 0; i < datos.Length; i++)
            {
                datos[i] = Caja(movil, 0, 0.2f, -0.07f, 0.022f, 0.022f, 0.022f, i % 2 == 0 ? Morado : Verde);
                Brilla(datos[i], i % 2 == 0 ? Morado : Verde);
            }
            // ventiladores en la torre
            aspas = new Transform[2];
            for (int l = 0; l < 2; l++)
            {
                float x = l == 0 ? -0.35f : 0.35f;
                Cil(fijo, x, 0.205f, 0.168f, 0.074f, 0.012f, 2, Negro);
                aspas[l] = Grupo(movil, "Aspas", new Vector3(x, 0.205f, 0.158f));
                for (int a = 0; a < 3; a++)
                    Caja(aspas[l], 0, 0, 0, 0.13f, 0.026f, 0.006f, Acero).localRotation = Quaternion.Euler(0, 0, a * 60);
            }
            Pantalla(0, 0.43f, 0.25f, 0.46f, 0.18f, 10);
            FilaLeds(12, 0.056f, -0.333f, 0.78f);
        }

        void HacerGrabadora()
        {
            Caja(fijo, 0, 0.03f, 0, 0.88f, 0.06f, 0.66f, Claro);
            Caja(fijo, 0, 0.01f, -0.334f, 0.88f, 0.014f, 0.008f, Rojo);
            // cuerpo con la ranura
            Caja(fijo, -0.17f, 0.17f, 0.2f, 0.48f, 0.22f, 0.24f, Grafito);
            Caja(fijo, -0.17f, 0.285f, 0.2f, 0.5f, 0.014f, 0.26f, Rojo);
            Caja(fijo, -0.17f, 0.115f, 0.078f, 0.17f, 0.075f, 0.012f, Acero);
            Caja(fijo, -0.17f, 0.115f, 0.071f, 0.12f, 0.04f, 0.006f, Negro);
            // carril y carro que mete el USB
            for (int s = -1; s <= 1; s += 2) Caja(fijo, -0.17f + s * 0.1f, 0.067f, -0.1f, 0.016f, 0.014f, 0.34f, Acero);
            Apoyo.localPosition = new Vector3(-0.17f, 0.09f, -0.16f);
            Caja(Apoyo, 0, -0.008f, 0, 0.24f, 0.014f, 0.16f, Negro);
            // plato con el disco de la imagen y su brazo láser
            Cil(fijo, 0.26f, 0.068f, -0.06f, 0.165f, 0.016f, 1, Negro);
            disco = Grupo(movil, "Disco", new Vector3(0.26f, 0.085f, -0.06f));
            Cil(disco, 0, 0, 0, 0.15f, 0.008f, 1, new Color(0.75f, 0.8f, 0.9f));
            Cil(disco, 0, 0.004f, 0, 0.05f, 0.008f, 1, Rojo);
            Cil(disco, 0, 0.007f, 0, 0.018f, 0.014f, 1, Negro);
            for (int i = 0; i < 3; i++)   // reflejos, para que se note que gira
            {
                var g = Grupo(disco, "Reflejo", Vector3.zero); g.localRotation = Quaternion.Euler(0, i * 120, 0);
                Caja(g, 0, 0.005f, 0.1f, 0.022f, 0.002f, 0.085f, i == 0 ? new Color(1f, 0.6f, 0.7f) : i == 1 ? new Color(0.6f, 1f, 0.8f) : new Color(0.6f, 0.75f, 1f));
            }
            Cil(fijo, 0.4f, 0.1f, 0.13f, 0.026f, 0.1f, 1, Acero);
            brazo = Grupo(movil, "Brazo", new Vector3(0.4f, 0.145f, 0.13f));
            Caja(brazo, 0, 0, -0.1f, 0.026f, 0.018f, 0.22f, Claro);
            Caja(brazo, 0, -0.012f, -0.2f, 0.04f, 0.036f, 0.045f, Grafito);
            hazR = Brilla(haz = Caja(brazo, 0, -0.04f, -0.2f, 0.008f, 0.03f, 0.008f, Rojo), Rojo);
            lucesAct = Brilla(Caja(movil, -0.17f, 0.17f, 0.077f, 0.1f, 0.016f, 0.008f, Rojo), Rojo);
            Pantalla(-0.17f, 0.4f, 0.22f, 0.42f, 0.18f, 12);
            FilaLeds(10, 0.044f, -0.333f, 0.78f);
        }

        void HacerCrimpadora()
        {
            Caja(fijo, 0, 0.025f, 0, 0.88f, 0.05f, 0.66f, Grafito);
            Caja(fijo, 0, 0.01f, -0.334f, 0.88f, 0.014f, 0.008f, Azul);
            // plato giratorio para la bobina
            Cil(fijo, -0.24f, 0.058f, 0, 0.18f, 0.02f, 1, Acero);
            Apoyo.localPosition = new Vector3(-0.24f, 0.078f, 0);
            Cil(Apoyo, 0, -0.006f, 0, 0.165f, 0.012f, 1, Negro);
            for (int i = 0; i < 4; i++)
            {
                var g = Grupo(Apoyo, "Marca", Vector3.zero); g.localRotation = Quaternion.Euler(0, i * 90, 0);
                Caja(g, 0, 0.001f, 0.145f, 0.03f, 0.004f, 0.02f, Azul);
            }
            // prensa: yunque, dos columnas, travesaño y cabezal que baja
            Caja(fijo, 0.22f, 0.075f, 0.02f, 0.22f, 0.05f, 0.24f, Acero);
            Caja(fijo, 0.22f, 0.105f, 0.02f, 0.12f, 0.016f, 0.12f, Negro);
            for (int s = -1; s <= 1; s += 2) Cil(fijo, 0.22f + s * 0.13f, 0.24f, 0.05f, 0.02f, 0.38f, 1, Acero);
            Caja(fijo, 0.22f, 0.43f, 0.05f, 0.34f, 0.07f, 0.14f, Azul);
            prensa = Grupo(movil, "Prensa", new Vector3(0.22f, 0.3f, 0.03f));
            Caja(prensa, 0, 0, 0.02f, 0.3f, 0.05f, 0.1f, Claro);
            Cil(prensa, 0, 0.08f, 0.02f, 0.025f, 0.14f, 1, Acero);
            Caja(prensa, 0, -0.045f, 0, 0.085f, 0.05f, 0.08f, Ambar);
            // palanca con pomo rojo, a la derecha
            palanca = Grupo(movil, "Palanca", new Vector3(0.405f, 0.43f, 0.05f));
            Cil(palanca, 0, 0, 0, 0.034f, 0.05f, 0, Acero);
            Cil(palanca, 0.012f, 0.13f, 0, 0.012f, 0.26f, 1, Acero);
            Paleta.Forma(PrimitiveType.Sphere, palanca, new Vector3(0.012f, 0.27f, 0), Vector3.one * 0.06f, Rojo);
            // cable: de la bobina a la prensa, y el que va saliendo con su conector
            cableEntra = Cil(movil, 0, 0.122f, 0.02f, 0.011f, 0.3f, 0, Azul);
            cableSale = Cil(movil, 0.22f, 0.122f, -0.1f, 0.011f, 0.1f, 2, Azul);
            conector = Grupo(movil, "Conector", new Vector3(0.22f, 0.122f, -0.1f));
            Caja(conector, 0, 0, 0, 0.036f, 0.03f, 0.055f, new Color(0.85f, 0.92f, 0.97f));
            Caja(conector, 0, 0.01f, -0.022f, 0.028f, 0.014f, 0.014f, Ambar);
            aviso = Brilla(Caja(movil, 0.22f, 0.43f, -0.022f, 0.05f, 0.03f, 0.006f, Azul), Azul);
            leds = new Renderer[8];
            for (int i = 0; i < leds.Length; i++)
                leds[i] = Caja(movil, -0.34f + 0.68f * (i + 0.5f) / leds.Length, 0.036f, -0.333f, 0.06f, 0.02f, 0.012f, Apagado).GetComponent<Renderer>();
            if (Application.isPlaying) chispas = CrearChispas();
        }

        ParticleSystem CrearChispas()
        {
            var go = new GameObject("Chispas");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.22f, 0.14f, -0.01f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.022f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.55f), new Color(1f, 0.6f, 0.15f));
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var em = ps.emission; em.enabled = false;
            var forma = ps.shape; forma.shapeType = ParticleSystemShapeType.Sphere; forma.radius = 0.02f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Ambiente.MaterialParticulas;
            return ps;
        }

        // ------------------------------------------------------------------ animación
        /// <param name="t">Progreso del trabajo, de 0 a 1.</param>
        /// <param name="pendiente">Hay una pieza encima que aún no está hecha.</param>
        /// <param name="terminado">Hay una pieza ya hecha esperando a que la cojan.</param>
        /// <param name="activo">Está trabajando ahora mismo.</param>
        public void Actualizar(float t, bool pendiente, bool terminado, bool activo, float dt)
        {
            t = pendiente ? Mathf.Clamp01(t) : 0;
            // por la red el progreso llega a saltos: se alisa (y al empezar de nuevo vuelve a cero de golpe)
            visto = t < visto ? t : Mathf.MoveTowards(visto, t, dt * 1.5f);
            marcha = Mathf.MoveTowards(marcha, activo ? 1 : 0, dt * 4f);   // arranca y para con suavidad
            fase += dt * marcha;
            brilloFin = Mathf.MoveTowards(brilloFin, 0, dt);
            if (terminado && !terminadoAntes && !primera)
            {
                brilloFin = 1.2f;
                GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Pitido, transform.position);
                if (chispas) chispas.Emit(18);
            }
            terminadoAntes = terminado;
            if (dt > 0) primera = false;

            Luces(terminado);
            switch (tipo)
            {
                case TipoEstacion.Clonar: AnimarClonadora(pendiente, dt); break;
                case TipoEstacion.GrabarUSB: AnimarGrabadora(pendiente, dt); break;
                default: AnimarCrimpadora(pendiente, terminado, dt); break;
            }
        }

        void Luces(bool terminado)
        {
            bool destello = brilloFin <= 0 || Mathf.Repeat(brilloFin * 5f, 1f) > 0.4f;   // al acabar parpadea y se queda en verde
            for (int i = 0; i < leds.Length; i++)
            {
                bool on = terminado ? destello : visto * leds.Length > i + 0.02f;
                Pintar(leds[i], on ? (terminado ? Verde : acento) : Apagado, on);
            }
            if (barras == null) return;
            for (int i = 0; i < barras.Length; i++)
            {
                // trabajando: barras de actividad; terminado: todas llenas en verde; parada: una línea baja
                float ruido = Mathf.PerlinNoise(i * 1.7f, fase * 5f);
                float h = terminado ? 0.3f + 0.45f * (i + 1) / barras.Length : Mathf.Lerp(0.06f, 0.15f + 0.75f * ruido, marcha);
                h *= altoPantalla;
                var b = barras[i].transform;
                var e = b.localScale; e.y = h; b.localScale = e;
                var p = b.localPosition; p.y = -altoPantalla / 2 + 0.008f + h / 2; b.localPosition = p;
                bool hecho = terminado || visto * barras.Length > i;
                Pintar(barras[i], hecho ? (terminado ? Verde : acento) : new Color(0.16f, 0.22f, 0.32f), true);
            }
            Pintar(pantalla, terminado ? new Color(0.03f, 0.16f, 0.09f) : new Color(0.03f, 0.08f, 0.16f), true);
        }

        static void Ver(Component c, bool si) { if (c.gameObject.activeSelf != si) c.gameObject.SetActive(si); }

        void AnimarClonadora(bool pendiente, float dt)
        {
            // la bandeja se hunde un poco al trabajar y sube al acabar
            Apoyo.localPosition = apoyoBase + Vector3.down * (0.022f * Mathf.SmoothStep(0, 1, marcha));
            float vaiven = 0.5f - 0.5f * Mathf.Cos(fase * 3.4f);   // 0 = aparcado al fondo
            lector.localPosition = new Vector3(0.22f, 0.1f, Mathf.Lerp(0.1f, Mathf.Lerp(0.1f, -0.22f, vaiven), marcha));
            Ver(haz, marcha > 0.05f);
            Pintar(lucesAct, marcha > 0.1f && Mathf.Repeat(fase * 7f, 1f) < 0.55f ? Verde : Morado, true);
            for (int i = 0; i < datos.Length; i++)
            {
                float u = Mathf.Repeat(fase * 0.9f + i / (float)datos.Length, 1f);
                Ver(datos[i], marcha > 0.3f);
                datos[i].localPosition = new Vector3(Mathf.Lerp(-0.22f, 0.22f, u), 0.15f + 0.2f * Mathf.Sin(u * Mathf.PI), -0.07f + 0.05f * Mathf.Sin(i * 2.1f));
                datos[i].localRotation = Quaternion.Euler(u * 360, u * 270, 0);
                datos[i].localScale = Vector3.one * (0.026f * Mathf.Sin(Mathf.Clamp01(u * 1.02f) * Mathf.PI) + 0.004f);
            }
            foreach (var a in aspas) a.Rotate(0, 0, dt * Mathf.Lerp(40f, 1100f, marcha), Space.Self);   // en reposo giran despacio
        }

        void AnimarGrabadora(bool pendiente, float dt)
        {
            Apoyo.localPosition = apoyoBase + Vector3.forward * (0.175f * Mathf.SmoothStep(0, 1, marcha));   // el carro mete el USB en la ranura
            disco.Rotate(0, dt * 900f * marcha, 0, Space.Self);
            // el brazo entra sobre el disco y va barriendo según avanza
            brazo.localRotation = Quaternion.Euler(0, Mathf.Lerp(-8f, Mathf.Lerp(22f, 44f, visto) + 3f * Mathf.Sin(fase * 9f), marcha), 0);
            Ver(haz, marcha > 0.5f && Mathf.Repeat(fase * 11f, 1f) < 0.8f);
            bool luz = marcha > 0.1f && Mathf.Repeat(fase * 8f, 1f) < 0.5f;
            Pintar(lucesAct, luz ? Ambar : new Color(0.4f, 0.08f, 0.1f), luz);
        }

        const float GolpesPorSegundo = 2f;
        float golpe;

        void AnimarCrimpadora(bool pendiente, bool terminado, float dt)
        {
            float antes = golpe;
            if (marcha > 0.2f) golpe += dt * GolpesPorSegundo;
            else golpe = Mathf.MoveTowards(golpe, Mathf.Ceil(golpe), dt * GolpesPorSegundo);   // termina la carrera y se queda arriba
            float u = Mathf.Repeat(golpe, 1f);
            // baja rápido, aguanta un instante y sube
            float baja = u < 0.35f ? Mathf.SmoothStep(0, 1, u / 0.35f) : u < 0.5f ? 1 : 1 - Mathf.SmoothStep(0, 1, (u - 0.5f) / 0.5f);
            prensa.localPosition = new Vector3(0.22f, Mathf.Lerp(0.3f, 0.202f, baja), 0.03f);
            palanca.localRotation = Quaternion.Euler(Mathf.Lerp(12f, -78f, baja), 0, 0);
            if (dt > 0 && Mathf.Floor(antes - 0.35f) < Mathf.Floor(golpe - 0.35f))
            {
                if (chispas) chispas.Emit(10);
                GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Golpe, transform.position);
            }
            Apoyo.Rotate(0, dt * 170f * marcha, 0, Space.Self);
            Ver(cableEntra, pendiente);
            cableEntra.localPosition = new Vector3(0.04f, 0.122f, 0.02f);
            // va saliendo por delante según avanza
            float largo = 0.2f * visto;
            Ver(cableSale, pendiente && visto > 0.02f);
            Ver(conector, pendiente && visto > 0.02f);
            cableSale.localPosition = new Vector3(0.22f, 0.122f, -0.03f - largo / 2);
            cableSale.localScale = new Vector3(0.022f, largo / 2, 0.022f);
            conector.localPosition = new Vector3(0.22f, 0.122f, -0.05f - largo);
            Pintar(aviso, terminado ? Verde : marcha > 0.1f ? Ambar : Azul, true);
        }
    }
}
