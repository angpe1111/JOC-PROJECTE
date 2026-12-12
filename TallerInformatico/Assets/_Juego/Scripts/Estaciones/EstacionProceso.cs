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

        float t;
        BarraProgreso barra;

        public float Progreso => t;

        protected override void Awake()
        {
            base.Awake();
            barra = BarraProgreso.Crear(transform, new Vector3(0, altoMesa + 0.95f, 0));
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

        void Avanzar(ProcesoDef proc, float dt)
        {
            t += dt / Mathf.Max(0.1f, proc.tiempo);
            barra.Mostrar(true);
            barra.Valor(t, manual ? new Color(0.3f, 0.8f, 1f) : Color.green);
            if (t >= 1f) Reemplazar(proc.salida);      // AlPoner pone t = 0
        }

        void Update()
        {
            if (Contenido == null) { barra.Mostrar(false); return; }
            if (!Red.Simula)
            {
                // en los demás ordenadores solo se pinta el progreso que manda el anfitrión
                barra.Mostrar(t > 0.01f);
                if (t > 0.01f) barra.Valor(t, ProcesoPara(Contenido.Def) != null ? (manual ? new Color(0.3f, 0.8f, 1f) : Color.green) : new Color(1f, 0.25f, 0.1f));
                return;
            }
            if (GestorPartida.Instancia && !GestorPartida.Instancia.Jugando) return;

            var proc = ProcesoPara(Contenido.Def);
            if (proc != null)
            {
                if (manual) { barra.Mostrar(t > 0); return; }
                t += Time.deltaTime / Mathf.Max(0.1f, proc.tiempo);
                barra.Mostrar(true);
                barra.Valor(t, Color.green);
                if (t >= 1f) Reemplazar(proc.salida);      // AlPoner pone t = 0
                return;
            }
            var quema = QuemadoPara(Contenido.Def);
            if (quema != null)
            {
                t += Time.deltaTime / Mathf.Max(0.1f, quema.tiempoQuemado);
                bool parpadeo = t > 0.4f && Mathf.Repeat(Time.time * (2f + 6f * t), 1f) > 0.5f;
                barra.Mostrar(t > 0.15f);
                barra.Valor(t, parpadeo ? Color.white : new Color(1f, 0.25f, 0.1f));
                if (t >= 1f) Reemplazar(quema.quemado);
                return;
            }
            barra.Mostrar(false);
        }
    }
}
