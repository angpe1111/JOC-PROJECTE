using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Oficina de personal (el antiguo mostrador de reparaciones). Con E se abre la lista de ayudantes que se pueden
    /// contratar con los puntos del turno. Cada uno se contrata una vez por turno y trabaja solo hasta que acaba.
    /// En red lo lleva el anfitrión; los clics de los demás viajan como <see cref="Red.Accion.Contratar"/>.
    /// Que un ayudante esté contratado se ve en todos los ordenadores porque la foto de red copia si está activo.
    /// </summary>
    public class PuestoContratar : Estacion
    {
        public static PuestoContratar Instancia { get; private set; }
        /// <summary>¿Tiene este ordenador la ventana abierta? (mientras, el jugador no se mueve)</summary>
        public static bool Abierta => abiertaPor || cerradaEn == Time.frameCount;   // el Esc que la cierra no abre además la pausa
        static Jugador abiertaPor;
        static int cerradaEn = -1;

        public List<Ayudante> plantilla = new List<Ayudante>();
        [Tooltip("Por dónde entra el ayudante al contratarlo")] public Vector3 entrada;

        protected override void Awake()
        {
            base.Awake();
            useGUILayout = false;
            Instancia = this;
            foreach (var t in FindObjectsByType<TextMesh>()) if (t.text == "CONTRATAR") t.gameObject.SetActive(false);   // el rótulo del mostrador: ahora es un dibujo
        }

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            if (abiertaPor) abiertaPor = null;
        }

        protected override string IconoCartel => "gente";
        public override void Pulsar(Jugador j) { }   // la ventana se abre en el ordenador de cada uno (ver Jugador.PulsarAccion)
        public override bool Acepta(ObjetoDef def) => false;

        public void Abrir(Jugador j)
        {
            if (!j || !j.EsPropio) return;
            abiertaPor = j;
        }

        public static void Cerrar() { if (abiertaPor) cerradaEn = Time.frameCount; abiertaPor = null; }

        /// <summary>Contrata al ayudante i: lo hace el anfitrión (o se le pide).</summary>
        public void Contratar(Jugador j, int i)
        {
            if (!Red.Simula) return;
            var gp = GestorPartida.Instancia;
            if (gp && !gp.Jugando) return;
            if (i < 0 || i >= plantilla.Count || !plantilla[i]) return;
            var a = plantilla[i];
            if (a.Contratado) { gp?.Aviso("Ya está contratado"); return; }
            if (gp && gp.Puntos < a.precio) { gp.Aviso("No tenéis puntos suficientes"); return; }
            gp?.Sumar(-a.precio);
            a.Contratar(entrada);
            gp?.Aviso(Idioma.T("Contratado: {0}. Trabaja hasta que acabe el turno", Idioma.T(a.puesto)));
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Mision, transform.position);
        }

        void Update()
        {
            if (abiertaPor && (!abiertaPor.isActiveAndEnabled || Vector3.Distance(abiertaPor.transform.position, transform.position) > 4f)) Cerrar();
            if (abiertaPor && Input.GetKeyDown(KeyCode.Escape)) Cerrar();
        }

        // ------------------------------------------------------------------ ventana
        GUIStyle sTitulo, sTexto, sApagado, sPrecio, sBoton, sBotonPrim;

        void Estilos()
        {
            if (sTitulo != null) return;
            sTitulo = Tema.Texto(Tema.TTitulo, Tema.Tinta, true);
            sTexto = Tema.Texto(Tema.TNormal, Tema.Tinta, true);
            sApagado = Tema.Texto(Tema.TPequeno, Tema.Apagado, false, TextAnchor.UpperLeft, true);
            sPrecio = Tema.Texto(Tema.TNormal, Tema.Acento, true, TextAnchor.MiddleRight);
            sBoton = Tema.Boton(Tema.TPequeno);
            sBotonPrim = Tema.Boton(Tema.TNormal, true);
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
            const float ancho = 820;
            float alto = 190 + plantilla.Count * 120;
            var marco = new Rect((W - ancho) / 2, (H - alto) / 2, ancho, alto);
            Tema.Placa(marco, Tema.Panel, true);
            float x = marco.x + 32, y = marco.y + 24;
            Tema.Icono(new Rect(x, y, 34, 34), "gente", Tema.Acento);
            Etiq(new Rect(x + 48, y, 500, 40), "OFICINA DE PERSONAL", sTitulo);
            var gp = GestorPartida.Instancia;
            int puntos = gp ? gp.Puntos : 0;
            GUI.Label(new Rect(marco.xMax - 332, y + 4, 300, 30), $"{Idioma.T("Puntos")}: {puntos}", sPrecio);
            Etiq(new Rect(x, y + 40, ancho - 64, 40), "Contrata ayuda con los puntos del turno. Cada ayudante trabaja solo hasta que acaba el turno.", sApagado);
            y += 96;

            for (int i = 0; i < plantilla.Count; i++)
            {
                var a = plantilla[i];
                if (!a) continue;
                var fila = new Rect(x, y + i * 120, ancho - 64, 108);
                Tema.Marco(fila, Tema.PanelAlto, Tema.Linea, 6);
                Tema.Ranura(new Rect(fila.x + 14, fila.y + 16, 76, 76)); Tema.Icono(new Rect(fila.x + 28, fila.y + 30, 48, 48), a.oficio == Ayudante.Oficio.Mozo ? "tareas" : "llave", a.oficio == Ayudante.Oficio.Mozo ? new Color(1f, 0.6f, 0.2f) : Tema.Info);
                Etiq(new Rect(fila.x + 106, fila.y + 10, 350, 32), a.puesto, sTexto);
                Etiq(new Rect(fila.x + 106, fila.y + 44, fila.width - 300, 60), a.descripcion, sApagado);
                GUI.Label(new Rect(fila.xMax - 280, fila.y + 10, 90, 32), a.precio.ToString(), sPrecio);
                bool puede = !a.Contratado && puntos >= a.precio;
                GUI.enabled = puede;
                string boton = a.Contratado ? Idioma.T("Contratado") : Idioma.T("Contratar");
                if (GUI.Button(new Rect(fila.xMax - 176, fila.y + 28, 160, 52), boton, sBotonPrim)) Pedir(i);
                GUI.enabled = true;
            }

            if (GUI.Button(new Rect(marco.xMax - 32 - 164, marco.yMax - 70, 164, 50), Idioma.T("Cerrar (Esc)"), sBoton)) Cerrar();
        }

        void Pedir(int i)
        {
            if (abiertaPor) abiertaPor.PedirContratar(i);
        }
    }
}
