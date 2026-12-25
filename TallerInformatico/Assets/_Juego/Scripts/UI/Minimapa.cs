using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Minimapa (abajo a la derecha) y mapa grande (tecla "Mapa", N por defecto).
    /// Encima de un plano del aula generado al cargar la escena: dónde está cada cosa (la foto de las piezas de cada
    /// mostrador, las herramientas, las máquinas, el teléfono...), lo que pide cada avería, los personajes y los jugadores.
    /// Lo que hace falta en ese momento sale más grande y con un anillo que late.
    /// Lo dibuja el HUD con <see cref="Dibujar"/>.
    /// </summary>
    public class Minimapa : MonoBehaviour
    {
        public static Minimapa Instancia { get; private set; }

        [Tooltip("Zona del mundo que se ve (x, z, ancho, fondo)")]
        public Rect mundo = new Rect(-15f, -10f, 30f, 20f);

        /// <summary>¿Está abierto el mapa grande?</summary>
        public bool Grande { get; private set; }

        // salas: nombre y centro (x, z)
        static (string nombre, Vector2 pos)[] Salas => Mapas.EnCircuito ? SalasCircuito : SalasTaller;
        static readonly (string nombre, Vector2 pos)[] SalasCircuito =
        {
            ("BOX A", new Vector2(-5.5f, 5.6f)), ("BOX B", new Vector2(5.5f, 5.6f)), ("BOX C", new Vector2(-6.6f, -5.2f)), ("BOX D", new Vector2(6.6f, -5.2f)), ("SALIDA", new Vector2(0f, 0.5f)),
        };
        static readonly (string nombre, Vector2 pos)[] SalasTaller =
        {
            ("SERVIDORES", new Vector2(8.5f, 5.9f)), ("TALLER", new Vector2(-9.5f, 6.8f)), ("ALMACÉN", new Vector2(-10f, -3.2f)),
            ("DESCANSO", new Vector2(11.7f, -7.1f)), ("PASILLO", new Vector2(0f, 0.6f)), ("MUELLE", new Vector2(0f, -6f)),
            ("LABORATORIO", new Vector2(0f, 6.6f)), ("PERSONAL", new Vector2(10.3f, -2.6f)), ("ASEO", new Vector2(6.5f, -8f)),
        };

        Texture2D foto;
        readonly List<Npc> npcs = new List<Npc>();
        float buscarNpcs;
        static Texture2D blanco, circulo, anillo, flecha;
        GUIStyle sala, leyenda, letra;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; if (foto) Destroy(foto); }

        void Start() { Rehacer(); }

        static readonly Rect MundoCircuito = new Rect(-12f, -8f, 24f, 16f);
        Rect mundoTaller;
        /// <summary>El plano del mapa que está puesto.</summary>
        public void Rehacer()
        {
            if (mundoTaller.width <= 0) mundoTaller = mundo;
            mundo = Mapas.EnCircuito ? MundoCircuito : mundoTaller;
            if (foto) Destroy(foto);
            GenerarPlano();
        }

        void Update()
        {
            var j = Jugador.Local;
            if (j && Input.GetKeyDown(Teclas.Tecla(0, Teclas.Accion.Mapa))) Grande = !Grande;
            var gp = GestorPartida.Instancia;
            if (Grande && gp && !gp.Jugando) Grande = false;
        }

        // Una textura estática por escena. Cada texel representa 12,5 cm en el aula.
        const int Ancho = 240, Alto = 160;
        readonly Vector2[] esquinas = new Vector2[4];
        static readonly Vector3[] vp = { Vector3.zero, Vector3.right, new Vector3(1,1), Vector3.up };

        void GenerarPlano()
        {
            var px = new Color32[Ancho * Alto];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(24,52,65,255);
            void Bloque(Bounds b, Color32 color)
            {
                int x0 = Mathf.FloorToInt(Ancho * Mathf.InverseLerp(mundo.xMin,mundo.xMax,b.min.x));
                int x1 = Mathf.CeilToInt(Ancho * Mathf.InverseLerp(mundo.xMin,mundo.xMax,b.max.x));
                int y0 = Mathf.FloorToInt(Alto * Mathf.InverseLerp(mundo.yMin,mundo.yMax,b.min.z));
                int y1 = Mathf.CeilToInt(Alto * Mathf.InverseLerp(mundo.yMin,mundo.yMax,b.max.z));
                for (int y=y0; y<y1; y++)
                    for (int x=x0; x<x1; x++) px[y*Ancho+x]=color;
            }
            // todos los muebles con colisión (antes solo salían los del aula vieja: el laboratorio, el muelle y la oficina
            // se veían vacíos). Fuera: límites, suelo, lo que se mueve y las estaciones, que van después con su color.
            foreach (var b in FindObjectsByType<BoxCollider>())
            {
                if (!b.enabled || b.isTrigger || b.name == "Pared" || b.name == "Suelo" || b.name == "Muro") continue;
                var bb = b.bounds;
                if (bb.max.y < .45f || bb.min.y > 1.2f || bb.center.z < mundo.yMin || bb.center.z > mundo.yMax) continue;
                if (b.GetComponentInParent<Estacion>() || b.GetComponentInParent<Npc>() || b.GetComponentInParent<Jugador>()) continue;
                Bloque(bb, new Color32(50,86,101,255));
            }
            foreach (var e in FindObjectsByType<Estacion>())
            {
                if (e is EnSuelo || e is Carrito || e is Furgoneta || e is Charco || e is CableSuelo || !e.TryGetComponent<BoxCollider>(out var b)) continue;
                Bloque(b.bounds, e is Servidor ? new Color32(51,140,159,255) :
                    new Color32(84,112,120,255));
            }
            foreach (var b in FindObjectsByType<BoxCollider>()) if (b.name == "Muro") Bloque(b.bounds, new Color32(226,219,200,255));   // las paredes del circuito
            // Consultar solo la malla de colisión, sin techo, recortes ni luces del escenario.
            foreach (var muro in FindObjectsByType<MeshCollider>())
            {
                if (!muro.enabled || !muro.name.StartsWith("colision_paredes")) continue;
                var caja = muro.bounds;
                for (int y=0; y<Alto; y++)
                for (int x=0; x<Ancho; x++)
                {
                    float wx = mundo.xMin+(x+.5f)*mundo.width/Ancho;
                    float wz = mundo.yMin+(y+.5f)*mundo.height/Alto;
                    if (wx<caja.min.x || wx>caja.max.x || wz<caja.min.z || wz>caja.max.z) continue;
                    var rayo = new Ray(new Vector3(wx,caja.max.y+.1f,wz),Vector3.down);
                    if (muro.Raycast(rayo,out var hit,caja.size.y+.2f) && hit.point.y>.35f)
                        px[y*Ancho+x]=new Color32(226,219,200,255);
                }
            }
            foto = new Texture2D(Ancho,Alto,TextureFormat.RGBA32,false)
                { name="Plano del taller", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
            foto.SetPixels32(px);
            foto.Apply(false,true);
        }

        void DibujarObras(Rect r)
        {
            var aula=GestorAula.Instancia;
            if (!aula) return;
            for (int i=0; i<aula.tramosObras.Count; i++)
            {
                if (!aula.TramoCerrado(i)) continue;
                var b=aula.tramosObras[i];
                var centro=APantalla(new Vector3(b.center.x,0,b.center.y),r);
                float ancho=Mathf.Max(4,r.width*b.width/mundo.width);
                float alto=Mathf.Max(4,r.height*b.height/mundo.height);
                Tema.Caja(new Rect(centro.x-ancho/2,centro.y-alto/2,ancho,alto),Tema.Hex(0xFFB338),0);
            }
        }

        // ------------------------------------------------------------------ dibujo
        Vector2 APantalla(Vector3 p, Rect r)
        {
            float u = Mathf.InverseLerp(mundo.xMin, mundo.xMax, p.x);
            float v = Mathf.InverseLerp(mundo.yMin, mundo.yMax, p.z);
            return new Vector2(r.x + u * r.width, r.y + (1 - v) * r.height);
        }

        static void Texturas()
        {
            if (blanco) return;
            blanco = Texture2D.whiteTexture;
            circulo = Disco(64, false);
            anillo = Disco(64, true);
            flecha = new Texture2D(48, 48, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 48; y++)
                for (int x = 0; x < 48; x++)
                {
                    // flecha hacia arriba (punta en y alta) con muesca atrás; 16 muestras por punto, para que no salga a escalones
                    int dentro = 0;
                    for (int m = 0; m < 16; m++)
                    {
                        float u = Mathf.Abs((x + (m % 4 + 0.5f) / 4f - 24f) / 24f), v = (y + (m / 4 + 0.5f) / 4f - 24f) / 24f;
                        if (v < 0.95f - u * 2f && v > -0.38f - u * 0.62f) dentro++;
                    }
                    flecha.SetPixel(x, y, new Color(1, 1, 1, dentro / 16f));
                }
            flecha.Apply();
        }

        static Texture2D Disco(int n, bool hueco)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01((1f - d) * c);
                    if (hueco) a *= Mathf.Clamp01((d - 0.78f) * c);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return t;
        }

        static void Pintar(Texture t, Vector2 c, float tam, Color col, float angulo = 0)
        {
            var antes = GUI.color; var m = GUI.matrix;
            if (angulo != 0) Tema.Girar(angulo, c);
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - tam / 2, c.y - tam / 2, tam, tam), t);
            GUI.color = antes; GUI.matrix = m;
        }

        static void Linea(Vector2 a, Vector2 b, float grosor, Color col)
        {
            var d = b - a;
            float largo = d.magnitude;
            if (largo < 0.5f) return;
            var antes = GUI.color; var m = GUI.matrix;
            Tema.Girar(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.color = col;
            GUI.DrawTexture(new Rect(a.x, a.y - grosor / 2, largo, grosor), blanco);
            GUI.color = antes; GUI.matrix = m;
        }

        // ------------------------------------------------------------------ qué hay en cada sitio
        class Punto
        {
            public Vector2 p; public float radio, peso, alfa; public IconoDe.Cosa que; public Color aro; public bool late, hueco;
            public string aviso; public Color colorAviso;
        }
        readonly List<Punto> puntos = new List<Punto>(), libres = new List<Punto>();

        /// <summary>hueco = sin disco, solo el dibujo (lo que está siempre ahí y no hay que ir a buscar).</summary>
        Punto Apuntar(Vector2 p, IconoDe.Cosa que, Color aro, float radio, bool late = false, bool hueco = false)
        {
            Punto q;
            if (libres.Count > 0) { q = libres[libres.Count - 1]; libres.RemoveAt(libres.Count - 1); } else q = new Punto();
            q.p = p; q.que = que; q.aro = aro; q.radio = radio; q.late = late; q.hueco = hueco;
            q.peso = late ? 0.5f : 1f; q.alfa = 1f; q.aviso = null;
            puntos.Add(q);
            return q;
        }

        static bool LlevaAlguien(System.Func<ObjetoDef, bool> vale)
        {
            foreach (var j in Jugador.Todos) if (j && j.EsPropio && j.Lleva && vale(j.Lleva.Def)) return true;
            return false;
        }

        void Reunir(Rect r, float k)
        {
            libres.AddRange(puntos); puntos.Clear();
            Color filo = Tema.Hex(0x7E9DA8), gris = Tema.Hex(0xB9CDD4);
            foreach (var e in IconoDe.Estaciones())
            {
                if (!e || !e.isActiveAndEnabled) continue;
                var pos = e.transform.position;
                if (!mundo.Contains(new Vector2(pos.x, pos.z)) && !(e is Furgoneta)) continue;
                var p = APantalla(pos, r);
                var que = IconoDe.Sitio(e);
                if (!que.Hay) continue;
                switch (e)
                {
                    case Servidor s:
                        if (s.Roto)
                        {
                            var q = Apuntar(p, que, IconoDe.Urgencia(s), 12.5f * k, true);
                            if (s.EnLlamas) { q.aviso = "llama"; q.colorAviso = Tema.Hex(0xFF8A2A); }
                            else if (s.Doble) { q.aviso = "gente"; q.colorAviso = Tema.Info; }
                        }
                        else if (s.Estado == Servidor.EstadoServidor.Vacio) Apuntar(p, que, Tema.Info, 7f * k);
                        break;
                    case Dispensador d:
                    {
                        bool falta = Necesidades.Falta(d.objeto), vacio = !d.Ilimitado && d.existencias <= 0;
                        var q = Apuntar(p, que, vacio ? Tema.Peligro : falta ? Tema.Acento : filo, (falta ? 10f : 8f) * k, falta);
                        if (vacio) { q.alfa = 0.55f; q.aviso = "tienda"; q.colorAviso = Tema.Peligro; }
                        break;
                    }
                    case EstacionProceso m:
                    {
                        // la foto de lo que sale; si está hecho o hay que llevarle algo, se destaca
                        bool trabaja = m.Contenido && m.Acepta(m.Contenido.Def), hecho = m.Contenido && !trabaja;
                        bool toca = !m.Contenido && LlevaAlguien(m.Acepta);
                        Apuntar(p, que, hecho ? Tema.Ok : trabaja ? Tema.Info : toca ? Tema.Acento : Tema.Info, (hecho || toca ? 10.5f : 8.5f) * k, hecho || toca);
                        break;
                    }
                    case Papelera _:
                    {
                        bool toca = LlevaAlguien(o => o.esRoto);
                        Apuntar(p, IconoDe.Dibujo("reciclar", toca ? Tema.Ok : gris), Tema.Ok, (toca ? 10.5f : 6f) * k, toca, !toca);
                        break;
                    }
                    case Telefono t: Suelto(p, "telefono", t.Sonando, Tema.Acento, gris, k); break;
                    case Impresora im: Suelto(p, "impresora", im.Atascada, Tema.Peligro, gris, k); break;
                    case CuadroElectrico _: Suelto(p, "rayo", GestorEnergia.Instancia && GestorEnergia.Instancia.Apagon, Tema.Acento, gris, k); break;
                    case OrdenadorPizarra pc: if (pc.Colgado) Apuntar(p, que, Tema.Peligro, 11.5f * k, true); else Suelto(p, "sistema", false, filo, gris, k); break;
                    case CajaMaterial cm: if (cm.TienePendrive) Apuntar(p, que, Tema.Acento, 11.5f * k, true); else Suelto(p, "caja", false, filo, gris, k); break;
                    case Furgoneta f: if (f.Estado == Furgoneta.Fase.Aparcada && f.Cajas > 0) Apuntar(p, que, Tema.Info, 12.5f * k, true); break;
                    case Charco _: case CableSuelo _: Apuntar(p, que, que.color, 9f * k); break;
                    case Cafetera _: case PuestoVendedor _: case PuestoContratar _: Suelto(p, que.icono, false, filo, gris, k); break;
                    case Carrito _: Apuntar(p, que, Tema.Crema, 8f * k); break;
                    default:   // piezas y herramientas sueltas, en el suelo o en una mesa (las rotas no: hay que tirarlas, no buscarlas)
                        if (e.Contenido && !e.Contenido.Def.esRoto)
                        {
                            bool falta = Necesidades.Falta(e.Contenido.Def);
                            Apuntar(p, que, falta ? Tema.Acento : Tema.Crema, (falta ? 11f : 8.5f) * k, falta);
                        }
                        break;
                }
            }
            Separar(r);
        }

        /// <summary>Lo que normalmente solo se señala con un dibujo y a veces pide que vaya alguien.</summary>
        void Suelto(Vector2 p, string icono, bool llama, Color c, Color normal, float k) =>
            Apuntar(p, IconoDe.Dibujo(icono, llama ? c : normal), c, (llama ? 12f : 6.5f) * k, llama, !llama);

        /// <summary>Los que caen encima unos de otros se apartan lo justo; los que piden ayuda apenas se mueven de su sitio.</summary>
        void Separar(Rect r)
        {
            for (int vuelta = 0; vuelta < 40; vuelta++)
            {
                bool quieto = true;
                for (int i = 0; i < puntos.Count; i++)
                    for (int j = i + 1; j < puntos.Count; j++)
                    {
                        var a = puntos[i]; var b = puntos[j];
                        float hace = a.radio + b.radio + 1f;
                        var d = b.p - a.p;
                        if (Mathf.Abs(d.x) >= hace || Mathf.Abs(d.y) >= hace) continue;
                        float lejos = d.magnitude;
                        if (lejos >= hace) continue;
                        if (lejos < 0.01f) { d = new Vector2(0.7f, i % 2 == 0 ? 0.7f : -0.7f); lejos = 1f; }
                        d *= (hace - lejos) / lejos / (a.peso + b.peso);
                        a.p -= d * a.peso; b.p += d * b.peso;
                        quieto = false;
                    }
                foreach (var q in puntos)
                    q.p = new Vector2(Mathf.Clamp(q.p.x, r.xMin + q.radio + 2, r.xMax - q.radio - 2), Mathf.Clamp(q.p.y, r.yMin + q.radio + 2, r.yMax - q.radio - 2));
                if (quieto) break;
            }
        }

        void PintarPuntos(bool losQueLaten, float k, float pulso)
        {
            foreach (var q in puntos)
            {
                if (q.late != losQueLaten) continue;
                if (q.hueco) { float l = q.radio * 2; Tema.Icono(new Rect(q.p.x - l / 2, q.p.y - l / 2, l, l), q.que.icono, Tema.ConAlfa(q.que.color, 0.8f)); continue; }
                if (q.late) Pintar(anillo, q.p, q.radio * (2.3f + 0.9f * pulso), Tema.ConAlfa(q.aro, 0.9f - 0.75f * pulso));
                Tema.Disco(q.p, q.radio * 2, q.que, q.aro, (q.late ? 2.4f : 1.4f) * Mathf.Max(1f, k * 0.8f), q.alfa);
                if (q.aviso != null) Tema.Insignia(q.p + new Vector2(0.72f, -0.72f) * q.radio, q.radio * 1.05f, q.aviso, q.colorAviso);
            }
        }

        void Estilos(float escala)
        {
            if (sala == null)
            {
                sala = Tema.Texto(14, Tema.ConAlfa(Tema.Tinta, 0.98f), true, TextAnchor.MiddleCenter);
                leyenda = Tema.Texto(13, Tema.Apagado, false, TextAnchor.MiddleLeft);
                letra = Tema.Texto(15, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            }
            sala.fontSize = Mathf.RoundToInt(12 * escala);
            sala.normal.textColor = Tema.ConAlfa(Tema.Tinta, Grande ? 0.75f : 0.5f);   // de fondo: lo que manda son los dibujos
        }

        /// <summary>Lo pinta en el rectángulo (coordenadas del HUD). En grande, ocupa el centro de la pantalla.</summary>
        public void Dibujar(Rect r, float W = 0, float H = 0)
        {
            Texturas();
            if (Grande && W > 0)
            {
                float alto = H * 0.78f, ancho = alto * mundo.width / mundo.height;
                if (ancho > W * 0.9f) { ancho = W * 0.9f; alto = ancho * mundo.height / mundo.width; }
                Tema.Caja(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.55f), 0);
                r = new Rect((W - ancho) / 2, (H - alto) / 2 - 10, ancho, alto);
            }
            if (Event.current.type != EventType.Repaint) return;   // no hay nada que pulsar
            float esc = r.width / 375f, k = Grande && W > 0 ? esc * 0.72f : esc;   // k: tamaño de los dibujos (en el grande sobra sitio)
            float escTexto = Mathf.Clamp(esc, 1f, 2.2f);   // el hueco crece con la letra: en el mapa grande los nombres salían cortados
            Estilos(escTexto);

            Tema.Marco(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), Tema.Panel, Tema.Linea);
            if (foto) GUI.DrawTexture(r, foto, ScaleMode.StretchToFill, false, 0, Color.white, 0, 4f);
            DibujarObras(r);

            // nombres de las salas
            foreach (var (nombre, pos) in Salas)
                GUI.Label(new Rect(APantalla(new Vector3(pos.x, 0, pos.y), r) - new Vector2(80, 12) * escTexto, new Vector2(160, 24) * escTexto), Idioma.T(nombre), sala);

            // lo que se ve en pantalla (el trapecio de la cámara sobre el suelo)
            foreach (var j in Jugador.Todos)
            {
                if (!j || !j.EsPropio || !j.camara || !j.vistaCenital) continue;
                if (JugadoresLocales.Compartida && j.numeroLocal > 0) continue;   // es la misma cámara
                var cam = j.camara;
                bool ok = true;
                for (int i = 0; i < 4; i++)
                {
                    var rayo = cam.ViewportPointToRay(vp[i]);
                    if (rayo.direction.y > -0.01f) { ok = false; break; }
                    float t = -rayo.origin.y / rayo.direction.y;
                    var p = rayo.origin + rayo.direction * t;
                    var s = APantalla(p, r);
                    esquinas[i] = new Vector2(Mathf.Clamp(s.x, r.xMin, r.xMax), Mathf.Clamp(s.y, r.yMin, r.yMax));
                }
                if (!ok) continue;
                // rectángulo recto que abarca lo visible (las líneas giradas se descolocaban con la escala del HUD)
                float x0 = Mathf.Min(esquinas[0].x, esquinas[1].x, esquinas[2].x, esquinas[3].x), x1 = Mathf.Max(esquinas[0].x, esquinas[1].x, esquinas[2].x, esquinas[3].x);
                float y0 = Mathf.Min(esquinas[0].y, esquinas[1].y, esquinas[2].y, esquinas[3].y), y1 = Mathf.Max(esquinas[0].y, esquinas[1].y, esquinas[2].y, esquinas[3].y);
                var c = Tema.ConAlfa(Tema.Tinta, 0.35f); float g = 1.5f;
                Tema.Caja(new Rect(x0, y0, x1 - x0, g), c, 0); Tema.Caja(new Rect(x0, y1 - g, x1 - x0, g), c, 0);
                Tema.Caja(new Rect(x0, y0, g, y1 - y0), c, 0); Tema.Caja(new Rect(x1 - g, y0, g, y1 - y0), c, 0);
            }

            float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            Reunir(r, k);
            PintarPuntos(false, k, pulso);
            PintarPuntos(true, k, pulso);

            // jefe y becario
            if (Time.unscaledTime > buscarNpcs)
            {
                buscarNpcs = Time.unscaledTime + 1f;
                npcs.Clear();
                npcs.AddRange(FindObjectsByType<Npc>(FindObjectsInactive.Exclude));
            }
            foreach (var n in npcs)
            {
                if (!n || !n.isActiveAndEnabled || n is Cliente) continue;
                var p = APantalla(n.transform.position, r);
                var c = n is Jefe ? Tema.Acento : n is Becario ? Tema.Ok : n is Ayudante ? Tema.Info : Tema.Apagado;
                Tema.Insignia(p, 17 * k, n is Jefe ? "corona" : n is Ayudante ? "llave" : "persona", c);
            }

            // jugadores: flecha hacia donde miran
            foreach (var j in Jugador.Todos)
            {
                if (!j) continue;
                bool yo = j == Jugador.Local;
                var p = APantalla(j.transform.position, r);
                var f = j.transform.forward;
                float ang = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                var col = ColorJugador.De(j);   // cada uno con su color (el de la ropa y el aro); el tuyo con borde blanco
                Pintar(flecha, p, (yo ? 25 : 20) * k, yo ? Color.white : Tema.ConAlfa(Color.black, 0.7f), ang);
                Pintar(flecha, p, (yo ? 19 : 16) * k, col, ang);
            }

            // power-ups caídos
            if (PowerUps.Instancia)
                foreach (var c in PowerUps.Instancia.Caidos)
                {
                    var p = APantalla(c.pos, r);
                    var col = PowerUps.Colores[(int)c.tipo];
                    float f = Mathf.Repeat(Time.unscaledTime * 0.9f, 1f);
                    Pintar(anillo, p, (18 + 18 * f) * k, Tema.ConAlfa(col, 1f - f));
                    Pintar(circulo, p, 20 * k, Tema.Fondo);
                    Pintar(PowerUps.Icono(c.tipo), p, 20 * k, Color.white);
                }

            // marcas de los compañeros ("¡aquí!"): anillo que se abre, del color de quien la pone
            foreach (var m in Marcas.Activas)
            {
                var p = APantalla(m.pos, r);
                float f = Mathf.Repeat(Time.unscaledTime * 1.2f, 1f);
                Pintar(anillo, p, (14 + 34 * f) * k, Tema.ConAlfa(m.color, 1f - f));
                Pintar(circulo, p, 12 * k, Color.white);
                Pintar(circulo, p, 9 * k, m.color);
            }

            // leyenda (en el grande) o la tecla que lo abre (en el pequeño)
            var tecla = Teclas.Nombre(Teclas.Tecla(0, Teclas.Accion.Mapa));
            if (Grande && W > 0)
            {
                float y = r.yMax + 26, x = r.x;
                void Texto(string texto) { var tx = Idioma.T(texto); float an = leyenda.CalcSize(new GUIContent(tx)).x; GUI.Label(new Rect(x + 20, y - 11, an + 6, 22), tx, leyenda); x += 48 + an; }
                void Disco(IconoDe.Cosa q, Color c, string texto) { Tema.Disco(new Vector2(x + 6, y), 26, q, c, 2.4f); Texto(texto); }
                void Ficha(string icono, Color c, string texto) { Tema.Insignia(new Vector2(x + 6, y), 24, icono, c); Texto(texto); }
                x += 8;
                Pintar(flecha, new Vector2(x + 4, y), 22, Jugador.Local ? ColorJugador.De(Jugador.Local) : Color.white); Texto("Tú");
                Disco("llave", Tema.Peligro, "Avería: lo que pide");
                Disco("mano", Tema.Hex(0x7E9DA8), "Piezas y herramientas");
                Disco("mano", Tema.Acento, "Hace falta ahora");
                Ficha("corona", Tema.Acento, "Jefe");
                Ficha("persona", Tema.Ok, "Becario");
                Ficha("llave", Tema.Info, "Ayudante");
                Ficha("rayo", PowerUps.Colores[0], "Power-up");
                TeclaMapa(new Vector2(r.xMax - 70, y), tecla, "cruz");
            }
            else TeclaMapa(new Vector2(r.x + 2, r.yMax + 26), tecla, "mapa");
        }

        void TeclaMapa(Vector2 p, string tecla, string icono)
        {
            float an = Mathf.Max(30, letra.CalcSize(new GUIContent(tecla)).x + 16);
            Tema.Tecla(new Rect(p.x, p.y - 14, an, 28), false);
            GUI.Label(new Rect(p.x, p.y - 16, an, 28), tecla, letra);
            Tema.Icono(new Rect(p.x + an + 8, p.y - 11, 22, 22), icono, Tema.Apagado);
        }
    }
}
