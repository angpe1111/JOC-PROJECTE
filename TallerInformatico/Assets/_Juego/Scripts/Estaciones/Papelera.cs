namespace TallerInformatico
{
    /// <summary>Reciclaje: tira lo que lleves en la mano. Las piezas rotas cuentan para las misiones.</summary>
    public class Papelera : Estacion
    {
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
