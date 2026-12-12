using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Teléfono del jefe: suena cuando hay una misión de llamada. Se atiende manteniendo Reparar.</summary>
    public class Telefono : Estacion
    {
        public float tiempoAtender = 3f;

        float progreso;
        BarraProgreso barra;
        TextMesh texto;
        Transform auricular;

        public bool Sonando => GestorMisiones.Instancia && GestorMisiones.Instancia.HayActiva(TipoMision.AtenderLlamada);

        protected override void Awake()
        {
            base.Awake();
            barra = BarraProgreso.Crear(transform, new Vector3(0, altoMesa + 1.0f, 0));
            texto = Paleta.Etiqueta(transform, "", new Vector3(0, altoMesa + 0.7f, 0), 0.07f, new Color(1f, 0.85f, 0.2f));
            Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, altoMesa + 0.05f, 0), new Vector3(0.35f, 0.1f, 0.25f), new Color(0.12f, 0.12f, 0.14f));
            auricular = Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, altoMesa + 0.13f, 0), new Vector3(0.38f, 0.06f, 0.09f), new Color(0.15f, 0.15f, 0.18f)).transform;
        }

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
            texto.text = suena ? "¡RING RING!" : "";
            float vibra = suena ? Mathf.Sin(Time.time * 40f) * 0.02f : 0f;
            auricular.localPosition = new Vector3(vibra, altoMesa + 0.13f + Mathf.Abs(vibra), 0);
            barra.Mostrar(suena && progreso > 0);
            if (progreso > 0) barra.Valor(progreso, new Color(0.3f, 0.8f, 1f));
            if (!suena) progreso = 0;
        }
    }
}
