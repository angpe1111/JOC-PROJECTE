using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Cuadro eléctrico: durante un apagón, mantén Reparar para rearmar la luz.</summary>
    public class CuadroElectrico : Estacion
    {
        public float tiempoRearme = 3f;
        float progreso;
        BarraProgreso barra;
        TextMesh texto;
        Renderer palanca;

        public float Progreso => progreso;

        protected override void Awake()
        {
            altoMesa = 1.9f;
            base.Awake();
            barra = BarraProgreso.Crear(transform, new Vector3(0, 2.3f, 0));
            texto = Paleta.Etiqueta(transform, "", new Vector3(0, 2.05f, -0.2f), 0.05f, new Color(1f, 0.85f, 0.2f));
            palanca = Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, 1.25f, -0.2f), new Vector3(0.12f, 0.25f, 0.08f), Color.green).GetComponent<Renderer>();
        }

        public override void Pulsar(Jugador j) { }
        public override bool Acepta(ObjetoDef def) => false;

        public override void EscribirRed(FastBufferWriter w) { base.EscribirRed(w); w.WriteValueSafe(progreso); }
        public override void LeerRed(FastBufferReader r) { base.LeerRed(r); r.ReadValueSafe(out progreso); }

        public override void Trabajar(Jugador j, float dt)
        {
            var ge = GestorEnergia.Instancia;
            if (!ge || !ge.Apagon) return;
            j.Trabajando = true;
            progreso += dt / tiempoRearme;
            if (progreso >= 1f) { progreso = 0; ge.Restaurar(); }
        }

        void Update()
        {
            bool apagon = GestorEnergia.Instancia && GestorEnergia.Instancia.Apagon;
            texto.text = apagon ? "¡REARMAR!" : "Cuadro eléctrico";
            palanca.sharedMaterial = Paleta.De(apagon ? (Mathf.Repeat(Time.time * 3, 1) > 0.5f ? Color.red : new Color(0.3f, 0, 0)) : Color.green);
            palanca.transform.localRotation = Quaternion.Euler(apagon ? 35 : -35, 0, 0);
            barra.Mostrar(apagon && progreso > 0);
            if (progreso > 0) barra.Valor(progreso, new Color(0.3f, 0.8f, 1f));
            if (!apagon) progreso = 0;
        }

        public override Vector3 PuntoDeUso => transform.position + transform.rotation * Vector3.back * 1.0f;
    }
}
