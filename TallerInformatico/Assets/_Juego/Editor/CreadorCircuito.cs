#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TallerInformatico.Editor
{
    /// <summary>
    /// El mapa del contrarreloj: un circuito alrededor de los boxes. En el centro, la plaza de salida con las piezas al norte y las
    /// máquinas al sur; los racks, en cuatro boxes que dan a la pista, y la red y el clima en las paredes de los lados.
    /// Mide 22 x 16 m y ocupa el mismo sitio que el taller: nunca están los dos encendidos (ver Mapas).
    /// </summary>
    public static partial class CreadorEscena
    {
        const float CircuitoX = 11f, CircuitoZ = 8f;

        static GameObject Circuito(ObjetoDef[] piezas, ObjetoDef extintor, ProcesoDef clonar, ProcesoDef grabar, ProcesoDef crimpar)
        {
            var raiz = new GameObject("Circuito");
            var t = raiz.transform;
            Vector3 N = Vector3.forward, S = Vector3.back, E = Vector3.right, O = Vector3.left;
            Color blanco = new Color(0.93f, 0.93f, 0.9f), amarillo = new Color(0.97f, 0.74f, 0.1f), goma = new Color(0.05f, 0.05f, 0.055f), acero = new Color(0.2f, 0.22f, 0.25f), naranja = new Color(0.93f, 0.38f, 0.1f);

            // ================= suelo =================
            var suelo = new GameObject("Suelo").transform; suelo.SetParent(t, false);
            var col = suelo.gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(44, 0.1f, 32); col.center = new Vector3(0, -0.05f, 0);
            float capa = 0.001f;   // cada plano, un pelo por encima del anterior
            GameObject Plano(string nombre, float x, float z, float ancho, float fondo, string textura, Color tinte, float metros, float brillo = 0.25f, float giro = 0, float metrosY = 0)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = "Suelo " + nombre;
                go.transform.SetParent(suelo, false);
                go.transform.localPosition = new Vector3(x, capa, z); capa += 0.0008f;
                go.transform.localRotation = Quaternion.Euler(90, giro, 0);
                go.transform.localScale = new Vector3(ancho, fondo, 1);
                var m = Mat("Circuito " + nombre, tinte);
                m.mainTexture = textura == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{Escenario}/Texturas/{textura}.png");
                m.mainTextureScale = new Vector2(ancho / metros, fondo / (metrosY > 0 ? metrosY : metros));
                m.SetFloat("_Glossiness", brillo); m.SetFloat("_Metallic", 0);
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return go;
            }
            Plano("fuera", 0, 0, 44, 32, "T_Suelo_Hormigon", new Color(0.2f, 0.22f, 0.26f), 3f, 0.1f);
            Plano("boxes", 0, 0, 22, 16, "T_Suelo_Pulido", new Color(0.86f, 0.89f, 0.94f), 3f, 0.35f);
            // la pista: una vuelta alrededor de los boxes (de dentro a fuera, lo que mide el carril)
            const float px = 8.35f, pzN = 4.85f, pzS = -4.95f, carril = 1.5f;
            Color asfalto = new Color(0.36f, 0.37f, 0.41f);
            float zN = pzN + carril / 2, zS = pzS - carril / 2, largoX = 2 * (px + carril), largoZ = pzN - pzS;
            Plano("pista norte", 0, zN, largoX, carril, "T_Suelo_Hormigon", asfalto, 3f, 0.15f);
            Plano("pista sur", 0, zS, largoX, carril, "T_Suelo_Hormigon", asfalto, 3f, 0.15f);
            foreach (int l in new[] { -1, 1 }) Plano("pista lado", l * (px + carril / 2), (pzN + pzS) / 2, carril, largoZ, "T_Suelo_Hormigon", asfalto, 3f, 0.15f);
            // bordillos rojos y blancos, por dentro y por fuera
            const float bordillo = 0.17f;
            foreach (var (z, largo) in new[] { (pzN + carril, largoX), (pzS - carril, largoX), (pzN, 2 * px), (pzS, 2 * px) }) Plano("bordillo largo " + largo.ToString("0"), 0, z, largo, bordillo, "T_Piano", Color.white, 1.2f, 0.3f, 0, bordillo);
            foreach (int l in new[] { -1, 1 })
            {
                Plano("bordillo lado fuera", l * (px + carril), (pzN + pzS) / 2, largoZ + 2 * carril, bordillo, "T_Piano", Color.white, 1.2f, 0.3f, 90, bordillo);
                Plano("bordillo lado dentro", l * px, (pzN + pzS) / 2, largoZ, bordillo, "T_Piano", Color.white, 1.2f, 0.3f, 90, bordillo);
            }
            // línea de meta y flechas del sentido de la marcha (el de las agujas del reloj)
            Plano("meta", 0, zN, 0.9f, carril - bordillo, "T_Meta", Color.white, 0.9f, 0.3f, 0, 0.9f);
            void Flecha(float x, float z, float giro)
            {
                var f = new GameObject("Flecha").transform; f.SetParent(suelo, false); f.localPosition = new Vector3(x, 0, z); f.localRotation = Quaternion.Euler(0, giro, 0);
                foreach (int l in new[] { -1, 1 })   // un galón que apunta a +x
                    Caja(f, new Vector3(0, 0.022f, l * 0.17f), new Vector3(0.52f, 0.004f, 0.13f), blanco, "Galón").transform.localRotation = Quaternion.Euler(0, l * 42, 0);
            }
            foreach (float x in new[] { -3f, -2.4f, 2.4f, 3f }) Flecha(x, zN, 0);   // sin pisar las letras de los boxes
            foreach (float x in new[] { -5.5f, -4.9f, 4.9f, 5.5f }) Flecha(x, zS, 180);
            foreach (float z in new[] { -0.3f, 0.3f }) { Flecha(px + carril / 2, z, 90); Flecha(-px - carril / 2, z, 270); }
            // las dos islas del centro, sobre su zona pintada: azul las piezas, granate las máquinas
            foreach (var (nombre, z, c) in new[] { ("piezas", 3f, new Color(0.2f, 0.36f, 0.52f)), ("máquinas", -2.4f, new Color(0.5f, 0.23f, 0.22f)) })
            {
                Plano("borde " + nombre, 0, z, 6.3f, 3.1f, null, blanco, 1f);
                Plano("zona " + nombre, 0, z, 6.14f, 2.94f, "T_Suelo_Hormigon", c, 3f, 0.3f);
            }
            // la parrilla: los seis sitios donde aparecen los jugadores
            for (int i = 0; i < 6; i++)
            {
                float x = -1.2f + i * 0.8f;
                Caja(suelo, new Vector3(x, 0.02f, 0.98f), new Vector3(0.62f, 0.004f, 0.06f), blanco, "Parrilla");
                foreach (int l in new[] { -1, 1 }) Caja(suelo, new Vector3(x + l * 0.28f, 0.02f, 0.8f), new Vector3(0.06f, 0.004f, 0.36f), blanco, "Parrilla");
            }
            // cada box, con su línea amarilla y su letra
            void Box(string letra, float x, float z, float ancho, float zLetra)
            {
                Caja(suelo, new Vector3(x, 0.02f, z), new Vector3(ancho, 0.004f, 0.09f), amarillo, "Línea de box");
                var tm = Paleta.Etiqueta(suelo, letra, new Vector3(x, 0.03f, zLetra), 0.13f, new Color(1f, 1f, 1f, 0.6f));
                Object.DestroyImmediate(tm.GetComponent<MirarCamara>()); tm.transform.rotation = Quaternion.Euler(90, 0, 0); tm.gameObject.name = "Rótulo " + letra;
            }
            Box("A", -5.5f, 6.62f, 4.2f, zN); Box("B", 5.5f, 6.62f, 4.2f, zN); Box("C", -6.6f, -3.98f, 3.1f, -4.4f); Box("D", 6.6f, -3.98f, 3.1f, -4.4f);

            // ================= paredes =================
            var muros = new GameObject("Muros").transform; muros.SetParent(t, false);
            var pared = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/Circuito pared.mat");
            if (!pared) { pared = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Raiz + "/Shaders/ParedRecortable.shader")); AssetDatabase.CreateAsset(pared, $"{Mats}/Circuito pared.mat"); }
            pared.SetFloat("_Diseno", 1f); pared.SetFloat("_AltoFriso", 1.35f);
            pared.SetTexture("_Estuco", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Escenario}/Texturas/T_Pared_Estuco.png"));
            pared.SetColor("_ColorAlto", new Color(0.88f, 0.89f, 0.9f)); pared.SetColor("_ColorFriso", new Color(0.13f, 0.25f, 0.36f));
            for (int i = 0; i < 5; i++) pared.SetVector("_Sala" + i, new Vector4(900, 900, 901, 901));   // sin salas: todo del mismo color
            EditorUtility.SetDirty(pared);
            foreach (var (p, tam) in new[] { (new Vector3(0, 1.5f, CircuitoZ + 0.15f), new Vector3(2 * CircuitoX + 0.6f, 3, 0.3f)), (new Vector3(CircuitoX + 0.15f, 1.5f, 0), new Vector3(0.3f, 3, 2 * CircuitoZ)), (new Vector3(-CircuitoX - 0.15f, 1.5f, 0), new Vector3(0.3f, 3, 2 * CircuitoZ)) })
                Bloque(muros, p, tam, Color.white, "Muro").GetComponent<Renderer>().sharedMaterial = pared;
            // al sur, una barrera de neumáticos: baja, para que la cámara no tenga nada delante (el choque sí llega arriba)
            var tope = new GameObject("Muro").transform; tope.SetParent(muros, false); tope.localPosition = new Vector3(0, 0, -CircuitoZ + 0.05f);
            var ct = tope.gameObject.AddComponent<BoxCollider>(); ct.size = new Vector3(2 * CircuitoX + 0.6f, 3f, 0.62f); ct.center = new Vector3(0, 1.5f, 0);
            int cuantos = 34; float paso = 2 * CircuitoX / cuantos;
            for (int i = 0; i < cuantos; i++)
            {
                float x = -CircuitoX + paso * (i + 0.5f); bool claro = i / 2 % 3 == 0;
                for (int k = 0; k < 2; k++) Forma(tope, PrimitiveType.Cylinder, new Vector3(x, 0.14f + k * 0.28f, 0), new Vector3(0.63f, 0.132f, 0.63f), claro ? (k == 0 ? blanco : new Color(0.78f, 0.1f, 0.08f)) : goma, "Neumático");
                Forma(tope, PrimitiveType.Cylinder, new Vector3(x, 0.55f, 0), new Vector3(0.3f, 0.006f, 0.3f), new Color(0.015f, 0.015f, 0.018f), "Hueco");
            }

            // ================= equipos =================
            var eq = new GameObject("Equipos").transform; eq.SetParent(t, false);
            for (int i = 0; i < 4; i++) { Rack(eq, new Vector3(-7f + i, 0, 7.2f), "SRV-A" + (i + 1), false, null, null); Rack(eq, new Vector3(4f + i, 0, 7.2f), "SRV-B" + (i + 1), false, null, null); }
            for (int i = 0; i < 3; i++) { Rack(eq, new Vector3(-7.6f + i, 0, -3.35f), "SRV-C" + (i + 1), false, null, null); Rack(eq, new Vector3(5.6f + i, 0, -3.35f), "SRV-D" + (i + 1), false, null, null); }
            Switch(eq, new Vector3(10.5f, 0, -0.5f), "SW-1"); Switch(eq, new Vector3(10.5f, 0, 0.5f), "SW-2");
            Switch(eq, new Vector3(-10.5f, 0, -0.5f), "SW-3"); Switch(eq, new Vector3(-10.5f, 0, 0.5f), "SW-4");
            foreach (var s in new[] { "SW-3", "SW-4" }) eq.Find("Equipo " + s).localRotation = Quaternion.Euler(0, 270, 0);   // los de la pared oeste miran al este
            Clima(eq, new Vector3(10.5f, 0, 2.4f), "CLIMA-1", 90); Clima(eq, new Vector3(-10.5f, 0, 2.4f), "CLIMA-2", 270);

            // ================= isla de piezas y máquinas =================
            for (int i = 0; i < 6; i++) Disp(eq, new Vector3(-1.1f + i % 3 * 1.1f, 0, i < 3 ? 2.5f : 3.5f), piezas[i], i < 3 ? S : N, 8, 8);
            foreach (var d in eq.GetComponentsInChildren<Dispensador>()) d.sinFin = true;
            for (int f = 0; f < 2; f++)
            {
                var lado = f == 0 ? N : S; float z = f == 0 ? -1.9f : -2.9f;
                Proceso(eq, new Vector3(-1.1f, 0, z), "Clonar SO", TipoEstacion.Clonar, clonar, false, new Color(0.55f, 0.3f, 0.85f), lado);
                Proceso(eq, new Vector3(0, 0, z), "Grabar USB", TipoEstacion.GrabarUSB, grabar, false, new Color(0.85f, 0.3f, 0.35f), lado);
                Proceso(eq, new Vector3(1.1f, 0, z), "Crimpadora", TipoEstacion.Crimpar, crimpar, true, new Color(0.25f, 0.55f, 0.9f), lado);
            }
            Color reciclar = new Color(0.2f, 0.5f, 0.25f);
            foreach (int l in new[] { -1, 1 })
            {
                var lado = l < 0 ? O : E;
                Mesa<Papelera>(eq, new Vector3(l * 2.25f, 0, 3f), reciclar, "Reciclaje", lado);
                Mesa<Papelera>(eq, new Vector3(l * 2.25f, 0, -2.4f), reciclar, "Reciclaje", lado);
                Mesa<Papelera>(eq, new Vector3(l * 8.55f, 0, 7.35f), reciclar, "Reciclaje", S);
                Disp(eq, new Vector3(l * 10.4f, 0, -2.2f), extintor, -lado);
                Mesa<Estacion>(eq, new Vector3(l * 4.2f, 0, 0.6f), new Color(0.33f, 0.35f, 0.41f), "", -lado);   // para dejar cosas a mano
            }
            // nombres únicos: la red ordena las estaciones por sitio y, si coinciden con una del taller, por nombre
            foreach (var e in eq.GetComponentsInChildren<Estacion>()) e.gameObject.name = "Circuito " + e.gameObject.name;

            // ================= pórtico de salida, con el semáforo y el reloj =================
            var portico = new GameObject("Pórtico").transform; portico.SetParent(t, false); portico.localPosition = new Vector3(0, 0, 7.55f);
            foreach (int l in new[] { -1, 1 }) Bloque(portico, new Vector3(l * 2.45f, 1.55f, 0), new Vector3(0.16f, 3.1f, 0.16f), acero, "Poste");
            Caja(portico, new Vector3(0, 3.08f, 0), new Vector3(5.1f, 0.14f, 0.2f), acero, "Travesaño");
            var panel = new GameObject("Panel").transform; panel.SetParent(portico, false); panel.localPosition = new Vector3(0, 2.05f, -0.12f); panel.localRotation = Quaternion.Euler(32, 0, 0);   // echado hacia atrás: se lee desde arriba
            Caja(panel, Vector3.zero, new Vector3(4.6f, 1.9f, 0.12f), new Color(0.035f, 0.035f, 0.04f), "Fondo");
            foreach (int l in new[] { -1, 1 }) Caja(panel, new Vector3(0, l * 0.98f, 0), new Vector3(4.7f, 0.07f, 0.16f), naranja, "Marco");
            var cr = raiz.AddComponent<Contrarreloj>();
            var focos = new List<Renderer>(); var segs = new List<Renderer>();
            Color apagado = new Color(0.09f, 0.08f, 0.08f);
            for (int i = 0; i < 5; i++) focos.Add(Forma(panel, PrimitiveType.Sphere, new Vector3(-1.5f + i * 0.75f, 0.67f, -0.08f), new Vector3(0.36f, 0.36f, 0.12f), apagado, "Foco").GetComponent<Renderer>());
            const float an = 0.52f, al = 0.5f, gr = 0.12f;
            var cifras = new[] { -1.15f, 0.25f, 1.1f };
            foreach (float x in cifras)
            {
                Renderer Seg(float dx, float dy, bool tumbado) => Caja(panel, new Vector3(x + dx, -0.25f + dy, -0.075f), tumbado ? new Vector3(an - gr, gr, 0.04f) : new Vector3(gr, al - gr * 0.4f, 0.04f), apagado, "Segmento").GetComponent<Renderer>();
                segs.Add(Seg(0, al, true)); segs.Add(Seg(an / 2, al / 2, false)); segs.Add(Seg(an / 2, -al / 2, false)); segs.Add(Seg(0, -al, true));
                segs.Add(Seg(-an / 2, -al / 2, false)); segs.Add(Seg(-an / 2, al / 2, false)); segs.Add(Seg(0, 0, true));
            }
            foreach (int l in new[] { -1, 1 }) Caja(panel, new Vector3(-0.45f, -0.25f + l * 0.2f, -0.075f), new Vector3(0.13f, 0.13f, 0.04f), new Color(1f, 0.62f, 0.1f), "Dos puntos");
            cr.focos = focos.ToArray(); cr.segmentos = segs.ToArray();

            // ================= adornos: neumáticos apilados y cajas en las esquinas =================
            var adornos = new GameObject("Adornos").transform; adornos.SetParent(t, false);
            void Pila(float x, float z, int n)
            {
                var p = new GameObject("Pila de neumáticos").transform; p.SetParent(adornos, false); p.localPosition = new Vector3(x, 0, z);
                for (int k = 0; k < n; k++) { Forma(p, PrimitiveType.Cylinder, new Vector3(0, 0.14f + k * 0.28f, 0), new Vector3(0.7f, 0.13f, 0.7f), goma, "Neumático"); Forma(p, PrimitiveType.Cylinder, new Vector3(0, 0.14f + k * 0.28f, 0), new Vector3(0.705f, 0.02f, 0.705f), amarillo, "Marca"); }
                Forma(p, PrimitiveType.Cylinder, new Vector3(0, n * 0.28f, 0), new Vector3(0.34f, 0.006f, 0.34f), new Color(0.015f, 0.015f, 0.018f), "Hueco");
                var c = p.gameObject.AddComponent<BoxCollider>(); c.size = new Vector3(0.66f, n * 0.28f, 0.66f); c.center = new Vector3(0, n * 0.14f, 0);
            }
            foreach (int l in new[] { -1, 1 })
            {
                Pila(l * 10.55f, 7.55f, 4); Pila(l * 9.8f, 7.6f, 3); Pila(l * 10.55f, 6.8f, 2);
                Pila(l * 10.55f, -7.1f, 3); Pila(l * 10.55f, -6.35f, 2);
                Modelo("Prop_ArmarioBajo", adornos, new Vector3(l * 10.6f, 0, 4.4f), l > 0 ? 90 : 270);
                var arm = new GameObject("Armario").transform; arm.SetParent(adornos, false); arm.localPosition = new Vector3(l * 10.6f, 0, 4.4f);
                var c = arm.gameObject.AddComponent<BoxCollider>(); c.size = new Vector3(0.7f, 1f, 1.2f); c.center = new Vector3(0, 0.5f, 0);
            }

            // ================= luces =================
            var luces = new GameObject("Luces del circuito").transform; luces.SetParent(t, false);
            void Luz(Vector3 p, Color c, float fuerza, float alcance)
            {
                var l = new GameObject("Foco").AddComponent<Light>(); l.transform.SetParent(luces, false); l.transform.localPosition = p;
                l.type = LightType.Point; l.color = c; l.intensity = fuerza; l.range = alcance; l.shadows = LightShadows.None;
            }
            Color calida = new Color(1f, 0.86f, 0.66f), fria = new Color(0.7f, 0.85f, 1f);
            foreach (int l in new[] { -1, 1 }) { Luz(new Vector3(l * 5.6f, 3.2f, 5.3f), fria, 1f, 7.5f); Luz(new Vector3(l * 6.6f, 3.2f, -4.8f), fria, 0.95f, 7f); Luz(new Vector3(l * 9f, 3f, 0.6f), calida, 0.7f, 6f); }
            Luz(new Vector3(0, 3.4f, 0.6f), calida, 1.1f, 7.5f); Luz(new Vector3(0, 3f, -4.6f), calida, 0.7f, 6f);
            return raiz;
        }
    }
}
#endif
