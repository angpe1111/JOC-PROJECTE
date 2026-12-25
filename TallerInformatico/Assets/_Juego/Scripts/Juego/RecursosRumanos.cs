using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// La puerta de Recursos Rumanos (el hueco de la pared este, por donde entran los contratados) y la cinemática de
    /// despido: si el turno acaba sin ninguna estrella, sale el de personal, pone al equipo en fila y lo echa a la calle.
    /// Cada ordenador la hace por su cuenta con copias de los personajes: no viaja nada por la red ni mueve a los jugadores.
    /// </summary>
    public partial class RecursosRumanos : MonoBehaviour
    {
        public static RecursosRumanos Instancia { get; private set; }
        /// <summary>La cinemática está en marcha: el HUD solo dibuja sus franjas y sus rótulos.</summary>
        public static bool EnCurso => Instancia && Instancia.t >= 0 && !Instancia.acabada;
        /// <summary>La cámara es suya (también al terminar, con los resultados delante).</summary>
        public static bool LlevaCamara => Instancia && Instancia.t >= (Instancia.victoria ? 0.02f : TPuerta);

        // el hueco: 1,5 m en la pared este, con el suelo de fuera detrás
        static readonly Vector3 Sitio = new Vector3(14.95f, 0, -2.6f);
        const float TPuerta = 2.3f, TFila = 5.6f, TEchar = 10.4f, Entre = 0.5f;

        Transform hoja, luzDentro;
        Quaternion cerrada;
        float signo = 1, abre;           // 0 cerrada, 1 abierta
        float t = -1, mirarPuerta;
        bool acabada;
        int paso;
        float TPortazo => TEchar + 0.9f + Entre * Mathf.Max(1, dobles.Count) + 0.7f;
        float TSello => TPortazo + 0.5f;
        float TFinal => TSello + 2.1f;

        class Doble
        {
            public Transform t; public Animator a; public Transform cabeza;
            public Quaternion poseCabeza, puestaCabeza; public bool volando;
            public string nombre; public int personaje, reparaciones;
            public Transform manoIzq, manoDer; public bool rocia;
        }
        readonly List<Doble> dobles = new List<Doble>();
        DePersonal actor;
        readonly List<(GameObject go, int capa)> apartados = new List<(GameObject, int)>();
        readonly List<(Camera c, int mascara, float cerca)> camaras = new List<(Camera, int, float)>();
        const int CapaOculta = 31;

        // ------------------------------------------------------------------ la puerta
        void Awake()
        {
            Instancia = this;
            transform.SetPositionAndRotation(Sitio, Quaternion.Euler(0, 90, 0));   // el frente (-Z) mira a la sala
            var go = Paleta.Prop("Rrhh_Puerta", transform, Vector3.zero);
            if (!go) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (EquipoSala.Pintura) r.sharedMaterial = EquipoSala.Pintura;
                if (r.name != "Hoja") continue;
                hoja = r.transform;
                cerrada = hoja.rotation;
                // hacia qué lado gira para abrirse a la sala
                var centro = r.bounds.center - hoja.position;
                signo = Vector3.Dot(Quaternion.AngleAxis(40, Vector3.up) * centro, -transform.forward) > 0 ? 1 : -1;
            }
            Rotulo(go.transform, new Vector3(0, 2.6f, -0.078f), Quaternion.identity, 0.0205f, new Color(0.07f, 0.12f, 0.24f));
            // y en la moqueta, para que se lea con la vista de arriba
            Rotulo(go.transform, new Vector3(0, 0.036f, 1.2f), Quaternion.Euler(90, -90, 0), 0.027f, new Color(0.95f, 0.88f, 0.8f));
            luzDentro = new GameObject("Luz del despacho").transform;
            luzDentro.SetParent(transform, false);
            luzDentro.localPosition = new Vector3(0, 2.1f, 1.5f);
            var l = luzDentro.gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.range = 4.2f; l.intensity = 1.5f; l.color = new Color(1f, 0.85f, 0.6f); l.shadows = LightShadows.None;
        }

        void OnDestroy() { Restaurar(); if (Instancia == this) Instancia = null; }

        static void Rotulo(Transform puerta, Vector3 donde, Quaternion giro, float tam, Color color)
        {
            var sh = Resources.Load<Shader>("Shaders/TextoPintado");
            var f = Tema.Fuente ? Tema.Fuente : Paleta.Fuente;
            if (!sh || !f) return;
            var go = new GameObject("Placa");   // con este nombre EtiquetasLegibles no lo toca
            go.transform.SetParent(puerta, false);
            go.transform.localPosition = donde; go.transform.localRotation = giro;
            var tm = go.AddComponent<TextMesh>();
            tm.font = f; tm.fontStyle = FontStyle.Bold; tm.fontSize = 96; tm.characterSize = tam; tm.lineSpacing = 0.85f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = "RECURSOS\nRUMANOS";   // es el nombre del departamento: no se traduce
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = new Material(sh) { mainTexture = f.material.mainTexture };
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp) return;
            bool fin = gp.Fase == GestorPartida.Estado.Fin && gp.NivelActual && !gp.EsTutorial && !gp.EsContrarreloj;
            bool despedidos = fin && gp.EstrellasFinales == 0;
            if (despedidos && t < 0) { t = 0; paso = 0; acabada = false; Sonar(GestorSonido.Sonido.Derrota); }
            bool ganado = fin && gp.EstrellasFinales > 0;
            if (ganado && t < 0) EmpezarVictoria();
            if (!despedidos && !ganado && t >= 0) { Restaurar(); t = -1; }

            float abrir = 0;
            if (t >= 0)
            {
                t += Time.deltaTime;
                if (!acabada && t > 1f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))) Saltar();
                if (victoria) { if (!acabada || vPaso == 12) GuionVictoria(); }
                else Guion();
                abrir = victoria ? 0 : t > TPuerta + 0.55f && t < TPortazo ? 1 : 0;
            }
            else
            {
                // en la partida se abre sola cuando entra o pasa un contratado
                if (Time.time > mirarPuerta) { mirarPuerta = Time.time + 0.2f; alguien = FindObjectsByType<Ayudante>().Any(a => (a.transform.position - Sitio).sqrMagnitude < 1.7f * 1.7f); }
                abrir = alguien ? 1 : 0;
            }
            float antes = abre;
            abre = Mathf.MoveTowards(abre, abrir, Time.deltaTime * (t >= 0 ? 6f : 2.5f));
            if (t < 0 && antes > 0 && abre <= 0) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Portazo, Sitio);
            if (hoja && antes != abre) hoja.rotation = Quaternion.AngleAxis(signo * 105f * Mathf.SmoothStep(0, 1, abre), Vector3.up) * cerrada;
        }
        bool alguien;

        // ------------------------------------------------------------------ guion
        void Sonar(GestorSonido.Sonido s) => GestorSonido.Instancia?.TocarLocal(s);

        void Saltar()
        {
            if (victoria) { SaltarVictoria(); return; }
            if (paso < 1) Montar();
            t = TFinal; paso = 99; acabada = true;
            foreach (var d in dobles) if (d.t) d.t.gameObject.SetActive(false);
        }

        void Guion()
        {
            if (paso == 0 && t >= TPuerta) { Montar(); paso = 1; }
            if (paso == 1 && t >= TPuerta + 0.55f) { paso = 2; Sonar(GestorSonido.Sonido.Portazo); temblor = 1; }
            if (paso == 2 && t >= TFila) { paso = 3; EnFila(); }
            if (paso == 3 && t >= TEchar) { paso = 4; EnCola(); }
            if (paso == 4 && t >= TPortazo) { paso = 5; Sonar(GestorSonido.Sonido.Portazo); temblor = 0.7f; }
            if (paso == 5 && t >= TSello) { paso = 6; Sonar(GestorSonido.Sonido.Golpe); temblor = 1; }
            if (paso == 6 && t >= TFinal) { paso = 7; acabada = true; }
            if (!actor) return;

            if (t < TFila)   // sale y se planta delante de la puerta
                actor.IrA(Vector3.Lerp(new Vector3(16.6f, 0, -2.6f), new Vector3(13.95f, 0, -2.6f), (t - TPuerta - 0.75f) / 1.6f), Vector3.left, DePersonal.Gesto.Nada);
            else if (t < TEchar)   // se pasea delante de la fila y suelta el discurso
            {
                float x = 11.6f + Mathf.Sin((t - TFila) * 1.3f) * 0.45f;
                actor.IrA(new Vector3(x, 0, -3.8f), new Vector3(0.45f, 0, -1f), DePersonal.Gesto.Senalar);
            }
            else if (t < TPortazo) Echar();
            else actor.IrA(new Vector3(13.7f, 0, -2.6f), Vector3.left, DePersonal.Gesto.Sacudirse);
        }

        static readonly Vector3 SitioPatada = new Vector3(13.5f, 0, -3.05f);
        void Echar()
        {
            actor.IrA(SitioPatada, new Vector3(0.6f, 0, 0.55f), DePersonal.Gesto.Nada);
            for (int i = 0; i < dobles.Count; i++)
            {
                var d = dobles[i];
                float golpe = TEchar + 0.9f + i * Entre, k = t - golpe;
                if (k > -0.3f && k < 0.2f) actor.Patada(Mathf.InverseLerp(-0.3f, 0f, k) * Mathf.InverseLerp(0.2f, 0.05f, k));
                if (k < 0)
                {
                    // avanza en la cola hasta delante de la puerta
                    float delante = Mathf.Max(0, (golpe - 0.12f - t) / Entre);
                    var p = new Vector3(14.05f - Mathf.Min(delante, i + 1) * 0.66f, 0, -2.45f);
                    float v = (p - d.t.position).magnitude / Mathf.Max(0.001f, Time.deltaTime);
                    d.t.position = Vector3.MoveTowards(d.t.position, p, 5f * Time.deltaTime);
                    d.a.SetFloat("Velocidad", Mathf.Clamp(v, 0, 3f), 0.08f, Time.deltaTime);
                }
                else
                {
                    if (!d.volando)
                    {
                        d.volando = true; temblor = 0.45f;
                        d.a.SetFloat("Velocidad", 0); d.a.SetTrigger("Tropezar");
                        Sonar(GestorSonido.Sonido.Golpe);
                    }
                    // parábola por la puerta, dando vueltas, hasta la calle
                    var ini = new Vector3(14.05f, 0, -2.45f);
                    d.t.position = ini + new Vector3(6.5f * k, 3.1f * k - 4.2f * k * k, (-3.0f - ini.z) * Mathf.Min(1, k * 2.4f));   // pasa rozando la cámara
                    d.t.rotation = Quaternion.AngleAxis(Mathf.Min(k, 1.2f) * 330f, Vector3.back) * Quaternion.Euler(0, 90, 0);
                    if (k > 1.1f && d.t.gameObject.activeSelf) d.t.gameObject.SetActive(false);
                }
            }
        }

        // ------------------------------------------------------------------ montaje
        void Montar()
        {
            HacerDobles();
            actor = new GameObject("De personal").AddComponent<DePersonal>();
            actor.transform.position = new Vector3(16.6f, 0, -2.6f);

            var luz = new GameObject("Foco").AddComponent<Light>();   // para que se vean las caras aunque haya apagón
            luz.transform.SetParent(actor.transform.parent, false);
            luz.transform.position = new Vector3(13.3f, 2.7f, -3.2f);
            luz.type = LightType.Point; luz.range = 6f; luz.intensity = 1.5f; luz.color = new Color(1f, 0.93f, 0.82f);
            foco = luz.gameObject;
        }

        /// <summary>Copias de los jugadores para la cinemática; los de verdad y lo que estorba dejan de verse.</summary>
        void HacerDobles()
        {
            foreach (var j in Jugador.Todos.Where(x => x).OrderBy(x => x.IdPartida))
            {
                if (!j.animator) continue;
                var go = Instantiate(j.animator.gameObject, transform.parent);
                go.name = "Doble";
                foreach (var c in go.GetComponentsInChildren<CuerpoJugador>(true)) DestroyImmediate(c);
                foreach (var l in go.GetComponentsInChildren<Light>(true)) Destroy(l.gameObject);
                foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true)) Destroy(p.gameObject);
                go.transform.localScale = j.animator.transform.lossyScale;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.enabled = true; r.shadowCastingMode = ShadowCastingMode.On; }
                var d = new Doble { t = go.transform, a = go.GetComponent<Animator>(), reparaciones = j.ReparacionesTotal };
                d.a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                d.a.Rebind();
                foreach (var h in go.GetComponentsInChildren<Transform>()) { if (h.name.EndsWith("Head")) d.cabeza = h; else if (h.name.EndsWith("LeftHand")) d.manoIzq = h; else if (h.name.EndsWith("RightHand")) d.manoDer = h; }
                if (d.cabeza && d.cabeza.localScale.x < 0.1f) d.cabeza.localScale *= 1000f;   // en primera persona se la encoge
                if (d.cabeza) d.poseCabeza = d.puestaCabeza = d.cabeza.localRotation;
                var mj = j.GetComponent<ModelosJugador>();
                d.personaje = mj ? Mathf.Max(0, mj.Actual) : 0;
                d.nombre = j.red ? j.red.NombreMostrado : j.numeroLocal == 1 ? "Jugador 2" : Jugador.Todos.Count > 1 ? "Jugador 1" : "Tú";
                d.t.position = new Vector3(400, 0, 400);
                dobles.Add(d);
            }
            // los de verdad (y los contratados) se quitan de en medio: solo dejan de verse
            foreach (var j in Jugador.Todos) if (j) { Apartar(j.transform); if (j.Mirando) j.Mirando.Resaltar(false); }
            foreach (var a in FindObjectsByType<Npc>()) if ((a.transform.position - Sitio).sqrMagnitude < 7f * 7f) Apartar(a.transform);
            // los letreros del suelo y de las mesas se pintarían encima de la gente
            foreach (var tm in FindObjectsByType<TextMesh>()) if (tm.name != "Placa") Apartar(tm.transform);
            foreach (var j in Jugador.Todos)
                if (j && j.EsPropio && j.camara) { camaras.Add((j.camara, j.camara.cullingMask, j.camara.nearClipPlane)); j.camara.cullingMask &= ~(1 << CapaOculta); }
        }
        GameObject foco;

        void Apartar(Transform raiz)
        {
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.layer == CapaOculta) continue;
                apartados.Add((r.gameObject, r.gameObject.layer));
                r.gameObject.layer = CapaOculta;
            }
        }

        void Restaurar()
        {
            foreach (var (go, capa) in apartados) if (go) go.layer = capa;
            foreach (var (c, mascara, cerca) in camaras) if (c) { c.cullingMask = mascara; c.nearClipPlane = cerca; }
            foreach (var d in dobles) if (d.t) Destroy(d.t.gameObject);
            if (actor) Destroy(actor.gameObject);
            if (foco) Destroy(foco);
            RestaurarVictoria();
            apartados.Clear(); camaras.Clear(); dobles.Clear();
        }

        void EnFila()
        {
            if (actor) actor.transform.position = new Vector3(11.6f, 0, -3.8f);
            int n = dobles.Count;
            for (int i = 0; i < n; i++)
                dobles[i].t.SetPositionAndRotation(new Vector3(12.2f + ((n - 1) / 2f - i) * 0.66f, 0, -4.95f), Quaternion.Euler(0, 8f - i * 3f, 0));
        }

        void EnCola()
        {
            if (actor) actor.transform.position = SitioPatada;
            for (int i = 0; i < dobles.Count; i++)
                dobles[i].t.SetPositionAndRotation(new Vector3(14.05f - (i + 1) * 0.66f, 0, -2.45f), Quaternion.Euler(0, 90, 0));
        }

        // ------------------------------------------------------------------ cámara
        float temblor;

        void LateUpdate()
        {
            // cabizbajos mientras les cae la bronca (el giro se suma a la pose de la animación, sin acumularse)
            foreach (var d in dobles)
            {
                if (!d.cabeza || d.volando || victoria) continue;
                var q = d.cabeza.localRotation;
                if (!q.Equals(d.puestaCabeza)) d.poseCabeza = q; else d.cabeza.localRotation = d.poseCabeza;
                if (t >= TFila) d.cabeza.rotation = Quaternion.AngleAxis(24f, d.t.right) * d.cabeza.rotation;
                d.puestaCabeza = d.cabeza.localRotation;
            }
            if (t < 0 || (!victoria && t < TPuerta)) return;
            Vector3 p, m; float fov;
            if (victoria) { ExtintoresEnMano(); CamaraVictoria(out p, out m, out fov); }
            else if (t < TFila)
            {
                float k = Mathf.SmoothStep(0, 1, (t - TPuerta) / (TFila - TPuerta));
                p = Vector3.Lerp(new Vector3(11.1f, 0.95f, -1.95f), new Vector3(12.0f, 1.25f, -2.0f), k); m = Vector3.Lerp(new Vector3(14.9f, 1.75f, -2.55f), new Vector3(14.5f, 1.5f, -2.6f), k); fov = 48;
            }
            else if (t < TEchar)
            {
                float k = (t - TFila) / (TEchar - TFila), an = Mathf.Max(0, dobles.Count - 3) * 0.25f;
                p = Vector3.Lerp(new Vector3(13.8f + an, 1.4f, -2.75f), new Vector3(13.2f + an, 1.55f, -2.55f), k); m = new Vector3(12.05f, 1.0f, -4.9f); fov = 50 + an * 12f;
            }
            else if (t < TPortazo)
            {
                float k = (t - TEchar) / (TPortazo - TEchar);
                // desde dentro del despacho: el despedido sale volando hacia la cámara
                p = Vector3.Lerp(new Vector3(17.1f, 1.0f, -1.85f), new Vector3(16.8f, 1.05f, -1.9f), k); m = new Vector3(13.9f, 1.15f, -2.65f); fov = 58;
            }
            else
            {
                float k = Mathf.SmoothStep(0, 1, (t - TPortazo) / 6f);
                p = Vector3.Lerp(new Vector3(11.0f, 1.3f, -2.1f), new Vector3(10.4f, 1.4f, -2.05f), k); m = new Vector3(14.9f, 1.6f, -2.6f); fov = 46;
            }
            temblor = Mathf.MoveTowards(temblor, 0, Time.deltaTime * 2.2f);
            float s = temblor * temblor * 0.09f;
            p += new Vector3(Mathf.PerlinNoise(t * 31f, 0) - 0.5f, Mathf.PerlinNoise(0, t * 31f) - 0.5f, Mathf.PerlinNoise(t * 31f, 7) - 0.5f) * s * 2f;
            var giro = Quaternion.LookRotation(m - p);
            foreach (var (c, _, _) in camaras)
                if (c) { c.transform.SetPositionAndRotation(p, giro); c.fieldOfView = fov; c.nearClipPlane = 0.1f; }
        }

        // ------------------------------------------------------------------ rótulos (los pinta el HUD, ya escalado)
        GUIStyle st;

        void Letra(Rect r, string s, int tam, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool sombra = true, bool ajustar = true)
        {
            if (st == null) st = new GUIStyle(GUI.skin.label) { font = Tema.Fuente, wordWrap = false, clipping = TextClipping.Overflow };
            st.fontSize = tam; st.fontStyle = FontStyle.Bold; st.alignment = a;
            string x = Idioma.T(s);
            if (ajustar) while (st.fontSize > 12 && st.CalcSize(new GUIContent(x)).x > r.width) st.fontSize -= 2;
            if (sombra) { st.normal.textColor = new Color(0, 0, 0, c.a * 0.7f); GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), x, st); }
            st.normal.textColor = c; GUI.Label(r, x, st);
        }

        public void Dibujar(float W, float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            var gp = GestorPartida.Instancia;
            float franja = H * 0.115f * Mathf.SmoothStep(0, 1, t / 0.5f);
            Tema.Caja(new Rect(0, 0, W, franja), Color.black, 0);
            Tema.Caja(new Rect(0, H - franja, W, franja), Color.black, 0);

            if (victoria)
            {
                DibujarVictoria(W, H, franja);
                if (t > 1f) Letra(new Rect(W - 330, 14, 300, 30), "Espacio: saltar", 18, Tema.Apagado, TextAnchor.MiddleRight);
                return;
            }
            if (t < TPuerta + 0.1f)
            {
                // el cartel del final, a lo ancho
                float e = Mathf.SmoothStep(0, 1, t / 0.35f), fuera = Mathf.InverseLerp(TPuerta + 0.1f, TPuerta - 0.2f, t);
                float ancho = 1080 * e, y = H * 0.24f;
                Tema.Caja(new Rect(W / 2 - ancho / 2, y, ancho, 150), Tema.Hex(0x14060A, 0.88f * fuera), 0);
                Tema.Caja(new Rect(W / 2 - ancho / 2, y, ancho, 5), Tema.ConAlfa(Tema.Peligro, fuera), 0);
                Tema.Caja(new Rect(W / 2 - ancho / 2, y + 145, ancho, 5), Tema.ConAlfa(Tema.Peligro, fuera), 0);
                float a = Mathf.InverseLerp(0.2f, 0.5f, t) * fuera;
                Letra(new Rect(W / 2 - 520, y + 12, 1040, 84), "TURNO PERDIDO", 72, Tema.ConAlfa(Tema.Peligro, a));
                string motivo = gp.SalaCaida ? "¡La sala se ha caído!" : $"Te faltaron {gp.NivelActual.estrella1 - gp.Puntos} puntos para la primera estrella";
                Letra(new Rect(W / 2 - 520, y + 94, 1040, 40), motivo, 26, Tema.ConAlfa(Tema.Tinta, a));
            }

            bool varios = dobles.Count > 1;
            string frase = t < TFila + 0.2f ? "" : t < TFila + 2.2f ? "«¿Quién llevaba esta sala?»" : t < TEchar ? varios ? "«Da igual. Recoged vuestras cosas: estáis todos en la calle.»" : "«Da igual. Recoge tus cosas: estás en la calle.»"
                : t < TPortazo ? varios ? "«¡Fuera! ¡El siguiente!»" : "«¡Fuera!»" : "";
            if (frase != "")
            {
                Letra(new Rect(W / 2 - 700, H - franja + 8, 1400, 28), "Recursos Rumanos", 20, Tema.Acento);
                Letra(new Rect(W / 2 - 700, H - franja + 36, 1400, franja - 48), frase, 32, Tema.Tinta);
            }

            if (t >= TFila && t < TEchar) Fichas(W, H - franja - 118);

            if (t >= TSello)
            {
                // el sello, estampado sobre la imagen
                float k = Mathf.Clamp01((t - TSello) / 0.13f), esc = Mathf.Lerp(2.6f, 1f, k * k);
                var antes = GUI.matrix;
                GUI.matrix = antes * Matrix4x4.TRS(new Vector3(W / 2, H * 0.52f, 0), Quaternion.Euler(0, 0, -9f), Vector3.one * esc);
                var rojo = Tema.Hex(0xE0302A, k);
                GUI.DrawTexture(new Rect(-430, -95, 860, 190), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.08f, 0.01f, 0.01f, 0.55f * k), 0, 14);
                GUI.DrawTexture(new Rect(-430, -95, 860, 190), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, rojo, 12, 14);
                Letra(new Rect(-400, -80, 800, 160), varios ? "DESPEDIDOS" : "DESPEDIDO", 122, rojo, TextAnchor.MiddleCenter, false);
                GUI.matrix = antes;
            }
            if (t > 1f) Letra(new Rect(W - 330, 14, 300, 30), "Espacio: saltar", 18, Tema.Apagado, TextAnchor.MiddleRight);
        }

        /// <summary>Una ficha por técnico, como la foto del equipo al final de una partida.</summary>
        void Fichas(float W, float y)
        {
            int n = dobles.Count;
            if (n == 0) return;
            float ancho = Mathf.Min(300, (W - 60) / n), x0 = W / 2 - ancho * n / 2;
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.SmoothStep(0, 1, (t - TFila - 0.3f - i * 0.12f) / 0.3f);
                if (k <= 0) continue;
                var d = dobles[i];
                var r = new Rect(x0 + i * ancho + 5, y + (1 - k) * 40, ancho - 10, 104);   // en el mismo orden que se ven
                Tema.Marco(r, Tema.ConAlfa(Tema.Panel, 0.92f * k), Tema.ConAlfa(Tema.Peligro, k));
                var foto = Personajes.Retrato(d.personaje);
                float x = r.x + 10;
                if (foto && ancho > 200) { GUI.DrawTexture(new Rect(x, r.y + 10, 84, 84), foto, ScaleMode.ScaleAndCrop, true, 0, new Color(0.75f, 0.75f, 0.78f, k), 0, 6); x += 94; }
                float w = r.xMax - x - 8;
                Letra(new Rect(x, r.y + 8, w, 30), d.nombre, 22, Tema.ConAlfa(Tema.Tinta, k), TextAnchor.MiddleLeft, false);
                Letra(new Rect(x, r.y + 40, w, 24), $"Reparaciones: {d.reparaciones}", 17, Tema.ConAlfa(Tema.Apagado, k), TextAnchor.MiddleLeft, false);
                Letra(new Rect(x, r.y + 66, w, 26), "Finiquito: 0 €", 18, Tema.ConAlfa(Tema.Peligro, k), TextAnchor.MiddleLeft, false);
            }
        }
    }

    /// <summary>El de personal: el mismo muñeco que los demás de la sala, movido por la cinemática.</summary>
    public class DePersonal : Npc
    {
        public enum Gesto { Nada, Senalar, Sacudirse, Firmar, Susto, Aplastado, Mareado, Caido }
        Gesto gesto;
        float patada, peso;

        protected override void Start() { colorCuerpo = new Color(0.12f, 0.13f, 0.18f); base.Start(); }
        protected override void Update() { }   // lo mueve RecursosRumanos

        public void IrA(Vector3 p, Vector3 mira, Gesto g)
        {
            var d = p - transform.position; d.y = 0;
            transform.position = Vector3.MoveTowards(transform.position, p, 4.5f * Time.deltaTime);
            var hacia = g == Gesto.Senalar || d.magnitude < 0.02f ? mira : d;   // señalando, no deja de mirar a la fila
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(hacia), Time.deltaTime * 10f);
            if (g != gesto) { gesto = g; peso = 0; }
            patada = 0;
        }

        public void Patada(float k) { patada = k; }

        // ---- la escena de la victoria: aquí no anda solo, lo colocan ----
        float desde;
        public void Poner(Gesto g, bool yaHecho = false) { gesto = g; peso = yaHecho ? 1 : 0; desde = yaHecho ? -9 : Time.time; }
        public void Llevar(Vector3 p, Vector3 mira) { transform.SetPositionAndRotation(p, Quaternion.LookRotation(mira)); }
        public Vector3 Cabeza => cuerpo ? cuerpo.TransformPoint(new Vector3(0, 1.55f, 0)) : transform.position + Vector3.up * 1.5f;

        void PoseVictoria()
        {
            float s = Time.time - desde, k = Mathf.SmoothStep(0, 1, peso);
            cuerpo.localScale = Vector3.one;
            if (gesto == Gesto.Firmar || gesto == Gesto.Susto)
            {
                // sentado: firma, y al oír los pasos deja de mover la mano; con la puerta por los aires se levanta con las manos arriba
                float de = gesto == Gesto.Susto ? k : 0;
                cuerpo.localPosition = Vector3.Lerp(new Vector3(0, -0.12f, 0), new Vector3(0, 0.05f * Mathf.Abs(Mathf.Sin(s * 14f)), 0), de);
                cuerpo.localRotation = Quaternion.Euler(Mathf.Lerp(s < 1.45f ? 13 : 2, Mathf.Lerp(-7, 23, Mathf.SmoothStep(0, 1, (s - 0.7f) / 0.35f)), de), 0, 0);
                for (int i = 0; i < 2; i++)
                {
                    piernas[i].localRotation = Quaternion.Euler(Mathf.Lerp(-82, 0, de), 0, 0);
                    float firma = i == 1 && s < 1.5f ? Mathf.Sin(s * 17f) * 7f : 0;
                    brazos[i].localRotation = Quaternion.Slerp(Quaternion.Euler(-58 + firma, (i == 0 ? 14 : -14) + firma, 0), s < 0.85f ? Quaternion.Euler(-160 + 12 * Mathf.Sin(s * 22f + i), 0, i == 0 ? -18 : 18) : Quaternion.Euler(i == 0 ? -50 : -100 + 14 * Mathf.Sin(s * 13f), 0, i == 0 ? -10 : 0), de);
                }
            }
            else if (gesto == Gesto.Aplastado)
            {
                float q = Mathf.Clamp01(s / 0.1f) * Mathf.Exp(-s * 1.5f);   // se encoge como un acordeón y rebota
                cuerpo.localScale = new Vector3(1 + 0.2f * q, 1 - 0.32f * q, 1 + 0.2f * q);
                cuerpo.localRotation = Quaternion.Euler(8 * q, 0, 0);
                for (int i = 0; i < 2; i++) brazos[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? -75 : 75) * q);
            }
            else if (gesto == Gesto.Mareado)
            {
                cuerpo.localRotation = Quaternion.Euler(9 * Mathf.Sin(s * 5.1f), 0, 13 * Mathf.Sin(s * 6.3f));
                for (int i = 0; i < 2; i++) { brazos[i].localRotation = Quaternion.Euler(24 * Mathf.Sin(s * 6f + i * 2), 0, i == 0 ? -34 : 34); piernas[i].localRotation = Quaternion.Euler((i == 0 ? 24 : -24) * Mathf.Sin(s * 11f), 0, 0); }
            }
            else
            {
                float q = Mathf.Clamp01(s / 0.36f); q *= q;   // tieso como una tabla
                cuerpo.localRotation = Quaternion.Euler(-88 * q, 0, 0);
                cuerpo.localPosition = new Vector3(0, 0.17f * q + (s > 0.36f ? 0.07f * Mathf.Exp(-(s - 0.36f) * 9f) * Mathf.Abs(Mathf.Sin((s - 0.36f) * 16f)) : 0), 0);
                for (int i = 0; i < 2; i++) { brazos[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? -70 : 70) * q); piernas[i].localRotation = Quaternion.Euler(s > 0.36f && s < 1.1f ? -16 * Mathf.Abs(Mathf.Sin((s - 0.36f) * 12f + i)) : 0, 0, (i == 0 ? -9 : 9) * q); }
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!cuerpo) return;
            peso = Mathf.MoveTowards(peso, 1, Time.deltaTime * 4f);
            if (gesto >= Gesto.Firmar) { PoseVictoria(); return; }
            if (gesto == Gesto.Senalar)
                brazos[1].localRotation = Quaternion.Slerp(brazos[1].localRotation, Quaternion.Euler(-82 + 14 * Mathf.Sin(Time.time * 9f), 8 * Mathf.Sin(Time.time * 4f), 0), peso);
            else if (gesto == Gesto.Sacudirse)
                for (int i = 0; i < 2; i++)
                    brazos[i].localRotation = Quaternion.Slerp(brazos[i].localRotation, Quaternion.Euler(-62 + (i == 0 ? 14 : -14) * Mathf.Sin(Time.time * 13f), i == 0 ? 24 : -24, 0), peso);
            if (patada > 0)
            {
                piernas[1].localRotation = Quaternion.Euler(-95 * patada, 0, 0);
                cuerpo.localRotation = Quaternion.Euler(-14 * patada, 0, 0);
            }
            else cuerpo.localRotation = Quaternion.identity;
        }
    }
}
