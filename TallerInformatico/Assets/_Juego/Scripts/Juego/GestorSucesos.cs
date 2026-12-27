using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Sucesos que animan el turno, uno cada minuto más o menos:
    /// · Hora punta: durante un rato se rompe más, pero cada reparación vale el doble.
    /// · Cliente VIP: un servidor marcado en dorado; arreglarlo antes de que se caiga da un extra.
    /// · Ciberataque: hackean varios servidores a la vez; hay que limpiarlos todos a tiempo.
    /// · Paquete sorpresa: piezas gratis en el pasillo central (de las que menos quedan en el almacén).
    /// No empieza ninguno durante un examen, una alarma o un apagón. Lo decide el anfitrión; los demás
    /// reciben qué hay en marcha con la foto de la partida. Se crea solo (ver GestorPartida.Awake).
    /// </summary>
    public partial class GestorSucesos : MonoBehaviour
    {
        public enum Tipo : byte { Nada, HoraPunta, Vip, Ciberataque, Paquete, Jefe }

        public static GestorSucesos Instancia { get; private set; }

        [Tooltip("Para pruebas: no empieza nada por su cuenta")] public bool pausado;
        public float primero = 50f;
        public float cada = 65f;
        public float duracionHoraPunta = 30f;
        public float duracionCiberataque = 60f;

        public Tipo Actual { get; private set; }
        public float Restante { get; private set; }
        /// <summary>Servidor del cliente VIP (o null).</summary>
        public Servidor Vip { get; private set; }
        public int Hechos { get; private set; }
        public int Total { get; private set; }

        static bool En(Tipo t) => Instancia && Instancia.Actual == t;
        /// <summary>Multiplica los puntos de cada reparación.</summary>
        public static int FactorPuntos => En(Tipo.HoraPunta) ? 2 : 1;
        /// <summary>Multiplica la velocidad a la que llegan averías.</summary>
        public static float FactorRitmo => En(Tipo.HoraPunta) ? 1.8f : 1f;

        const int ExtraVip = 40, PierdeVip = 20, ExtraCiberataque = 25, PierdeCiberataque = 20;

        float siguiente;
        bool facil = true, avisadoFinal;
        Tipo anterior;
        readonly List<Servidor> objetivos = new List<Servidor>();

        void Awake() { Instancia = this; siguiente = primero; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }
        void Start() { if (GestorAverias.Instancia) GestorAverias.Instancia.AlReparar += AlReparar; }

        /// <summary>El primer turno solo tiene cliente VIP y paquete; los demás, todo.</summary>
        public void Configurar(int nivel) { facil = nivel == 0; siguiente = primero; ReiniciarJefe(); }

        // ------------------------------------------------------------------ textos del cartel (HUD)
        int Seg => Mathf.CeilToInt(Restante);
        public string Titulo => Actual switch
        {
            Tipo.HoraPunta => $"HORA PUNTA · {Seg} s",
            Tipo.Vip => Vip ? $"CLIENTE VIP · {Vip.nombreServidor}" : "CLIENTE VIP",
            Tipo.Ciberataque => $"CIBERATAQUE · {Seg} s",
            Tipo.Paquete => "PAQUETE SORPRESA",
            Tipo.Jefe => $"CIBERATAQUE TOTAL · Fase {FaseJefe}/{FasesJefe} · {Seg} s",
            _ => null
        };
        public string Detalle => Actual switch
        {
            Tipo.HoraPunta => "Se rompe más, pero reparar da el doble",
            Tipo.Vip => "Arréglalo antes de que se caiga",
            Tipo.Ciberataque or Tipo.Jefe => $"Limpia los hackeos con el USB de seguridad: {Hechos}/{Total}",
            Tipo.Paquete => "Piezas gratis en el pasillo central",
            _ => ""
        };

        // ------------------------------------------------------------------ cada frame
        void Update()
        {
            MarcaVip(); VerJefe();
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.Jugando) return;
            if (!avisadoFinal && !gp.EsContrarreloj && !gp.EsPropHunt && !gp.EsReparto && gp.duracion > 90f && gp.Restante < 60f)
            {
                avisadoFinal = true;
                gp.AvisoLocal("¡Último minuto!");
                GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Mision);
            }
            if (!Red.Simula) return;

            if (TocaJefe(gp)) return;
            if (Actual == Tipo.Nada)
            {
                if (pausado || (siguiente -= Time.deltaTime) > 0 || gp.Restante < 45f) return;
                if ((GestorAula.Instancia && GestorAula.Instancia.Banner != null) || (GestorEnergia.Instancia && GestorEnergia.Instancia.Apagon)) return;
                Empezar(Elegir(gp));
                return;
            }

            if ((Actual != Tipo.Ciberataque && Actual != Tipo.Jefe) || !PowerUps.Congelado) Restante -= Time.deltaTime;   // con el pantallazo azul, el reloj del ataque también se para
            switch (Actual)
            {
                case Tipo.HoraPunta:
                    if (Restante > 0) break;
                    gp.Aviso($"Fin de la hora punta: {Hechos} reparaciones");
                    Acabar();
                    break;
                case Tipo.Vip:
                    if (Vip && Vip.Estado == Servidor.EstadoServidor.Averiado) { Restante = Vip.Restante; break; }
                    if (Vip && Vip.Estado == Servidor.EstadoServidor.Caido)
                    {
                        gp.Sumar(-PierdeVip);
                        gp.Aviso($"El cliente VIP se ha ido enfadado  -{PierdeVip}");
                    }
                    Acabar();
                    break;
                case Tipo.Ciberataque:
                    if (Restante > 0) break;
                    gp.Sumar(-PierdeCiberataque);
                    gp.Aviso($"El ciberataque ha tenido éxito  -{PierdeCiberataque}");
                    GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Error);
                    Acabar();
                    break;
                case Tipo.Paquete:
                    if (Restante <= 0) Acabar();
                    break;
                case Tipo.Jefe:
                    // la fase cambia un momento después: así un "Reinicio total" no se salta las tres de golpe
                    if (pausaFase > 0) { if ((pausaFase -= Time.deltaTime) <= 0) SiguienteFase(gp); }
                    else if (Restante <= 0) PerderJefe(gp);
                    break;
            }
        }

        Tipo Elegir(GestorPartida gp)
        {
            // con la sala en las últimas no se aprieta más: llega ayuda
            if (gp.Uptime < 35f) return Tipo.Paquete;
            var t = anterior;
            while (t == anterior || t == Tipo.Nada) t = facil ? (Random.value < 0.5f ? Tipo.Vip : Tipo.Paquete) : (Tipo)Random.Range(1, 5);
            return t;
        }

        /// <summary>Empieza un suceso (también lo usa la prueba). Devuelve false si ahora no se puede.</summary>
        public bool Empezar(Tipo t)
        {
            var gp = GestorPartida.Instancia; var ga = GestorAverias.Instancia;
            if (Actual != Tipo.Nada || !gp || !ga || !Red.Simula) return false;
            Hechos = Total = 0; objetivos.Clear();
            bool vale = true;
            var sonido = GestorSonido.Sonido.Mision;
            switch (t)
            {
                case Tipo.HoraPunta:
                    Restante = duracionHoraPunta;
                    ga.Romper();
                    gp.Aviso("¡HORA PUNTA! Reparar vale el doble");
                    break;
                case Tipo.Vip:
                    Vip = ServidorSano(ga);
                    vale = Vip && ga.Romper(Vip, null, true);
                    if (!vale) { Vip = null; break; }
                    Restante = Vip.Restante;
                    gp.Aviso($"Cliente VIP: arregla {Vip.nombreServidor} cuanto antes");
                    break;
                case Tipo.Ciberataque:
                    var hackeo = ga.averias.Find(a => a && a.seContagia);
                    int cuantos = Mathf.Clamp(1 + Dificultad.Jugadores, 2, 4);
                    for (int i = 0; hackeo && i < cuantos; i++)
                    {
                        var s = ga.Romper(null, hackeo, true);
                        if (s) objetivos.Add(s);
                    }
                    Total = objetivos.Count;
                    vale = Total > 0;
                    if (!vale) break;
                    Restante = duracionCiberataque;
                    sonido = GestorSonido.Sonido.Alarma;
                    gp.Aviso("¡CIBERATAQUE! Coge el USB de seguridad");
                    break;
                case Tipo.Paquete:
                    vale = Paquete();
                    Restante = 10f;
                    if (vale) gp.Aviso("Ha llegado un paquete sorpresa al pasillo central");
                    break;
                default: return false;
            }
            if (!vale) { siguiente = 10f; return false; }   // no se podía: se prueba otro dentro de un rato
            Actual = anterior = t;
            GestorSonido.Instancia?.Tocar(sonido);
            return true;
        }

        void Acabar()
        {
            Actual = Tipo.Nada; Vip = null; objetivos.Clear();
            siguiente = cada * Random.Range(0.85f, 1.2f);
        }

        void AlReparar(Servidor s, AveriaDef a, bool caido)
        {
            var gp = GestorPartida.Instancia;
            if (!Red.Simula || !gp) return;
            switch (Actual)
            {
                case Tipo.HoraPunta:
                    if (s.EnLlamas || s.Roto) return;   // apagar el fuego no es arreglarlo
                    if (++Hechos == 3) Red.DifundirLogro(Logros.Id.HoraPunta);
                    break;
                case Tipo.Vip:
                    if (s != Vip || s.Roto) return;
                    if (!caido)
                    {
                        int pts = gp.Sumar(ExtraVip);
                        gp.Aviso($"Cliente VIP contento  +{pts}");
                        TextoFlotante.Crear(s.transform.position + Vector3.up * (s.altura + 1.3f), $"VIP +{pts}", Tema.Acento);
                        Red.DifundirLogro(Logros.Id.ClienteVip);
                    }
                    Acabar();
                    break;
                case Tipo.Jefe:
                    if (!s.Roto && objetivos.Remove(s)) { Hechos++; if (objetivos.Count == 0) pausaFase = FaseJefe < FasesJefe ? 2.2f : 0.3f; }
                    break;
                case Tipo.Ciberataque:
                    if (s.Roto || !objetivos.Remove(s)) return;
                    Hechos++;
                    if (objetivos.Count > 0) return;
                    int premio = gp.Sumar(ExtraCiberataque * Total);
                    gp.Aviso($"¡Ciberataque repelido!  +{premio}");
                    GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Logro);
                    Red.DifundirLogro(Logros.Id.Ciberataque);
                    Acabar();
                    break;
            }
        }

        static Servidor ServidorSano(GestorAverias ga)
        {
            var sanos = ga.Equipos.FindAll(e => e && e.tipo == TipoDispositivo.Servidor && !e.escondido && e.Estado == Servidor.EstadoServidor.Funcionando);
            return sanos.Count > 0 ? sanos[Random.Range(0, sanos.Count)] : null;
        }

        // ------------------------------------------------------------------ paquete sorpresa
        /// <summary>Deja tres piezas en el suelo del pasillo central, empezando por las que menos quedan.</summary>
        bool Paquete()
        {
            var huecos = new List<Dispensador>(); ObjetoDef comodin = null;
            foreach (var d in FindObjectsByType<Dispensador>())
            {
                if (!d || !d.objeto || d.Ilimitado || d.objeto.segundosBebida > 0) continue;
                if (d.objeto.comodin) comodin = d.objeto; else huecos.Add(d);
            }
            huecos.Sort((a, b) => a.existencias.CompareTo(b.existencias));
            var piezas = new List<ObjetoDef>();
            foreach (var d in huecos) { if (piezas.Count >= 3) break; if (!piezas.Contains(d.objeto)) piezas.Add(d.objeto); }
            if (comodin && piezas.Count > 0 && Random.value < 0.4f) piezas[piezas.Count - 1] = comodin;

            var zona = GestorAula.Instancia ? GestorAula.Instancia.PuntoEncuentro : new Rect(-3.4f, -2.2f, 6.8f, 5.3f);
            var puestos = new List<Vector3>();
            for (int intento = 0; intento < 80 && puestos.Count < piezas.Count; intento++)
            {
                var p = new Vector3(Random.Range(zona.xMin + 0.5f, zona.xMax - 0.5f), 0, Random.Range(zona.yMin + 0.5f, zona.yMax - 0.5f));
                if (puestos.Exists(q => (q - p).sqrMagnitude < 0.8f)) continue;
                // lejos de las mesas: pegada a una, al ir a cogerla se apuntaba a la mesa. Si no cabe, se conforma con menos hueco
                float hueco = intento < 55 ? 0.95f : 0.45f;
                if (Physics.CheckBox(p + Vector3.up * 0.7f, new Vector3(hueco, 0.55f, hueco), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                puestos.Add(p);
            }
            for (int i = 0; i < puestos.Count; i++)
            {
                EnSuelo.Crear(Objeto.Crear(piezas[i], puestos[i]), puestos[i]);
                TextoFlotante.Crear(puestos[i] + Vector3.up, "+1 " + piezas[i].nombre, Tema.Ok);
            }
            Total = puestos.Count;
            return Total > 0;
        }

        // ------------------------------------------------------------------ marca del cliente VIP (en todos los ordenadores)
        GameObject marca; Servidor marcado; CartelIcono corona; Light brillo;
        void MarcaVip()
        {
            if (marcado != Vip)
            {
                if (marca) Destroy(marca);
                marca = null; marcado = Vip;
                if (!Vip) return;
                var oro = Tema.Acento;
                marca = new GameObject("Marca VIP");
                marca.transform.SetParent(Vip.transform, false);
                // aro dorado en el suelo, delante del equipo, y una corona encima
                Paleta.Forma(PrimitiveType.Cylinder, marca.transform, new Vector3(0, 0.012f, -0.9f), new Vector3(1.1f, 0.006f, 1.1f), oro).GetComponent<Renderer>().sharedMaterial = Paleta.Luz(oro, 0.8f);
                corona = CartelIcono.Crear(marca.transform, new Vector3(0, Vip.altura + 1.55f, 0), 0.5f);
                corona.Poner(CartelIcono.Dibujo("corona", oro, 1f, oro));
                var l = new GameObject("Brillo");
                l.transform.SetParent(marca.transform, false);
                l.transform.localPosition = new Vector3(0, Vip.altura * 0.6f, -1.1f);
                brillo = l.AddComponent<Light>();
                brillo.type = LightType.Point; brillo.color = oro; brillo.range = 3.5f; brillo.shadows = LightShadows.None;
            }
            if (!marca) return;
            float lat = Mathf.Sin(Time.time * 4f);
            corona.Escala = 1f + 0.12f * lat;
            brillo.intensity = 1.6f + 0.6f * lat;
        }

        // ------------------------------------------------------------------ red
        public void EscribirRed(FastBufferWriter w)
        {
            w.WriteValueSafe((byte)Actual); w.WriteValueSafe(Restante); w.WriteValueSafe(Red.Ref(Vip));
            w.WriteValueSafe((byte)Hechos); w.WriteValueSafe((byte)Total); w.WriteValueSafe((byte)FaseJefe);
        }

        public void LeerRed(FastBufferReader r)
        {
            r.ReadValueSafe(out byte tipo); r.ReadValueSafe(out float queda); r.ReadValueSafe(out int vip);
            r.ReadValueSafe(out byte hechos); r.ReadValueSafe(out byte total); r.ReadValueSafe(out byte fase); FaseJefe = fase;
            Actual = (Tipo)tipo; Restante = queda; Vip = Red.Resolver(vip) as Servidor; Hechos = hechos; Total = total;
        }
    }
}
