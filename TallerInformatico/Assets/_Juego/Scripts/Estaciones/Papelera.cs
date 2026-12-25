namespace TallerInformatico
{
    /// <summary>Reciclaje: tira lo que lleves en la mano. Las piezas rotas cuentan para las misiones.</summary>
    public class Papelera : Estacion
    {
        protected override string IconoCartel => "reciclar";
        protected override bool MarcoCenido => true;
        float mirar;

        /// <summary>Con una pieza rota en la mano, la papelera se señala sola.</summary>
        void Update()
        {
            if (UnityEngine.Time.time < mirar) return;
            mirar = UnityEngine.Time.time + 0.2f;
            bool toca = false;
            foreach (var j in Jugador.Todos) if (j && j.EsPropio && j.Lleva && j.Lleva.Def.esRoto) toca = true;
            cartel.SoloCerca = !toca;
            cartel.Escala = toca ? 1.15f : 1f;
            cartel.Poner(CartelIcono.Dibujo("reciclar", toca ? Tema.Ok : Tema.Linea));
        }

        public override void Pulsar(Jugador j)
        {
            if (j.Lleva == null) return;
            var o = j.Soltar();
            if (o.Def.esRoto) GestorMisiones.Instancia?.Notificar(TipoMision.Reciclar);
            Destroy(o.gameObject);
        }

        public override bool Acepta(ObjetoDef def) => false;
    }
}
