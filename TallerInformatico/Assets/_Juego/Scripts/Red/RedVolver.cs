using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Volver a entrar en la última partida si se corta, y el retardo de cada uno.</summary>
    public partial class Red
    {
        static string ultimaSala, ultimaIP; static float ultimaVez = -9999;
        public static bool PuedeVolver => !Activa && Time.realtimeSinceStartup - ultimaVez < 900 && (ultimaSala != null || ultimaIP != null);

        static void Recordar(string sala, string ip) { ultimaSala = sala; ultimaIP = ip; ultimaVez = Time.realtimeSinceStartup; }
        public static void VolverAEntrar()
        {
            if (!PuedeVolver) return;
            if (ultimaSala != null) _ = ConectarRelay(false, ultimaSala); else Unirse(ultimaIP);
        }

        const string MotivoEchado = "El anfitrión te ha sacado de la partida";
        public static void Echar(Jugador j) { if (EsServidor && j && j.red && j.red.OwnerClientId != NetworkManager.ServerClientId) NM.DisconnectClient(j.red.OwnerClientId, MotivoEchado); }

        /// <summary>Milisegundos de ida y vuelta con el anfitrión, o -1 si desde aquí no se sabe.</summary>
        public static int Retardo(Jugador j)
        {
            if (!Activa || !j || !j.red || !NM.NetworkConfig.NetworkTransport) return -1;
            ulong quien = j.red.OwnerClientId;
            if (quien == NetworkManager.ServerClientId) return -1;
            if (EsServidor) return (int)NM.NetworkConfig.NetworkTransport.GetCurrentRtt(quien);
            return quien == NM.LocalClientId ? (int)NM.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId) : -1;
        }
    }
}
