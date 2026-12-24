using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Póster del aula: si te quedas 10 s delante leyéndolo, descubres la letra pequeña (pista y logro).</summary>
    public class Poster : MonoBehaviour
    {
        public float segundos = 10f;
        public float distancia = 2.2f;
        float leido;
        bool hecho;

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (hecho || !gp || !gp.Jugando) return;
            bool alguien = false;
            foreach (var j in Jugador.Todos)
            {
                if (!j || !j.EsPropio) continue;
                var d = transform.position - j.transform.position; d.y = 0;
                if (d.magnitude < distancia && Vector3.Dot(j.transform.forward, d.normalized) > 0.5f) alguien = true;
            }
            leido = alguien ? leido + Time.deltaTime : Mathf.Max(0, leido - Time.deltaTime * 2f);
            if (leido < segundos) return;
            hecho = true;
            gp.AvisoLocal("Letra pequeña del póster: «Si algo falla, pregúntale al pato de los aseos»");
            Red.DifundirLogro(Logros.Id.Poster);
        }

        /// <summary>Para el HUD: cuánto lleva leído (0..1).</summary>
        public float Fraccion => hecho ? 0 : leido / segundos;
    }
}
