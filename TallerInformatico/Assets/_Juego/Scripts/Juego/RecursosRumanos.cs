using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// La puerta de Recursos Rumanos (el hueco de la pared este, por donde entran los contratados) y las cinemáticas del final del turno.
    /// Sin ninguna estrella, sale el de personal, pone al equipo en fila y lo echa a la calle (RecursosRumanosCalle); con alguna, el equipo
    /// le revienta la puerta (RecursosRumanosVictoria). Los planos, los focos y los personajes copiados están en RecursosRumanosCine.
    /// Cada ordenador la hace por su cuenta: no viaja nada por la red ni mueve a los jugadores.
    /// </summary>
    public partial class RecursosRumanos : MonoBehaviour
    {
        public static RecursosRumanos Instancia { get; private set; }
        /// <summary>La cinemática está en marcha: el HUD solo dibuja sus franjas y sus rótulos.</summary>
        public static bool EnCurso => Instancia && Instancia.t >= 0 && (!Instancia.acabada || EnCine);
        /// <summary>La cámara es suya (también al terminar, con los resultados delante).</summary>
        public static bool LlevaCamara => Instancia && Instancia.t >= (Instancia.victoria ? 0.02f : TPuerta);

        // el hueco: 1,5 m en la pared este, con el suelo de fuera detrás
        static readonly Vector3 Sitio = new Vector3(14.95f, 0, -2.6f);

        // el guion del despido, en segundos
        const float TPuerta = 2.1f, TAbre = TPuerta + 1.0f, TCara = TAbre + 1.3f, TFila = TCara + 1.6f, TVeredicto = TFila + 2.2f, TCalle = TVeredicto + 2.4f;
        const float Entre = 0.5f, Vuelo = 0.8f;
        float TPatada(int i) => TCalle + 0.7f + i * Entre;
        float TCaja => TPatada(Mathf.Max(0, cuantos - 1)) + Vuelo + 0.25f;   // les tira la caja con sus cosas
        float TPortazo => TCaja + 1.45f;
        float TSello => TPortazo + 0.35f;
        float TBanco => TSello + 1.35f;                                     // sentados bajo la lluvia
        float TFinal => TBanco + 2.6f;

        Transform hoja, luzDentro;
        Quaternion cerrada;
        float signo = 1, abre;           // 0 cerrada, 1 abierta
        float t = -1, mirarPuerta;
        bool acabada, alguien;
        int cuantos = 1;                 // los que salen en la escena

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
            bool fin = EnCine || gp.Fase == GestorPartida.Estado.Fin && gp.NivelActual && !gp.SinCinematica;
            bool despedidos = fin && EstrellasGuion == 0, ganado = fin && EstrellasGuion > 0;
            if (despedidos && t < 0) EmpezarDespido();
            if (ganado && t < 0) EmpezarVictoria();
            if (!fin && t >= 0) { Restaurar(); t = -1; }
            if (EnCine && acabada) { AcabarCine(); return; }

            float abrir = 0;
            if (t >= 0)
            {
                t += Time.deltaTime;
                if (!acabada && t > 1f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))) Saltar();
                while (pista < pistas.Count && t >= pistas[pista].cuando) pistas[pista++].que();
                if (victoria) MoverVictoria(); else MoverDespido();
                abrir = !victoria && t > TAbre && t < TCalle ? 1 : 0;
            }
            else
            {
                // en la partida se abre sola cuando entra o pasa un contratado
                if (Time.time > mirarPuerta) { mirarPuerta = Time.time + 0.2f; alguien = FindObjectsByType<Ayudante>().Any(a => (a.transform.position - Sitio).sqrMagnitude < 1.7f * 1.7f); }
                abrir = alguien ? 1 : 0;
            }
            float antes = abre;
            abre = Mathf.MoveTowards(abre, abrir, Time.deltaTime * (t >= 0 ? 9f : 2.5f));
            if (t < 0 && antes > 0 && abre <= 0) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Portazo, Sitio);
            if (hoja && antes != abre) hoja.rotation = Quaternion.AngleAxis(signo * 105f * Mathf.SmoothStep(0, 1, abre), Vector3.up) * cerrada;
        }

        // ------------------------------------------------------------------ guion: lo que pasa y cuándo
        readonly List<(float cuando, Action que)> pistas = new List<(float, Action)>();
        int pista;
        void Pista(float cuando, Action que) => pistas.Add((cuando, que));
        void OrdenarPistas() { var o = pistas.OrderBy(p => p.cuando).ToList(); pistas.Clear(); pistas.AddRange(o); pista = 0; }

        void Sonar(GestorSonido.Sonido s) => GestorSonido.Instancia?.TocarLocal(s);

        void Saltar()
        {
            pista = pistas.Count;   // lo que faltaba por pasar ya no pasa
            temblor = tiron = golpeLente = fogonazo = blanco = negro = 0;
            if (victoria) SaltarVictoria(); else SaltarDespido();
            acabada = true;
        }

        void EmpezarDespido()
        {
            t = 0; acabada = victoria = false; pistas.Clear();
            cuantos = EnCine ? ModoCine.Reparto : Mathf.Max(1, Jugador.Todos.Count(x => x && x.animator));
            Preparar();
            Sonar(GestorSonido.Sonido.Derrota);
            Pista(0.3f, () =>   // con el cartel delante, para que no se note
            {
                CrearCalle();
                GestorSonido.Instancia?.PrepararCine(GestorSonido.Sonido.Bum, GestorSonido.Sonido.Pisada, GestorSonido.Sonido.Zas, GestorSonido.Sonido.Lluvia, GestorSonido.Sonido.Trueno, GestorSonido.Sonido.Trombon);
            });
            Pista(TPuerta, AlDespacho);
            for (int i = 0; i < 3; i++) Pista(TPuerta + 0.12f + i * 0.31f, () => { Sonar(GestorSonido.Sonido.Pisada); temblor = Mathf.Max(temblor, 0.3f); });
            Pista(TAbre, () => { Sonar(GestorSonido.Sonido.Portazo); Sonar(GestorSonido.Sonido.Bum); Golpetazo(0.85f, 0.05f, 0.05f); });
            for (int i = 0; i < 3; i++) Pista(TAbre + 0.35f + i * 0.33f, () => { Sonar(GestorSonido.Sonido.Pisada); temblor = Mathf.Max(temblor, 0.22f); });
            Pista(TFila, EnFila);
            Pista(TVeredicto, EnVeredicto);
            Pista(TVeredicto + 1.25f, () => { Sonar(GestorSonido.Sonido.Bum); Golpetazo(0.4f, 0, 0.09f); });   // «…a la calle»
            Pista(TCalle - 0.16f, () => Sonar(GestorSonido.Sonido.Zas));
            PistasCalle();
            OrdenarPistas();
        }

        /// <summary>Corte a la puerta del despacho: ya mandan las copias, y los focos tapan un posible apagón.</summary>
        void AlDespacho()
        {
            HacerDobles();
            actor = new GameObject("De personal").AddComponent<DePersonal>();
            actor.transform.SetPositionAndRotation(new Vector3(16.5f, 0, -2.6f), Quaternion.Euler(0, -90, 0));
            actor.ceno = 1;
            fDentro = Foco(null, new Vector3(17.3f, 2.35f, -2.6f), new Vector3(13.7f, 0.5f, -2.6f), 60, 0.01f, new Color(1f, 0.83f, 0.58f), true);   // el contraluz de su despacho
            fActor = Foco(null, new Vector3(12.1f, 2.7f, -1.3f), new Vector3(13.7f, 1.3f, -2.6f), 62, 0.8f, new Color(1f, 0.92f, 0.82f), !Modesto);
            fFila = Foco(null, new Vector3(13.3f, 2.8f, -2.7f), new Vector3(12.2f, 1.1f, -4.95f), 82, 0.85f, new Color(1f, 0.95f, 0.88f), true);
            fContra = Foco(null, new Vector3(10.9f, 2.8f, -6.0f), new Vector3(12.4f, 1.2f, -4.6f), 85, 0.5f, new Color(0.45f, 1f, 0.8f));
            fRotulo = Foco(null, new Vector3(13.75f, 3.05f, -2.6f), new Vector3(14.95f, 2.45f, -2.6f), 74, 0.5f, new Color(1f, 0.9f, 0.74f));
            focos.AddRange(new[] { fDentro, fActor, fFila, fContra, fRotulo });
            fFila.enabled = fContra.enabled = false;
        }
        Light fDentro, fActor, fFila, fContra, fRotulo;

        void EnFila()
        {
            fActor.enabled = fDentro.enabled = false; fFila.enabled = true; fContra.enabled = !Modesto;
            int n = dobles.Count;
            for (int i = 0; i < n; i++) dobles[i].t.SetPositionAndRotation(new Vector3(EnLaFila(i), 0, -4.95f), Quaternion.Euler(0, 8f - i * 3f, 0));
        }
        float EnLaFila(int i) => 12.2f + ((dobles.Count - 1) / 2f - i) * 0.66f;
        /// <summary>El hueco de la fila por el que se le ve desde detrás.</summary>
        float Hueco => dobles.Count == 1 ? 12.72f : dobles.Count % 2 == 0 ? 12.2f : 12.53f;

        void EnVeredicto()
        {
            // se separan un poco para que quepa él en medio: en la cámara no se nota
            for (int i = 0; i < dobles.Count; i++)
            {
                float x = EnLaFila(i); if (dobles.Count > 1) x += x > Hueco ? 0.16f : -0.16f;
                dobles[i].t.SetPositionAndRotation(new Vector3(x, 0, -4.95f), Quaternion.identity);
            }
            actor.Llevar(new Vector3(Hueco, 0, -3.5f), Vector3.back);
            actor.Poner(DePersonal.Gesto.Senalar);
            fFila.transform.SetPositionAndRotation(new Vector3(Hueco - 1.7f, 2.75f, -5.4f), Quaternion.LookRotation(new Vector3(Hueco, 1.35f, -3.5f) - new Vector3(Hueco - 1.7f, 2.75f, -5.4f)));
            fFila.spotAngle = 58;
            fContra.transform.SetPositionAndRotation(new Vector3(Hueco + 1.3f, 2.8f, -2.2f), Quaternion.LookRotation(new Vector3(Hueco, 1.3f, -4.4f) - new Vector3(Hueco + 1.3f, 2.8f, -2.2f)));
            fContra.color = new Color(1f, 0.85f, 0.65f); Nivel(fContra, 0.8f);
            fActor.enabled = true; fActor.shadows = LightShadows.None; fActor.spotAngle = 44; Nivel(fActor, 0.75f);
            fActor.transform.SetPositionAndRotation(new Vector3(Hueco + 0.5f, 2.35f, -4.75f), Quaternion.LookRotation(new Vector3(-0.5f, -0.85f, 1.25f)));
        }

        void MoverDespido()
        {
            fondoMusica = Mathf.MoveTowards(fondoMusica, acabada ? 0.45f : 0f, Time.deltaTime * 1.4f);
            if (t < TPuerta)   // la imagen se queda sin color
            {
                float k = Suave(0.1f, 1.3f, t);
                Lente.Saturacion = Mathf.Lerp(1, 0.18f, k); Lente.Exposicion = Mathf.Lerp(1, 0.72f, k); Lente.Vineta = 0.22f * k;
                negro = Suave(TPuerta - 0.16f, TPuerta - 0.02f, t);
                return;
            }
            if (!actor) return;
            if (t >= TCalle) { MoverCalle(); return; }
            negro = Mathf.Max(1 - Suave(TPuerta, TPuerta + 0.35f, t), Suave(TCalle - 0.14f, TCalle - 0.01f, t));
            Lente.Saturacion = 0.92f; Lente.Exposicion = 1.05f; Lente.Vineta = 0.1f;
            Lente.Sombras = new Color(-0.015f, 0, 0.03f); Lente.Luces = new Color(0.03f, 0.012f, -0.02f);
            float luz = Mathf.SmoothStep(0, 1, abre);
            Nivel(fDentro, 1.5f * luz * (t < TFila ? 1 : 0));
            Lente.Sol = new Vector3(16.3f, 1.75f, -2.6f); Lente.ColorRayos = new Color(1f, 0.85f, 0.6f); Lente.Rayos = t < TCara ? 0.85f * luz : 0;

            if (t < TCara)
            {
                if (t > TAbre + 0.05f) actor.IrA(new Vector3(13.65f, 0, -2.6f), Vector3.left, DePersonal.Gesto.Nada, 2.35f);
                actor.mira = new Vector3(11.5f, 1.3f, -3.4f);
            }
            else if (t < TFila)
            {
                actor.IrA(new Vector3(13.65f, 0, -2.6f), new Vector3(-1f, 0, -0.55f), DePersonal.Gesto.Hablar);
                actor.habla = t > TCara + 0.15f && t < TFila - 0.35f; actor.mira = new Vector3(12.1f, 1.25f, -3.9f);
            }
            else if (t < TVeredicto) { actor.habla = false; actor.Llevar(new Vector3(12.2f, 0, -1.2f), Vector3.back); }   // detrás de la cámara
            else { actor.habla = t > TVeredicto + 0.1f && t < TCalle - 0.55f; actor.mira = new Vector3(Hueco, 1.05f, -6f); }
        }

        Plano PlanoDespido()
        {
            if (t < TCara)
            {
                // desde el suelo: la puerta, los pasos, y sale él a contraluz
                float k = Suave(TPuerta, TCara, t);
                return Plano.Entre(new Plano(new Vector3(11.15f, 0.58f, -2.0f), new Vector3(14.9f, 1.52f, -2.62f), 3.0f, 0.004f, 0.8f), new Plano(new Vector3(11.8f, 0.62f, -2.12f), new Vector3(13.9f, 1.3f, -2.62f), 2.05f, 0.008f, 1f), k);
            }
            if (t < TFila)
            {
                float k = Mathf.InverseLerp(TCara, TFila, t); var c = actor.Cabeza;
                return new Plano(c + new Vector3(-1.55f + 0.12f * k, -0.12f, -0.4f + 0.03f * k), c + new Vector3(0, -0.09f, 0), Mathf.Lerp(0.92f, 0.8f, k), 0.016f, 0.8f, -2f);
            }
            if (t < TVeredicto)
            {
                // de cara en cara, por delante de la fila
                float k = Suave(TFila - 0.15f, TVeredicto + 0.15f, t); int n = dobles.Count;
                float x = n == 1 ? 12.2f : Mathf.Lerp(EnLaFila(0) + 0.15f, EnLaFila(n - 1) - 0.15f, k), z = n == 1 ? Mathf.Lerp(-3.05f, -3.4f, k) : -3.2f;
                return new Plano(new Vector3(x + 0.35f, 1.3f, z), new Vector3(x, 1.27f, -4.95f), n == 1 ? 1.1f : 1.02f, 0.011f, 0.7f);
            }
            {
                // desde detrás de la fila y desde abajo, con él señalando
                float k = Suave(TVeredicto, TCalle, t), g = Hueco + (dobles.Count == 1 ? 0.12f : 0);
                return new Plano(new Vector3(g, 1.1f, -6.05f + 0.3f * k), new Vector3(Hueco, 1.32f, -3.5f), Mathf.Lerp(1.5f, 1.25f, k), 0.013f, 0.9f, 2.5f);
            }
        }

        // ------------------------------------------------------------------ después de la animación: cuerpos y cámara
        void LateUpdate()
        {
            if (t < 0) return;
            foreach (var d in dobles) d.Soltar();
            if (victoria) CuerposVictoria();
            else if (t < TCalle)
                foreach (var d in dobles) { Inclinar(d.cabeza, d.t.right, t < TVeredicto ? 13 : 24); Inclinar(d.pecho, d.t.right, 6); }   // cabizbajos mientras les cae la bronca
            else CuerposCalle();
            foreach (var d in dobles) d.Guardar();
            if (LlevaCamara && (victoria || actor)) Rodar(victoria ? PlanoVictoria() : t < TCalle ? PlanoDespido() : PlanoCalle());
            fogonazo = Mathf.MoveTowards(fogonazo, 0, Time.deltaTime * 3.2f);
        }
        float fogonazo, blanco;   // destello, y espuma en la lente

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

        void Dice(float W, float H, float franja, string frase)
        {
            if (frase == "") return;
            Letra(new Rect(W / 2 - 700, H - franja + 8, 1400, 28), "Recursos Rumanos", 20, Tema.Acento);
            Letra(new Rect(W / 2 - 700, H - franja + 36, 1400, franja - 48), frase, 32, Tema.Tinta);
        }

        public void Dibujar(float W, float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            var gp = GestorPartida.Instancia;
            float franja = H * Franja * Mathf.SmoothStep(0, 1, t / 0.5f);
            if (negro > 0) Tema.Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, negro), 0);
            if (fogonazo > 0 && !Opciones.SinSacudidas) Tema.Caja(new Rect(0, 0, W, H), new Color(0.93f, 0.96f, 1f, Mathf.Min(1, fogonazo)), 0);
            if (victoria) EspumaEnLaLente(W, H);
            Tema.Caja(new Rect(0, 0, W, franja), Color.black, 0);
            Tema.Caja(new Rect(0, H - franja, W, franja), Color.black, 0);
            if (t > 1f) Letra(new Rect(W - 330, 14, 300, 30), "Espacio: saltar", 18, Tema.Apagado, TextAnchor.MiddleRight);

            if (victoria) { DibujarVictoria(W, H, franja); return; }
            if (t < TPuerta)
            {
                // el cartel del final, a lo ancho
                float e = Mathf.SmoothStep(0, 1, t / 0.35f), fuera = Mathf.InverseLerp(TPuerta, TPuerta - 0.25f, t);
                float ancho = 1080 * e, y = H * 0.24f;
                Tema.Caja(new Rect(W / 2 - ancho / 2, y, ancho, 150), Tema.Hex(0x14060A, 0.88f * fuera), 0);
                Tema.Caja(new Rect(W / 2 - ancho / 2, y, ancho, 5), Tema.ConAlfa(Tema.Peligro, fuera), 0);
                Tema.Caja(new Rect(W / 2 - ancho / 2, y + 145, ancho, 5), Tema.ConAlfa(Tema.Peligro, fuera), 0);
                float a = Mathf.InverseLerp(0.2f, 0.5f, t) * fuera;
                Letra(new Rect(W / 2 - 520, y + 12, 1040, 84), "TURNO PERDIDO", 72, Tema.ConAlfa(Tema.Peligro, a));
                string motivo = EnCine || gp.SalaCaida || !gp.NivelActual ? "¡La sala se ha caído!" : $"Te faltaron {gp.NivelActual.estrella1 - gp.Puntos} puntos para la primera estrella";
                Letra(new Rect(W / 2 - 520, y + 94, 1040, 40), motivo, 26, Tema.ConAlfa(Tema.Tinta, a));
            }

            bool varios = dobles.Count > 1;
            Dice(W, H, franja, t < TCara + 0.1f ? "" : t < TFila + 0.25f ? "«¿Quién llevaba esta sala?»" : t < TVeredicto + 0.05f ? "" : t < TCalle - 0.1f ? varios ? "«Da igual. Recoged vuestras cosas: estáis todos en la calle.»" : "«Da igual. Recoge tus cosas: estás en la calle.»"
                : t > TCalle + 0.35f && t < TCaja ? varios ? "«¡Fuera! ¡El siguiente!»" : "«¡Fuera!»" : "");
            if (t >= TFila && t < TVeredicto) Fichas(W, H - franja - 118);

            if (t >= TSello && t < TBanco)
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
        }

        /// <summary>Una ficha por técnico, como la foto del equipo al final de una partida.</summary>
        void Fichas(float W, float y)
        {
            int n = dobles.Count;
            if (n == 0) return;
            float ancho = Mathf.Min(300, (W - 60) / n), x0 = W / 2 - ancho * n / 2;
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.SmoothStep(0, 1, (t - TFila - 0.15f - i * 0.8f / n) / 0.25f);
                if (k <= 0) continue;
                var d = dobles[i];
                var r = new Rect(x0 + i * ancho + 5, y + (1 - k) * 40, ancho - 10, 104);   // en el mismo orden en que se ven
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
}
