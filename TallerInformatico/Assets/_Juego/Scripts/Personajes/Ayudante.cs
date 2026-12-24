using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Ayudante que se contrata con los puntos del turno en la oficina de personal (<see cref="PuestoContratar"/>).
    /// - Mozo de almacén: cuando la furgoneta está aparcada, saca las cajas y las vacía en su hueco del almacén.
    /// - Técnico: cuando un equipo ya tiene la pieza puesta, va y termina la reparación (un poco más lento que un jugador).
    /// Anda por una red de puntos del mapa (los pasos entre salas) para no atravesar paredes.
    /// Lo mueve el anfitrión; los demás ordenadores lo ven por la foto de red (como al jefe y al becario).
    /// Dura hasta que acaba el turno.
    /// </summary>
    public class Ayudante : Npc
    {
        public enum Oficio : byte { Mozo, Tecnico }

        public Oficio oficio;
        [Tooltip("Lo que pone encima de la cabeza y en la oficina")] public string puesto = "MOZO DE ALMACÉN";
        public string descripcion = "";
        public int precio = 60;
        [Tooltip("Dónde espera cuando no tiene nada que hacer")] public Vector3 casa;
        [Tooltip("Lo rápido que repara comparado con un jugador")] public float ritmoReparar = 0.7f;

        [Header("Caminos del mapa (los pone el creador de la escena)")]
        public List<Vector3> nodos = new List<Vector3>();
        public List<Vector2Int> enlaces = new List<Vector2Int>();

        enum Tarea { Nada, IrCasa, IrFurgoneta, IrHueco, IrEquipo, Reparando }
        Tarea tarea;
        ObjetoDef caja;
        Dispensador hueco;
        Servidor equipo;
        float pensar;
        GameObject cajaEnBrazos;
        List<int>[] vecinos;
        static readonly HashSet<Servidor> reservados = new HashSet<Servidor>();

        public bool Contratado => gameObject.activeSelf;

        protected override void Start()
        {
            enBucle = false;
            pausa = 0f;
            velocidad = 2.2f * Progreso.RitmoPersonal;
            nombreVisible = puesto;
            base.Start();
        }

        protected override void ConstruirCuerpo()
        {
            base.ConstruirCuerpo();
            var c = transform.Find("Cuerpo");
            // chaleco de trabajo y gorra del color del oficio
            var col = oficio == Oficio.Mozo ? new Color(1f, 0.55f, 0.1f) : new Color(0.15f, 0.6f, 0.95f);
            Paleta.Forma(PrimitiveType.Cube, c, new Vector3(0, 0.95f, 0), new Vector3(0.52f, 0.42f, 0.42f), col);
            Paleta.Forma(PrimitiveType.Cylinder, c, new Vector3(0, 1.76f, 0), new Vector3(0.36f, 0.05f, 0.36f), col);
            cajaEnBrazos = Paleta.Forma(PrimitiveType.Cube, c, new Vector3(0, 1.0f, 0.38f), new Vector3(0.45f, 0.3f, 0.36f), new Color(0.66f, 0.5f, 0.32f));
            foreach (var cl in cajaEnBrazos.GetComponentsInChildren<Collider>()) Destroy(cl);
            cajaEnBrazos.SetActive(false);
        }

        // ------------------------------------------------------------------ contratar / despedir (anfitrión)
        public void Contratar(Vector3 entrada)
        {
            entrada.y = 0;
            transform.position = entrada;
            ruta.Clear();
            tarea = Tarea.Nada; pensar = 0.3f;
            gameObject.SetActive(true);
        }

        /// <summary>Se acaba el turno: se va.</summary>
        public void Despedir()
        {
            if (equipo) reservados.Remove(equipo);
            equipo = null; hueco = null; caja = null;
            if (cajaEnBrazos) cajaEnBrazos.SetActive(false);
            tarea = Tarea.Nada;
            gameObject.SetActive(false);
        }

        void OnDisable() { if (equipo) reservados.Remove(equipo); }

        // ------------------------------------------------------------------ trabajo
        protected override void Update()
        {
            base.Update();
            if (!Red.Simula) return;
            var gp = GestorPartida.Instancia;
            if (gp && !gp.Jugando) return;

            switch (tarea)
            {
                case Tarea.Nada:
                case Tarea.IrCasa:
                    if (tarea == Tarea.IrCasa && Llego) tarea = Tarea.Nada;
                    pensar -= Time.deltaTime;
                    if (pensar > 0) return;
                    pensar = 0.5f;
                    if (oficio == Oficio.Mozo ? BuscarCaja() : BuscarEquipo()) return;
                    if (tarea == Tarea.Nada && Plano(transform.position - casa).magnitude > 0.6f) { IrA(casa); tarea = Tarea.IrCasa; }
                    return;

                case Tarea.IrFurgoneta:
                {
                    if (!Llego) return;
                    var f = Furgoneta.Instancia;
                    caja = f ? f.SacarCaja(d => HuecoPara(d) != null) : null;
                    hueco = caja ? HuecoPara(caja) : null;
                    if (!caja || !hueco) { caja = null; tarea = Tarea.Nada; return; }
                    cajaEnBrazos.SetActive(true);
                    GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position);
                    IrA(hueco.PuntoDeUso);
                    tarea = Tarea.IrHueco;
                    return;
                }

                case Tarea.IrHueco:
                    if (!Llego) return;
                    if (hueco && caja)
                    {
                        int n = hueco.Rellenar(caja.unidadesCaja);
                        if (n > 0) TextoFlotante.Crear(hueco.transform.position + Vector3.up * 2f, $"+{n} {caja.contenidoCaja.nombre}", Tema.Ok);
                        GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position);
                    }
                    caja = null; hueco = null;
                    cajaEnBrazos.SetActive(false);
                    tarea = Tarea.Nada; pensar = 0.2f;
                    return;

                case Tarea.IrEquipo:
                    if (!equipo || !equipo.PuedeAyudante) { DejarEquipo(); return; }
                    if (Llego) tarea = Tarea.Reparando;
                    return;

                case Tarea.Reparando:
                    if (!equipo || !equipo.PuedeAyudante) { DejarEquipo(); return; }
                    var mira = Plano(equipo.transform.position - transform.position);
                    if (mira.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mira), Time.deltaTime * 8f);
                    equipo.TrabajarAyudante(Time.deltaTime * ritmoReparar * Progreso.RitmoPersonal);
                    if (!equipo.Roto) DejarEquipo();
                    return;
            }
        }

        bool BuscarCaja()
        {
            var f = Furgoneta.Instancia;
            if (!f || f.Estado != Furgoneta.Fase.Aparcada || f.Cajas == 0 || !f.TieneCaja(d => HuecoPara(d) != null)) return false;
            IrA(f.PuntoDeUso);
            tarea = Tarea.IrFurgoneta;
            return true;
        }

        bool BuscarEquipo()
        {
            Servidor mejor = null; float dmin = float.MaxValue;
            if (!GestorAverias.Instancia) return false;
            foreach (var s in GestorAverias.Instancia.Equipos)
            {
                if (!s || !s.isActiveAndEnabled || !s.PuedeAyudante || reservados.Contains(s)) continue;
                float d = Vector3.Distance(s.transform.position, transform.position);
                if (d < dmin) { dmin = d; mejor = s; }
            }
            if (!mejor) return false;
            equipo = mejor;
            reservados.Add(equipo);
            IrA(equipo.PuntoDeUso);
            tarea = Tarea.IrEquipo;
            return true;
        }

        void DejarEquipo()
        {
            if (equipo) reservados.Remove(equipo);
            equipo = null;
            tarea = Tarea.Nada; pensar = 0.3f;
        }

        Dispensador[] huecos;
        /// <summary>Hueco del almacén donde cabe entera esta caja del pedido.</summary>
        Dispensador HuecoPara(ObjetoDef c)
        {
            if (!c || !c.contenidoCaja) return null;
            if (huecos == null) huecos = FindObjectsByType<Dispensador>();
            foreach (var d in huecos)
                if (d && !d.Ilimitado && d.objeto == c.contenidoCaja && d.maximo - d.existencias >= Mathf.Max(1, c.unidadesCaja)) return d;
            return null;
        }

        // ------------------------------------------------------------------ caminos
        static Vector3 Plano(Vector3 v) { v.y = 0; return v; }

        void IrA(Vector3 destino)
        {
            destino.y = transform.position.y;
            var camino = new List<Vector3>();
            int a = Cercano(transform.position), b = Cercano(destino);
            if (a >= 0 && b >= 0 && a != b)
                foreach (var i in Camino(a, b)) camino.Add(new Vector3(nodos[i].x, transform.position.y, nodos[i].z));
            // si el primer punto queda detrás (ya está más cerca del segundo), se salta
            if (camino.Count >= 2 && Vector3.Distance(transform.position, camino[1]) < Vector3.Distance(camino[0], camino[1])) camino.RemoveAt(0);
            camino.Add(destino);
            ruta = camino;
            indice = 0; Llego = false; esperando = 0;
        }

        int Cercano(Vector3 p)
        {
            int mejor = -1; float dmin = float.MaxValue;
            for (int i = 0; i < nodos.Count; i++)
            {
                float d = Plano(nodos[i] - p).sqrMagnitude;
                if (d < dmin) { dmin = d; mejor = i; }
            }
            return mejor;
        }

        /// <summary>Camino más corto entre dos nodos (Dijkstra; son pocos).</summary>
        List<int> Camino(int a, int b)
        {
            if (vecinos == null)
            {
                vecinos = new List<int>[nodos.Count];
                for (int i = 0; i < nodos.Count; i++) vecinos[i] = new List<int>();
                foreach (var e in enlaces)
                    if (e.x >= 0 && e.y >= 0 && e.x < nodos.Count && e.y < nodos.Count) { vecinos[e.x].Add(e.y); vecinos[e.y].Add(e.x); }
            }
            int n = nodos.Count;
            var dist = new float[n]; var prev = new int[n]; var hecho = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[a] = 0;
            for (int k = 0; k < n; k++)
            {
                int u = -1;
                for (int i = 0; i < n; i++) if (!hecho[i] && (u < 0 || dist[i] < dist[u])) u = i;
                if (u < 0 || dist[u] == float.MaxValue || u == b) break;
                hecho[u] = true;
                foreach (var v in vecinos[u])
                {
                    float nd = dist[u] + Vector3.Distance(nodos[u], nodos[v]);
                    if (nd < dist[v]) { dist[v] = nd; prev[v] = u; }
                }
            }
            var res = new List<int>();
            if (dist[b] == float.MaxValue) return res;   // sin camino: va recto
            for (int v = b; v >= 0; v = prev[v]) res.Insert(0, v);
            return res;
        }
    }
}
