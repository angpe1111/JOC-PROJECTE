using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El jefe pasea por la sala. Si te pilla cerca con equipos caídos, te echa la bronca y quita puntos.
    /// A veces llega con una tarea urgente (misión nueva).
    /// </summary>
    public class Jefe : Npc
    {
        public float distanciaBronca = 3.5f;
        public int puntosBronca = 10;
        public float esperaBronca = 20f;
        public float cadaTareaUrgente = 55f;

        float enfriamiento, tTarea;
        public int Broncas { get; private set; }

        protected override void Start()
        {
            nombreVisible = "JEFE";
            colorCuerpo = new Color(0.15f, 0.17f, 0.25f);
            base.Start();
            tTarea = cadaTareaUrgente;
        }

        protected override void ConstruirCuerpo()
        {
            base.ConstruirCuerpo();
            var c = transform.Find("Cuerpo");
            Paleta.Forma(PrimitiveType.Cube, c, new Vector3(0, 1.1f, 0.2f), new Vector3(0.08f, 0.35f, 0.02f), new Color(0.8f, 0.1f, 0.1f));   // corbata
            Paleta.Forma(PrimitiveType.Cube, c, new Vector3(0, 1.78f, 0), new Vector3(0.36f, 0.08f, 0.36f), new Color(0.25f, 0.2f, 0.15f));     // pelo
        }

        protected override void Update()
        {
            base.Update();
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.Jugando || !Red.Simula) return;
            if (enfriamiento > 0) enfriamiento -= Time.deltaTime;
            var ga = GestorAverias.Instancia;
            if (enfriamiento <= 0 && ga && ga.Caidos > 0 && DistanciaJugador < distanciaBronca)
            {
                // el caído más cercano al jefe (el que está viendo), y solo equipos de la sala
                var caido = ga.Equipos.Where(e => e && e.tipo != TipoDispositivo.Portatil && e.Estado == Servidor.EstadoServidor.Caido)
                    .OrderBy(e => (e.transform.position - transform.position).sqrMagnitude).FirstOrDefault();
                if (caido) Bronca(caido.nombreServidor);
            }

            tTarea -= Time.deltaTime;
            if (tTarea <= 0 && DistanciaJugador < 6f)
            {
                tTarea = cadaTareaUrgente * Random.Range(0.8f, 1.3f);
                if (GestorMisiones.Instancia?.Nueva() != null) gp.Aviso("Jefe: «¡Tengo una tarea urgente para ti!»");
            }
        }

        /// <summary>Echa la bronca (también lo usa la prueba).</summary>
        public void Bronca(string equipo)
        {
            enfriamiento = esperaBronca;
            Broncas++;
            GestorPartida.Instancia?.Sumar(-puntosBronca);
            GestorPartida.Instancia?.Aviso($"Jefe: «¿Por qué está caído {equipo}?»  -{puntosBronca}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Error, transform.position);
        }
    }
}
