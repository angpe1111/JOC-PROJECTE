using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Mostrador del encargado del almacén, en el muelle de carga. Con E se abre el catálogo de CAJAS de piezas
    /// (el pedido es del equipo: lo ven y lo tocan todos). Al hacerlo se paga con los puntos del turno y sale la
    /// <see cref="Furgoneta"/>: llega al muelle con las cajas, hay que descargarla y llevar cada caja a su hueco del
    /// almacén. Mientras la furgoneta no se ha ido, no se puede pedir otra vez.
    /// En red lo lleva el anfitrión; los clics de los demás viajan como <see cref="Red.Accion.Vendedor"/>.
    /// </summary>
    public class PuestoVendedor : Estacion
    {
        public static PuestoVendedor Instancia { get; private set; }
        /// <summary>¿Tiene este ordenador el catálogo abierto? (mientras, el jugador no se mueve)</summary>
        public static bool Abierta => abiertaPor || cerradaEn == Time.frameCount;   // el Esc que la cierra no abre además la pausa
        static Jugador abiertaPor;
        static int cerradaEn = -1;

        [Header("Catálogo de cajas (mismo orden en las dos listas)")]
        public List<ObjetoDef> catalogo = new List<ObjetoDef>();
        public List<int> precios = new List<int>();
        public int maximoPedido = 6;

        public const int Enviar = -1, Quitar = 1000;   // códigos de la acción de red (0..n-1 = añadir esa caja)

        readonly List<int> pedido = new List<int>();
        public IReadOnlyList<int> Pedido => pedido;
        Dispensador[] huecos;

        Furgoneta Furgo => Furgoneta.Instancia;
        /// <summary>Se puede pedir: la furgoneta está libre (no viene ni está por descargar).</summary>
        public bool SePuedePedir => !Furgo || Furgo.Libre;

        protected override void Awake()
        {
            base.Awake();
            useGUILayout = false;
            Instancia = this;
        }

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            if (abiertaPor) abiertaPor = null;
        }

        public int Precio(int i) => i >= 0 && i < precios.Count ? Mathf.Max(1, Mathf.RoundToInt(precios[i] * Progreso.PrecioCajas)) : 0;
        public int Total { get { int t = 0; foreach (var i in pedido) t += Precio(i); return t; } }

        /// <summary>Lo que queda en el almacén de la pieza que trae esta caja.</summary>
        string Existencias(ObjetoDef caja)
        {
            if (huecos == null) huecos = FindObjectsByType<Dispensador>();
            int n = 0, max = 0;
            foreach (var d in huecos)
                if (d && !d.Ilimitado && caja && d.objeto == caja.contenidoCaja) { n += d.existencias; max += d.maximo; }
            return max > 0 ? $"{n}/{max}" : "";
        }

        protected override string IconoCartel => "tienda";
        public override void Pulsar(Jugador j) { }   // el catálogo se abre en el ordenador de cada uno (ver Jugador.PulsarAccion)
        public override bool Acepta(ObjetoDef def) => false;

        // ------------------------------------------------------------------ catálogo (en cada ordenador)
        public void Abrir(Jugador j)
        {
            if (!j || !j.EsPropio) return;
            abiertaPor = j;
        }

        public static void Cerrar() { if (abiertaPor) cerradaEn = Time.frameCount; abiertaPor = null; }

        /// <summary>Lo que pulsa un jugador en el catálogo: lo hace el anfitrión (o se le pide).</summary>
        public void Encargar(Jugador j, int codigo)
        {
            if (!Red.Simula) return;
            var gp = GestorPartida.Instancia;
            if (gp && !gp.Jugando) return;
            if (!SePuedePedir) { gp?.Aviso("Hay que descargar la furgoneta antes de pedir otra vez"); return; }
            if (codigo == Enviar)
            {
                if (pedido.Count == 0) return;
                int total = Total;
                if (gp && gp.Puntos < total) { gp.Aviso("No tenéis puntos suficientes para ese pedido"); return; }
                var cajas = new List<ObjetoDef>();
                foreach (var i in pedido) cajas.Add(catalogo[i]);
                if (Furgo && !Furgo.Enviar(cajas)) return;
                gp?.Sumar(-total);
                pedido.Clear();
                gp?.Aviso($"[furgoneta] [reloj] {Mathf.RoundToInt(Furgo ? Furgo.FaltaParaLlegar : 0)} s");
                GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Mision, transform.position);
                return;
            }
            if (codigo >= Quitar) { int i = codigo - Quitar; if (i >= 0 && i < pedido.Count) pedido.RemoveAt(i); return; }
            if (codigo < 0 || codigo >= catalogo.Count || !catalogo[codigo]) return;
            if (pedido.Count >= maximoPedido) { gp?.Aviso($"Como mucho {maximoPedido} cajas por pedido"); return; }
            pedido.Add(codigo);
        }

        void Update()
        {
            if (abiertaPor && (!abiertaPor.isActiveAndEnabled || Vector3.Distance(abiertaPor.transform.position, transform.position) > 3.2f)) Cerrar();
            if (abiertaPor && Input.GetKeyDown(KeyCode.Escape)) Cerrar();
        }

        // ------------------------------------------------------------------ red
        public override void EscribirRed(FastBufferWriter w)
        {
            base.EscribirRed(w);
            w.WriteValueSafe((byte)pedido.Count);
            foreach (var i in pedido) w.WriteValueSafe((byte)i);
        }

        public override void LeerRed(FastBufferReader r)
        {
            base.LeerRed(r);
            r.ReadValueSafe(out byte n);
            pedido.Clear();
            for (int i = 0; i < n; i++) { r.ReadValueSafe(out byte v); pedido.Add(v); }
        }

        // ------------------------------------------------------------------ ventana del catálogo
        GUIStyle sTitulo, sTexto, sApagado, sPrecio, sBoton, sBotonPrim, sBotonPeq;

        void Estilos()
        {
            if (sTitulo != null) return;
            sTitulo = Tema.Texto(Tema.TTitulo, Tema.Tinta, true);
            sTexto = Tema.Texto(Tema.TNormal, Tema.Tinta);
            sApagado = Tema.Texto(Tema.TPequeno, Tema.Apagado, false, TextAnchor.UpperLeft, true);
            sPrecio = Tema.Texto(Tema.TNormal, Tema.Acento, true, TextAnchor.MiddleRight);
            sBoton = Tema.Boton(Tema.TPequeno);
            sBotonPrim = Tema.Boton(Tema.TNormal, true);
            sBotonPeq = Tema.Boton(Tema.TPequeno);
            sBotonPeq.padding = new RectOffset(4, 4, 2, 2);
        }

        static void Etiq(Rect r, string t, GUIStyle s) => GUI.Label(r, Idioma.T(t), s);

        void OnGUI()
        {
            if (!abiertaPor || !abiertaPor.EsPropio) return;
            Estilos();
            GUI.depth = -10;
            float esc = Mathf.Max(0.35f, Mathf.Min(Screen.height / 1080f, Screen.width / 1600f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(esc, esc, 1));
            float W = Screen.width / esc, H = Screen.height / esc;
            const float ancho = 900; float alto = 260 + 40 * Mathf.Max(8, catalogo.Count) + 20;   // crece con el catálogo
            var marco = new Rect((W - ancho) / 2, (H - alto) / 2, ancho, alto);
            Tema.Placa(marco, Tema.Panel, true);
            float x = marco.x + 32, y = marco.y + 24;
            Tema.Icono(new Rect(x, y, 34, 34), "tienda", Tema.Acento);
            Etiq(new Rect(x + 48, y, 540, 40), "ENCARGADO DEL ALMACÉN", sTitulo);
            var gp = GestorPartida.Instancia;
            int puntos = gp ? gp.Puntos : 0;
            GUI.Label(new Rect(marco.xMax - 332, y + 4, 300, 30), $"{Idioma.T("Puntos")}: {puntos}", sPrecio);
            Etiq(new Rect(x, y + 40, ancho - 64, 40), "Pide cajas de piezas: llegan en furgoneta al muelle y hay que llevarlas al almacén. Se pagan con los puntos del turno.", sApagado);
            y += 92;

            bool aqui = SePuedePedir;
            // ---- catálogo (izquierda) ----
            float colAncho = 470;
            for (int i = 0; i < catalogo.Count; i++)
            {
                if (!catalogo[i]) continue;
                var fila = new Rect(x, y + i * 40, colAncho, 36);
                var dentro = catalogo[i].contenidoCaja ? catalogo[i].contenidoCaja : catalogo[i];   // la foto y el nombre, de lo que trae la caja
                Tema.Pieza(new Rect(fila.x, fila.y, 42, fila.height), dentro, dentro.color);
                Etiq(new Rect(fila.x + 52, fila.y + 4, 180, 30), dentro.nombre, sTexto);
                GUI.Label(new Rect(fila.x + 236, fila.y + 7, 90, 26), Existencias(catalogo[i]), sApagado);
                GUI.Label(new Rect(fila.x + 250, fila.y + 2, 100, 32), Precio(i).ToString(), sPrecio);
                GUI.enabled = aqui && pedido.Count < maximoPedido;
                if (GUI.Button(new Rect(fila.xMax - 108, fila.y + 2, 108, 32), Idioma.T("Añadir"), sBoton)) Pedir(i);
                GUI.enabled = true;
            }

            // ---- pedido (derecha) ----
            float px = x + colAncho + 30, pw = marco.xMax - 32 - px;
            Tema.Marco(new Rect(px, y - 6, pw, 380), Tema.PanelAlto, Tema.Linea, 6);
            Etiq(new Rect(px + 16, y + 2, pw - 32, 30), "Pedido", sTexto);
            float py = y + 40;
            for (int k = 0; k < pedido.Count; k++)
            {
                int i = pedido[k];
                if (i < 0 || i >= catalogo.Count || !catalogo[i]) continue;
                Etiq(new Rect(px + 16, py + k * 34, pw - 120, 30), catalogo[i].nombre, sApagado);
                GUI.Label(new Rect(px + pw - 110, py + k * 34, 50, 30), Precio(i).ToString(), sPrecio);
                GUI.enabled = aqui;
                if (GUI.Button(new Rect(px + pw - 48, py + k * 34, 32, 28), "x", sBotonPeq)) Pedir(Quitar + k);
                GUI.enabled = true;
            }
            if (pedido.Count == 0) Etiq(new Rect(px + 16, py, pw - 32, 60), "Todavía no hay nada en el pedido.", sApagado);
            GUI.Label(new Rect(px + 16, y + 300, pw - 32, 30), $"{Idioma.T("Total")}: {Total}", sPrecio);

            // ---- estado y botones ----
            float by = marco.yMax - 76;
            var f = Furgo;
            string estado = aqui
                ? (pedido.Count > 0 && Total > puntos ? Idioma.T("No tenéis puntos suficientes para ese pedido") : "")
                : f.Estado == Furgoneta.Fase.Llegando ? $"{Idioma.T("La furgoneta está en camino")} · {Mathf.CeilToInt(f.FaltaParaLlegar)} s"
                : f.Estado == Furgoneta.Fase.Aparcada ? Idioma.T($"Cajas por descargar: {f.Cajas}")
                : Idioma.T("La furgoneta se va");
            GUI.Label(new Rect(x, by + 8, 420, 40), estado, sApagado);
            GUI.enabled = aqui && pedido.Count > 0 && Total <= puntos;
            if (GUI.Button(new Rect(marco.xMax - 32 - 420, by, 240, 52), Idioma.T("Hacer pedido"), sBotonPrim)) Pedir(Enviar);
            GUI.enabled = true;
            if (GUI.Button(new Rect(marco.xMax - 32 - 164, by, 164, 52), Idioma.T("Cerrar (Esc)"), sBoton)) Cerrar();
        }

        void Pedir(int codigo)
        {
            if (abiertaPor) abiertaPor.PedirAlVendedor(codigo);
        }
    }
}
