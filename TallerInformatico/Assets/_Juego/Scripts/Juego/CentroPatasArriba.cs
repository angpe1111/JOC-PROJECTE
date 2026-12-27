using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// El centro de datos cuando se cae: los armarios por el suelo, fuego, un tubo que gotea, media oficina pegada al techo con Raúl
    /// tecleando boca abajo, Albert sujetando un armario, Artem con el extintor, Clemente corriendo en círculos y Joan Ramon bailando
    /// sin enterarse. Al llegar el servidor nuevo, una escena corta: se enchufa y todo vuelve a su sitio.
    /// </summary>
    public class CentroPatasArriba : MonoBehaviour
    {
        public static CentroPatasArriba Instancia { get; private set; }
        /// <summary>Lo que dura la escena de quien lo trae y en qué segundo se levanta todo.</summary>
        public const float Corte = 2.6f, Arranca = Corte + 1.45f, Dura = Arranca + 3.4f;
        public static bool EnEscena => Instancia && Instancia.escena;
        public static bool EscenaDe(Furgo f) => f && Instancia && Instancia.escena == f;
        /// <summary>Por dónde va la escena, en segundos (para los rótulos).</summary>
        public float Escena => tFix;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; Quitar(); }

        // ================================================================ mallas
        static Mesh mRack, mPrincipal, mServidor, mIsla, mSilla, mDesastre, mOrden, mGiro, mCaja, mExtintor; static readonly Color Oscuro = new Color(0.10f, 0.12f, 0.14f), Claro = new Color(0.84f, 0.84f, 0.80f), Madera = new Color(0.70f, 0.50f, 0.32f), Rojo = new Color(0.80f, 0.15f, 0.10f), Tela = new Color(0.16f, 0.40f, 0.46f);
        const float Y = Ciudad.Bordillo; static readonly Vector3 Isla = new Vector3(57.0f, Y, 47.7f), Principal = new Vector3(63, Y, 51.2f), Fuga = new Vector3(70.8f, Y, 42.6f);
        const float Techo = Y + 7.58f; Light lamparita; float ojos;

        static void Rack(Malla m, float sem, bool abierto)
        {
            m.E(0).Caja(new Vector3(0, 1.35f, -0.02f), new Vector3(0.78f, 2.7f, 0.92f), Oscuro, Oscuro * 1.3f, true).Caja(new Vector3(0, 2.66f, 0.46f), new Vector3(0.80f, 0.10f, 0.06f), new Color(0.24f, 0.27f, 0.30f)).Caja(new Vector3(0, 0.05f, 0.46f), new Vector3(0.80f, 0.10f, 0.06f), new Color(0.24f, 0.27f, 0.30f));
            foreach (int s in new[] { -1, 1 }) m.Caja(new Vector3(s * 0.375f, 1.35f, 0.47f), new Vector3(0.045f, 2.6f, 0.05f), new Color(0.24f, 0.27f, 0.30f)); m.E(20, sem).Cuad(new Vector3(0.35f, 0.10f, 0.452f), new Vector3(0.35f, 2.60f, 0.452f), new Vector3(-0.35f, 2.60f, 0.452f), new Vector3(-0.35f, 0.10f, 0.452f), new Color(0.20f, 0.23f, 0.26f), 1, 17);
            if (!abierto) return;
            // un servidor a medio sacar y los cables colgando
            m.E(0).Caja(new Vector3(0.03f, 1.62f, 0.58f), new Vector3(0.62f, 0.13f, 0.44f), new Color(0.30f, 0.33f, 0.37f), new Color(0.42f, 0.45f, 0.48f), true); var c = new[] { new Color(0.92f, 0.70f, 0.14f), new Color(0.18f, 0.48f, 0.82f), new Color(0.84f, 0.22f, 0.18f), new Color(0.24f, 0.66f, 0.34f) };
            for (int i = 0; i < 7; i++) { float x = -0.30f + i * 0.1f, y = 0.7f + i * 37 % 5 * 0.34f, l = 0.34f + i * 53 % 7 * 0.06f; m.Barra(new Vector3(x, y, 0.46f), new Vector3(x + 0.05f, y - l * 0.4f, 0.62f), 0.028f, c[i % 4]).Barra(new Vector3(x + 0.05f, y - l * 0.4f, 0.62f), new Vector3(x + 0.02f, y - l, 0.56f), 0.028f, c[i % 4]); }
        }
        static void Mesa(Malla m, string pantalla)
        {
            // mesa con su cajonera, pantalla, teclado, taza y una planta. Quien trabaja se sienta en z negativo mirando a z positivo
            m.E(0).Caja(new Vector3(0, 0.64f, 0.12f), new Vector3(1.7f, 0.06f, 0.78f), Madera, Madera * 1.12f, true).Caja(new Vector3(-0.78f, 0.31f, 0.12f), new Vector3(0.06f, 0.62f, 0.7f), Claro, null, true).Caja(new Vector3(0.60f, 0.31f, 0.12f), new Vector3(0.42f, 0.62f, 0.64f), Claro, null, true); for (int i = 0; i < 3; i++) m.Caja(new Vector3(0.60f, 0.13f + i * 0.19f, -0.205f), new Vector3(0.16f, 0.025f, 0.02f), Oscuro);
            m.Caja(new Vector3(-0.05f, 0.70f, 0.36f), new Vector3(0.26f, 0.03f, 0.18f), Oscuro).Caja(new Vector3(-0.05f, 0.80f, 0.39f), new Vector3(0.06f, 0.22f, 0.04f), Oscuro).Caja(new Vector3(-0.05f, 1.06f, 0.37f), new Vector3(0.80f, 0.50f, 0.05f), Oscuro, null, true); Ciudad.Imagen(m, new Vector3(-0.05f, 1.06f, 0.343f), Vector3.back, 0.74f, 0.44f, CiudadLetras.Cartel(pantalla), Color.white); Ciudad.Imagen(m, new Vector3(-0.05f, 1.06f, 0.397f), Vector3.forward, 0.22f, 0.22f, CiudadLetras.Icono("nueve"), Oscuro, 17, 0);
            m.E(0).Caja(new Vector3(-0.05f, 0.685f, 0.0f), new Vector3(0.46f, 0.03f, 0.16f), new Color(0.24f, 0.26f, 0.29f), new Color(0.40f, 0.42f, 0.45f)).Caja(new Vector3(0.30f, 0.685f, 0.0f), new Vector3(0.07f, 0.03f, 0.11f), Oscuro).Cil(new Vector3(0.52f, 0.67f, -0.05f), 0.045f, 0.05f, 0.11f, 10, Rojo, new Color(0.25f, 0.15f, 0.10f)).Barra(new Vector3(0.57f, 0.70f, -0.05f), new Vector3(0.60f, 0.75f, -0.05f), 0.02f, Rojo);
            m.Cil(new Vector3(0.66f, 0.67f, 0.30f), 0.08f, 0.10f, 0.16f, 9, new Color(0.76f, 0.40f, 0.26f), new Color(0.28f, 0.20f, 0.14f)); for (int i = 0; i < 7; i++) { float a = i * 0.9f; m.Barra(new Vector3(0.66f, 0.82f, 0.30f), new Vector3(0.66f + Mathf.Cos(a) * 0.14f, 1.02f + i % 3 * 0.06f, 0.30f + Mathf.Sin(a) * 0.14f), 0.035f, new Color(0.26f, 0.50f, 0.24f)); }
            m.Caja(new Vector3(-0.58f, 0.68f, 0.02f), new Vector3(0.24f, 0.02f, 0.32f), Color.white * 0.94f).Caja(new Vector3(-0.60f, 0.70f, 0.04f), new Vector3(0.22f, 0.015f, 0.30f), new Color(0.96f, 0.84f, 0.42f));
        }
        static void Silla(Malla m)
        {
            m.E(0).Caja(new Vector3(0, 0.40f, 0), new Vector3(0.46f, 0.08f, 0.44f), Tela, Tela * 1.15f, true).Caja(new Vector3(0, 0.74f, -0.24f), new Vector3(0.42f, 0.48f, 0.06f), Tela, Tela * 1.15f, true).Barra(new Vector3(0, 0.36f, -0.22f), new Vector3(0, 0.62f, -0.27f), 0.05f, Oscuro).Cil(new Vector3(0, 0.08f, 0), 0.035f, 0.035f, 0.30f, 8, Oscuro, null, false);
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.25f; m.Barra(new Vector3(0, 0.10f, 0), d + Vector3.up * 0.06f, 0.035f, Oscuro).Cil(d, 0.03f, 0.03f, 0.05f, 6, Oscuro, Oscuro); }
        }
        static void Cafetera(Malla m) => m.E(0).Caja(new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.9f, 0.6f), Claro, Madera, true).Caja(new Vector3(0, 1.18f, 0), new Vector3(0.5f, 0.56f, 0.42f), new Color(0.62f, 0.14f, 0.12f), new Color(0.72f, 0.20f, 0.16f)).Caja(new Vector3(0, 1.10f, 0.215f), new Vector3(0.30f, 0.26f, 0.02f), Oscuro).E(Malla.Brilla).Caja(new Vector3(0.12f, 1.36f, 0.215f), new Vector3(0.05f, 0.05f, 0.02f), new Color(1f, 0.6f, 0.2f));
        static void Garrafa(Malla m) { m.E(0).Caja(new Vector3(0, 0.5f, 0), new Vector3(0.36f, 1.0f, 0.36f), Claro, null, true).Caja(new Vector3(0, 0.72f, 0.185f), new Vector3(0.22f, 0.16f, 0.02f), Oscuro).Cil(new Vector3(0, 1.0f, 0), 0.10f, 0.17f, 0.10f, 12, new Color(0.45f, 0.70f, 0.86f), null, false).Cil(new Vector3(0, 1.10f, 0), 0.17f, 0.17f, 0.34f, 12, new Color(0.45f, 0.70f, 0.86f), new Color(0.60f, 0.82f, 0.94f)); }
        static void Monitor(Malla m, bool azul) { m.E(0).Caja(new Vector3(0, 0.03f, 0), new Vector3(0.30f, 0.03f, 0.20f), Oscuro).Caja(new Vector3(0, 0.14f, 0.03f), new Vector3(0.06f, 0.20f, 0.04f), Oscuro).Caja(new Vector3(0, 0.42f, 0), new Vector3(0.80f, 0.50f, 0.05f), Oscuro, null, true); if (azul) Ciudad.Imagen(m, new Vector3(0, 0.42f, -0.028f), Vector3.back, 0.74f, 0.44f, CiudadLetras.Cartel("bsod"), Color.white); }

        /// <summary>Los fluorescentes del techo: en su sitio o colgando de un cable.</summary>
        static void Tubos(Malla m, bool rotos)
        {
            for (int i = 0; i < 12; i++)
            {
                if (i == 5) continue; float x = 54.4f + i % 4 * 5.75f, z = 35.6f + i / 4 * 7.4f, al = Y + 5.55f; bool cuelga = rotos && i * 7 % 3 != 1; float cae = cuelga ? 34 + i * 29 % 30 : 0; var b = new Vector3(x, al, z - 0.9f);
                m.En(b, Quaternion.Euler(cae, rotos ? i * 47 % 26 - 13 : 0, 0)).E(0).Caja(new Vector3(0, 0.05f, 0.9f), new Vector3(0.34f, 0.07f, 1.9f), new Color(0.72f, 0.74f, 0.74f), null, true).E(rotos ? 19 : Malla.Brilla, i * 0.37f); foreach (int s in new[] { -1, 1 }) m.Caja(new Vector3(s * 0.08f, -0.01f, 0.9f), new Vector3(0.07f, 0.05f, 1.76f), rotos ? new Color(0.80f, 0.86f, 0.92f) * (cuelga ? 1 : 0.7f) : new Color(0.95f, 0.98f, 1f)); m.En(Vector3.zero, 0).E(0).Barra(b + new Vector3(0, 0.08f, 0.1f), new Vector3(x, Techo, z - 0.8f), 0.025f, Oscuro); if (!cuelga) m.Barra(b + new Vector3(0, 0.08f, 1.7f), new Vector3(x, Techo, z + 0.8f), 0.025f, Oscuro);
            }
        }
        static void Mallas()
        {
            if (mRack) return; var m = new Malla(); m.P(0); Rack(m, 3, true); mRack = m.Hacer("Armario suelto");
            // el armario principal: un hueco en medio, donde va el servidor nuevo
            m = new Malla(); m.P(0); Rack(m, 9, false); m.E(0).Caja(new Vector3(0, 1.22f, 0.44f), new Vector3(0.70f, 0.52f, 0.05f), new Color(0.02f, 0.02f, 0.03f)); foreach (int s in new[] { -1, 1 }) m.E(19).Caja(new Vector3(s * 0.31f, 1.44f, 0.47f), new Vector3(0.05f, 0.05f, 0.02f), new Color(1, 0.18f, 0.1f)); m.E(0).Caja(new Vector3(0, 3.1f, 0), new Vector3(1.3f, 0.62f, 0.12f), Oscuro, null, true).Barra(new Vector3(0, 2.7f, 0), new Vector3(0, 2.85f, 0), 0.1f, Oscuro); Ciudad.Imagen(m, new Vector3(0, 3.1f, 0.065f), Vector3.forward, 0.5f, 0.5f, CiudadLetras.Icono("aviso"), Rojo, 17, 0); mPrincipal = m.Hacer("Armario principal");
            m = new Malla(); m.P(1).E(Malla.Brilla).Caja(new Vector3(0, 0, 0.415f), new Vector3(0.58f, 0.06f, 0.02f), Color.white); m.P(0).E(0).Caja(Vector3.zero, new Vector3(0.68f, 0.44f, 0.8f), new Color(0.26f, 0.30f, 0.34f), new Color(0.38f, 0.42f, 0.46f), true); for (int i = 0; i < 3; i++) m.Caja(new Vector3(0, i < 1 ? -0.14f : i < 2 ? 0.12f : 0.18f, 0.405f), new Vector3(0.6f, 0.03f, 0.02f), Oscuro); foreach (int s in new[] { -1, 1 }) m.Caja(new Vector3(s * 0.30f, 0, 0.43f), new Vector3(0.03f, 0.30f, 0.06f), new Color(0.92f, 0.62f, 0.18f)); mServidor = m.Hacer("Servidor nuevo");
            m = new Malla(); m.P(0); Mesa(m, "bsod"); mIsla = m.Hacer("Mesa de Raúl"); m = new Malla(); m.P(0); Silla(m); mSilla = m.Hacer("Silla");
            m = new Malla(); m.P(0).E(0).Cil(new Vector3(0, -0.20f, 0), 0.075f, 0.075f, 0.36f, 12, Rojo, null, false).Cil(new Vector3(0, 0.16f, 0), 0.075f, 0.03f, 0.05f, 12, Rojo, Oscuro).Caja(new Vector3(0, 0.24f, 0.02f), new Vector3(0.05f, 0.05f, 0.14f), Oscuro).Barra(new Vector3(0, 0.23f, 0.06f), new Vector3(0, 0.12f, 0.20f), 0.03f, Oscuro).Cil(new Vector3(0, 0.05f, 0.25f), 0.03f, 0.05f, 0.05f, 8, Oscuro, Oscuro).Caja(new Vector3(0, 0, 0.075f), new Vector3(0.09f, 0.14f, 0.01f), Claro); mExtintor = m.Hacer("Extintor");

            // ---- lo que hay cuando todo está patas arriba: una sola malla
            m = new Malla(); m.P(0); var q180 = Quaternion.Euler(180, 0, 0);
            void En(Vector3 p, Quaternion g, System.Action<Malla> que) { m.En(p, g); que(m); m.En(Vector3.zero, 0); }
            // en el techo, boca abajo: otra mesa, sillas, la cafetera y la garrafa
            En(new Vector3(68.0f, Techo, 38.2f), Quaternion.Euler(0, 160, 180), x => Mesa(x, "bsod")); En(new Vector3(68.5f, Techo, 36.9f), Quaternion.Euler(0, 200, 180), Silla); En(new Vector3(59.4f, Techo, 38.4f), Quaternion.Euler(0, 40, 180), Silla); En(new Vector3(66.6f, Techo, 49.4f), Quaternion.Euler(0, 180, 180), Cafetera); En(new Vector3(65.5f, Techo, 49.4f), Quaternion.Euler(0, 170, 180), Garrafa); En(new Vector3(60.6f, Techo, 34.4f), Quaternion.Euler(0, 75, 180), Garrafa);
            foreach (var (x, z, g) in new[] { (61.4f, 45.4f, 25f), (65.2f, 43.6f, 196f), (68.4f, 46.6f, 150f), (59.8f, 36.6f, 80f) }) En(new Vector3(x, Techo, z), Quaternion.Euler(0, g, 180), r => Rack(r, x, true)); En(new Vector3(63.2f, Techo, 47.0f), Quaternion.Euler(0, 20, 180), x => Mesa(x, "bsod")); En(new Vector3(63.5f, Techo, 47.9f), Quaternion.Euler(0, 210, 180), Silla); En(new Vector3(66.9f, Techo, 41.3f), Quaternion.Euler(0, 130, 180), Silla); En(new Vector3(60.2f, Techo, 40.2f), Quaternion.Euler(0, 65, 180), Cafetera); Tubos(m, true);
            // por el suelo: mesas volcadas, sillas del revés, pantallas azules y servidores
            En(new Vector3(54.2f, Y + 0.70f, 35.2f), Quaternion.Euler(0, 24, 180), x => Mesa(x, "bsod")); En(new Vector3(71.9f, Y + 0.45f, 48.2f), Quaternion.Euler(92, 200, 0), x => Mesa(x, "bsod")); En(new Vector3(56.3f, Y + 0.30f, 36.6f), Quaternion.Euler(100, 70, 0), Silla); En(new Vector3(70.4f, Y + 0.92f, 36.4f), Quaternion.Euler(0, 30, 176), Silla); En(new Vector3(61.0f, Y + 0.28f, 49.2f), Quaternion.Euler(80, -40, 20), Silla);
            En(new Vector3(55.8f, Y + 0.02f, 40.6f), Quaternion.Euler(0, 150, 0), x => Monitor(x, true)); En(new Vector3(70.0f, Y + 0.70f, 45.2f), Quaternion.Euler(0, 30, 180), x => Monitor(x, true)); En(new Vector3(66.8f, Y + 0.05f, 50.0f), Quaternion.Euler(-88, 20, 0), x => Monitor(x, true)); En(new Vector3(54.0f, Y + 0.05f, 50.6f), Quaternion.Euler(0, 215, 12), x => Monitor(x, true)); En(new Vector3(71.8f, Y + 0.03f, 33.9f), Quaternion.Euler(0, -30, 0), Cafetera);
            var az = new System.Random(5); float R(float a, float b) => a + (float)az.NextDouble() * (b - a);
            for (int i = 0; i < 11; i++) { float x = i % 2 == 0 ? R(52.4f, 57.6f) : R(68.4f, 73.4f), z = R(33.6f, 51.5f); En(new Vector3(x, Y + 0.10f + i % 3 * 0.02f, z), Quaternion.Euler(R(-9, 9), R(0, 360), R(-16, 16)), k => k.E(0).Caja(Vector3.zero, new Vector3(0.62f, 0.15f, 0.72f), new Color(0.27f, 0.30f, 0.34f), new Color(0.40f, 0.43f, 0.46f), true).E(19).Caja(new Vector3(0.22f, 0, 0.365f), new Vector3(0.04f, 0.04f, 0.02f), new Color(1, 0.2f, 0.12f))); }
            // baldosas del suelo técnico levantadas, con su agujero y los cables que salen
            foreach (var (x, z) in new[] { (54.6f, 45.8f), (57.6f, 34.4f), (69.4f, 40.2f), (72.8f, 50.6f), (60.4f, 46.0f), (67.2f, 47.6f) })
            {
                m.E(0).Piso(x - 0.32f, z - 0.32f, x + 0.32f, z + 0.32f, Y + 0.012f, new Color(0.05f, 0.06f, 0.07f)); En(new Vector3(x + 0.52f, Y + 0.17f, z + 0.12f), Quaternion.Euler(R(-12, 12), R(0, 90), 28), k => k.E(0).Caja(Vector3.zero, new Vector3(0.62f, 0.05f, 0.62f), new Color(0.72f, 0.75f, 0.76f), new Color(0.80f, 0.83f, 0.84f), true));
                for (int i = 0; i < 4; i++) { var p = new Vector3(x + R(-0.2f, 0.2f), Y, z + R(-0.2f, 0.2f)); var a = p + new Vector3(R(-0.3f, 0.3f), R(0.3f, 0.6f), R(-0.3f, 0.3f)); var b = p + new Vector3(R(-1.2f, 1.2f), 0.03f, R(-1.2f, 1.2f)); var c = i % 3 == 0 ? new Color(0.92f, 0.70f, 0.14f) : i % 3 == 1 ? new Color(0.18f, 0.48f, 0.82f) : new Color(0.24f, 0.66f, 0.34f); m.E(0).Barra(p, a, 0.035f, c).Barra(a, b, 0.035f, c); }
            }
            // papeles, cables colgando del techo y el charco de la fuga
            for (int i = 0; i < 70; i++) { float x = R(51.6f, 74.4f), z = R(32.6f, 52.8f); m.En(new Vector3(x, Y + 0.018f + i % 5 * 0.002f, z), R(0, 360)).E(0).Piso(-0.10f, -0.14f, 0.10f, 0.14f, 0, Color.white * R(0.82f, 0.97f)); } m.En(Vector3.zero, 0);
            for (int i = 0; i < 16; i++) { float x = R(52, 74), z = 35.5f + i % 4 * 5.4f; if (z > 53) z = 51.7f; if (x > 54 && x < 60 && z > 40 && z < 48) x += 6.5f; var p = new Vector3(x, Y + 7.15f, z); var c = i % 3 == 0 ? new Color(0.92f, 0.70f, 0.14f) : i % 3 == 1 ? new Color(0.18f, 0.48f, 0.82f) : Oscuro; for (int k = 0; k < 4; k++) { var q = p + new Vector3(R(-0.16f, 0.16f), -R(0.3f, 0.6f), R(-0.16f, 0.16f)); m.E(0).Barra(p, q, 0.04f, c); p = q; } }
            for (int i = 0; i < 26; i++) { float a = i * Mathf.PI * 2 / 26, b = (i + 1) * Mathf.PI * 2 / 26; float ra = 2.0f + 0.45f * Mathf.Sin(a * 3) + 0.25f * Mathf.Sin(a * 5 + 1), rb = 2.0f + 0.45f * Mathf.Sin(b * 3) + 0.25f * Mathf.Sin(b * 5 + 1); var c0 = Fuga + Vector3.up * 0.022f; m.E(Malla.Agua).Tri(c0, c0 + new Vector3(Mathf.Sin(a) * ra, 0, Mathf.Cos(a) * ra), c0 + new Vector3(Mathf.Sin(b) * rb, 0, Mathf.Cos(b) * rb), new Color(0.30f, 0.46f, 0.52f)); }
            mDesastre = m.Hacer("Desastre");

            // ---- y lo mismo recogido
            m = new Malla(); m.P(0); Tubos(m, false); En(new Vector3(70.4f, Y, 37.4f), Quaternion.Euler(0, 180, 0), x => Mesa(x, "v_9life")); En(new Vector3(70.4f, Y, 38.1f), Quaternion.Euler(0, 180, 0), Silla); En(new Vector3(54.6f, Y, 37.4f), Quaternion.Euler(0, 180, 0), x => Mesa(x, "v_9life")); En(new Vector3(54.6f, Y, 38.1f), Quaternion.Euler(0, 180, 0), Silla); En(new Vector3(69.6f, Y, 50.6f), Quaternion.Euler(0, 180, 0), Cafetera); En(new Vector3(70.7f, Y, 50.6f), Quaternion.Euler(0, 180, 0), Garrafa); mOrden = m.Hacer("Orden");

            // haz de las luces de alarma: dos abanicos que giran, blancos (el color lo pone cada una)
            var v = new List<Vector3>(); var co = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>(); foreach (int s in new[] { -1, 1 }) foreach (float g in new[] { -0.5f, 0.5f }) { int b = v.Count; v.Add(new Vector3(0, 0, 0)); v.Add(new Vector3(-1.5f * (g > 0 ? 1 : 0.2f), g * 1.5f - 0.9f, s * 5.4f)); v.Add(new Vector3(1.5f * (g > 0 ? 1 : 0.2f), g * 1.5f - 0.9f, s * 5.4f)); co.Add(new Color(1, 0.16f, 0.08f, 0.42f)); co.Add(Color.clear); co.Add(Color.clear); for (int i = 0; i < 3; i++) uv.Add(new Vector2(0.5f, 0.5f)); t.AddRange(new[] { b, b + 1, b + 2 }); }
            mGiro = new Mesh { name = "Haz de alarma" }; mGiro.SetVertices(v); mGiro.SetColors(co); mGiro.SetUVs(0, uv); mGiro.SetTriangles(t, 0); mGiro.RecalculateBounds();
        }

        // ================================================================ montar
        /// <summary>Un armario caído: su hueco de la fila, hacia dónde mira, cuánto se tumba y lo que se tuerce.</summary>
        struct Caido { public Vector3 b; public float giro, tumba, tuerce, sale, tarda; public Transform t; }
        static readonly Caido[] Racks =
        {
            new Caido { b = new Vector3(51.35f, Y, 40), giro = 90, tumba = 87, tuerce = 10, tarda = 0 }, new Caido { b = new Vector3(51.35f, Y, 44.8f), giro = 90, tumba = 64, tuerce = -14, tarda = 0.12f }, new Caido { b = new Vector3(74.65f, Y, 40), giro = -90, tumba = 27, tuerce = 0, tarda = 0.30f }, new Caido { b = new Vector3(74.65f, Y, 44.8f), giro = -90, tumba = 87, tuerce = -16, tarda = 0.08f },
            new Caido { b = new Vector3(59.3f, Y, 53.65f), giro = 180, tumba = 87, tuerce = 18, tarda = 0.20f }, new Caido { b = new Vector3(65.7f, Y, 53.65f), giro = 180, tumba = 74, tuerce = -24, tarda = 0.26f }, new Caido { b = new Vector3(72.1f, Y, 53.65f), giro = 180, tumba = 52, tuerce = 30, tarda = 0.16f },
        };
        Transform raiz; Renderer desastre, orden, servidor; Transform isla, silla, caja, extintor; readonly Transform[] giros = new Transform[4]; readonly Actor[] ellos = new Actor[5]; readonly Vector3[] apartado = new Vector3[5];
        bool mal, montado, cerca; float t = 99, tFix = -1, tHumo, tFuego, tChispa, tGota, tMira, tCrear; Furgo escena; int vez; Vector3 furgoTras;
        /// <summary>De 0 (todo patas arriba) a 1 (todo en su sitio).</summary>
        static readonly int[] BailesDe = { 5, 3, 9, 6 };

        public void Montar()
        {
            Quitar(); Mallas(); montado = true; raiz = new GameObject("Centro de datos").transform; raiz.position = Ciudad.Centro; mal = false; t = 99; tFix = -1; escena = null; vez = 0;
            desastre = Malla.Copia(mDesastre, raiz, Vector3.zero, Quaternion.identity); orden = Malla.Copia(mOrden, raiz, Vector3.zero, Quaternion.identity); desastre.enabled = false;
            for (int i = 0; i < Racks.Length; i++) { Racks[i].t = Malla.Copia(mRack, raiz, Vector3.zero, Quaternion.identity).transform; } Malla.Copia(mPrincipal, raiz, Principal, Quaternion.Euler(0, 180, 0)); servidor = Malla.Copia(mServidor, raiz, HuecoServidor(1), Quaternion.Euler(0, 180, 0)); Malla.Pintar(servidor, Azul);
            isla = Malla.Copia(mIsla, raiz, Isla, Quaternion.identity).transform; silla = Malla.Copia(mSilla, isla, new Vector3(-0.05f, 0, -0.52f), Quaternion.identity).transform; lamparita = new GameObject("Luz de la pantalla").AddComponent<Light>(); lamparita.transform.SetParent(isla, false); lamparita.transform.localPosition = new Vector3(-0.75f, 1.55f, 0.75f); lamparita.type = LightType.Point; lamparita.range = 3.4f; lamparita.intensity = 1.25f; lamparita.color = new Color(1f, 0.94f, 0.84f); lamparita.renderMode = LightRenderMode.ForcePixel; lamparita.enabled = false; ojos = 0;
            caja = Malla.Copia(mServidor, raiz, Vector3.zero, Quaternion.identity).transform; caja.gameObject.SetActive(false); extintor = Malla.Copia(mExtintor, raiz, Vector3.zero, Quaternion.identity).transform; extintor.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++) { var g = new GameObject("Alarma"); g.transform.SetParent(raiz, false); g.transform.localPosition = new Vector3(i % 2 == 0 ? 53.2f : 72.8f, Y + 5.2f, i < 2 ? 35 : 51); g.AddComponent<MeshFilter>().sharedMesh = mGiro; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Efectos.Suma; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; giros[i] = g.transform; g.SetActive(false); }
            for (int i = 0; i < Racks.Length; i++) Tumbar(i, 1); Macizos(); Ciudad.Caos(0);
        }
        public void Quitar()
        {
            escena = null; tFix = -1; montado = false; if (ojos > 0) Ciudad.Interior(0, 1); ojos = 0; for (int i = 0; i < 5; i++) { ellos[i]?.Quitar(); ellos[i] = null; } if (raiz) Destroy(raiz.gameObject); raiz = null; if (Ciudad.Instancia) Ciudad.Instancia.sueltos.Clear(); Ciudad.Caos(0);
        }
        static readonly Color Azul = new Color(0.30f, 0.85f, 1f), Luz = new Color(1f, 0.25f, 0.15f);
        static Vector3 HuecoServidor(float dentro) => Principal + new Vector3(0, 1.22f, Mathf.Lerp(-1.15f, -0.06f, dentro));
        /// <summary>Coloca un armario: 1 de pie en su hueco, 0 por el suelo. Gira sobre el canto de delante.</summary>
        void Tumbar(int i, float pie)
        {
            var r = Racks[i]; var q = Quaternion.Euler(0, r.giro + r.tuerce * Mathf.Clamp01(1 - pie), 0); float a = r.tumba * (1 - pie); if (i == 2 && pie <= 0) a += 2.2f * Mathf.Sin(Time.time * 2.3f) + 0.7f * Mathf.Sin(Time.time * 17); var canto = r.b + Quaternion.Euler(0, r.giro, 0) * new Vector3(0, 0, 0.47f); var g = q * Quaternion.Euler(a, 0, 0);
            r.t.localPosition = canto + Vector3.up * (0.02f + 0.03f * Mathf.Clamp01(1 - pie)) + g * new Vector3(0, 0, -0.47f); r.t.localRotation = g;
        }
        /// <summary>Con lo que choca la furgoneta: los armarios tumbados y el principal.</summary>
        void Macizos()
        {
            var l = Ciudad.Instancia.sueltos; l.Clear(); void Uno(Vector2 c, Vector2 m, float giro, float alto) { float a = giro * Mathf.Deg2Rad; l.Add(new Ciudad.Solido { c = c, m = m, d = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)), y0 = 0, y1 = alto }); } Uno(new Vector2(Principal.x, Principal.z), new Vector2(0.5f, 0.6f), 0, 3);
            if (mal) { for (int i = 0; i < Racks.Length; i++) { var r = Racks[i]; if (i == 2) continue; float largo = 2.7f * Mathf.Sin(r.tumba * Mathf.Deg2Rad); var f = Quaternion.Euler(0, r.giro + r.tuerce, 0) * Vector3.forward; var c = r.b + Quaternion.Euler(0, r.giro, 0) * new Vector3(0, 0, 0.47f) + f * largo / 2; Uno(new Vector2(c.x, c.z), new Vector2(0.4f, largo / 2), r.giro + r.tuerce, 1.6f); } Uno(new Vector2(54.2f, 35.2f), new Vector2(0.8f, 0.4f), 24, 1); Uno(new Vector2(71.9f, 48.2f), new Vector2(0.8f, 0.4f), 200, 1); }
            else foreach (var p in new[] { new Vector2(70.4f, 37.4f), new Vector2(54.6f, 37.4f), new Vector2(70.1f, 50.6f), new Vector2(Isla.x, Isla.z) }) Uno(p, new Vector2(0.9f, 0.5f), 0, 1.2f);
        }

        /// <summary>Ya está aquí el servidor. Quien lo trae ve la escena; los demás, cómo se levanta todo.</summary>
        public void Arreglado(Furgo f)
        {
            if (!montado) return; tFix = 0; furgoTras = f ? Ciudad.ALocal(f.transform.position) : new Vector3(63, Y, 40.5f); if (f && f.Mia) escena = f;
        }

        // ================================================================ cada fotograma
        void Update()
        {
            if (!montado || !raiz || !Ciudad.Instancia) return; var re = Reparto.Instancia; float dt = Time.deltaTime; t += dt; var gp = GestorPartida.Instancia; if (escena && gp && gp.Fase != GestorPartida.Estado.Jugando && gp.Fase != GestorPartida.Estado.Pausa) escena = null;
            if (tFix >= 0) { float a = tFix; tFix += dt; Ritmo(a, tFix); if (tFix >= Dura) { Fin(); tFix = -1; } } else if (re && re.CentroCaido != mal) Cambia(re.CentroCaido);
            float d = 1e9f; var c = new Vector3(63, Y, 43); foreach (var f in Furgo.Todas) if (f && (f.Mia || f.DeCine)) d = Mathf.Min(d, (f.pos - c).sqrMagnitude); if (Mira) d = 0; bool ve = d < 82 * 82; if (ve != cerca || raiz.gameObject.activeSelf != ve) { cerca = ve; raiz.gameObject.SetActive(ve); }
            float orden = Orden; Ciudad.Caos(1 - Mathf.Clamp01(orden)); lamparita.enabled = escena && tFix >= 0 && tFix < Corte;
            if (escena && escena.j == Jugador.Local && tFix > 1 && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) Saltar();
            bool mia = false; foreach (var f in Furgo.Todas) if (f && f.Mia && f.pos.x > 50 && f.pos.x < 76 && f.pos.z > 30.5f && f.pos.z < 55) mia = true; float o1 = Mathf.MoveTowards(ojos, mia || Mira ? 1 : 0, dt * 2.2f); if (o1 > 0 || ojos > 0) Ciudad.Interior(o1, Mathf.Clamp01(orden)); ojos = o1;
            if (mal || tFix >= 0 && tFix < Arranca)
            {
                // la columna de humo se ve desde toda la ciudad
                if ((tHumo -= dt) <= 0) { tHumo = 0.13f; for (int i = 0; i < 2; i++) Efectos.Humo(Ciudad.AlMundo(new Vector3(i == 0 ? 57 : 69.5f, Y + 8.2f, 46)), new Vector3(0.9f, 5.2f, 0.4f), 1, new Color(0.13f, 0.13f, 0.14f, 0.62f), 3.6f, 5.2f); }
            }
            if (!ve) return; Pinta(orden, dt, d);
        }
        /// <summary>Para las fotos: que se monte entero aunque no haya nadie cerca.</summary>
        public static bool Mira;
        /// <summary>De 0 (patas arriba) a 1 (en su sitio), con todo lo que tarda en cambiar.</summary>
        float Orden => mal ? 1 - Mathf.Clamp01(t / 1.4f) : Mathf.Clamp01(t / 1.6f);
        void Cambia(bool a)
        {
            mal = a; t = 0; vez += a ? 1 : 0; if (raiz) { desastre.enabled = a; orden.enabled = !a; foreach (var g in giros) g.gameObject.SetActive(a); Macizos(); } if (cerca) { for (int i = 0; i < 14; i++) Efectos.Polvo(Ciudad.AlMundo(new Vector3(Random.Range(52f, 74f), Y + 0.4f, Random.Range(34f, 52f))), Vector3.up, 3, new Color(0.7f, 0.7f, 0.68f, 0.5f), 2.2f, 1.1f); }
        }
        /// <summary>Lo que pasa en cada segundo de la escena.</summary>
        void Ritmo(float a, float b)
        {
            bool En(float s) => a < s && b >= s; var hueco = Ciudad.AlMundo(HuecoServidor(1) + Vector3.back * 0.5f);
            if (En(Corte) && escena) { escena.Colocar(new Vector3(63, Y, 39.8f), 180); furgoTras = escena.pos; }
            if (En(Corte + 0.97f)) { Suena(GestorSonido.Sonido.Clonc, hueco); Efectos.Chispas(hueco, Vector3.back * 3 + Vector3.up * 2, 40, 1.3f); Efectos.Destello(hueco, 5, new Color(0.5f, 0.9f, 1f), 0.25f); if (escena) escena.Agita(0.5f); }
            if (En(Arranca)) { Cambia(false); Suena(GestorSonido.Sonido.PowerUp, hueco); if (cerca) { for (int i = 0; i < 6; i++) Efectos.Papeles(Ciudad.AlMundo(new Vector3(55 + i * 3.2f, Y + 1, 44 + i % 2 * 4)), Vector3.up * 4, 10); } }
            for (int i = 0; i < 4; i++) if (En(Arranca + 0.42f + i * 0.13f)) { Suena(GestorSonido.Sonido.Golpe, Ciudad.AlMundo(Racks[i * 2 % 7].b)); if (escena) escena.Agita(0.3f); }
            if (En(Arranca + Cae)) { var p = Ciudad.AlMundo(Isla); Suena(GestorSonido.Sonido.Bum, p); for (int i = 0; i < 14; i++) { var d = Quaternion.Euler(0, i * 25.7f, 0) * Vector3.forward; Efectos.Polvo(p + d * 1.1f + Vector3.up * 0.1f, d * 3.4f, 2, new Color(0.75f, 0.75f, 0.72f, 0.34f), 1.1f, 0.6f); } if (escena) escena.Agita(0.9f); }
            if (En(Arranca + 1.25f)) { Suena(GestorSonido.Sonido.Logro, hueco); for (int i = 0; i < 5; i++) Efectos.Chispas(Ciudad.AlMundo(new Vector3(56 + i * 3.5f, Y + 5.4f, 47)), Vector3.down, 22, 0.8f); }
        }
        const float Cae = 1.02f;
        static void Suena(GestorSonido.Sonido s, Vector3 p) => GestorSonido.Instancia?.TocarLocal(s, p);
        /// <summary>Quien la está viendo se la salta; en la sala todo sigue pasando igual.</summary>
        void Saltar() { var f = escena; if (tFix < Corte) { f.Colocar(new Vector3(63, Y, 39.8f), 180); furgoTras = f.pos; } escena = null; if (f.j) f.j.CortarCamaraFurgo(); }
        void Fin() { var f = escena; escena = null; if (f && f.j && f.j.camara) f.j.CamaraFurgoDesde(f.j.camara.transform, f.j.camara.fieldOfView); }

        void Pinta(float orden, float dt, float d2)
        {
            // los armarios: se levantan uno detrás de otro, con rebote
            for (int i = 0; i < Racks.Length; i++) { float k = mal ? 1 - Mathf.Pow(Mathf.Clamp01((t - Racks[i].tarda) / 0.55f), 2.2f) : Actor.Curva(Mathf.Clamp01((t - Racks[i].tarda) / 0.8f), Actor.Paso.Rebota); if (t > 3) k = mal ? 0 : 1; Tumbar(i, k); }
            float mete = tFix < 0 ? (mal ? 0 : 1) : Mathf.Clamp01((tFix - Corte - 0.77f) / 0.2f); servidor.enabled = mete > 0 || !mal && tFix < 0; servidor.transform.localPosition = HuecoServidor(mete); Malla.Pintar(servidor, tFix < 0 && !mal || tFix > Corte + 0.97f ? Azul : new Color(0.3f, 0.3f, 0.32f));
            // la isla: del techo al suelo dando media vuelta en el aire
            float cae = Subida; isla.localPosition = new Vector3(Isla.x, Mathf.Lerp(Isla.y, Techo, cae), Isla.z); isla.localRotation = Quaternion.Euler(0, 0, 180 * Mathf.SmoothStep(0, 1, cae * 1.15f - 0.05f)) * Quaternion.Euler(0, 200, 0);
            foreach (var g in giros) if (g.gameObject.activeSelf) g.Rotate(0, 260 * dt, 0, Space.World);
            if (!mal && !(tFix >= 0 && tFix < Arranca) || d2 > 60 * 60) return;
            if ((tFuego -= dt) <= 0) { tFuego = 0.05f; Efectos.Fuego(Ciudad.AlMundo(new Vector3(53.3f, Y + 0.85f, 40)), 0.5f, 2, 1.1f); Efectos.Fuego(Ciudad.AlMundo(new Vector3(59.2f, Y + 0.85f, 51.6f)), 0.45f, 2, 1.2f); Efectos.Fuego(Ciudad.AlMundo(new Vector3(71.9f, Y + 0.9f, 48.2f)), 0.3f, 1, 0.8f); if (Random.value < 0.4f) Efectos.Humo(Ciudad.AlMundo(new Vector3(Random.value < 0.5f ? 53.4f : 59.3f, Y + 2.1f, Random.value < 0.5f ? 40 : 51.5f)), Vector3.up * 1.8f, 1, new Color(0.14f, 0.14f, 0.15f, 0.42f), 1.6f, 1.8f); }
            if ((tGota -= dt) <= 0) { tGota = 0.04f; Efectos.Gotas(Ciudad.AlMundo(Fuga + Vector3.up * 6.4f), Vector3.down * 2, 3, 0.35f); if (Random.value < 0.5f) Efectos.Gotas(Ciudad.AlMundo(Fuga + Vector3.up * 0.1f), Vector3.up * 1.6f, 2, 1.1f); }
            if ((tChispa -= dt) <= 0) { tChispa = Random.Range(0.12f, 0.5f); var p = Random.value < 0.6f ? new Vector3(Random.Range(53f, 73f), Y + Random.Range(4.9f, 6.2f), 35.5f + Random.Range(0, 4) * 5.4f) : Racks[Random.Range(0, 7)].b + new Vector3(0, 1.4f, -1); p = Ciudad.AlMundo(p); Efectos.Chispas(p, Vector3.down, Random.Range(10, 26)); Efectos.Destello(p, 1.6f, new Color(0.6f, 0.8f, 1f)); if (d2 < 26 * 26 && Random.value < 0.5f) Suena(GestorSonido.Sonido.Chispa, p); }
        }
        /// <summary>Lo alta que está la isla: 1 en el techo. Al arreglarse cae a plomo; al estropearse sube flotando.</summary>
        float Subida { get { if (mal) return Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.3f) / 1.5f)); float s = t - 0.28f, k = Mathf.Max(0, 1 - s * s / ((Cae - 0.28f) * (Cae - 0.28f))); if (s < 0) return 1; float r = t - Cae; if (r > 0 && r < 0.36f) return 0.035f * Mathf.Sin(r / 0.36f * Mathf.PI); return t > Cae ? 0 : k; } }

        // ================================================================ los cinco
        static Vector4 W(float x, float y, float z, float w = 1) => new Vector4(x, y, z, w);
        static float Ruido(float s, float f = 0) => Mathf.PerlinNoise(s, f * 7.31f + 0.5f) * 2 - 1;
        /// <summary>Se aparta de las furgonetas.</summary>
        Vector3 Hueco(int i, Vector3 p, float dt)
        {
            var mejor = Vector3.zero; foreach (var f in Furgo.Todas) { if (!f || f.pos.y > 1) continue; var v = new Vector2(p.x, p.z) + new Vector2(apartado[i].x, apartado[i].z) - f.Plano; float a = Vector2.Dot(v, f.Frente), l = Vector2.Dot(v, new Vector2(f.Frente.y, -f.Frente.x)); if (Mathf.Abs(a) < 3.0f && Mathf.Abs(l) < 1.9f) { var lado = new Vector2(f.Frente.y, -f.Frente.x) * (l >= 0 ? 1 : -1); mejor = new Vector3(lado.x, 0, lado.y) * (1.9f - Mathf.Abs(l) + 0.5f); } }
            apartado[i] = mejor != Vector3.zero ? Vector3.ClampMagnitude(apartado[i] + mejor * Mathf.Min(1, dt * 14), 3) : Vector3.Lerp(apartado[i], Vector3.zero, dt * 0.8f); return p + apartado[i];
        }
        bool Crear(int i) { if (ellos[i] != null) return true; if (tCrear > 0) return false; tCrear = 0.04f; ellos[i] = new Actor(i, raiz, ColorJugador.Colores[(i * 2 + 1) % ColorJugador.Colores.Length], true); return true; }

        void LateUpdate()
        {
            if (!montado || !raiz || !cerca) return; float dt = Time.deltaTime, s = Time.time; tCrear -= dt; float d2 = 1e9f; foreach (var f in Furgo.Todas) if (f && (f.Mia || f.DeCine)) d2 = Mathf.Min(d2, (f.pos - new Vector3(63, Y, 43)).sqrMagnitude);
            bool hay = Mira || escena || d2 < 62 * 62 && (mal || tFix >= 0 || t < 14); if (!hay) { for (int i = 0; i < 5; i++) if (ellos[i] != null) ellos[i].Visible = false; extintor.gameObject.SetActive(false); caja.gameObject.SetActive(false); return; }
            for (int i = 0; i < 5; i++) if (!Crear(i)) return; else ellos[i].Visible = true;
            bool caos = mal || tFix >= 0 && tFix < Arranca; float bien = caos ? -1 : t; var W0 = Ciudad.Centro; extintor.gameObject.SetActive(caos);

            // ---- Raúl: en su mesa, esté donde esté la mesa
            {
                var r = ellos[Personajes.Raul]; var q = isla.rotation; r.Gesto("Moverse"); r.a.SetFloat("Velocidad", 0); float a = s * 12, b = s * 12 + 0.5f; int ia = Mathf.FloorToInt(a), ib = Mathf.FloorToInt(b);
                var p = new Postura { y = 0.475f - r.AltoCadera, pi = W(-0.13f, 0.02f, 0.30f), pd = W(0.13f, 0.02f, 0.27f), pecho = 11, cabX = -2, cabY = 10 * Ruido(s * 0.9f), giro = 3 * Ruido(s * 1.3f, 5), mi = W(-0.09f + 0.05f * Ruido(ia * 0.73f, 1), 0.715f + 0.03f * Mathf.Abs(Mathf.Sin(a * Mathf.PI)), 0.46f), md = W(0.09f + 0.05f * Ruido(ib * 0.67f, 4), 0.715f + 0.03f * Mathf.Abs(Mathf.Sin(b * Mathf.PI)), 0.46f) };
                var manos = p; manos.mi = W(-0.34f, 1.36f, 0.06f); manos.md = W(0.34f, 1.36f, 0.06f); manos.ci = new Vector3(-0.8f, -0.1f, 0); manos.cd = new Vector3(0.8f, -0.1f, 0); manos.pecho = -8; manos.cabX = -10; manos.cabY = 0;
                if (tFix >= 0 && tFix < Arranca) { float k = Mathf.SmoothStep(0, 1, (tFix - 0.95f) / 0.3f) * (1 - Mathf.SmoothStep(0, 1, (tFix - Corte + 0.1f) / 0.25f)), v = Vuelta(tFix); var mira = p; mira.cabY = Mathf.Lerp(-38, -25, v); mira.cabX = Mathf.Lerp(4, -13, v); mira.giro = Mathf.Lerp(-14, -9, v); mira.mi = W(-0.50f, 1.02f, 0.16f); mira.md = W(0.50f, 1.02f, 0.16f); mira.ci = new Vector3(-0.5f, -0.8f, -0.1f); mira.cd = new Vector3(0.5f, -0.8f, -0.1f); p = Postura.Entre(p, mira, k); }   // se fija en la cámara y se encoge de hombros
                if (bien >= 0) p = bien < Cae ? Postura.Entre(p, manos, Mathf.Clamp01(bien * 4)) : bien < Cae + 0.3f ? new Postura { y = 0.30f - r.AltoCadera, pi = p.pi, pd = p.pd, pecho = 34, cabX = 24, mi = W(-0.2f, 0.72f, 0.4f), md = W(0.2f, 0.72f, 0.4f) } : bien < 5 ? Postura.Entre(p, Alza(p, s), 1) : p;
                r.Poner(isla.TransformPoint(new Vector3(-0.05f, 0, -0.50f)), q, p);
            }
            // ---- Albert: aguantando el armario que se cae
            {
                var r = ellos[Personajes.Albert]; if (caos)
                {
                    r.Gesto("Moverse"); r.a.SetFloat("Velocidad", 0); var ar = Racks[2].t; float y = 1.18f; Vector3 M(float x) { var p = ar.TransformPoint(new Vector3(x, 1.34f, 0.47f)); return p; } var pies = W0 + new Vector3(73.08f, Y, 40f); var giro = Quaternion.Euler(0, 90, 0); Vector4 L(Vector3 w) { var v = Quaternion.Inverse(giro) * (w - pies); return W(v.x, v.y, v.z); } float tem = 0.012f * Mathf.Sin(s * 31), can = 4 * Mathf.Sin(s * 2.3f);
                    r.Poner(pies, giro, new Postura { x = tem, y = -0.10f, z = -0.10f, cuerpoX = 17 + can * 0.5f, pecho = 6, cabX = -16 + can, cabY = 24 * Mathf.Sin(s * 0.8f), cabZ = 6 * Ruido(s * 3), pi = W(-0.15f, 0, 0.16f), pd = W(0.15f, 0, -0.46f), mi = L(M(0.17f)), md = L(M(-0.17f)), ci = new Vector3(-0.7f, -0.35f, 0), cd = new Vector3(0.7f, -0.35f, 0) }); _ = y;
                    if (Random.value < dt * 5 && d2 < 30 * 30) Efectos.Gotas(r.cabeza.position + Vector3.up * 0.25f, new Vector3(Random.Range(-1f, 1f), 1.5f, Random.Range(-1f, 1f)), 1, 0.3f);
                }
                else Contento(r, W0 + new Vector3(72.2f, Y, 40.4f), 250, bien, 1);
            }
            // ---- Artem: al fuego con el extintor
            {
                var r = ellos[Personajes.Lisboa]; var pies = Hueco(2, new Vector3(56.4f, Y, 41.2f), dt) + W0; if (caos)
                {
                    r.Gesto("Moverse"); r.a.SetFloat("Velocidad", 0); float barre = Mathf.Sin(s * 1.9f) * 16; var giro = Quaternion.Euler(0, 250 + barre, 0); r.Poner(pies, giro, new Postura { y = -0.05f, z = 0.02f * Mathf.Sin(s * 26), pecho = 6, cabX = 4, giro = -8, pi = W(-0.13f, 0, 0.18f), pd = W(0.14f, 0, -0.16f), mi = W(-0.06f, 0.90f, 0.40f), md = W(0.13f, 0.98f, 0.18f), ci = new Vector3(-0.6f, -0.5f, 0), cd = new Vector3(0.7f, -0.3f, -0.3f) });
                    var b = giro * Vector3.forward; extintor.SetPositionAndRotation(pies + giro * new Vector3(0.10f, 0.80f, 0.20f), giro); if ((tMira -= dt) <= 0) { tMira = 0.035f; Efectos.Polvo(pies + giro * new Vector3(0.10f, 0.86f, 0.52f), b * 6.5f + Vector3.down * 0.6f, 2, new Color(0.96f, 0.97f, 1f, 0.55f), 0.8f, 0.8f); }
                }
                else Contento(r, pies, 160, bien, 2);
            }
            // ---- Clemente: en círculos con las manos en la cabeza; cuando llega el servidor, lo enchufa
            {
                var r = ellos[Personajes.Clemente]; caja.gameObject.SetActive(tFix > Corte && tFix < Corte + 0.81f);
                if (caos && (tFix < 0 || tFix < Corte)) { float g = s * 2.5f; var c = new Vector3(63, Y, 47.4f); var p = Hueco(3, c + new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)) * 1.75f, dt) + W0; float yaw = -g * Mathf.Rad2Deg; r.Anda(1); r.Poner(p, yaw, new Postura { cuerpoX = 9, cuerpoZ = -7, cabX = -8, cabY = 26 * Mathf.Sin(s * 5), mi = W(-0.15f, 1.30f, 0.04f), md = W(0.15f, 1.30f, 0.04f), ci = new Vector3(-1, 0.1f, 0.1f), cd = new Vector3(1, 0.1f, 0.1f) }); }
                else if (caos)
                {
                    float k = Mathf.SmoothStep(0, 1, (tFix - Corte) / 0.72f), e = Mathf.Clamp01((tFix - Corte - 0.75f) / 0.22f); var p = W0 + new Vector3(63, Y, Mathf.Lerp(46.4f, 49.62f, k)); bool corre = k < 0.97f; if (corre) r.Anda(1, true); else { r.Gesto("Moverse"); r.a.SetFloat("Velocidad", 0); } var pos = new Postura { cuerpoX = corre ? 12 : 5 + 14 * e, z = 0.12f * e, y = -0.03f, mi = W(-0.30f, 1.10f, 0.42f + 0.22f * e), md = W(0.30f, 1.10f, 0.42f + 0.22f * e), ci = new Vector3(-0.7f, -0.6f, 0), cd = new Vector3(0.7f, -0.6f, 0) }; if (!corre) { pos.pi = W(-0.14f, 0, 0.18f); pos.pd = W(0.14f, 0, -0.26f); }
                    r.Poner(p, 0, pos); caja.SetPositionAndRotation(p + new Vector3(0, 1.20f, 0.62f + 0.1f * e), Quaternion.identity);
                }
                else Contento(r, W0 + new Vector3(62.2f, Y, 48.9f), 185, bien, 3);
            }
            // ---- Joan Ramon: a lo suyo
            {
                var r = ellos[Personajes.JoanRamon]; var p = Hueco(4, new Vector3(68.6f, Y, 45.6f), dt); r.t.SetPositionAndRotation(p + W0, Quaternion.Euler(0, 205 + 12 * Mathf.Sin(s * 0.5f), 0)); bool duda = bien >= 0 && bien < 3.6f; r.Gesto(duda ? "Moverse" : Bailes.Estado(BailesDe[vez % BailesDe.Length])); r.a.SetFloat("Velocidad", 0);
                if (duda) { float q = Mathf.SmoothStep(0, 1, (bien - 2.35f) / 0.28f); var no = Postura.Planta(0.13f); no.mi = W(-0.22f, 0.80f, 0.10f); no.md = W(0.22f, 0.80f, 0.10f); no.cabY = 34 * Mathf.Sin(bien * 4.2f) * (1 - q); var hombros = no; hombros.mi = W(-0.40f, 0.97f, 0.27f); hombros.md = W(0.40f, 0.97f, 0.27f); hombros.ci = new Vector3(-0.35f, -0.9f, -0.25f); hombros.cd = new Vector3(0.35f, -0.9f, -0.25f); hombros.cabZ = 9; hombros.cabX = -4; r.Poner(p + W0, 156, Postura.Entre(no, hombros, q)); r.Palmas(125 * q); }
            }
        }
        static Postura Alza(Postura p, float s) { float k = Mathf.Abs(Mathf.Sin(s * 7)); p.mi = W(-0.26f, 1.20f + 0.18f * k, 0.12f); p.md = W(0.26f, 1.20f + 0.18f * k, 0.12f); p.ci = new Vector3(-0.8f, -0.2f, 0); p.cd = new Vector3(0.8f, -0.2f, 0); p.pecho = -4; p.cabX = -12; p.cabY = 12 * Mathf.Sin(s * 3); return p; }
        static void Contento(Actor r, Vector3 p, float yaw, float s, int i) { r.t.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); r.a.SetFloat("Velocidad", 0); r.a.SetBool("Llevando", false); r.Gesto(s < 0.75f ? "Moverse" : s < 6 + i * 0.3f ? "Celebrar" : "Moverse", 0.15f, i * 0.21f); }

        // ================================================================ la escena
        /// <summary>De 0 a 1: la cámara se separa de Raúl mientras da la vuelta.</summary>
        static float Vuelta(float s) => Actor.Curva(Mathf.InverseLerp(0.85f, 1.65f, s), Actor.Paso.Suave);
        /// <summary>Un plano: dónde está la cámara, a qué mira, cuánto abarca y cuánto está girada.</summary>
        public void Camara(Camera c, Jugador j)
        {
            float s = tFix; Vector3 p, m; float fov, gira = 0; var W0 = Ciudad.Centro;
            if (s < Corte)
            {
                // Raúl, del derecho... hasta que la cámara da la vuelta y resulta que está en el techo
                float k = Vuelta(s), z = Mathf.Lerp(0.86f, 0.70f, Mathf.Clamp01(s / 0.85f)), r = Mathf.Clamp01((s - 1.6f) / (Corte - 1.6f)); var cerca = isla.TransformPoint(new Vector3(-1.45f, 1.22f, z)); var lejos = Ciudad.AlMundo(new Vector3(55.4f, Y + 4.2f - 0.1f * r, 41.4f - 0.5f * r)); p = Vector3.Lerp(cerca, lejos, k); m = Vector3.Lerp(isla.TransformPoint(new Vector3(-0.02f, 1.02f, -0.34f)), Ciudad.AlMundo(new Vector3(57.9f, Y + 5.35f, 48.2f)), k); fov = Mathf.Lerp(38, 50, k); gira = 180 * (1 - k);
            }
            else if (s < Arranca - 0.12f) { float u = s - Corte, k = u / 1.3f; p = W0 + new Vector3(Mathf.Lerp(65.5f, 65.1f, k), Y + 1.5f, Mathf.Lerp(48.2f, 48.9f, k)); m = W0 + new Vector3(Mathf.Lerp(62.9f, 63, k), Y + 1.12f, Mathf.Lerp(48.9f, 50.3f, k)); fov = Mathf.Lerp(46, 40, k); gira = -3; if (u > 0.97f) { float q = Mathf.Exp(-(u - 0.97f) * 9); p += new Vector3(Ruido(s * 24), Ruido(s * 24, 3), 0) * 0.10f * q * (Opciones.SinSacudidas ? 0 : 1); } }
            else if (s < Arranca + Cae + 0.95f)
            {
                // vuelve la corriente: la mesa se acuerda de que hay gravedad
                float u = s - Arranca, k = Mathf.Clamp01((u + 0.12f) / (Cae + 0.12f)); p = W0 + new Vector3(Mathf.Lerp(55.6f, 58.95f, Mathf.SmoothStep(0, 1, k * 1.1f - 0.1f)), Y + 1.30f + 4.1f * Subida, Mathf.Lerp(44.4f, 45.0f, k)); m = W0 + new Vector3(Isla.x + 0.12f, Mathf.Max(Y + 0.95f, isla.localPosition.y - 0.75f * Subida + 0.8f * (1 - Subida)), Isla.z + 0.15f); fov = u < Cae ? Mathf.Lerp(50, 54, k) : Mathf.Lerp(54, 41, Mathf.SmoothStep(0, 1, (u - Cae) / 0.9f)); gira = Mathf.Lerp(6, -2, k);
                float q = Mathf.Max(0, u - Cae); if (u > Cae && !Opciones.SinSacudidas) p += new Vector3(Ruido(s * 24), Ruido(s * 24, 3), 0) * 0.36f * Mathf.Exp(-q * 7);
            }
            else { float k = Mathf.Clamp01((s - Arranca - Cae - 0.95f) / (Dura - Arranca - Cae - 0.95f)); p = W0 + new Vector3(Mathf.Lerp(69.75f, 69.55f, k), Y + 1.42f, Mathf.Lerp(43.0f, 43.4f, k)); m = W0 + new Vector3(68.25f, Y + 1.16f, 45.8f); fov = Mathf.Lerp(47, 43, k); gira = 2; }
            c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(m - p) * Quaternion.Euler(0, 0, gira)); c.fieldOfView = fov;
        }
    }
}
