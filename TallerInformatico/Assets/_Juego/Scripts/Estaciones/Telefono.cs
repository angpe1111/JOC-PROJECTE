using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Teléfono del jefe: suena cuando hay una misión de llamada. Se atiende manteniendo Reparar.</summary>
    public class Telefono : Estacion
    {
        public float tiempoAtender = 3f;

        float progreso;
        Transform auricular;
        Vector3 reposo;

        public bool Sonando => GestorMisiones.Instancia && GestorMisiones.Instancia.HayActiva(TipoMision.AtenderLlamada);

        protected override void Awake()
        {
            base.Awake();
            // el auricular del modelo; las cajas negras son solo para un mapa que no lo tenga
            foreach (var t in GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Telefono_Auricular")) auricular = t;
            if (auricular) { reposo = transform.InverseTransformPoint(auricular.position); return; }
            Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, altoMesa + 0.05f, 0), new Vector3(0.35f, 0.1f, 0.25f), new Color(0.12f, 0.12f, 0.14f));
            auricular = Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, altoMesa + 0.13f, 0), new Vector3(0.38f, 0.06f, 0.09f), new Color(0.15f, 0.15f, 0.18f)).transform;
            reposo = auricular.localPosition;
        }

        protected override string IconoCartel => "telefono";
        protected override bool MarcoCenido => true;
        public override void Pulsar(Jugador j) { }
        public override bool Acepta(ObjetoDef def) => false;

        public override void EscribirRed(FastBufferWriter w) { base.EscribirRed(w); w.WriteValueSafe(progreso); }
        public override void LeerRed(FastBufferReader r) { base.LeerRed(r); r.ReadValueSafe(out progreso); }

        public override void Trabajar(Jugador j, float dt)
        {
            if (!Sonando) return;
            j.Trabajando = true;
            progreso += dt / tiempoAtender;
            if (progreso >= 1f)
            {
                progreso = 0;
                GestorMisiones.Instancia.Notificar(TipoMision.AtenderLlamada);
                GestorPartida.Instancia?.Aviso("El jefe: «Vale, gracias. Seguid así.»");
            }
        }

        void Update()
        {
            bool suena = Sonando;
            cartel.SoloCerca = !suena;
            cartel.Escala = suena ? 1.2f + 0.12f * Mathf.Sin(Time.time * 12f) : 1f;
            cartel.Poner(CartelIcono.Dibujo("telefono", progreso > 0 ? Tema.Info : suena ? Tema.Acento : Tema.Linea, progreso > 0 ? progreso : 1f, suena ? Tema.Acento : Tema.Tinta));
            float vibra = suena ? Mathf.Sin(Time.time * 40f) * 0.012f : 0f;
            auricular.position = transform.TransformPoint(reposo + new Vector3(vibra, Mathf.Abs(vibra), 0));
            if (!suena) progreso = 0;
        }
    }
}
