using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Usuarios con tickets: llega alguien al mostrador de soporte con el portátil roto. El portátil del
    /// mostrador se avería con lo que traiga; se repara como cualquier equipo y el usuario se va contento.
    /// Si tarda demasiado, se va enfadado y resta puntos.
    /// </summary>
    public class GestorTickets : MonoBehaviour
    {
        public static GestorTickets Instancia { get; private set; }

        [Tooltip("Segundos entre usuarios (0 = nunca)")] public float intervalo = 0f;
        public Servidor portatil;
        public List<AveriaDef> averiasTicket = new List<AveriaDef>();
        [Tooltip("Camino del usuario: de la puerta al mostrador")]
        public List<Vector3> camino = new List<Vector3>();
        public int bonusContento = 10;
        public int penalizacionEnfadado = 15;

        /// <summary>Lo que dice quien trae el portátil. Nunca es culpa suya.</summary>
        static readonly string[] Quejas =
        {
            "«Yo no he tocado nada»", "«Ya he probado a reiniciar... el monitor»", "«Se ha roto solo»", "«Mi sobrino dice que son cinco minutos»",
            "«Ayer funcionaba»", "«¿Internet lo tenéis aquí guardado?»", "«La contraseña es la de siempre»", "«He borrado una carpeta que ponía System32»",
            "«Sale un mensaje. No lo he leído»", "«El ratón no llega: se me acaba la mesa»",
        };

        Cliente cliente;
        bool ticketActivo;
        float t;
        public bool TicketActivo => ticketActivo;
        public int Atendidos { get; private set; }

        void Awake() { Instancia = this; }
        void Start() { t = intervalo > 0 ? intervalo * 0.5f : float.MaxValue; }

        public void Configurar(float cada) { intervalo = cada; t = intervalo > 0 ? intervalo * 0.5f : float.MaxValue; }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.Jugando || !portatil || !Red.Simula) return;

            if (!cliente && !ticketActivo)
            {
                t -= Time.deltaTime;
                if (t <= 0) { t = intervalo * Random.Range(0.8f, 1.2f); LlegaCliente(); }
                return;
            }
            // el usuario ya está en el mostrador: abre el ticket
            if (cliente && !cliente.Yendose && cliente.Llego && !ticketActivo) AbrirTicket(null);

            if (ticketActivo)
            {
                if (portatil.Estado == Servidor.EstadoServidor.Funcionando) Cerrar(true);
                else if (portatil.Estado == Servidor.EstadoServidor.Caido) Cerrar(false);
            }
        }

        void LlegaCliente()
        {
            var go = new GameObject("Usuario");
            cliente = go.AddComponent<Cliente>();
            cliente.ruta = new List<Vector3>(camino);
            go.transform.position = camino.Count > 0 ? camino[0] : portatil.transform.position;
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Pitido);
        }

        /// <summary>Abre un ticket ya (la prueba lo usa sin esperar a que llegue andando).</summary>
        public void AbrirTicket(AveriaDef a)
        {
            if (ticketActivo || averiasTicket.Count == 0) return;
            a ??= averiasTicket[Random.Range(0, averiasTicket.Count)];
            if (!portatil.Averiar(a)) return;
            ticketActivo = true;
            string dice = Quejas[Random.Range(0, Quejas.Length)];
            GestorPartida.Instancia?.Aviso($"Ticket en el mostrador: {a.nombre}");
            Red.AvisarATodos(dice);
        }

        void Cerrar(bool contento)
        {
            ticketActivo = false;
            var gp = GestorPartida.Instancia;
            if (contento) { Atendidos++; gp?.Sumar(bonusContento); gp?.Aviso($"Usuario contento  +{bonusContento}"); }
            else { portatil.Resetear(); gp?.Sumar(-penalizacionEnfadado); gp?.Aviso($"El usuario se ha ido enfadado  -{penalizacionEnfadado}"); }
            if (cliente) cliente.Irse(contento);
            cliente = null;
        }
    }
}
