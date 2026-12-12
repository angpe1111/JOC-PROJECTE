using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Usuario que trae su portátil al mostrador de soporte, espera y se va (contento o enfadado).</summary>
    public class Cliente : Npc
    {
        public bool Yendose { get; private set; }
        public bool Contento { get; private set; }

        protected override void Start()
        {
            enBucle = false;
            pausa = 0f;
            colorCuerpo = Color.HSVToRGB(Random.value, 0.5f, 0.75f);
            nombreVisible = "Usuario";
            base.Start();
        }

        protected override void ConstruirCuerpo()
        {
            base.ConstruirCuerpo();
            Paleta.Forma(PrimitiveType.Cube, transform.Find("Cuerpo"), new Vector3(0.3f, 0.9f, 0.1f), new Vector3(0.05f, 0.25f, 0.35f), new Color(0.2f, 0.2f, 0.22f));   // portátil bajo el brazo
        }

        /// <summary>Se marcha por donde vino y desaparece.</summary>
        public void Irse(bool contento)
        {
            if (Yendose) return;
            IrseVisual(contento);
            ruta.Reverse();
            indice = 0; Llego = false; esperando = 0.8f;
            velocidad = contento ? 1.8f : 2.4f;
        }

        /// <summary>La cara al irse (en red, los demás ordenadores solo hacen esto).</summary>
        public void IrseVisual(bool contento)
        {
            Yendose = true;
            Contento = contento;
            Paleta.Etiqueta(transform, contento ? ":)" : ">:(", new Vector3(0, 2.35f, 0), 0.08f, contento ? Color.green : Color.red);
        }

        protected override void Update()
        {
            base.Update();
            if (Yendose && Llego && Red.Simula) Destroy(gameObject);
        }
    }
}
