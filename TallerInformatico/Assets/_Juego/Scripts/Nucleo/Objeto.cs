using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Un objeto real en la escena (lo que el jugador lleva o lo que hay encima de una estación).</summary>
    public class Objeto : MonoBehaviour
    {
        public ObjetoDef Def { get; private set; }
        /// <summary>Usos que le quedan (destornillador...). -1 = infinitos.</summary>
        public int Usos { get; set; } = -1;

        public static Objeto Crear(ObjetoDef def, Vector3 posicion)
        {
            var go = new GameObject(def.nombre);
            go.transform.position = posicion;
            var o = go.AddComponent<Objeto>();
            o.Def = def;
            o.Usos = def.usos > 0 ? def.usos + Progreso.Nivel(Progreso.Mejora.Destornillador) * 3 : -1;
            o.ConstruirVisual();
            return o;
        }

        /// <summary>Gasta un uso. Devuelve true si se ha agotado.</summary>
        public bool Gastar()
        {
            if (Usos < 0) return false;
            Usos--;
            return Usos <= 0;
        }

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> cacheTex = new System.Collections.Generic.Dictionary<string, Texture2D>();

        static Texture2D CargarTextura(string mname)
        {
            if (cacheTex.TryGetValue(mname, out var t)) return t;
            t = Resources.Load<Texture2D>("ModelosPiezas/Textures/" + mname);
            cacheTex[mname] = t;
            return t;
        }

        static string ClaveModelo(string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return null;
            string n = nombre.ToLowerInvariant();
            if (n.Contains("procesador")) return "Procesador";
            if (n.Contains("disipador")) return "Disipador";
            if (n.Contains("gráfica")) return "Grafica";
            if (n.Contains("bebida")) return "Bebida";
            if (n.Contains("patata")) return "Patata";
            if (n.Contains("ram")) return "RAM";
            if (n.Contains("ssd")) return "SSD";
            if (n.Contains("disco")) return "HDD";
            if (n.Contains("fuente")) return "Fuente";
            if (n.Contains("ventilador")) return "Ventilador";
            if (n.Contains("servidor")) return "Servidor";
            if (n.Contains("bobina")) return "Bobina";
            if (n.Contains("usb")) return "USB";
            if (n.Contains("cable") && n.Contains("roto")) return "CableRJ45_Roto";
            if (n.Contains("rj45") || n.Contains("cable")) return "CableRJ45";
            return null;
        }

        internal static Bounds LimitesLocales(Transform raiz, GameObject hijo)
        {
            var rs = hijo.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.1f);
            bool init = false;
            Bounds b = default;
            foreach (var r in rs)
            {
                var wb = r.bounds;
                var min = wb.min; var max = wb.max;
                for (int ix = 0; ix < 2; ix++)
                for (int iy = 0; iy < 2; iy++)
                for (int iz = 0; iz < 2; iz++)
                {
                    var wp = new Vector3(ix == 0 ? min.x : max.x, iy == 0 ? min.y : max.y, iz == 0 ? min.z : max.z);
                    var lp = raiz.InverseTransformPoint(wp);
                    if (!init) { b = new Bounds(lp, Vector3.zero); init = true; }
                    else b.Encapsulate(lp);
                }
            }
            return b;
        }

        bool? extintor;
        public bool EsExtintor { get { if (extintor == null && Def) extintor = Def.nombre != null && Def.nombre.ToLowerInvariant().Contains("extintor"); return extintor ?? false; } }

        // El modelo del extintor se copia de la escena una sola vez (antes se recorría todo el mapa cada vez que se cogía uno).
        static GameObject plantillaExtintor;
        static UnityEngine.SceneManagement.Scene escenaSinExtintor;

        /// <summary>Copia del extintor del mapa sin nada más que la forma (para la escena final). Devuelve null si el mapa no tiene.</summary>
        public static GameObject MaquetaExtintor(Transform padre) => ClonarExtintorDeEscena(padre);

        static GameObject ClonarExtintorDeEscena(Transform padre)
        {
            var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!plantillaExtintor)
            {
                if (escenaSinExtintor == escena) return null;
                plantillaExtintor = CrearPlantillaExtintor();
                if (!plantillaExtintor) { escenaSinExtintor = escena; return null; }
            }
            var raiz = Instantiate(plantillaExtintor, padre, false);
            raiz.name = "ModeloExtintor";
            raiz.SetActive(true);
            raiz.transform.localPosition = Vector3.zero;
            raiz.transform.localRotation = Quaternion.identity;
            raiz.transform.localScale = Vector3.one;
            float alto = plantillaAlto;
            if (alto > 0.01f && (alto > 0.72f || alto < 0.35f))
                raiz.transform.localScale = Vector3.one * (0.55f / alto);
            var bLoc = LimitesLocales(padre, raiz);
            raiz.transform.localPosition = new Vector3(-bLoc.center.x, -bLoc.min.y + 0.005f, -bLoc.center.z);
            return raiz;
        }

        static float plantillaAlto;

        static GameObject CrearPlantillaExtintor()
        {
            MeshRenderer cuerpo = null;
            var todos = FindObjectsByType<MeshRenderer>();
            foreach (var r in todos)
            {
                if (!r || r.GetComponentInParent<Objeto>()) continue;
                string n = r.gameObject.name.ToLowerInvariant();
                if (!n.StartsWith("extintor")) continue;
                if (n.Contains("cartel") || n.Contains("colisi") || n.Contains("manguera") || n.Contains("palanca") || n.Contains("pasador")) continue;
                cuerpo = r;
                if (n == "extintor") break;
            }
            if (!cuerpo) return null;

            var centroRef = cuerpo.bounds.center;
            var partes = new System.Collections.Generic.List<MeshRenderer>();
            Bounds bTotal = cuerpo.bounds;
            foreach (var r in todos)
            {
                if (!r || r.GetComponentInParent<Objeto>()) continue;
                string n = r.gameObject.name.ToLowerInvariant();
                if (!n.StartsWith("extintor")) continue;
                if (n.Contains("cartel") || n.Contains("colisi")) continue;
                if (Vector3.Distance(r.bounds.center, centroRef) > 0.85f) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh) continue;
                partes.Add(r);
                bTotal.Encapsulate(r.bounds);
            }
            if (partes.Count == 0) return null;

            var raiz = new GameObject("Plantilla extintor");
            raiz.SetActive(false);
            raiz.transform.position = new Vector3(bTotal.center.x, bTotal.min.y, bTotal.center.z);
            raiz.transform.rotation = Quaternion.identity;
            raiz.transform.localScale = Vector3.one;

            foreach (var r in partes)
            {
                var mfOrig = r.GetComponent<MeshFilter>();
                var parte = new GameObject(r.gameObject.name);
                parte.transform.position = r.transform.position;
                parte.transform.rotation = r.transform.rotation;
                parte.transform.localScale = r.transform.lossyScale;
                parte.transform.SetParent(raiz.transform, true);

                var mf = parte.AddComponent<MeshFilter>();
                mf.sharedMesh = mfOrig.sharedMesh;
                var mr = parte.AddComponent<MeshRenderer>();
                mr.sharedMaterials = r.sharedMaterials;
            }

            plantillaAlto = bTotal.size.y;
            return raiz;
        }

        // Materiales con textura y tinte, compartidos entre todas las piezas iguales
        // (antes cada pieza creaba copias nuevas con r.materials que nunca se borraban).
        static readonly System.Collections.Generic.Dictionary<(Material, Texture2D, Color), Material> cacheMats =
            new System.Collections.Generic.Dictionary<(Material, Texture2D, Color), Material>();

        static Material MaterialPieza(Material original, Texture2D tex, Color tinte)
        {
            var clave = (original, tex, tinte);
            if (cacheMats.TryGetValue(clave, out var m) && m) return m;
            m = new Material(original) { name = original.name + " (pieza)" };
            if (tex) m.mainTexture = tex;
            if (m.HasProperty("_Color")) m.color = tinte;
            cacheMats[clave] = m;
            return m;
        }

        void ConstruirVisual()
        {
            bool esExtintor = !Def.prefab && Def.nombre != null && Def.nombre.ToLowerInvariant().Contains("extintor");
            if (Def.nombre != null && Def.nombre.ToLowerInvariant().Contains("extintor") && !GetComponent<ChorroExtintor>())
                gameObject.AddComponent<ChorroExtintor>();   // chorro, silbido y retroceso al disparar
            if (esExtintor && ClonarExtintorDeEscena(transform) != null)
                return;

            string clave = Def.prefab || Def.contenidoCaja ? null : ClaveModelo(Def.nombre);   // las cajas del pedido son cajas, no la pieza que llevan
            var modelo = Def.prefab ? Def.prefab : (clave != null ? Resources.Load<GameObject>("ModelosPiezas/" + clave) : null);
            if (modelo)
            {
                var m = Instantiate(modelo, transform);
                m.transform.localPosition = Vector3.zero;
                m.transform.localRotation = Quaternion.identity;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);

                // Tumbar planos (RAM, SSD, HDD) automáticamente: el eje más fino siempre apunta hacia arriba (+Y)
                if (clave == "RAM" || clave == "SSD" || clave == "HDD")
                {
                    var b0 = LimitesLocales(transform, m);
                    var sz = b0.size;
                    if (sz.x < sz.y && sz.x <= sz.z)
                        m.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    else if (sz.z < sz.y && sz.z <= sz.x)
                        m.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    // Orientar el lado más largo en horizontal (eje X) para que se vea de frente en la estantería
                    var b1 = LimitesLocales(transform, m);
                    if (b1.size.z > b1.size.x * 1.15f)
                        m.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * m.transform.localRotation;
                }

                // Centrar en X/Z y apoyar la base exactamente sobre Y = 0.005 (sin hundirse en la mesa)
                var b = LimitesLocales(transform, m);
                m.transform.localPosition = new Vector3(-b.center.x, -b.min.y + 0.005f, -b.center.z);

                // Aplicar texturas reales extraídas en Resources/ModelosPiezas/Textures/ para que nunca salgan blancos.
                // Las piezas que comparten modelo (SSD vacío / SSD con SO) se tiñen con su color para distinguirlas.
                bool tenir = clave == "SSD";
                float tinte = clave == "SSD" ? 0.65f : clave == "RAM" ? 0.5f : clave == "Fuente" ? 0.35f : 0f;   // que se distingan de un vistazo
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var mat = mats[i];
                        if (!mat) continue;
                        string mname = mat.name.Replace(" (Instance)", "").Trim();
                        var tex = CargarTextura(mname);
                        Color c = tex ? Color.white : (mat.HasProperty("_Color") ? mat.color : Color.white);
                        if (tinte > 0 && (tenir || !Def.esRoto)) c = Color.Lerp(c, Def.color, tinte);
                        // el USB de seguridad, rojo (el vacío se queda con su color)
                        if (clave == "USB" && Def.nombre != null && Def.nombre.ToLowerInvariant().Contains("seguridad"))
                        {
                            if (mname == "USB_Cuerpo") c = new Color(0.92f, 0.18f, 0.18f);
                            else if (mname == "USB_LED") c = new Color(1f, 0.28f, 0.22f);
                        }
                        if (Def.esRoto && clave != "CableRJ45_Roto") c = Color.Lerp(c, new Color(0.28f, 0.2f, 0.18f), 0.55f);   // el cable roto ya trae su aspecto
                        mats[i] = MaterialPieza(mat, tex, c);
                    }
                    r.sharedMaterials = mats;
                }

                Pegatina(clave, b);

                // Indicador luminoso claro para distinguir "SSD con SO" de "SSD vacío"
                if (clave == "SSD" && Def.nombre != null && Def.nombre.ToLowerInvariant().Contains("con so"))
                {
                    float topY = b.size.y + 0.010f;
                    var colLed = new Color(0.68f, 0.32f, 1f);
                    var colOk = new Color(0.2f, 1f, 0.55f);
                    // Barra LED emisiva morada a lo largo del SSD + punto verde de sistema listo
                    var barra = Paleta.Forma(PrimitiveType.Cube, transform,
                        new Vector3(0f, topY, b.size.z * 0.22f),
                        new Vector3(Mathf.Max(0.14f, b.size.x * 0.72f), 0.012f, 0.022f), colLed);
                    barra.name = "LED_SO";
                    var mb = barra.GetComponent<Renderer>().material;
                    mb.EnableKeyword("_EMISSION");
                    mb.SetColor("_EmissionColor", colLed * 2.4f);

                    var punto = Paleta.Forma(PrimitiveType.Cube, transform,
                        new Vector3(Mathf.Max(0.06f, b.size.x * 0.30f), topY + 0.002f, -b.size.z * 0.22f),
                        new Vector3(0.024f, 0.014f, 0.024f), colOk);
                    punto.name = "LED_SO_OK";
                    var mp = punto.GetComponent<Renderer>().material;
                    mp.EnableKeyword("_EMISSION");
                    mp.SetColor("_EmissionColor", colOk * 2.6f);

                    var luzGo = new GameObject("Luz_SO");
                    luzGo.transform.SetParent(transform, false);
                    luzGo.transform.localPosition = new Vector3(0f, topY + 0.06f, 0f);
                    var luz = luzGo.AddComponent<Light>();
                    luz.type = LightType.Point;
                    luz.color = colLed;
                    luz.range = 0.75f;
                    luz.intensity = 1.8f;
                    luz.shadows = LightShadows.None;
                }
            }
            else if (Def.forma == ObjetoDef.Forma.Torre)
            {
                // torre de PC: caja alta + frontal oscuro
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y / 2, 0), Def.escala, Def.color);
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y * 0.55f, -Def.escala.z / 2 - 0.005f),
                    new Vector3(Def.escala.x * 0.7f, Def.escala.y * 0.6f, 0.01f), Color.Lerp(Def.color, Color.black, 0.6f));
            }
            else if (Def.forma == ObjetoDef.Forma.Ventilador)
            {
                // marco cuadrado + aspas (cilindro plano)
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y / 2, 0), Def.escala, Color.Lerp(Def.color, Color.black, 0.5f));
                Paleta.Forma(PrimitiveType.Cylinder, transform, new Vector3(0, Def.escala.y + 0.005f, 0),
                    new Vector3(Def.escala.x * 0.85f, 0.01f, Def.escala.z * 0.85f), Def.color);
            }
            else if (Def.forma == ObjetoDef.Forma.Cilindro)
            {
                // extintor, bobina de cable...: cilindro de pie (escala.y = alto)
                Paleta.Forma(PrimitiveType.Cylinder, transform, new Vector3(0, Def.escala.y / 2, 0),
                    new Vector3(Def.escala.x, Def.escala.y / 2, Def.escala.z), Def.color);
            }
            else if (Def.forma == ObjetoDef.Forma.Escalera)
            {
                // escalera de tijera vista como bloque escalonado (en el suelo se puede subir)
                float a = Def.escala.y, an = Def.escala.x, f = Def.escala.z;
                for (int i = 0; i < 3; i++)
                    Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, a * (i + 0.5f) / 3f, -f / 2 + f * (i + 0.5f) / 3f * 0.9f),
                        new Vector3(an, a / 3f * 0.25f, f / 3f), Def.color);
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(-an / 2, a / 2, 0), new Vector3(0.04f, a, f), Color.Lerp(Def.color, Color.gray, 0.5f));
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(an / 2, a / 2, 0), new Vector3(0.04f, a, f), Color.Lerp(Def.color, Color.gray, 0.5f));
            }
            else if (Def.forma == ObjetoDef.Forma.Fregona)
            {
                Paleta.Forma(PrimitiveType.Cylinder, transform, new Vector3(0, Def.escala.y / 2, 0), new Vector3(0.04f, Def.escala.y / 2, 0.04f), new Color(0.6f, 0.45f, 0.3f));
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, 0.05f, 0), new Vector3(Def.escala.x, 0.1f, Def.escala.z), Def.color);
            }
            else if (Def.forma == ObjetoDef.Forma.Caja)
            {
                // caja de cartón con cinta
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y / 2, 0), Def.escala, Def.color);
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y + 0.003f, 0),
                    new Vector3(Def.escala.x * 0.2f, 0.01f, Def.escala.z * 1.01f), new Color(0.85f, 0.8f, 0.6f));
            }
            else
            {
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y / 2, 0), Def.escala, Def.color);
            }
            if (!Def.contenidoCaja || !Application.isPlaying) return;
            // las cajas del pedido son todas iguales por fuera: un cartel con la foto de lo que traen
            var cartel = CartelIcono.Crear(transform, new Vector3(0, Def.escala.y + 0.42f, 0), 0.46f, true, 5f);
            cartel.name = "Etiqueta";   // con este nombre lo apagan quien lo lleva en la mano y la foto de red
            cartel.Poner(CartelIcono.Foto(Def.contenidoCaja, Def.contenidoCaja.color, 1, Def.unidadesCaja));
        }

        /// <summary>
        /// Pegatina encima de la pieza, del mismo color que en las tarjetas de averías y en la guía, con un dibujo
        /// (rayo = fuente, chips = RAM, disco = SSD). Las rotas llevan una X roja.
        /// </summary>
        void Pegatina(string clave, Bounds b)
        {
            if (clave != "RAM" && clave != "SSD" && clave != "HDD" && clave != "Fuente" && clave != "Ventilador") return;
            float y = b.size.y + 0.009f, lado = Mathf.Min(b.size.x, b.size.z);
            void Trozo(float x, float z, float an, float fo, Color c, float giro = 0, float sube = 0)
            {
                var t = Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(x, y + sube, z), new Vector3(an, 0.006f, fo), c);
                t.name = "Pegatina";
                t.transform.localRotation = Quaternion.Euler(0, giro, 0);
                t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (Def.esRoto)
            {
                var rojo = new Color(0.95f, 0.16f, 0.12f);
                Trozo(0, 0, lado * 0.9f, lado * 0.16f, rojo, 45f);
                Trozo(0, 0, lado * 0.9f, lado * 0.16f, rojo, -45f, 0.001f);
                return;
            }
            var tinta = new Color(0.07f, 0.08f, 0.1f);
            if (clave == "Fuente")
            {
                Trozo(0, 0, lado * 0.62f, lado * 0.62f, Def.color);
                Trozo(lado * 0.045f, lado * 0.1f, lado * 0.09f, lado * 0.3f, tinta, 28f, 0.004f);
                Trozo(-lado * 0.045f, -lado * 0.1f, lado * 0.09f, lado * 0.3f, tinta, 28f, 0.004f);
                Trozo(0, 0, lado * 0.26f, lado * 0.07f, tinta, 0f, 0.004f);
            }
            else if (clave == "RAM")
            {
                Trozo(0, 0, b.size.x * 0.34f, lado * 0.62f, Def.color);
                for (int i = -1; i <= 1; i++) Trozo(i * b.size.x * 0.1f, 0, b.size.x * 0.06f, lado * 0.36f, tinta, 0f, 0.004f);
            }
            else if (clave == "SSD" && !Def.nombre.ToLowerInvariant().Contains("con so"))   // el que lleva SO ya tiene su luz morada
            {
                Trozo(0, 0, b.size.x * 0.6f, lado * 0.5f, new Color(0.93f, 0.95f, 0.98f));
                Trozo(-b.size.x * 0.12f, 0, b.size.x * 0.24f, lado * 0.1f, new Color(0.2f, 0.45f, 0.95f), 0f, 0.004f);
            }
        }

        /// <summary>Lo coloca en un punto (mano del jugador, encima de una mesa...).</summary>
        public void Colocar(Transform ancla, Vector3 desplazamiento = default)
        {
            transform.SetParent(ancla, false);
            transform.localPosition = desplazamiento;
            transform.localRotation = Quaternion.identity;
        }
    }
}
