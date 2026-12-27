using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// La parte de red de un jugador. Cada uno mueve a su personaje (NetworkTransform con autoridad del dueño)
    /// y le pide al anfitrión las acciones: coger, meter piezas, soltar, el carrito y lo que está reparando.
    /// </summary>
    [RequireComponent(typeof(Jugador))]
    public class JugadorRed : NetworkBehaviour
    {
        /// <summary>Hacia dónde mira arriba/abajo (para la mano y la escalera).</summary>
        public readonly NetworkVariable<float> pitch = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<FixedString32Bytes> nombre = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Estación que está reparando ahora mismo (Red.Ref), 0 = nada.</summary>
        /// <summary>Personaje elegido (índice en Personajes.Nombres).</summary>
        public readonly NetworkVariable<byte> personaje = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Baile que está haciendo (0 = ninguno).</summary>
        public readonly NetworkVariable<byte> baile = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>En la sala: «estoy listo».</summary>
        public readonly NetworkVariable<bool> listo = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Color del jugador (índice en ColorJugador.Colores), para distinguirlo de los demás.</summary>
        public readonly NetworkVariable<byte> color = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Mejoras de la tienda de este jugador (Progreso.MejorasJuntas): valen para toda la partida.</summary>
        public readonly NetworkVariable<int> mejoras = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Cosméticos que lleva puestos (Aspecto.Paquete).</summary>
        public readonly NetworkVariable<ulong> aspecto = new NetworkVariable<ulong>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // estadísticas del turno para el resumen final: las cuenta el anfitrión (los metros, cada uno los suyos)
        public readonly NetworkVariable<int> statReparaciones = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> statTropiezos = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> statPiezas = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> statFuegos = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> statPases = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> statPiezazos = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> statMetros = new NetworkVariable<float>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<int> trabajandoEn = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        Jugador jugador;
        TextMesh etiqueta;

        public string Nombre => nombre.Value.ToString();

        /// <summary>
        /// Nombre para enseñar. Si dos jugadores se llaman igual (p. ej. dos copias del juego en el mismo
        /// ordenador, que comparten las opciones guardadas), al que entró después se le añade un número.
        /// </summary>
        public string NombreMostrado
        {
            get
            {
                var n = Nombre;
                if (string.IsNullOrEmpty(n)) return $"Jugador {OwnerClientId + 1}";
                int antes = 0;
                foreach (var j in Jugador.Todos)
                    if (j && j.red && j.red != this && j.red.OwnerClientId < OwnerClientId && j.red.Nombre == n) antes++;
                return antes == 0 ? n : $"{n} ({antes + 1})";
            }
        }

        void Awake()
        {
            jugador = GetComponent<Jugador>();
            jugador.red = this;
        }

        public override void OnNetworkSpawn()
        {
            DontDestroyOnLoad(gameObject);   // sobrevive a las recargas de la sala (repetir turno)
            jugador.PrepararRed(IsOwner);
            if (IsOwner) Teclas.Aplicar(jugador);   // el mío, con las teclas elegidas en Controles
            var modelos = GetComponent<ModelosJugador>();
            personaje.OnValueChanged += (a, b) => modelos?.Poner(b);
            if (IsOwner) personaje.Value = (byte)Opciones.Personaje;
            modelos?.Poner(personaje.Value);
            var cj = GetComponent<ColorJugador>();
            color.OnValueChanged += (a, b) => { cj?.Poner(b); PonerNombre(); };
            if (IsOwner) color.Value = (byte)ElegirColor();
            cj?.Poner(color.Value);
            aspecto.OnValueChanged += (a, b) => PonerAspecto(b);
            if (IsOwner) { aspecto.Value = Cosmeticos.Puesto.Paquete; mejoras.Value = Progreso.MejorasJuntas; }
            PonerAspecto(aspecto.Value);
            if (IsOwner)
            {
                Jugador.Local = jugador;
                var n = Opciones.Nombre;
                nombre.Value = new FixedString32Bytes(n.Length > 28 ? n.Substring(0, 28) : n);
            }
            else
            {
                etiqueta = Paleta.Etiqueta(transform, "", new Vector3(0, 2.0f, 0), 0.05f, new Color(0.6f, 0.95f, 1f));
                nombre.OnValueChanged += (a, b) => PonerNombre();
                titulo = Paleta.Etiqueta(transform, "", new Vector3(0, 1.88f, 0), 0.034f, new Color(1f, 0.86f, 0.5f));
                PonerNombre();
            }
        }

        TextMesh titulo;
        void PonerAspecto(ulong paquete)
        {
            GetComponent<Vestidor>()?.Poner(Aspecto.De(paquete));
            PonerNombre();
        }

        /// <summary>El dueño se ha cambiado de cosméticos (lo ven todos).</summary>
        public void CambiarAspecto(Aspecto a)
        {
            if (!IsOwner) return;
            aspecto.Value = a.Paquete;
            GetComponent<Vestidor>()?.Poner(a);
        }

        /// <summary>El dueño ha conseguido un logro jugando en la partida de otro: también es de los demás.</summary>
        public void CompartirLogro(Logros.Id id) { if (IsOwner) CompartirLogroRpc((byte)id); }

        [Rpc(SendTo.Server)]
        void CompartirLogroRpc(byte id, RpcParams p = default)
        {
            if (p.Receive.SenderClientId != OwnerClientId || id >= Logros.Cantidad) return;
            Red.DifundirLogro((Logros.Id)id);
        }

        /// <summary>Mi color guardado; si otro jugador ya lo lleva, el siguiente libre.</summary>
        int ElegirColor()
        {
            int c = Opciones.ColorJugador;
            for (int intento = 0; intento < ColorJugador.Colores.Length; intento++)
            {
                bool usado = false;
                foreach (var j in Jugador.Todos)
                    if (j && j.red && j.red != this && j.red.IsSpawned && j.red.color.Value == c) usado = true;
                if (!usado) return c;
                c = (c + 1) % ColorJugador.Colores.Length;
            }
            return c;
        }

        /// <summary>
        /// Al entrar todavía no se ve a todos (o entran varios a la vez), y se puede acabar con el color de otro: al principio
        /// se vuelve a mirar unas cuantas veces, y cede el que ha entrado más tarde. Cada cambio empieza la cuenta de nuevo,
        /// porque el color nuevo puede haberlo cogido otro mientras tanto.
        /// </summary>
        void RevisarColor()
        {
            revisiones--; revisarEn = Time.unscaledTime + 0.3f;
            foreach (var j in Jugador.Todos)
                if (j && j.red && j.red != this && j.red.IsSpawned && j.red.OwnerClientId < OwnerClientId && j.red.color.Value == color.Value) { PonerColor(ElegirColor()); revisiones = Revisiones; return; }
        }
        const int Revisiones = 16;
        int revisiones = Revisiones;
        float revisarEn;

        /// <summary>El dueño elige color (lo ven todos): se respeta aunque ya lo lleve otro.</summary>
        public void CambiarColor(int i)
        {
            if (!IsOwner) return;
            revisiones = 0;
            PonerColor(i);
        }

        void PonerColor(int i)
        {
            color.Value = (byte)Mathf.Clamp(i, 0, ColorJugador.Colores.Length - 1);
            GetComponent<ColorJugador>()?.Poner(color.Value);
        }

        void PonerNombre()
        {
            if (!etiqueta) return;
            etiqueta.color = ColorJugador.Colores[Mathf.Clamp(color.Value, 0, ColorJugador.Colores.Length - 1)];
            var n = Nombre;
            etiqueta.text = string.IsNullOrEmpty(n) ? $"Jugador {OwnerClientId + 1}" : NombreMostrado;
            if (titulo) titulo.text = Cosmeticos.NombreTitulo(Aspecto.De(aspecto.Value).titulo);
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer)
            {
                if (statReparaciones.Value != jugador.StatReparaciones) statReparaciones.Value = jugador.StatReparaciones;
                if (statTropiezos.Value != jugador.StatTropiezos) statTropiezos.Value = jugador.StatTropiezos;
                if (statPiezas.Value != jugador.StatPiezas) statPiezas.Value = jugador.StatPiezas;
                if (statFuegos.Value != jugador.StatFuegos) statFuegos.Value = jugador.StatFuegos;
                if (statPases.Value != jugador.StatPases) statPases.Value = jugador.StatPases;
                if (statPiezazos.Value != jugador.StatPiezazos) statPiezazos.Value = jugador.StatPiezazos;
            }
            if (IsOwner)
            {
                if (Mathf.Abs(pitch.Value - jugador.Pitch) > 0.5f) pitch.Value = jugador.Pitch;
                if (Mathf.Abs(statMetros.Value - jugador.StatMetros) > 1f) statMetros.Value = jugador.StatMetros;
                // lo que se compra en la sala cuenta desde ese momento
                if (Time.frameCount % 30 == 0) { int m = Progreso.MejorasJuntas; if (m != mejoras.Value) mejoras.Value = m; }
                if (revisiones > 0 && Time.unscaledTime > revisarEn) RevisarColor();
            }
            else
            {
                jugador.PonerPitch(pitch.Value);
                // el número de los nombres repetidos puede cambiar cuando entra o sale alguien
                if (etiqueta && Time.frameCount % 30 == 0) { PonerNombre(); bool f = Reparto.Activo; etiqueta.transform.localPosition = new Vector3(0, f ? 3.75f : 2.0f, 0); etiqueta.characterSize = f ? 0.13f : 0.05f; if (titulo) { titulo.transform.localPosition = new Vector3(0, f ? 3.4f : 1.88f, 0); titulo.characterSize = f ? 0.085f : 0.034f; } }   // con la furgoneta, por encima del techo
            }
        }

        /// <summary>El dueño cambia de personaje (lo ven todos).</summary>
        public void CambiarPersonaje(int i)
        {
            if (!IsOwner) return;
            personaje.Value = (byte)Personajes.Valido(i);
            GetComponent<ModelosJugador>()?.Poner(personaje.Value);
        }

        /// <summary>El dueño le pide al anfitrión una acción sobre una estación (o sin estación).</summary>
        public void Pedir(Red.Accion a, int objetivo) { if (IsSpawned) AccionRpc((byte)a, objetivo, default); }

        [Rpc(SendTo.Server)]
        void AccionRpc(byte accion, int objetivo, RpcParams p)
        {
            if (p.Receive.SenderClientId != OwnerClientId) return;   // cada uno solo manda en su personaje
            Red.Ejecutar(jugador, (Red.Accion)accion, objetivo);
        }

        /// <summary>Se ha tropezado (lo decide el anfitrión): el dueño se queda quieto un momento.</summary>
        [Rpc(SendTo.Owner)]
        public void AturdirRpc(float segundos) { jugador.Aturdir(segundos); }

        /// <summary>Le han dado en la cabeza con una pieza (lo decide el anfitrión): se cae al suelo en todos los ordenadores.</summary>
        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        public void TumbarRpc(float rumbo, float segundos) { jugador.CaerAlSuelo(rumbo, segundos); }

        /// <summary>Café, bebida energética o subidón de Albert (lo decide el anfitrión): el dueño va más rápido.</summary>
        [Rpc(SendTo.Owner)]
        public void ImpulsoRpc(byte tipo, float segundos) { jugador.ImpulsoLocal((Jugador.Impulso)tipo, segundos); }

        public override void OnNetworkDespawn()
        {
            if (Jugador.Local == jugador) Jugador.Local = null;
        }
    }
}
