using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Estación automática (la clonadora de discos, por ejemplo): dejas un objeto, trabaja sola y al
    /// terminar lo cambia por el resultado. Si el proceso tiene 'quemado' y no lo recoges a tiempo, se estropea.
    /// </summary>
    public class EstacionProceso : Estacion
    {
        public TipoEstacion tipo = TipoEstacion.Clonar;
        public List<ProcesoDef> procesos = new List<ProcesoDef>();
        [Tooltip("Manual: solo avanza mientras un jugador mantiene Reparar (como cortar en una cocina)")]
        public bool manual;

        /// <summary>Todas las que hay en la sala.</summary>
        public static readonly List<EstacionProceso> Todas = new List<EstacionProceso>();
        void OnEnable() { if (!Todas.Contains(this)) Todas.Add(this); }
        void OnDisable() { Todas.Remove(this); }

        float t;
        /// <summary>Lo que lleva hecho el proceso en marcha (0 a 1).</summary>
        public float Hecho => t;
        MaquinaProceso maquina;
        float tVisto, ultimoAvance = -10;

        public float Progreso => t;

        protected override void Awake()
        {
            base.Awake();
            cartel = CartelIcono.Crear(transform, new Vector3(0, altoMesa + 1.1f, 0), 0.5f, true, 4.5f);
            maquina = MaquinaProceso.Crear(transform, tipo, altoMesa, frente);
            if (maquina) { ancla.SetParent(maquina.Apoyo, false); ancla.localPosition = Vector3.zero; ancla.localRotation = Quaternion.identity; }
        }

        ProcesoDef ProcesoPara(ObjetoDef def) => procesos.Find(p => p && p.estacion == tipo && p.entrada == def);
        ProcesoDef QuemadoPara(ObjetoDef def) => procesos.Find(p => p && p.estacion == tipo && p.salida == def && p.quemado);

        public override bool Acepta(ObjetoDef def) => ProcesoPara(def) != null;

        public override void EscribirRed(FastBufferWriter w) { base.EscribirRed(w); w.WriteValueSafe(t); }
        public override void LeerRed(FastBufferReader r) { base.LeerRed(r); r.ReadValueSafe(out t); }

        protected override void AlPoner(Objeto o) { t = 0; }
        protected override void AlQuitar(Objeto o) { t = 0; }

        public override void Trabajar(Jugador j, float dt)
        {
            if (!manual || Contenido == null) return;
            var proc = ProcesoPara(Contenido.Def);
            if (proc == null) return;
            j.Trabajando = true;
            Avanzar(proc, dt);
        }

        /// <summary>
        /// Sin nada dentro: qué entra y qué sale. Trabajando: lo que va a salir, con el aro llenándose. Hecho: con su visto
        /// bueno, hasta que alguien lo recoge. Si se puede estropear, el aro se vuelve rojo y parpadea.
        /// </summary>
        void Cartel()
        {
            var dentro = Contenido ? Contenido.Def : null;
            var proc = dentro ? ProcesoPara(dentro) : null;
            if (dentro)
            {
                CartelIcono.Ficha f;
                if (proc)
                {
                    f = CartelIcono.Foto(proc.salida, manual ? Tema.Info : Tema.Ok, t);
                    f.apagada = false;
                    if (manual) { f.aviso = "llave"; f.colorAviso = Tema.Acento; }   // hay que ponerse a ello
                }
                else if (QuemadoPara(dentro) != null && t > 0.15f)
                {
                    f = CartelIcono.Foto(dentro, t > 0.4f && Mathf.Repeat(Time.time * (2f + 6f * t), 1f) > 0.5f ? Color.white : Tema.Peligro, t);
                    f.aviso = "aviso"; f.colorAviso = Tema.Peligro;
                }
                else { f = CartelIcono.Foto(dentro, Tema.Ok); f.aviso = "hecho"; f.colorAviso = Tema.Ok; }
                cartel.SoloCerca = false; cartel.Escala = 1.1f;
                cartel.Poner(f);
                return;
            }
            ProcesoDef p = null;
            foreach (var x in procesos) if (x && x.estacion == tipo && x.entrada && x.salida) { p = x; break; }
            cartel.Mostrar(p);
            if (!p) return;
            // con lo que entra en la mano, la máquina se señala sola
            bool toca = false;
            foreach (var j in Jugador.Todos) if (j && j.EsPropio && j.Lleva && j.Lleva.Def == p.entrada) toca = true;
            cartel.SoloCerca = !toca; cartel.Escala = toca ? 1.15f : 1f;
            cartel.Poner(CartelIcono.Foto(p.entrada, toca ? Tema.Acento : Tema.Linea), CartelIcono.Foto(p.salida, toca ? Tema.Ok : Tema.Linea));
        }

        void Avanzar(ProcesoDef proc, float dt)
        {
            t += dt / Mathf.Max(0.1f, proc.tiempo);
            if (t >= 1f) Reemplazar(proc.salida);      // AlPoner pone t = 0
        }

        /// <summary>Mueve la máquina con lo que se sabe en todos los ordenadores: qué hay encima y si el progreso avanza.</summary>
        void LateUpdate()
        {
            if (!maquina) return;
            bool pendiente = Contenido && ProcesoPara(Contenido.Def) != null;
            if (t > tVisto) ultimoAvance = Time.time;
            tVisto = t;
            maquina.Actualizar(t, pendiente, Contenido && !pendiente, pendiente && Time.time - ultimoAvance < 0.3f, Time.deltaTime);
        }

        void Update()
        {
            Cartel();
            if (Contenido == null || !Red.Simula) return;   // en los demás ordenadores el progreso lo manda el anfitrión
            if (GestorPartida.Instancia && !GestorPartida.Instancia.Jugando) return;

            var proc = ProcesoPara(Contenido.Def);
            if (proc != null)
            {
                if (manual) return;
                t += Time.deltaTime / Mathf.Max(0.1f, proc.tiempo);
                if (t >= 1f) Reemplazar(proc.salida);      // AlPoner pone t = 0
                return;
            }
            var quema = QuemadoPara(Contenido.Def);
            if (quema == null) return;
            t += Time.deltaTime / Mathf.Max(0.1f, quema.tiempoQuemado);
            if (t >= 1f) Reemplazar(quema.quemado);
        }
    }
}
