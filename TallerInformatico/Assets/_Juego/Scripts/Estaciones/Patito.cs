using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Secreto del lavabo: el patito de goma del técnico. Si le cuentas el problema (E),
    /// un equipo averiado se arregla solo y da puntos. Después necesita un rato para "pensar".
    /// </summary>
    public class Patito : Estacion
    {
        [Tooltip("Segundos hasta que vuelve a funcionar")]
        public float descanso = 75f;
        public int puntos = 30;

        float listo;
        public int Usos { get; private set; }

        public override bool Acepta(ObjetoDef def) => false;
        protected override bool MarcoCenido => true;

        public override void Pulsar(Jugador j)
        {
            var gp = GestorPartida.Instancia;
            if (Time.time < listo)
            {
                gp?.Aviso("El patito sigue pensando en lo último que le contaste…");
                return;
            }
            var rotos = new List<Servidor>();
            if (GestorAverias.Instancia)
                foreach (var s in GestorAverias.Instancia.Rotos)
                    if (s && s.tipo != TipoDispositivo.Portatil && !s.EnLlamas && s.Estado == Servidor.EstadoServidor.Averiado) rotos.Add(s);
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Cuac, transform.position);
            Red.DifundirLogro(Logros.Id.Patito);
            if (rotos.Count == 0)
            {
                gp?.Aviso("Le cuentas tus problemas al patito. Te escucha. Cuac.");
                return;
            }
            var srv = rotos[Random.Range(0, rotos.Count)];
            srv.Resetear();
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado, srv.transform.position);
            gp?.Sumar(puntos);
            TextoFlotante.Crear(transform.position + Vector3.up * 0.8f, "Cuac! +" + puntos, Tema.Acento);
            TextoFlotante.Crear(srv.transform.position + Vector3.up * 2.6f, "+" + puntos, Tema.Ok);
            gp?.Aviso($"Le explicas el fallo al patito… ¡y {srv.nombreServidor} se arregla solo! +{puntos}");
            listo = Time.time + descanso;
            Usos++;
        }
    }
}
