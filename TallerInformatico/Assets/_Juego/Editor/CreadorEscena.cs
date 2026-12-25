#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using System.Reflection;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico.Editor
{
    /// <summary>
    /// Monta la sala de servidores jugable: datos (piezas, averías, procesos, misiones) y escena.
    /// Menú: Taller > Crear escena de prueba. Se ejecuta solo la primera vez y cuando cambia VERSION.
    /// ¡Ojo! Rehace Taller.unity y la carpeta Datos: los cambios hechos a mano en ellas se pierden.
    /// </summary>
    [InitializeOnLoad]
    public static partial class CreadorEscena
    {
        const int VERSION = 53;   // 38 de Nailespector (muebles del aula) + compras: almacén limitado, encargado y furgoneta (cajas guardadas)
        const string Raiz = "Assets/_Juego";
        const string Datos = Raiz + "/Datos";
        const string Mats = Raiz + "/Materiales";
        public const string EscenaRuta = Raiz + "/Escenas/Taller.unity";
        static string ClaveVersion => "Taller.version." + Application.dataPath;

        // tamaño de la sala (x: -AnchoX..AnchoX, z: -FondoZ..FondoZ)
        const float AnchoX = 15f, FondoZ = 10f;

        static bool revisado;

        static CreadorEscena()
        {
            // se comprueba en cuanto el editor está libre (no al compilar ni en Play)
            EditorApplication.update += () =>
            {
                if (revisado || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                revisado = true;
                if (!File.Exists(EscenaRuta) || EditorPrefs.GetInt(ClaveVersion, 0) < VERSION) Crear();
            };
        }

        [MenuItem("Taller/Crear escena de prueba")]
        public static void Crear()
        {
            if (AssetDatabase.IsValidFolder(Datos)) AssetDatabase.DeleteAsset(Datos);
            foreach (var d in new[] { Raiz, Datos, Mats, Raiz + "/Escenas" })
                if (!AssetDatabase.IsValidFolder(d))
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));

            // ================= piezas y herramientas =================
            var ram = Obj("RAM", new Color(0.25f, 0.8f, 0.35f), ObjetoDef.Forma.Pieza, new Vector3(0.4f, 0.05f, 0.12f));
            var ssd = Obj("SSD vacío", new Color(0.75f, 0.75f, 0.8f), ObjetoDef.Forma.Pieza, new Vector3(0.26f, 0.05f, 0.18f));
            var ssdSO = Obj("SSD con SO", new Color(0.62f, 0.35f, 0.95f), ObjetoDef.Forma.Pieza, new Vector3(0.26f, 0.05f, 0.18f));
            var fuente = Obj("Fuente", new Color(0.95f, 0.75f, 0.2f), ObjetoDef.Forma.Pieza, new Vector3(0.3f, 0.2f, 0.3f));
            var vent = Obj("Ventilador", new Color(0.3f, 0.7f, 1f), ObjetoDef.Forma.Ventilador, new Vector3(0.3f, 0.06f, 0.3f));
            var usb = Obj("USB vacío", new Color(0.8f, 0.8f, 0.8f), ObjetoDef.Forma.Pieza, new Vector3(0.12f, 0.05f, 0.3f));
            var usbSeg = Obj("USB de seguridad", new Color(1f, 0.3f, 0.3f), ObjetoDef.Forma.Pieza, new Vector3(0.12f, 0.05f, 0.3f));
            var bobina = Obj("Bobina de cable", new Color(0.2f, 0.55f, 0.9f), ObjetoDef.Forma.Cilindro, new Vector3(0.32f, 0.18f, 0.32f));
            var rj45 = Obj("Cable RJ45", new Color(0.25f, 0.65f, 1f), ObjetoDef.Forma.Pieza, new Vector3(0.45f, 0.04f, 0.08f));
            var filtro = Obj("Filtro", new Color(0.95f, 0.95f, 0.9f), ObjetoDef.Forma.Pieza, new Vector3(0.45f, 0.05f, 0.35f));
            var extintor = Obj("Extintor", new Color(0.85f, 0.1f, 0.1f), ObjetoDef.Forma.Cilindro, new Vector3(0.16f, 0.5f, 0.16f));
            var srvNuevo = Obj("Servidor nuevo", new Color(0.72f, 0.55f, 0.35f), ObjetoDef.Forma.Caja, new Vector3(0.5f, 0.3f, 0.5f));
            Color roto = new Color(0.2f, 0.17f, 0.15f);
            var ramRota = Obj("RAM rota", roto, ObjetoDef.Forma.Pieza, new Vector3(0.4f, 0.05f, 0.12f), true);
            var discoRoto = Obj("Disco roto", roto, ObjetoDef.Forma.Pieza, new Vector3(0.26f, 0.05f, 0.18f), true);
            var fuenteQuem = Obj("Fuente quemada", roto, ObjetoDef.Forma.Pieza, new Vector3(0.3f, 0.2f, 0.3f), true);
            var ventRoto = Obj("Ventilador roto", roto, ObjetoDef.Forma.Ventilador, new Vector3(0.3f, 0.06f, 0.3f), true);
            var cableRoto = Obj("Cable roto", roto, ObjetoDef.Forma.Pieza, new Vector3(0.45f, 0.04f, 0.08f), true);
            var filtroSucio = Obj("Filtro sucio", new Color(0.35f, 0.3f, 0.25f), ObjetoDef.Forma.Pieza, new Vector3(0.45f, 0.05f, 0.35f), true);
            var bateria = Obj("Batería", new Color(0.15f, 0.35f, 0.2f), ObjetoDef.Forma.Caja, new Vector3(0.4f, 0.3f, 0.3f)); bateria.velocidadAlLlevar = 0.6f;
            var bateriaGastada = Obj("Batería gastada", roto, ObjetoDef.Forma.Caja, new Vector3(0.4f, 0.3f, 0.3f), true); bateriaGastada.velocidadAlLlevar = 0.6f;
            var fregona = Obj("Fregona", new Color(0.85f, 0.85f, 0.75f), ObjetoDef.Forma.Fregona, new Vector3(0.35f, 1.1f, 0.25f));
            var destSin = Obj("Destornillador sin batería", new Color(0.4f, 0.4f, 0.4f), ObjetoDef.Forma.Pieza, new Vector3(0.1f, 0.1f, 0.35f));
            var dest = Obj("Destornillador", new Color(1f, 0.75f, 0.1f), ObjetoDef.Forma.Pieza, new Vector3(0.1f, 0.1f, 0.35f));
            dest.aceleraReparacion = true; dest.usos = 6; dest.gastado = destSin;
            var diag = Obj("Portátil de diagnóstico", new Color(0.25f, 0.25f, 0.3f), ObjetoDef.Forma.Pieza, new Vector3(0.38f, 0.04f, 0.26f));
            // extras del pasillo: pocas unidades, se reponen pidiéndolas al encargado
            var bebida = Obj("Bebida energética", new Color(0.2f, 0.95f, 0.75f), ObjetoDef.Forma.Cilindro, new Vector3(0.13f, 0.24f, 0.13f));
            bebida.segundosBebida = 12f;
            var patata = Obj("Patata PC", new Color(0.78f, 0.6f, 0.32f), ObjetoDef.Forma.Cilindro, new Vector3(0.26f, 0.16f, 0.2f));
            patata.comodin = true;
            // cajas del pedido: se compran al encargado, llegan en la furgoneta y se vacían en su hueco del almacén
            ObjetoDef CajaDe(ObjetoDef pieza, int n)
            {
                var c = Obj("Caja de " + pieza.nombre, new Color(0.72f, 0.55f, 0.34f), ObjetoDef.Forma.Caja, new Vector3(0.45f, 0.32f, 0.38f));
                c.contenidoCaja = pieza; c.unidadesCaja = n; c.velocidadAlLlevar = 0.8f;
                return c;
            }
            var empalme = Obj("Empalmadora", new Color(0.95f, 0.5f, 0.1f), ObjetoDef.Forma.Pieza, new Vector3(0.22f, 0.12f, 0.16f));
            // las cajas se crean aquí, con las demás piezas, para que GuardarDatos las guarde y entren en el catálogo de red
            var cajasPedido = new List<ObjetoDef> { CajaDe(ram, 4), CajaDe(ssd, 4), CajaDe(fuente, 4), CajaDe(vent, 4), CajaDe(usb, 4), CajaDe(bobina, 4), CajaDe(bebida, 3), CajaDe(patata, 2) };
            var escalera = Obj("Escalera", new Color(0.7f, 0.72f, 0.75f), ObjetoDef.Forma.Escalera, new Vector3(0.6f, 0.75f, 0.6f));
            escalera.solidoEnSuelo = true; escalera.velocidadAlLlevar = 0.7f;

            // ================= procesos =================
            var pClonar = Proc("Clonar SO", TipoEstacion.Clonar, ssd, ssdSO, 5f);
            var pGrabar = Proc("Grabar USB", TipoEstacion.GrabarUSB, usb, usbSeg, 4f);
            var pCrimpar = Proc("Crimpar cable", TipoEstacion.Crimpar, bobina, rj45, 2.5f);
            var pCargar = Proc("Cargar destornillador", TipoEstacion.Cargar, destSin, dest, 4f);

            // ================= averías =================
            var S = TipoDispositivo.Servidor; var W = TipoDispositivo.Switch; var C = TipoDispositivo.Climatizacion;
            var averias = new List<AveriaDef>
            {
                Av("RAM dañada", S, ram, false, ramRota, 2.5f, 45f, 15, 1f),
                Av("Disco roto", S, ssdSO, false, discoRoto, 3f, 60f, 25, 0.7f),
                Av("Fuente quemada", S, fuente, false, fuenteQuem, 3f, 50f, 20, 0.7f),
                Av("Sobrecalentamiento", S, vent, false, ventRoto, 2f, 40f, 15, 0.9f),
                Av("Cable suelto", S, null, false, null, 1.5f, 35f, 10, 1f),
                Av("Virus", S, usbSeg, true, null, 3f, 55f, 20, 0.6f),
                Av("Puerto caído", W, rj45, false, cableRoto, 2f, 45f, 15, 0.8f),
                Av("Switch colgado", W, null, false, null, 2f, 35f, 10, 0.6f),
                Av("Filtro sucio", C, filtro, false, filtroSucio, 3f, 60f, 20, 0.35f),
                Av("Compresor parado", C, null, false, null, 4f, 55f, 15, 0.25f),
                Av("Batería agotada", TipoDispositivo.SAI, bateria, false, bateriaGastada, 3f, 60f, 20, 0.4f),
                Av("Hackeo", S, usbSeg, true, null, 3f, 50f, 25, 0.4f),
                Av("Fallo desconocido", S, diag, true, null, 1.5f, 55f, 5, 0.6f),
                Av("Fibra cortada", TipoDispositivo.Fibra, empalme, true, null, 3f, 70f, 30, 0.5f),
            };
            var incendio = Av("Incendio", S, extintor, true, null, 3f, 999f, 25, 0f);
            var parche = Av("Parche pendiente", S, usbSeg, true, null, 2f, 120f, 10, 0f);
            foreach (var a in averias)
            {
                if (a.nombre == "Hackeo") { a.seContagia = true; a.segundosParaContagiar = 15f; }
                if (a.nombre == "Fallo desconocido") a.diagnostico = true;
                if (a.nombre == "Fibra cortada") a.necesitaAltura = true;
            }
            // solo 6 objetos para coger (RAM, SSD, fuente, ventilador, USB y bobina) más el extintor:
            // fuera las averías que pedían otra cosa (filtro, batería, portátil de diagnóstico, empalmadora)
            averias.RemoveAll(a => a.pieza == filtro || a.pieza == bateria || a.pieza == diag || a.pieza == empalme);
            var sinCorriente = Av("Sin corriente", S, null, false, null, 1f, 40f, 5, 0f);
            var corto = Av("Cortocircuito", S, fuente, false, fuenteQuem, 3f, 45f, 20, 0f);
            var desenchufado = Av("Desenchufado", S, null, false, null, 1f, 30f, 5, 0f);
            var quemadoVecino = Av("Quemado por el fuego", S, fuente, false, fuenteQuem, 3f, 60f, 20, 0f);
            var P = TipoDispositivo.Portatil;
            var tickets = new List<AveriaDef>
            {
                Av("Portátil lento", P, ram, false, ramRota, 2.5f, 60f, 20, 0f),
                Av("Portátil no arranca", P, ssdSO, false, discoRoto, 3f, 75f, 25, 0f),
                Av("Portátil con virus", P, usbSeg, true, null, 2.5f, 60f, 20, 0f),
            };

            // ================= turnos =================
            var niveles = new List<NivelDef>
            {
                Niv("Turno de mañana", "Para empezar: servidores y switches que fallan, cables por el suelo y el jefe paseando.", 300, 9f, 4.5f, 6, 0, 0, 60, 0, 0, true, false, 1f, 900, 1400, 1900),
                Niv("Mediodía", "La impresora da guerra y las tareas se leen en la pizarra.", 300, 8.5f, 4.2f, 6, 0, 0, 55, 70, 35, true, false, 1f, 1000, 1550, 2100),
                Niv("Turno de noche", "Poca luz, apagones y el becario suelto. Vigila los SAI.", 300, 8f, 4f, 7, 75, 0, 50, 0, 35, false, true, 0.55f, 900, 1300, 1800),
                Niv("Black Friday", "Todo a la vez y más rápido. Mejor con 3 o 4 técnicos (o en Fácil).", 300, 6f, 3f, 9, 90, 0, 35, 40, 25, true, true, 1f, 900, 1250, 1700),
            };

            niveles[2].obras = 1;   // noche: cortado el paso entre las salas oeste
            niveles[3].obras = 2;   // Black Friday: cortada la entrada oeste de la sala del taller
            // mecánicas nuevas poco a poco: cada turno añade algo a lo anterior (sale en una tarjeta al empezar).
            // Las estrellas están calculadas con la simulación (Dificultad.FactorPuntos ajusta los puntos al número de jugadores).
            Mecanicas(niveles[0], false, false, false, false, false, 0,
                "Primer turno. Coge la pieza que pide cada avería en el almacén, métela con E y mantén F para reparar. Si reparas seguido sin que se caiga nada, haces RACHA y cada reparación vale más. Cuidado: si corres con algo en la mano por encima de un cable, tropiezas.");
            Mecanicas(niveles[1], true, true, false, false, true, 0,
                "NUEVO: el ordenador del profe que se cuelga y la impresora que se atasca (recoge los papeles). Y las TAREAS ya no salen en pantalla: ve a leerlas a la PIZARRA del aula.");
            Mecanicas(niveles[2], true, true, true, false, true, 70,
                "NUEVO: poca luz, apagones (rearma el cuadro eléctrico), el becario haciendo trastadas y exámenes online (que no caiga la red). Y el PC de la pizarra puede colgarse: busca el PENDRIVE con la copia en la caja de material.");
            Mecanicas(niveles[3], true, true, true, true, true, 60,
                "NUEVO: simulacros de incendio (todos al pasillo central cuando suene la alarma) y obras que cortan pasos. Todo lo demás, a la vez y más rápido.");

            // ================= misiones =================
            var misiones = new List<MisionDef>
            {
                Mis("Parchea 4 servidores", "Graba un USB de seguridad y pásalo por los servidores marcados.", TipoMision.ArreglarEquipos, 4, parche, 0, 130f, 60, 20),
                Mis("Recicla 5 piezas rotas", "Lleva piezas estropeadas al reciclaje.", TipoMision.Reciclar, 5, null, 0, 120f, 35, 10),
                Mis("Uptime al 95 %", "Mantén la sala por encima del 95 % durante 40 segundos.", TipoMision.MantenerUptime, 40, null, 95f, 100f, 40, 10),
                Mis("Llamada del jefe", "Atiende el teléfono de la oficina.", TipoMision.AtenderLlamada, 1, null, 0, 30f, 20, 15),
                Mis("Revisa la red", "Cambia el cable de los switches marcados.", TipoMision.ArreglarEquipos, 2, averias[6], 0, 90f, 45, 15),
            };
            var catalogoObjetos = new List<ObjetoDef>();
            var catalogoAverias = new List<AveriaDef>();
            foreach (var (a, _) in pendientes)
            {
                if (a is ObjetoDef od) catalogoObjetos.Add(od);
                else if (a is AveriaDef ad) catalogoAverias.Add(ad);
            }
            GuardarDatos();

            // ================= escena =================
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var luz = new GameObject("Luz").AddComponent<Light>();
            // luz cálida desde bastante arriba (68°): con las paredes a altura real, una luz baja tiraba sombras de 3 m
            // que cruzaban las salas. Sombras nítidas y sin "acné" (ajustes de calidad de feat/mejoras-y-modelos).
            luz.type = LightType.Directional; luz.intensity = 0.7f; luz.shadows = LightShadows.Soft; luz.shadowStrength = 0.65f;
            luz.shadowBias = 0.02f; luz.shadowNormalBias = 0.25f;
            luz.shadowResolution = LightShadowResolution.VeryHigh;
            luz.color = new Color(1f, 0.91f, 0.78f);
            luz.transform.rotation = Quaternion.Euler(68, -32, 0);
            luz.transform.position = new Vector3(0, 25, 0);   // fuera de la vista (su icono no tapa la cámara)
            // ambiente de tres tonos: cielo frío, paredes neutras y suelo que rebota cálido
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.28f, 0.33f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.25f);
            RenderSettings.ambientGroundColor = new Color(0.15f, 0.13f, 0.11f);
            // profundidad atmosférica sutil en salas lejanas
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.08f, 0.10f, 0.15f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 58f;
            // sonda de reflejos para metales (racks, cajas de PC, cristal)
            var sonda = new GameObject("Sonda de reflejos").AddComponent<ReflectionProbe>();
            sonda.transform.position = new Vector3(0f, 2.2f, 0f);
            sonda.mode = ReflectionProbeMode.Realtime;
            sonda.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            sonda.size = new Vector3(36f, 10f, 28f);
            sonda.resolution = 256;
            sonda.intensity = 0.85f;
            sonda.boxProjection = true;



            // ---- mapa: el aula (Arte/Escenario/aulaversion1.blend, preparada con Arte/scripts/preparar_aula.py) ----
            // Salas: noreste = servidores · noroeste = taller y soporte · suroeste = almacén y muelle · sureste = aula
            // · pasillo central = puesto de control. Coordenadas: x igual que en Blender, z = y de Blender.
            var suelo = new GameObject("Suelo").transform;
            var col = suelo.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(AnchoX * 2 + 1, 0.1f, FondoZ * 2 + 1); col.center = new Vector3(0, -0.05f, 0);
            zonasDeColor = !Aula(suelo);
            if (!zonasDeColor) SuelosPorSala(suelo);
            if (zonasDeColor)
                Caja(suelo, new Vector3(0, -0.05f, 0), new Vector3(AnchoX * 2, 0.1f, FondoZ * 2), new Color(0.22f, 0.24f, 0.29f), "Suelo técnico");
            // (mapa como la imagen de referencia: un rótulo grande por sala; las zonas solo marcan el borde)
            Zona(suelo, "", new Rect(-9.8f, -4.05f, 4.0f, 2.35f), new Color(0.2f, 0.3f, 0.45f));
            Zona(suelo, "", new Rect(-14.8f, -0.1f, 7.7f, 1.35f), new Color(0.35f, 0.28f, 0.45f));
            Zona(suelo, "", new Rect(-11.2f, 6.3f, 3.7f, 1.4f), new Color(0.4f, 0.25f, 0.2f));
            Zona(suelo, "RED", new Rect(13.4f, 0.2f, 1.5f, 9.6f), new Color(0.2f, 0.4f, 0.3f));
            Rotulo(suelo, "TALLER", new Vector3(-10.4f, 0.02f, 2.0f));
            Rotulo(suelo, "ALMACÉN", new Vector3(-7.8f, 0.02f, -5.2f));
            Rotulo(suelo, "LABORATORIO", new Vector3(-0.2f, 0.02f, 3.95f));
            Rotulo(suelo, "PASILLO A", new Vector3(9.7f, 0.02f, 7.75f));
            Rotulo(suelo, "PASILLO B", new Vector3(9.7f, 0.02f, 4.65f));
            Rotulo(suelo, "MUELLE DE CARGA", new Vector3(0.1f, 0.02f, -5.9f));
            Rotulo(suelo, "ENTRADA CLIENTES", new Vector3(12.0f, 0.02f, -4.25f));
            Rotulo(suelo, "ASEO", new Vector3(6.7f, 0.02f, -7.2f));
            Rotulo(suelo, "DESCANSO", new Vector3(11.8f, 0.02f, -6.95f));
            // límites exteriores (el aula trae sus paredes; estas son por si acaso)
            Pared(new Vector3(0, 1.5f, FondoZ + 0.2f), new Vector3(AnchoX * 2 + 1, 3, 0.4f));
            Pared(new Vector3(0, 1.5f, -FondoZ - 0.2f), new Vector3(AnchoX * 2 + 1, 3, 0.4f));
            Pared(new Vector3(AnchoX + 0.2f, 1.5f, 0), new Vector3(0.4f, 3, FondoZ * 2 + 1));
            Pared(new Vector3(-AnchoX - 0.2f, 1.5f, 0), new Vector3(0.4f, 3, FondoZ * 2 + 1));
            DecorarAula(new GameObject("Decoración").transform);
            DetallesSalas(new GameObject("Detalles de las salas").transform);
            MapaNuevo(new GameObject("Mapa nuevo").transform);   // (sin polvo en el aire: se quitó a petición)

            var sala = new GameObject("Sala de servidores").transform;
            Color colMesa = new Color(0.33f, 0.35f, 0.41f);
            Vector3 haciaN = Vector3.forward, haciaS = Vector3.back, haciaE = Vector3.right, haciaO = Vector3.left;

            // ---- sala noreste: los 18 servidores juntos, en tres filas de 6 ----
            // A pegada a la pared del fondo; B y C con un pasillo de 2,2 m delante de cada una. Las tres dan al sur.
            // (había una fila D en z -5.5, de pared a pared: tapaba el paso a la fila C y se quitó)
            var filas = new[] { ("A", 7.2f, 9.3f, 1.0f), ("B", 7.2f, 6.2f, 1.0f), ("C", 7.2f, 3.1f, 1.0f) };
            foreach (var (letra, x0, z, paso) in filas)
                for (int i = 0; i < 6; i++)
                    Rack(sala, new Vector3(x0 + i * paso, 0, z), $"SRV-{letra}{i + 1}", false, null, null);
            foreach (var srv in sala.GetComponentsInChildren<Servidor>()) srv.gameObject.name = "Servidor " + srv.nombreServidor;

            // ---- pared este de la sala de servidores: clima, red y SAI (se usan desde el oeste) ----
            Clima(sala, new Vector3(14.45f, 0, 8.9f), "CLIMA-1", 90);
            Switch(sala, new Vector3(14.45f, 0, 7.5f), "SW-1");
            Switch(sala, new Vector3(14.45f, 0, 6.55f), "SW-2");
            SAI(sala, new Vector3(14.45f, 0, 5.6f), "SAI-1");
            SAI(sala, new Vector3(14.45f, 0, 4.65f), "SAI-2");
            Switch(sala, new Vector3(14.45f, 0, 3.7f), "SW-3");
            Switch(sala, new Vector3(14.45f, 0, 2.75f), "SW-4");
            Clima(sala, new Vector3(14.45f, 0, 1.35f), "CLIMA-2", 90);

            // ---- pasillo central: una mesa para dejar cosas, el teléfono del jefe y una papelera (a mano desde todas las salas) ----
            Mesa<Estacion>(sala, new Vector3(0, 0, -1.2f), colMesa, "", haciaN);
            Mesa<Telefono>(sala, new Vector3(1.1f, 0, -1.2f), new Color(0.55f, 0.35f, 0.25f), "Teléfono del jefe", haciaN);
            Mesa<Papelera>(sala, new Vector3(-1.1f, 0, -1.2f), new Color(0.2f, 0.5f, 0.25f), "Reciclaje", haciaN);
            // ---- sala de descanso (abajo a la derecha, donde estaba la fila C): bebida energética y patata; el café, más abajo ----
            Disp(sala, new Vector3(11.5f, 0, -9.35f), bebida, haciaN, 2, 6);
            Disp(sala, new Vector3(13.8f, 0, -9.35f), patata, haciaN, 1, 4);

            // ---- sala suroeste: almacén (dos filas de cajas) y muelle ----
            // los 6 objetos que se pueden coger, en una isla de 3 + 3 entre el muelle y el taller
            var almacen = new ObjetoDef[] { ram, ssd, fuente, vent, usb, bobina };
            for (int i = 0; i < almacen.Length; i++) Disp(sala, new Vector3(-9.0f + i % 3 * 1.2f, 0, i < 3 ? -2.4f : -3.4f), almacen[i], i < 3 ? haciaN : haciaS);
            ExtintoresDePared(suelo, sala, extintor);   // el extintor que cuelga de la pared junto a la sala de servidores
            // con uno solo para tantos servidores el fuego (que salta al vecino cada 18 s) se descontrolaba: uno más en cada sala
            Disp(sala, new Vector3(9.4f, 0, 0.75f), extintor, haciaN);    // sala de arriba (filas A y B), pared sur
            Disp(sala, new Vector3(14.3f, 0, -7.05f), extintor, haciaO);  // sala de descanso

            // ---- estaciones: una de cada en el taller (junto al pasillo) y la otra dentro de la sala de servidores (pared oeste), para no
            //      cruzar el mapa entero cada vez que hay que clonar, grabar o crimpar ----
            Proceso(sala, new Vector3(4.95f, 0, 5.0f), "Clonar SO", TipoEstacion.Clonar, pClonar, false, new Color(0.55f, 0.3f, 0.85f), haciaE);
            Proceso(sala, new Vector3(-8.2f, 0, 0.35f), "Clonar SO", TipoEstacion.Clonar, pClonar, false, new Color(0.55f, 0.3f, 0.85f), haciaN);
            Proceso(sala, new Vector3(4.95f, 0, 6.6f), "Grabar USB", TipoEstacion.GrabarUSB, pGrabar, false, new Color(0.85f, 0.3f, 0.35f), haciaE);
            Proceso(sala, new Vector3(-9.6f, 0, 0.35f), "Grabar USB", TipoEstacion.GrabarUSB, pGrabar, false, new Color(0.85f, 0.3f, 0.35f), haciaN);
            Proceso(sala, new Vector3(4.95f, 0, 8.2f), "Crimpadora", TipoEstacion.Crimpar, pCrimpar, true, new Color(0.25f, 0.55f, 0.9f), haciaE);
            Proceso(sala, new Vector3(-11.0f, 0, 0.35f), "Crimpadora", TipoEstacion.Crimpar, pCrimpar, true, new Color(0.25f, 0.55f, 0.9f), haciaN);
            foreach (var x in new[] { -12.4f, -13.5f }) Mesa<Estacion>(sala, new Vector3(x, 0, 0.35f), colMesa, "", haciaN);   // para dejar piezas, a continuación
            Mesa<Estacion>(sala, new Vector3(11.0f, 0, 0.75f), colMesa, "", haciaN);   // y otra en la sala de servidores

            // ---- sala sureste, junto al paso: piezas de uso frecuente cerca de los servidores ----
            Mesa<Estacion>(sala, new Vector3(5.35f, 0, -3.6f), colMesa, "", haciaE);

            // ---- aula (sala sureste): ordenador del profe, impresora y póster ----
            Servidor pcProfe = null;   // ya no hay PC del profe que arreglar (ni usuarios en el mostrador)
            var impresora = Mesa<Impresora>(sala, new Vector3(5.6f, 0, -5.1f), new Color(0.6f, 0.6f, 0.65f), "Impresora", haciaE);
            Caja(impresora.transform, new Vector3(0, 1.1f, 0), new Vector3(0.6f, 0.36f, 0.5f), new Color(0.85f, 0.86f, 0.88f), "Carcasa");
            Caja(impresora.transform, new Vector3(0.2f, 1.2f, 0), new Vector3(0.25f, 0.02f, 0.4f), Color.white, "Bandeja");
            var luzAtasco = Caja(impresora.transform, new Vector3(-0.1f, 1.3f, 0.2f), new Vector3(0.08f, 0.05f, 0.08f), new Color(1f, 0.1f, 0.1f), "Luz de atasco");
            luzAtasco.SetActive(false);
            var poster = new GameObject("Póster del aula");
            poster.transform.SetParent(sala, false);
            poster.transform.localPosition = new Vector3(12.4f, 0.75f, -0.05f);   // por encima del mostrador
            Caja(poster.transform, new Vector3(0, 0.8f, 0), new Vector3(0.9f, 0.6f, 0.02f), new Color(0.95f, 0.92f, 0.8f), "Papel");
            var txtPoster = Paleta.Etiqueta(poster.transform, "NORMAS DEL AULA\n1. No comer\n2. Apagar al salir\n3. ...", new Vector3(0, 0.83f, -0.02f), 0.018f, new Color(0.15f, 0.15f, 0.2f));
            Object.DestroyImmediate(txtPoster.GetComponent<MirarCamara>());
            txtPoster.transform.localRotation = Quaternion.identity;
            poster.AddComponent<Poster>();
            var profe = new GameObject("Profesor").AddComponent<Npc>();
            profe.nombreVisible = "PROFE"; profe.colorCuerpo = new Color(0.3f, 0.45f, 0.35f); profe.velocidad = 0.7f; profe.pausa = 3f;
            profe.ruta = Puntos(9.5f, -0.38f, 12.2f, -0.38f);   // detrás del mostrador
            // ---- sala de descanso: máquina de café ----
            var cafe = Mesa<Cafetera>(sala, new Vector3(12.65f, 0, -9.35f), new Color(0.35f, 0.2f, 0.12f), "Café", haciaN);
            Caja(cafe.transform, new Vector3(0, 1.15f, 0.15f), new Vector3(0.5f, 0.5f, 0.4f), new Color(0.15f, 0.12f, 0.1f), "Cafetera");
            Caja(cafe.transform, new Vector3(-0.1f, 0.96f, -0.1f), new Vector3(0.1f, 0.12f, 0.1f), Color.white, "Vaso");
            // ---- secreto: servidor escondido al fondo del pasillo norte ----
            Rack(sala, new Vector3(-2.6f, 0, 9.3f), "SRV-ARMARIO", false, null, null);
            var srvArmario = sala.Find("Equipo SRV-ARMARIO")?.GetComponent<Servidor>();
            if (srvArmario) srvArmario.escondido = true;   // no se avería solo: nadie sabría dónde buscarlo

            // ---- lavabo (al sur del pasillo central) y su secreto ----
            Lavabo(new GameObject("Lavabo").transform);

            // ---- vendedor del muelle de carga: con E se le piden piezas y las trae en la furgoneta ----
            // cajas de 4 piezas de cada cosa que hay en el almacén (la furgoneta la monta MapaNuevo)
            var puesto = Mesa<PuestoVendedor>(sala, new Vector3(1.9f, 0, -4.3f), new Color(0.55f, 0.3f, 0.2f), "Pedidos", haciaO);
            puesto.catalogo = cajasPedido;
            puesto.precios = new List<int> { 8, 10, 8, 6, 6, 6, 15, 25 };   // RAM, SSD, fuente, ventilador, USB, bobina, bebida, patata
            var encargado = new GameObject("Encargado del almacén").AddComponent<Npc>();
            encargado.nombreVisible = "ENCARGADO"; encargado.colorCuerpo = new Color(0.55f, 0.3f, 0.2f);
            encargado.transform.SetPositionAndRotation(new Vector3(2.9f, 0, -4.3f), Quaternion.Euler(0, 270, 0));

            // ---- reciclaje ----
            Mesa<Papelera>(sala, new Vector3(-14.4f, 0, 1.6f), new Color(0.2f, 0.5f, 0.25f), "Reciclaje", haciaE);
            Mesa<Papelera>(sala, new Vector3(-5.4f, 0, -9.3f), new Color(0.2f, 0.5f, 0.25f), "Reciclaje", haciaN);
            Mesa<Papelera>(sala, new Vector3(8.0f, 0, 0.75f), new Color(0.2f, 0.5f, 0.25f), "Reciclaje", haciaN);   // en la sala de servidores
            Mesa<Papelera>(sala, new Vector3(5.6f, 0, -1.4f), new Color(0.2f, 0.5f, 0.25f), "Reciclaje", haciaN);   // en el aula, nada más pasar el hueco

            // ---- cuadro eléctrico (pared sur de la sala de servidores) ----
            var cuadro = new GameObject("Cuadro eléctrico");
            cuadro.transform.SetParent(sala, false);
            cuadro.transform.localPosition = new Vector3(12.7f, 0, 0.5f);
            cuadro.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var colC = cuadro.AddComponent<BoxCollider>(); colC.size = new Vector3(0.9f, 1.9f, 0.5f); colC.center = new Vector3(0, 0.95f, 0);
            if (Modelo("Cuadro_Electrico", cuadro.transform, Vector3.zero) == null)
            {
                Caja(cuadro.transform, new Vector3(0, 0.95f, 0), new Vector3(0.85f, 1.85f, 0.4f), new Color(0.55f, 0.57f, 0.6f), "Armario");
                Caja(cuadro.transform, new Vector3(0, 1.5f, -0.21f), new Vector3(0.4f, 0.25f, 0.02f), new Color(0.95f, 0.8f, 0.1f), "Aviso");
            }
            cuadro.AddComponent<CuadroElectrico>();
            // ---- fibra en lo alto (hace falta la escalera) ----
            // (sin fibra: la empalmadora y la escalera ya no están)
            Servidor mostr = null;     // el mostrador de soporte con el portátil de los usuarios ya no está
            // ---- luces de emergencia (sin techo: la vista es desde arriba) ----
            var techo = Techo();

            // ---- personajes ----
            var jefe = new GameObject("Jefe").AddComponent<Jefe>();
            jefe.ruta = Puntos(0, 0.6f, 6.1f, 0.6f, 6.1f, 7.75f, 13.3f, 7.75f, 13.3f, 4.65f, 6.1f, 4.65f, 6.1f, 0.6f,
                6.9f, 0f, 6.9f, -1.9f, 12.8f, -1.9f, 12.8f, -4.8f, 6.9f, -4.8f, 6.9f, 0f, 4.8f, 0.6f,
                -5.3f, 0.6f, -5.3f, -1.3f, -10.6f, -1.3f, -10.6f, -4.4f, -10.6f, -1.3f, -5.3f, -1.3f, -5.3f, 0.6f);
            var becario = new GameObject("Becario").AddComponent<Becario>();
            becario.ruta = Puntos(0, 0.6f, -5.5f, 0.6f, -5.5f, 2.0f, -12.5f, 2.0f, -12.5f, 5.9f, -7.0f, 5.9f, -7.0f, 2.0f, -5.5f, 2.0f, -5.5f, 0.6f, 4.8f, 0.6f,
                6.9f, -1.4f, 6.9f, -4.85f, 7.8f, -4.85f, 7.8f, -6.9f, 5.0f, -8.3f, 7.8f, -6.9f, 7.8f, -4.85f, 6.9f, -4.85f, 6.9f, -1.4f, 4.8f, 0.6f);   // el váter: el aseo de la esquina
            becario.zonaVater = new Rect(4.25f, -9.95f, 1.6f, 1.9f);
            becario.desenchufado = desenchufado;
            becario.piezasQueDeja = new List<ObjetoDef> { ram, fuente, vent, bobina };
            becario.gameObject.SetActive(false);

            // ---- jugador (vista desde arriba) ----
            var jugadorSolo = Jugador("Poxe", new Vector3(0, 0, 0.6f));
            var prefabRed = PrefabJugadorRed(jugadorSolo);

            // ---- gestores ----
            var gestores = new GameObject("Gestores");
            var gp = gestores.AddComponent<GestorPartida>();
            gp.materialBase = Mat("Base", Color.white);
            gp.duracion = 300f;
            var ga = gestores.AddComponent<GestorAverias>();
            ga.averias = averias;
            ga.averiaIncendio = incendio;
            var gm = gestores.AddComponent<GestorMisiones>();
            gm.posibles = misiones;
            gestores.AddComponent<HUD>();
            gestores.AddComponent<Minimapa>();
            gestores.AddComponent<RecortePared>();
            gestores.AddComponent<EtiquetasLegibles>();
            gestores.AddComponent<JugadoresLocales>();
            gestores.AddComponent<Tutorial>();
            gp.niveles = niveles;
            gp.materialParticulas = MatParticulas();
            gp.prefabJugadorRed = prefabRed;
            gp.catalogoObjetos = catalogoObjetos;
            gp.catalogoAverias = catalogoAverias;
            ga.averiaQuemado = quemadoVecino;
            var ge = gestores.AddComponent<GestorEnergia>();
            ge.lucesSala = LucesSalas();
            ge.luzPrincipal = luz; ge.sinCorriente = sinCorriente;
            ge.lucesEmergencia = techo.emergencia; ge.panelesTecho = techo.paneles;
            var gev = gestores.AddComponent<GestorEventos>();
            gev.fregona = fregona; gev.cortocircuito = corto;
            gev.puntosFuga = Puntos(8.5f, 7.75f, 11.0f, 7.75f, 9.0f, 4.65f, 9.0f, -1.9f, 9.0f, -4.9f, 0, 0.6f, -8f, -1.3f);
            gev.puntosCable = Puntos(2.0f, 0.6f, 6.0f, 3.2f, 13.3f, 5.6f, -5.3f, -2.6f, -10f, 2.0f, 9.5f, 4.65f, -2.0f, -0.2f, 10f, -4.9f);
            gev.puntosCarrito = Puntos(-2.4f, 1.6f, 2.4f, 1.6f);
            var gt = gestores.AddComponent<GestorTickets>();
            gt.portatil = mostr; gt.averiasTicket = tickets;
            gt.camino = Puntos(-2.5f, 0.6f, -4.7f, 0.6f, -4.7f, 5.3f);
            var gau = gestores.AddComponent<GestorAula>();
            gau.pcProfe = pcProfe; gau.averiasProfe = tickets; gau.impresora = impresora;
            gau.servidorArmario = srvArmario; gau.becario = becario;
            gau.tramosObras = new List<Rect> { new Rect(-7.5f, -0.35f, 4.3f, 0.3f), new Rect(-3.7f, -0.2f, 0.3f, 2.4f) };
            // ---- el circuito del contrarreloj: en la misma escena y apagado hasta que se elige ----
            var mapas = gestores.AddComponent<Mapas>();
            foreach (var raiz in escena.GetRootGameObjects())
                if (raiz != gestores && raiz != jugadorSolo && raiz.name != "Luz" && raiz.name != "Sonda de reflejos") mapas.taller.Add(raiz);
            mapas.circuito = Circuito(new[] { ram, ssd, fuente, vent, usb, bobina }, extintor, pClonar, pGrabar, pCrimpar);
            mapas.zumbidoCircuito = new List<Vector3> { new Vector3(-5.5f, 1, 7.2f), new Vector3(5.5f, 1, 7.2f), new Vector3(-6.6f, 1, -3.3f), new Vector3(6.6f, 1, -3.3f) };

            var son = gestores.AddComponent<GestorSonido>();
            son.puntosZumbido = new List<Vector3> { new Vector3(8, 1, 9.3f), new Vector3(11.5f, 1, 9.3f), new Vector3(8, 1, 6.2f), new Vector3(11.5f, 1, 6.2f), new Vector3(8, 1, 3.1f), new Vector3(11.5f, 1, 3.1f) };

            Optimizar("Decoración", "Detalles de las salas", "Mapa nuevo", "Circuito");
            mapas.circuito.SetActive(false);
            EditorSceneManager.SaveScene(escena, EscenaRuta);
            var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!lista.Exists(s => s.path == EscenaRuta)) lista.Insert(0, new EditorBuildSettingsScene(EscenaRuta, true));
            EditorBuildSettings.scenes = lista.ToArray();
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(ClaveVersion, VERSION);
            Debug.Log("[Taller] Sala de servidores creada en " + EscenaRuta + " (versión " + VERSION + "). Dale a Play.");
        }

        // ================= datos =================
        static T Asset<T>(string nombre) where T : ScriptableObject
        {
            string ruta = $"{Datos}/{nombre}.asset";
            var a = ScriptableObject.CreateInstance<T>();
            a.name = nombre;
            pendientes.Add((a, ruta));
            return a;
        }

        static ObjetoDef Obj(string n, Color c, ObjetoDef.Forma f, Vector3 esc, bool roto = false)
        {
            var o = Asset<ObjetoDef>("Pieza " + n);
            o.nombre = n; o.color = c; o.forma = f; o.escala = esc; o.esRoto = roto;
            return o;
        }

        static ProcesoDef Proc(string n, TipoEstacion tipo, ObjetoDef ent, ObjetoDef sal, float t)
        {
            var p = Asset<ProcesoDef>("Proceso " + n);
            p.estacion = tipo; p.entrada = ent; p.salida = sal; p.tiempo = t; p.quemado = null;
            return p;
        }

        static AveriaDef Av(string n, TipoDispositivo disp, ObjetoDef pieza, bool herramienta, ObjetoDef rota,
            float tRep, float limite, int pts, float prob)
        {
            var a = Asset<AveriaDef>("Avería " + n);
            a.nombre = n; a.dispositivo = disp; a.pieza = pieza; a.herramienta = herramienta; a.piezaRota = rota;
            a.tiempoReparacion = tRep; a.tiempoLimite = limite; a.puntos = pts; a.probabilidad = prob;
            return a;
        }

        static MisionDef Mis(string titulo, string desc, TipoMision tipo, int cantidad, AveriaDef av, float umbral,
            float limite, int recompensa, int penalizacion)
        {
            var m = Asset<MisionDef>("Misión " + titulo.Replace("%", "por ciento"));
            m.titulo = titulo; m.descripcion = desc; m.tipo = tipo; m.cantidad = cantidad; m.averia = av;
            m.umbral = umbral; m.tiempoLimite = limite; m.recompensa = recompensa; m.penalizacion = penalizacion;
            return m;
        }

        // ================= escena =================
        static Material Mat(string nombre, Color c)
        {
            string ruta = $"{Mats}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                Shader sh = GraphicsSettings.defaultRenderPipeline != null
                    ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
                if (!sh) sh = Shader.Find("Standard");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.color = c;
            EditorUtility.SetDirty(m);
            return m;
        }

        static string NombreColor(Color c) => "Color " + ColorUtility.ToHtmlStringRGB(c);

        static GameObject Caja(Transform padre, Vector3 pos, Vector3 escala, Color c, string nombre)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = Mat(NombreColor(c), c);
            return go;
        }

        static void Pared(Vector3 pos, Vector3 tam)
        {
            var go = new GameObject("Pared");
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = tam;
        }

        static void Zona(Transform padre, string nombre, Rect r, Color c)
        {
            if (zonasDeColor) Caja(padre, new Vector3(r.center.x, 0.003f, r.center.y), new Vector3(r.width, 0.006f, r.height), c, "Zona " + nombre);
            else   // con el suelo modelado: solo una franja de color en el borde de la zona
                foreach (var (p, s) in new[] { (new Vector3(r.center.x, 0.008f, r.yMin + 0.04f), new Vector3(r.width, 0.01f, 0.08f)), (new Vector3(r.center.x, 0.008f, r.yMax - 0.04f), new Vector3(r.width, 0.01f, 0.08f)),
                                               (new Vector3(r.xMin + 0.04f, 0.008f, r.center.y), new Vector3(0.08f, 0.01f, r.height)), (new Vector3(r.xMax - 0.04f, 0.008f, r.center.y), new Vector3(0.08f, 0.01f, r.height)) })
                    Caja(padre, p, s, c * 1.6f, "Borde zona " + nombre);
            Rotulo(padre, nombre, new Vector3(r.center.x, 0.02f, r.center.y));
        }

        static void Rotulo(Transform padre, string texto, Vector3 pos)
        {
            var tm = Paleta.Etiqueta(padre, texto, pos, 0.11f, new Color(1f, 1f, 1f, 0.35f));
            Object.DestroyImmediate(tm.GetComponent<MirarCamara>());
            tm.transform.rotation = Quaternion.Euler(90, 0, 0);
            tm.gameObject.name = "Rótulo " + texto;
        }

        static void EtiquetaFija(Transform t, string texto, Vector3 pos)
        {
            var tm = Paleta.Etiqueta(t, texto, pos, 0.045f);
            Object.DestroyImmediate(tm.GetComponent<MirarCamara>());
            tm.transform.localRotation = Quaternion.identity;
        }

        static T Mesa<T>(Transform padre, Vector3 pos, Color c, string etiqueta, Vector3? lado = null) where T : Estacion
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1f, 0.9f, 1f);
            col.center = new Vector3(0, 0.45f, 0);
            var frente = lado ?? Frente(pos);
            float giro = Quaternion.LookRotation(-frente).eulerAngles.y;
            // papeleras y teléfono: su propio mueble del aula (contenedor de reciclaje, mesita con teléfono)
            string propio = typeof(T) == typeof(Papelera) ? "Prop_Reciclaje" : typeof(T) == typeof(Telefono) ? "Prop_Telefono" : null;
            var mueble = propio != null ? Modelo(propio, go.transform, Vector3.zero, giro) : null;
            var modelo = mueble ? mueble : Modelo(typeof(T) == typeof(Dispensador) ? "Estanteria" : "Mesa_Trabajo", go.transform, Vector3.zero, giro);
            if (mueble) { }
            else if (modelo) Caja(go.transform, new Vector3(0, 0.905f, 0), new Vector3(0.9f, 0.012f, 0.9f), c, "Tapete");
            else
            {
                Caja(go.transform, new Vector3(0, 0.42f, 0), new Vector3(0.96f, 0.84f, 0.96f), new Color(0.18f, 0.19f, 0.23f), "Cuerpo");
                Caja(go.transform, new Vector3(0, 0.865f, 0), new Vector3(1f, 0.07f, 1f), c, "Tablero");
            }
            if (!string.IsNullOrEmpty(etiqueta))
            {
                // rótulo encima, tumbado y legible desde la cámara de arriba
                var tm = Paleta.Etiqueta(go.transform, etiqueta, new Vector3(0, typeof(T) == typeof(Papelera) ? 1.04f : 0.95f, -0.32f), 0.04f);
                Object.DestroyImmediate(tm.GetComponent<MirarCamara>());
                tm.transform.rotation = Quaternion.Euler(58, 0, 0);
            }
            var est = go.AddComponent<T>();
            est.frente = frente;
            return est;
        }

        static Servidor Equipo(Transform padre, Vector3 pos, string nombre, TipoDispositivo tipo, float alto, Vector3 tam, float rotY)
        {
            var go = new GameObject("Equipo " + nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(tam.x, alto, tam.z);
            col.center = new Vector3(0, alto / 2, 0);
            if (alto >= 1.2f) go.AddComponent<Ocultable>();   // desde arriba, si tapa a alguien se esconde
            return go.AddComponent<Servidor>().Configurar(nombre, tipo, alto);
        }

        static void Rack(Transform padre, Vector3 pos, string nombre, bool vacio, List<ObjetoDef> piezas, Color? color)
        {
            var s = Equipo(padre, pos, nombre, TipoDispositivo.Servidor, 2f, new Vector3(0.9f, 2f, 0.9f), 0);
            var t = s.transform;
            Transform bandejas;
            if (Modelo("Rack_Armario", t, Vector3.zero) != null)
            {
                bandejas = new GameObject("Bandejas").transform;
                bandejas.SetParent(t, false);
                Modelo("Rack_Servidores", bandejas, Vector3.zero);
            }
            else
            {
                Caja(t, new Vector3(0, 1f, 0.05f), new Vector3(0.88f, 2f, 0.78f), new Color(0.1f, 0.11f, 0.13f), "Armario");
                Caja(t, new Vector3(-0.42f, 1f, -0.42f), new Vector3(0.04f, 2f, 0.04f), new Color(0.3f, 0.32f, 0.36f), "Marco");
                Caja(t, new Vector3(0.42f, 1f, -0.42f), new Vector3(0.04f, 2f, 0.04f), new Color(0.3f, 0.32f, 0.36f), "Marco");
                bandejas = new GameObject("Bandejas").transform;
                bandejas.SetParent(t, false);
                for (int i = 0; i < 6; i++)
                    Caja(bandejas, new Vector3(0, 0.25f + i * 0.27f, -0.4f), new Vector3(0.78f, 0.2f, 0.06f), new Color(0.22f, 0.24f, 0.28f), "Bandeja");
            }
            if (vacio)
            {
                s.empiezaVacio = true;
                s.piezasInstalacion = piezas;
                s.visualInstalado = bandejas.gameObject;
                bandejas.gameObject.SetActive(false);
            }
        }

        static void Switch(Transform padre, Vector3 pos, string nombre)
        {
            var s = Equipo(padre, pos, nombre, TipoDispositivo.Switch, 1.3f, new Vector3(0.9f, 1.3f, 0.9f), 90);
            var t = s.transform;
            if (Modelo("Switch_Armario", t, Vector3.zero) != null) return;
            Caja(t, new Vector3(0, 0.65f, 0.05f), new Vector3(0.86f, 1.3f, 0.78f), new Color(0.12f, 0.2f, 0.17f), "Armario");
            for (int f = 0; f < 3; f++)
            {
                Caja(t, new Vector3(0, 0.45f + f * 0.25f, -0.36f), new Vector3(0.78f, 0.16f, 0.04f), new Color(0.2f, 0.28f, 0.25f), "Switch");
                for (int p = 0; p < 6; p++)
                    Caja(t, new Vector3(-0.3f + p * 0.12f, 0.45f + f * 0.25f, -0.39f), new Vector3(0.06f, 0.05f, 0.02f),
                        p % 2 == 0 ? new Color(0.95f, 0.8f, 0.2f) : new Color(0.25f, 0.65f, 1f), "Cable");
            }
        }

        static void Clima(Transform padre, Vector3 pos, string nombre, float rotY = 0)
        {
            var s = Equipo(padre, pos, nombre, TipoDispositivo.Climatizacion, 2.2f, new Vector3(1.6f, 2.2f, 0.9f), rotY);
            var t = s.transform;
            if (Modelo("Clima_CRAC", t, Vector3.zero) != null) return;
            Caja(t, new Vector3(0, 1.1f, 0.05f), new Vector3(1.56f, 2.2f, 0.78f), new Color(0.82f, 0.84f, 0.86f), "Carcasa");
            for (int i = 0; i < 5; i++)
                Caja(t, new Vector3(0, 0.6f + i * 0.18f, -0.36f), new Vector3(1.3f, 0.05f, 0.04f), new Color(0.55f, 0.58f, 0.62f), "Rejilla");
        }

        static void Disp(Transform padre, Vector3 pos, ObjetoDef def, Vector3? lado = null, int existencias = 4, int maximo = 8)
        {
            var d = Mesa<Dispensador>(padre, pos, Color.Lerp(def.color, Color.white, 0.2f), def.nombre, lado);
            d.objeto = def; d.existencias = existencias; d.maximo = maximo;
        }

        static void Proceso(Transform padre, Vector3 pos, string etiqueta, TipoEstacion tipo, ProcesoDef proc, bool manual, Color c, Vector3? lado = null)
        {
            var e = Mesa<EstacionProceso>(padre, pos, c, etiqueta, lado ?? Vector3.back);
            e.tipo = tipo; e.manual = manual;
            e.procesos = new List<ProcesoDef> { proc };
        }

        /// <summary>(nombre, carpeta en Modelos, clip que hace al reparar, brillo del material)</summary>
        /// <summary>(nombre, carpeta en Modelos, clip que hace al reparar, brillo del material, momentos de los golpes al reparar)</summary>
        static readonly (string nombre, string clipTrabajar, float brillo, float[] golpes)[] ModelosPersonajes =
        {
            ("Poxe", "Reparar", 0.35f, new float[0]),   // antes reparaba con la animación de Saludar
            ("Albert", "Reparar", 0.25f, new[] { 0.075f, 0.325f, 0.575f, 0.825f }),   // directo, cruzado, gancho y uppercut
        };

        /// <summary>Brillo de cada parte del personaje (Standard: 0 mate, 1 espejo).</summary>
        static readonly Dictionary<string, float> BrilloParte = new Dictionary<string, float>
        {
            { "Cuerpo", 0.38f }, { "Piel", 0.38f }, { "Pelo", 0.3f }, { "Camiseta", 0.1f }, { "Mangas", 0.12f }, { "Estampa", 0.2f }, { "Sudadera", 0.12f }, { "Pantalon", 0.22f },
            { "Zapatos", 0.45f }, { "Panuelo", 0.12f }, { "Guantes", 0.3f }, { "Ojos", 0.85f }, { "Extras", 0.45f },
        };
        /// <summary>Color liso de la piel que queda debajo de la ropa (media de la textura de la piel).</summary>
        static readonly Dictionary<string, Color> ColorPiel = new Dictionary<string, Color>
        {
            { "Albert", new Color(0.71f, 0.5f, 0.39f) },
        };

        static Animator ModeloPersonaje(Transform padre, (string nombre, string clipTrabajar, float brillo, float[] golpes) p)
        {
            string fbx = $"{Raiz}/Modelos/{p.nombre}/{p.nombre}.fbx";
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (!modelo) { Debug.LogWarning("[Taller] No encuentro " + fbx); return null; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            inst.name = p.nombre + " (modelo)";
            inst.transform.SetParent(padre, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localScale = Vector3.one * 0.85f;
            // cada parte (cuerpo, pelo, ropa, zapatos...) con su material: la misma textura pero distinto brillo.
            // El "Cuerpo" por capas tiene dos huecos: la piel con textura y la piel lisa que queda bajo la ropa.
            var textura = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Raiz}/Modelos/{p.nombre}/{p.nombre}_color.png");
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                string parte = r.name.Contains("_") ? r.name.Substring(r.name.LastIndexOf('_') + 1) : "Cuerpo";
                float brillo = BrilloParte.TryGetValue(parte, out var b) ? b : p.brillo;
                var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int k = 0; k < mats.Length; k++)
                {
                    bool bajoRopa = k > 0 && (parte == "Cuerpo" || parte == "Piel");
                    var m = Mat($"{p.nombre}_{parte}{(bajoRopa ? "_BajoRopa" : "")}", bajoRopa && ColorPiel.TryGetValue(p.nombre, out var cp) ? cp : Color.white);
                    m.mainTexture = bajoRopa ? null : textura;
                    m.SetFloat("_Glossiness", brillo);
                    m.SetFloat("_Metallic", 0f);
                    mats[k] = m;
                }
                r.sharedMaterials = mats;
            }
            var anim = inst.GetComponent<Animator>();
            if (!anim) anim = inst.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.runtimeAnimatorController = Controlador(fbx, $"{Raiz}/Modelos/{p.nombre}/{p.nombre}.controller", p.clipTrabajar);
            inst.AddComponent<CuerpoJugador>().golpes = p.golpes;
            return anim;
        }

        /// <summary>
        /// Talla de cada personaje para los accesorios de la tienda (hechos con la cabeza de Artem de molde): escala y desplazamiento en metros,
        /// con el personaje mirando a +Z, para la cabeza, la cara y la espalda.
        /// </summary>
        static readonly Dictionary<string, (Vector3 escala, Vector3 mueve)[]> Tallas = new Dictionary<string, (Vector3, Vector3)[]>
        {
            { "Raul", new[] { (new Vector3(1.085f, 1, 1), new Vector3(0, 0.004f, 0.001f)), (new Vector3(1.05f, 1.05f, 1), new Vector3(0, 0.004f, 0.012f)), (Vector3.one, new Vector3(0, 0, -0.045f)) } },
            { "Albert2", new[] { (new Vector3(1.05f, 1, 1.035f), new Vector3(0, 0.004f, 0.007f)), (new Vector3(0.97f, 1, 1), new Vector3(0, 0, 0.02f)), (Vector3.one, Vector3.zero) } },
            { "Lisboa", new[] { (Vector3.one, Vector3.zero), (Vector3.one, Vector3.zero), (Vector3.one, Vector3.zero) } },
            { "Clement", new[] { (new Vector3(0.91f, 0.97f, 0.945f), new Vector3(0, -0.004f, 0.013f)), (new Vector3(1.03f, 1.03f, 1), new Vector3(0, 0.008f, 0.018f)), (Vector3.one, new Vector3(0, 0, -0.045f)) } },
            { "JoanRamon", new[] { (new Vector3(0.95f, 1, 0.985f), new Vector3(0, 0.003f, 0.005f)), (new Vector3(0.97f, 1, 1), new Vector3(0, 0.006f, 0.012f)), (Vector3.one, new Vector3(0, 0, 0.012f)) } },
        };

        /// <summary>Deja en la cabeza y en la espalda los puntos de los que se cuelgan los accesorios (los usa Vestidor).</summary>
        static void Anclas(GameObject modelo, string nombre)
        {
            var sitios = new[] { ("Ancla_cabeza", "Head", new Vector3(0, 1.765f, 0.112f)), ("Ancla_cara", "Head", new Vector3(0, 1.606f, 0.394f)), ("Ancla_espalda", "Spine2", new Vector3(0, 1f, -0.1f)) };
            for (int i = 0; i < sitios.Length; i++)
            {
                var (ancla, hueso, eje) = sitios[i];
                Transform h = null; Matrix4x4 reposo = Matrix4x4.identity;
                foreach (var smr in modelo.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    int k = System.Array.FindIndex(smr.bones, b => b && b.name.EndsWith(":" + hueso));
                    if (k < 0) continue;
                    // dónde está el hueso con el personaje en reposo, visto desde la raíz del modelo
                    h = smr.bones[k]; reposo = modelo.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix * smr.sharedMesh.bindposes[k].inverse;
                    break;
                }
                if (!h) { Debug.LogWarning($"[Taller] {nombre} no tiene el hueso {hueso}: sin accesorios"); continue; }
                var (e, d) = Tallas.TryGetValue(nombre, out var t) ? t[i] : (Vector3.one, Vector3.zero);
                // los accesorios y las tallas están tomados sobre los cuerpos de taller: de ahí a las proporciones de verdad (Arte/scripts/personajes/proporciones.py)
                bool sudadera = nombre == "Raul" || nombre == "Clement";
                var (de, a_, por) = i < 2 ? (new Vector3(0, 1.303f, 0.112f), new Vector3(0, 1.424f, 0.112f), Vector3.one * 0.82f)
                    : (eje, new Vector3(0, sudadera ? 1.162f : 1.172f, -0.094f), new Vector3(0.97f, 0.9f, 1f));
                var m = reposo.inverse * Matrix4x4.Translate(a_) * Matrix4x4.Scale(por) * Matrix4x4.Translate(-de)
                    * Matrix4x4.Translate(d + eje) * Matrix4x4.Scale(e) * Matrix4x4.Translate(-eje);
                var a = new GameObject(ancla).transform;
                a.SetParent(h, false);
                a.localPosition = m.GetColumn(3);
                a.localRotation = reposo.inverse.rotation;
                a.localScale = new Vector3(m.GetColumn(0).magnitude, m.GetColumn(1).magnitude, m.GetColumn(2).magnitude);
            }
        }

        /// <summary>
        /// Prefab de los personajes que no van dentro de la escena: Resources/Personajes/[nombre], con sus materiales junto al modelo.
        /// Hay que repetirlo solo si cambian las partes del modelo o sus animaciones.
        /// </summary>
        [MenuItem("Taller/Preparar personajes sueltos")]
        public static void PrepararPersonajesSueltos()
        {
            const string destino = Raiz + "/Resources/Personajes";
            if (!AssetDatabase.IsValidFolder(destino)) AssetDatabase.CreateFolder(Raiz + "/Resources", "Personajes");
            foreach (var p in new[]
            {
                ("Raul", "Reparar", 0.25f, new[] { 0.10f, 0.35f, 0.845f }),
                ("Albert2", "Reparar", 0.25f, new[] { 0.075f, 0.325f, 0.575f, 0.825f }),   // directo, cruzado, gancho y uppercut
                ("Lisboa", "Reparar", 0.25f, new[] { 0.11f, 0.36f, 0.61f, 0.86f }),         // cada vuelta de destornillador
                ("Clement", "Reparar", 0.25f, new[] { 0.46f, 0.55f, 0.63f }),
                ("JoanRamon", "Reparar", 0.25f, new[] { 0.01f, 0.26f, 0.51f, 0.76f }),      // en cada golpe de compás
            })
            {
                var a = ModeloPersonaje(null, p);
                if (!a) continue;
                foreach (var r in a.GetComponentsInChildren<Renderer>())
                    foreach (var m in r.sharedMaterials)
                    {
                        string de = AssetDatabase.GetAssetPath(m), a2 = $"{Raiz}/Modelos/{p.Item1}/{m.name}.mat";
                        if (de == a2) continue;
                        AssetDatabase.DeleteAsset(a2);
                        AssetDatabase.MoveAsset(de, a2);
                    }
                a.gameObject.name = p.Item1;
                Anclas(a.gameObject, p.Item1);
                var cj = a.GetComponent<CuerpoJugador>();
                cj.punos = p.Item1 == "Albert2"; cj.soloDerecha = p.Item1 != "Albert2" && p.Item1 != "JoanRamon";
                PrefabUtility.SaveAsPrefabAsset(a.gameObject, $"{destino}/{p.Item1}.prefab");
                Object.DestroyImmediate(a.gameObject);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Taller] Personajes sueltos preparados");
        }

        /// <summary>Copia del jugador con lo necesario para la red (NetworkObject, NetworkTransform del dueño y JugadorRed).</summary>
        static GameObject PrefabJugadorRed(GameObject solo)
        {
            const string carpeta = Raiz + "/Prefabs";
            if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder(Raiz, "Prefabs");
            var copia = Object.Instantiate(solo);
            copia.name = "JugadorRed";
            copia.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copia.AddComponent<NetworkObject>();
            var nt = copia.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;   // cada uno mueve a su personaje
            nt.SyncRotAngleX = false; nt.SyncRotAngleZ = false;
            nt.SyncScaleX = false; nt.SyncScaleY = false; nt.SyncScaleZ = false;
            nt.Interpolate = true;
            copia.AddComponent<JugadorRed>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(copia, carpeta + "/JugadorRed.prefab");
            Object.DestroyImmediate(copia);
            // el identificador de red del prefab se genera al validarlo (método interno del paquete)
            var no = prefab.GetComponent<NetworkObject>();
            typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(no, null);
            var hash = typeof(NetworkObject).GetField("GlobalObjectIdHash", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(no);
            if (hash is uint h && h == 0) Debug.LogError("[Taller] El prefab del jugador en red no tiene identificador (GlobalObjectIdHash = 0)");
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        static GameObject Jugador(string nombre, Vector3 pos)
        {
            var go = new GameObject(nombre);
            go.transform.position = pos;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.7f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.85f, 0);

            var ojos = new GameObject("Ojos").transform;
            ojos.SetParent(go.transform, false);
            ojos.localPosition = new Vector3(0, 1.42f, 0.14f);
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.transform.SetParent(ojos, false);
            cam.fieldOfView = 70; cam.nearClipPlane = 0.12f; cam.farClipPlane = 120;   // 0.12: no se ve el interior de la propia cabeza
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
            cam.gameObject.AddComponent<AudioListener>();
            cam.allowHDR = true;
            cam.gameObject.AddComponent<EfectoCamara>().shader = AssetDatabase.LoadAssetAtPath<Shader>(Raiz + "/Shaders/EfectoCamara.shader");

            var j = go.AddComponent<Jugador>();
            j.ojos = ojos; j.camara = cam;
            var mano = new GameObject("Mano").transform;
            mano.SetParent(ojos, false);
            mano.localPosition = new Vector3(0.12f, -0.36f, 0.52f);   // al alcance de las dos manos
            j.mano = mano;

            // un modelo por personaje (mismo orden que Personajes.Nombres); ModelosJugador enseña el elegido
            var modelos = new List<Animator>();
            foreach (var p in ModelosPersonajes)
            {
                var a = ModeloPersonaje(go.transform, p);
                if (a) modelos.Add(a);
            }
            if (modelos.Count > 0)
            {
                j.animator = modelos[0];
                go.AddComponent<ModelosJugador>().modelos = modelos.ToArray();
                for (int i = 1; i < modelos.Count; i++) modelos[i].gameObject.SetActive(false);
            }
            else
            {
                Debug.LogWarning("[Taller] No encuentro los modelos de los personajes; uso una cápsula.");
                var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
                cuerpo.transform.SetParent(go.transform, false);
                cuerpo.transform.localPosition = new Vector3(0, 0.85f, 0);
                cuerpo.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
            }
            return go;
        }

        /// <summary>Animator: parado / andar / correr según la velocidad, más el resto de clips sueltos.</summary>
        static RuntimeAnimatorController Controlador(string fbx, string ruta, string clipTrabajar)
        {
            AssetDatabase.DeleteAsset(ruta);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) clips[c.name] = c;
            // los bailes que se compran van en un archivo aparte, solo con el esqueleto
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx.Replace(".fbx", "_tienda.fbx")))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) clips[c.name] = c;

            var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(ruta);
            ctrl.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Trabajando", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var estado = ctrl.CreateBlendTreeInController("Moverse", out var arbol, 0);
            arbol.blendParameter = "Velocidad";
            arbol.useAutomaticThresholds = false;
            if (clips.TryGetValue("Quieto", out var q)) arbol.AddChild(q, 0f);
            if (clips.TryGetValue("Andar", out var a)) arbol.AddChild(a, 4.6f);   // la animación va a ritmo normal justo a la velocidad de andar
            if (clips.TryGetValue("Correr", out var r)) arbol.AddChild(r, 7.4f);
            sm.defaultState = estado;
            // andar llevando algo (si el modelo trae "Caminar_Llevando"): mismo árbol, con esa animación en vez de Andar
            UnityEditor.Animations.AnimatorState llevando = null;
            if (clips.TryGetValue("Caminar_Llevando", out var cl))
            {
                ctrl.AddParameter("Llevando", AnimatorControllerParameterType.Bool);
                llevando = ctrl.CreateBlendTreeInController("Moverse llevando", out var arbolL, 0);
                arbolL.blendParameter = "Velocidad";
                arbolL.useAutomaticThresholds = false;
                if (q) arbolL.AddChild(q, 0f);
                arbolL.AddChild(cl, 4.6f);
                if (r) arbolL.AddChild(r, 7.4f);
                var ida = estado.AddTransition(llevando); ida.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Llevando"); ida.duration = 0.2f; ida.hasExitTime = false;
                var vuelta = llevando.AddTransition(estado); vuelta.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Llevando"); vuelta.duration = 0.2f; vuelta.hasExitTime = false;
            }
            if (clips.TryGetValue(clipTrabajar, out var s))
            {
                var trabajar = sm.AddState("Trabajando");
                trabajar.motion = s;
                foreach (var desde in new[] { estado, llevando })
                {
                    if (desde == null) continue;
                    var ida = desde.AddTransition(trabajar); ida.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Trabajando"); ida.duration = 0.15f; ida.hasExitTime = false;
                }
                var vuelta = trabajar.AddTransition(estado); vuelta.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Trabajando"); vuelta.duration = 0.2f; vuelta.hasExitTime = false;
            }
            ctrl.AddParameter("EnElAire", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Celebrando", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Tropezar", AnimatorControllerParameterType.Trigger);
            // desde cualquier estado: celebrar (fin del turno), tropezar (cable) y saltar (en el aire)
            if (clips.TryGetValue("Celebrar", out var cel))
            {
                var st = sm.AddState("Celebrar"); st.motion = cel;
                var ida = sm.AddAnyStateTransition(st); ida.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Celebrando"); ida.duration = 0.25f; ida.canTransitionToSelf = false;
                var vuelta = st.AddTransition(estado); vuelta.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Celebrando"); vuelta.duration = 0.2f; vuelta.hasExitTime = false;
            }
            if (clips.TryGetValue("Tropezar", out var tro))
            {
                var st = sm.AddState("Tropezar"); st.motion = tro; st.speed = Mathf.Max(1f, tro.length / 0.95f);   // de vuelta en pie cuando ya se puede andar
                var ida = sm.AddAnyStateTransition(st); ida.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Tropezar"); ida.duration = 0.08f; ida.canTransitionToSelf = false;
                var vuelta = st.AddTransition(estado); vuelta.hasExitTime = true; vuelta.exitTime = 0.9f; vuelta.duration = 0.15f;
            }
            if (clips.TryGetValue("Saltar", out var sal))
            {
                var st = sm.AddState("Saltar"); st.motion = sal;
                var ida = sm.AddAnyStateTransition(st); ida.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "EnElAire"); ida.duration = 0.1f; ida.canTransitionToSelf = false;
                var vuelta = st.AddTransition(estado); vuelta.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "EnElAire"); vuelta.duration = 0.12f; vuelta.hasExitTime = false;
            }
            // patinar en un charco y rociar con el extintor (solo los modelos que traen esas animaciones)
            foreach (var (clip, nombre, param, dur) in new[] { ("Patinar", "Patinar", "Patinando", 0.15f), ("Esc_Espuma", "Rociar", "Rociando", 0.15f) })
            {
                if (!clips.TryGetValue(clip, out var cp)) continue;
                ctrl.AddParameter(param, AnimatorControllerParameterType.Bool);
                var st = sm.AddState(nombre); st.motion = cp;
                var ida = sm.AddAnyStateTransition(st); ida.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, param); ida.duration = dur; ida.canTransitionToSelf = false;
                var vuelta = st.AddTransition(estado); vuelta.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, param); vuelta.duration = 0.2f; vuelta.hasExitTime = false;
            }
            // gestos de la escena de Recursos Rumanos: sueltos, los pone ella con Play/CrossFade
            foreach (var c in clips) if (c.Key.StartsWith("Esc_")) sm.AddState(c.Key).motion = c.Value;
            // bailes de la ruleta: parámetro Baile (0 = nada, 1..6 = baile); se sale en cuanto vuelve a 0
            ctrl.AddParameter("Baile", AnimatorControllerParameterType.Int);
            for (int b = 1; b <= Bailes.Cantidad; b++)
            {
                if (!clips.TryGetValue(Bailes.Clips[b - 1], out var cb)) { Debug.LogWarning($"[Taller] {fbx} no tiene el baile {Bailes.Clips[b - 1]}"); continue; }
                var st = sm.AddState(Bailes.Estado(b)); st.motion = cb;
                var ida = sm.AddAnyStateTransition(st); ida.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Equals, b, "Baile"); ida.duration = 0.2f; ida.canTransitionToSelf = false;
                var vuelta = st.AddTransition(estado); vuelta.AddCondition(UnityEditor.Animations.AnimatorConditionMode.NotEqual, b, "Baile"); vuelta.duration = 0.2f; vuelta.hasExitTime = false;
            }
            // IK activado: las manos sujetan lo que se lleva (CuerpoJugador)
            var capas = ctrl.layers; capas[0].iKPass = true; ctrl.layers = capas;
            AssetDatabase.SaveAssets();
            if (clips.Count == 0) Debug.LogWarning("[Taller] " + fbx + " no trae animaciones.");
            return ctrl;
        }        // ================= decoración (con colisión: se puede saltar encima de cajas y mesas) =================
        static GameObject Bloque(Transform padre, Vector3 pos, Vector3 esc, Color c, string nombre, float rotY = 0)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            go.transform.localScale = esc;
            go.GetComponent<Renderer>().sharedMaterial = Mat(NombreColor(c), c);
            return go;
        }

        static GameObject Forma(Transform padre, PrimitiveType tipo, Vector3 pos, Vector3 esc, Color c, string nombre, bool colision = false)
        {
            var go = GameObject.CreatePrimitive(tipo);
            if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = esc;
            go.GetComponent<Renderer>().sharedMaterial = Mat(NombreColor(c), c);
            return go;
        }

        static void Decorar(Transform d)
        {
            Color gris = new Color(0.3f, 0.32f, 0.36f), negro = new Color(0.08f, 0.08f, 0.1f), carton = new Color(0.66f, 0.5f, 0.32f);

            // --- puesto de control (NOC) entre los racks y la red ---
            var noc = new GameObject("Puesto de control").transform; noc.SetParent(d, false); noc.localPosition = new Vector3(9.6f, 0, 5f);
            Bloque(noc, new Vector3(0, 0.74f, 0), new Vector3(1.0f, 0.06f, 2.6f), new Color(0.42f, 0.36f, 0.3f), "Tablero");
            Bloque(noc, new Vector3(0.4f, 0.37f, 0), new Vector3(0.06f, 0.74f, 2.5f), gris, "Faldón");
            for (int i = -1; i <= 1; i++)
            {
                Forma(noc, PrimitiveType.Cube, new Vector3(0.25f, 1.08f, i * 0.8f), new Vector3(0.05f, 0.45f, 0.72f), negro, "Monitor");
                Forma(noc, PrimitiveType.Cube, new Vector3(0.22f, 1.08f, i * 0.8f), new Vector3(0.01f, 0.4f, 0.66f), new Color(0.15f, 0.45f + 0.1f * i, 0.75f), "Pantalla").AddComponent<PantallaGrafica>().dato = (PantallaGrafica.Dato)(i + 1);
                Forma(noc, PrimitiveType.Cube, new Vector3(0.3f, 0.82f, i * 0.8f), new Vector3(0.15f, 0.1f, 0.06f), negro, "Pie");
            }
            Forma(noc, PrimitiveType.Cube, new Vector3(-0.15f, 0.78f, 0), new Vector3(0.18f, 0.02f, 0.45f), negro, "Teclado");
            Silla(noc, new Vector3(-0.75f, 0, 0.2f), 90);
            Silla(noc, new Vector3(-0.8f, 0, -0.9f), 70);

            // --- oficina ---
            Silla(d, new Vector3(9.2f, 0, -7.4f), 200);
            var agua = new GameObject("Fuente de agua").transform; agua.SetParent(d, false); agua.localPosition = new Vector3(9.8f, 0, -8.6f);
            Bloque(agua, new Vector3(0, 0.5f, 0), new Vector3(0.4f, 1f, 0.4f), new Color(0.9f, 0.9f, 0.92f), "Base");
            Forma(agua, PrimitiveType.Cylinder, new Vector3(0, 1.25f, 0), new Vector3(0.32f, 0.25f, 0.32f), new Color(0.4f, 0.7f, 1f), "Garrafa");
            var pizarra = Forma(d, PrimitiveType.Cube, new Vector3(7f, 1.5f, -9.45f), new Vector3(2.2f, 1.1f, 0.05f), new Color(0.95f, 0.96f, 0.97f), "Pizarra");
            Forma(d, PrimitiveType.Cube, new Vector3(6.4f, 1.6f, -9.42f), new Vector3(0.6f, 0.03f, 0.01f), new Color(0.2f, 0.3f, 0.8f), "Garabato");
            Forma(d, PrimitiveType.Cube, new Vector3(7.3f, 1.4f, -9.42f), new Vector3(0.9f, 0.03f, 0.01f), new Color(0.8f, 0.2f, 0.2f), "Garabato");

            // --- muelle: palé y cajas apiladas (se puede subir saltando) ---
            var muelle = new GameObject("Cajas del muelle").transform; muelle.SetParent(d, false); muelle.localPosition = new Vector3(10.6f, 0, -6.3f);
            Bloque(muelle, new Vector3(0, 0.07f, 0), new Vector3(1.2f, 0.14f, 1.0f), new Color(0.55f, 0.42f, 0.25f), "Palé");
            Bloque(muelle, new Vector3(-0.25f, 0.42f, -0.2f), new Vector3(0.6f, 0.56f, 0.55f), carton, "Caja", 8);
            Bloque(muelle, new Vector3(0.3f, 0.39f, 0.2f), new Vector3(0.55f, 0.5f, 0.5f), Color.Lerp(carton, Color.white, 0.1f), "Caja", -6);
            Bloque(muelle, new Vector3(0f, 0.92f, 0f), new Vector3(0.5f, 0.45f, 0.5f), carton, "Caja", 20);
            Bloque(d, new Vector3(-11.4f, 0.3f, 8.5f), new Vector3(0.6f, 0.6f, 0.6f), carton, "Caja", 15);
            Bloque(d, new Vector3(-11.2f, 0.25f, 7.8f), new Vector3(0.5f, 0.5f, 0.5f), carton, "Caja", -10);
            // franjas de seguridad del muelle
            for (int i = 0; i < 9; i++)
                Forma(d, PrimitiveType.Cube, new Vector3(10.1f + i * 0.5f, 0.008f, -4.9f), new Vector3(0.25f, 0.01f, 0.12f),
                    i % 2 == 0 ? new Color(0.95f, 0.8f, 0.1f) : negro, "Franja muelle");

            // --- bandejas de cables sobre los pasillos ---
            foreach (var z in new[] { 7f, 3f, -1f, -4f })
                foreach (var (x0, x1) in new[] { (-7.5f, -3.5f), (3.5f, 7.5f) })
                {
                    if (z < -3 && x0 > 0) continue;
                    var b = new GameObject("Bandeja de cables").transform; b.SetParent(d, false); b.localPosition = new Vector3((x0 + x1) / 2, 2.55f, z);
                    float largo = x1 - x0;
                    Forma(b, PrimitiveType.Cube, new Vector3(0, 0, -0.2f), new Vector3(largo, 0.06f, 0.03f), new Color(0.85f, 0.7f, 0.1f), "Riel");
                    Forma(b, PrimitiveType.Cube, new Vector3(0, 0, 0.2f), new Vector3(largo, 0.06f, 0.03f), new Color(0.85f, 0.7f, 0.1f), "Riel");
                    for (float x = -largo / 2 + 0.25f; x < largo / 2; x += 0.5f)
                        Forma(b, PrimitiveType.Cube, new Vector3(x, -0.02f, 0), new Vector3(0.03f, 0.02f, 0.4f), new Color(0.85f, 0.7f, 0.1f), "Travesaño");
                    for (int c = 0; c < 4; c++)   // cables de colores
                        Forma(b, PrimitiveType.Cube, new Vector3(0, 0.02f, -0.12f + c * 0.08f), new Vector3(largo, 0.035f, 0.035f),
                            new[] { new Color(0.2f, 0.5f, 1f), new Color(1f, 0.6f, 0.1f), new Color(0.2f, 0.8f, 0.3f), new Color(0.9f, 0.2f, 0.3f) }[c], "Cable");
                    Forma(b, PrimitiveType.Cylinder, new Vector3(-largo / 2 + 0.2f, 0.25f, 0), new Vector3(0.03f, 0.25f, 0.03f), gris, "Varilla");
                    Forma(b, PrimitiveType.Cylinder, new Vector3(largo / 2 - 0.2f, 0.25f, 0), new Vector3(0.03f, 0.25f, 0.03f), gris, "Varilla");
                }

            // --- plantas ---
            foreach (var p in new[] { new Vector3(-11.9f, 0, -5.2f), new Vector3(11.8f, 0, 8.6f), new Vector3(4.6f, 0, -8.7f) })
            {
                var pl = new GameObject("Planta").transform; pl.SetParent(d, false); pl.localPosition = p;
                Forma(pl, PrimitiveType.Cylinder, new Vector3(0, 0.25f, 0), new Vector3(0.45f, 0.25f, 0.45f), new Color(0.75f, 0.45f, 0.3f), "Maceta", true);
                for (int i = 0; i < 5; i++)
                    Forma(pl, PrimitiveType.Sphere, new Vector3(Mathf.Sin(i * 1.3f) * 0.18f, 0.75f + i * 0.12f, Mathf.Cos(i * 1.3f) * 0.18f),
                        Vector3.one * (0.45f - i * 0.05f), new Color(0.2f, 0.55f + i * 0.04f, 0.25f), "Hojas");
            }

            // --- carteles en las paredes ---
            Cartel(d, "SALIDA", new Vector3(12.5f, 2.75f, -9.47f), 180, new Color(0.1f, 0.6f, 0.25f));
            Cartel(d, "SALA DE SERVIDORES", new Vector3(0, 2.6f, 9.47f), 0, new Color(0.15f, 0.3f, 0.6f));
            Cartel(d, "EXTINTOR", new Vector3(13.95f, 2.0f, -5.5f), 90, new Color(0.8f, 0.1f, 0.1f));
            Cartel(d, "ALMACÉN", new Vector3(-13.95f, 2.6f, 0), 270, new Color(0.2f, 0.35f, 0.55f));
        }

        static void Silla(Transform padre, Vector3 pos, float rotY)
        {
            var s = new GameObject("Silla").transform; s.SetParent(padre, false); s.localPosition = pos; s.localRotation = Quaternion.Euler(0, rotY, 0);
            Color negro = new Color(0.1f, 0.1f, 0.12f);
            Bloque(s, new Vector3(0, 0.48f, 0), new Vector3(0.5f, 0.08f, 0.5f), negro, "Asiento");
            Forma(s, PrimitiveType.Cube, new Vector3(0, 0.82f, -0.23f), new Vector3(0.46f, 0.55f, 0.06f), negro, "Respaldo");
            Forma(s, PrimitiveType.Cylinder, new Vector3(0, 0.25f, 0), new Vector3(0.06f, 0.22f, 0.06f), new Color(0.5f, 0.5f, 0.55f), "Pata");
            for (int i = 0; i < 5; i++)
            {
                var r = Quaternion.Euler(0, i * 72, 0);
                var pata = Forma(s, PrimitiveType.Cube, r * new Vector3(0, 0.04f, 0.18f), new Vector3(0.05f, 0.04f, 0.36f), negro, "Base");
                pata.transform.localRotation = r;
            }
        }

        static void Cartel(Transform padre, string texto, Vector3 pos, float rotY, Color c)
        {
            var go = new GameObject("Cartel " + texto).transform; go.SetParent(padre, false);
            go.localPosition = pos; go.localRotation = Quaternion.Euler(0, rotY, 0);
            Forma(go, PrimitiveType.Cube, Vector3.zero, new Vector3(0.25f + texto.Length * 0.16f, 0.4f, 0.03f), c, "Placa");
            var tm = Paleta.Etiqueta(go, texto, new Vector3(0, 0, -0.02f), 0.06f);
            Object.DestroyImmediate(tm.GetComponent<MirarCamara>());
            tm.transform.localRotation = Quaternion.identity;
        }

        // ================= v7: SAI, fibra, techo, niveles, partículas =================
        static void Mecanicas(NivelDef n, bool profe, bool impresora, bool examen, bool simulacro, bool pizarra, float caidaPizarra, string novedades)
        {
            n.profe = profe; n.impresora = impresora; n.examen = examen; n.simulacro = simulacro;
            n.pizarra = pizarra; n.intervaloCaidaPizarra = caidaPizarra; n.novedades = novedades;
        }

        static NivelDef Niv(string nombre, string desc, float dur, float i0, float i1, int max, float apagon, float fuga, float cables,
            float tickets, float misiones, bool jefe, bool becario, float luz, int e1, int e2, int e3)
        {
            var n = Asset<NivelDef>("Nivel " + nombre);
            n.nombre = nombre; n.descripcion = desc; n.duracion = dur; n.intervaloInicial = i0; n.intervaloFinal = i1; n.maxSimultaneas = max;
            n.intervaloApagon = apagon; n.intervaloFuga = fuga; n.intervaloCables = cables; n.intervaloTickets = tickets; n.intervaloMisiones = misiones;
            n.jefe = jefe; n.becario = becario; n.luz = luz; n.estrella1 = e1; n.estrella2 = e2; n.estrella3 = e3;
            return n;
        }

        static void SAI(Transform padre, Vector3 pos, string nombre)
        {
            var s = Equipo(padre, pos, nombre, TipoDispositivo.SAI, 1.5f, new Vector3(0.9f, 1.5f, 0.9f), 90);
            if (Modelo("SAI", s.transform, Vector3.zero) != null) return;
            Caja(s.transform, new Vector3(0, 0.75f, 0.05f), new Vector3(0.86f, 1.5f, 0.78f), new Color(0.12f, 0.12f, 0.14f), "Armario");
            Caja(s.transform, new Vector3(0, 0.95f, -0.37f), new Vector3(0.5f, 0.25f, 0.02f), new Color(0.1f, 0.35f, 0.2f), "Pantalla");
            for (int i = 0; i < 3; i++) Caja(s.transform, new Vector3(0, 0.25f + i * 0.18f, -0.37f), new Vector3(0.7f, 0.12f, 0.02f), new Color(0.2f, 0.22f, 0.26f), "Batería");
        }

        static void Fibra(Transform padre, Vector3 pos, string nombre)
        {
            var s = Equipo(padre, pos, nombre, TipoDispositivo.Fibra, 0.35f, new Vector3(0.9f, 0.35f, 0.6f), 0);
            Caja(s.transform, new Vector3(0, 0.17f, 0), new Vector3(0.85f, 0.3f, 0.55f), new Color(0.95f, 0.75f, 0.1f), "Caja de empalmes");
            Caja(s.transform, new Vector3(0, 0.36f, 0), new Vector3(0.05f, 0.4f, 0.05f), new Color(0.3f, 0.3f, 0.32f), "Soporte");
        }

        class DatosTecho { public List<Light> emergencia = new List<Light>(); public List<Renderer> paneles = new List<Renderer>(); }

        static DatosTecho Techo()
        {
            // vista desde arriba: sin techo ni paneles; solo las luces de emergencia de los apagones
            var d = new DatosTecho();
            var t = new GameObject("Luces de emergencia").transform;
            foreach (var p in new[] { new Vector3(-10, 2.9f, 5), new Vector3(-10, 2.9f, -4), new Vector3(0, 2.9f, 0.5f), new Vector3(9, 2.9f, 6), new Vector3(9, 2.9f, 2), new Vector3(9, 2.9f, -5) })
            {
                var l = new GameObject("Luz emergencia").AddComponent<Light>();
                l.transform.SetParent(t, false); l.transform.localPosition = p;
                l.type = LightType.Point; l.color = new Color(1f, 0.25f, 0.2f); l.range = 9f; l.intensity = 1.6f; l.shadows = LightShadows.None;
                l.enabled = false;
                d.emergencia.Add(l);
            }
            return d;
        }

        /// <summary>Luz propia de cada sala (sin sombras): fría en los servidores, cálida en el taller y el pasillo, de día en el aula.</summary>
        static List<Light> LucesSalas()
        {
            var t = new GameObject("Luces de las salas").transform;
            var l = new List<Light>();
            void Poner(string n, Vector3 p, Color c, float i, float r)
            {
                var go = new GameObject(n); go.transform.SetParent(t, false); go.transform.position = p;
                var luz = go.AddComponent<Light>();
                luz.type = LightType.Point; luz.color = c; luz.intensity = i * 0.65f; luz.range = r; luz.shadows = LightShadows.None;
                luz.renderMode = LightRenderMode.Auto;
                l.Add(luz);
            }
            Color servidores = new Color(0.45f, 0.75f, 1f), taller = new Color(1f, 0.8f, 0.58f), almacen = new Color(1f, 0.88f, 0.72f),
                  aula = new Color(0.95f, 0.97f, 1f), pasillo = new Color(1f, 0.74f, 0.48f), lavabo = new Color(0.82f, 1f, 0.9f);
            Poner("Servidores arriba", new Vector3(8.5f, 2.7f, 5.9f), servidores, 1.5f, 7.5f);
            Poner("Servidores arriba 2", new Vector3(9f, 2.6f, 2.4f), servidores, 1.0f, 6.5f);
            Poner("Oficina", new Vector3(9.4f, 2.7f, -4.0f), aula, 1.1f, 7f);
            Poner("Descanso", new Vector3(12.0f, 2.5f, -8.0f), pasillo, 1.4f, 6f);
            Poner("Taller", new Vector3(-10f, 2.8f, 7.6f), taller, 1.4f, 8f);
            Poner("Soporte", new Vector3(-6f, 2.6f, 3.4f), taller, 1.0f, 6f);
            Poner("Almacén", new Vector3(-11f, 2.8f, -2.6f), almacen, 1.2f, 8f);
            Poner("Muelle", new Vector3(-7f, 2.6f, -7.4f), almacen, 0.9f, 6f);
            Poner("Aula", new Vector3(10.5f, 2.9f, -1.2f), aula, 0.8f, 5f);
            Poner("Pasillo", new Vector3(0f, 2.5f, 0.8f), pasillo, 1.5f, 6.5f);
            Poner("Lavabo", new Vector3(-0.5f, 2.4f, -5.6f), lavabo, 1.0f, 5.5f);
            return l;
        }

        /// <summary>Motas de polvo flotando a contraluz en cada sala (muy sutil).</summary>
        static void Polvo(Transform t)
        {
            foreach (var (pos, tam) in new[] { (new Vector3(9f, 1.4f, 5f), new Vector3(9f, 2.4f, 8f)), (new Vector3(-10f, 1.4f, 5.5f), new Vector3(9f, 2.4f, 8f)),
                                              (new Vector3(-10f, 1.4f, -5f), new Vector3(9f, 2.4f, 8f)), (new Vector3(9f, 1.4f, -5f), new Vector3(10f, 2.4f, 8f)),
                                              (new Vector3(0f, 1.4f, 0.5f), new Vector3(6f, 2.4f, 5f)) })
            {
                var go = new GameObject("Polvo"); go.transform.SetParent(t, false); go.transform.position = pos;
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = true; main.playOnAwake = true; main.duration = 10f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
                main.startSpeed = 0.02f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
                main.startColor = new Color(1f, 0.95f, 0.85f, 0.35f);
                main.maxParticles = 120;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.prewarm = true;
                var em = ps.emission; em.rateOverTime = 9f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = tam;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f); vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.04f); vel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                          new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
                col.color = g;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = MatParticulas();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Los extintores colgados del aula se cogen con E: se crean aquí (en la escena, igual en todos los ordenadores).</summary>
        static void ExtintoresDePared(Transform suelo, Transform sala, ObjetoDef extintor)
        {
            var aula = BuscarHijo(suelo, "Aula");
            if (!aula) return;
            foreach (var r in aula.GetComponentsInChildren<Renderer>())
            {
                var n = r.gameObject.name;
                if (!n.StartsWith("Extintor.") || n.Contains("Nube")) continue;   // el cuerpo; no la manguera ni la palanca
                var b = r.bounds;
                var go = new GameObject("Extintor de pared");
                go.transform.SetParent(sala, false);
                go.transform.position = new Vector3(b.center.x, 0, b.center.z);
                var col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0, Mathf.Max(0.6f, b.center.y), 0);
                col.size = new Vector3(0.85f, 1.2f, 0.85f);
                // se usa desde delante: el lado abierto (hacia el sur)
                go.AddComponent<Dispensador>().ConfigurarDePared(extintor, Mathf.Max(0.8f, b.center.y), Vector3.back);
            }
        }

        /// <summary>
        /// Rendimiento: los muebles que no se mueven nunca se marcan como estáticos (Unity los dibuja juntos, en muchas
        /// menos llamadas) y las cosas pequeñas no hacen sombra. Fuera lo que se mueve, cambia o gira hacia la cámara.
        /// </summary>
        static void Optimizar(params string[] raices)
        {
            int quietos = 0, sinSombra = 0;
            foreach (var nombre in raices)
            {
                var raiz = GameObject.Find(nombre);
                if (!raiz) continue;
                foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.GetComponent<TextMesh>() || r.GetComponentInParent<Furgoneta>(true) || r.GetComponentInParent<Npc>(true)
                        || r.GetComponentInParent<Estacion>(true) || r.GetComponentInParent<MirarCamara>(true) || r.GetComponentInParent<PantallaGrafica>(true)) continue;
                    var tam = r.bounds.size;
                    if (Mathf.Max(tam.x, tam.y, tam.z) < 0.3f) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sinSombra++; }
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
                    quietos++;
                }
            }
            Debug.Log($"[Taller] Optimizado: {quietos} muebles estáticos, {sinSombra} cosas pequeñas sin sombra.");
        }

        static List<Vector3> Puntos(params float[] xz)
        {
            var l = new List<Vector3>();
            for (int i = 0; i + 1 < xz.Length; i += 2) l.Add(new Vector3(xz[i], 0, xz[i + 1]));
            return l;
        }

        /// <summary>Pone el aula (Escenario/Aula.fbx) como mapa: colisiones de paredes y muebles. False si no está.</summary>
        static bool Aula(Transform padre)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Escenario}/Aula.fbx");
            if (!asset) { Debug.LogWarning("[Taller] Falta Escenario/Aula.fbx: suelo liso."); return false; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = "Aula";
            go.transform.SetParent(padre, false);
            // Blender (x, y, z) llega como (-x, z, -y): media vuelta y queda x = x, z = y de Blender. El suelo está a 4 cm.
            go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            go.transform.localPosition = new Vector3(0, -0.04f, 0);
            var b = Limites(go);
            if (b.size.x > 1f && Mathf.Abs(b.size.x - 30f) > 1f)
            {
                go.transform.localScale *= 30f / b.size.x;   // por si llega en otra unidad
                b = Limites(go);
            }
            // comprobación: la mesa del puesto de control de la sala suroeste está en Blender (-4.6, -5.5)
            var refe = BuscarHijo(go.transform, "Mesa_Puesto_Control.004");
            if (refe && refe.GetComponent<Renderer>())
            {
                var c = refe.GetComponent<Renderer>().bounds.center;
                if (Mathf.Abs(c.x + 4.6f) > 0.6f || Mathf.Abs(c.z + 5.5f) > 0.6f)
                    Debug.LogWarning($"[Taller] El aula no ha quedado donde se esperaba (mesa de control en {c}).");
            }
            Debug.Log($"[Taller] Aula colocada: {b.min} .. {b.max}");

            DespejarAula(go.transform);

            var colisiones = new GameObject("Colisiones de muebles").transform;
            colisiones.SetParent(padre, false);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var n = r.gameObject.name;
                if (!r.gameObject.activeInHierarchy) continue;   // lo que se ha quitado para despejar
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                if (n.StartsWith("colision_paredes"))
                {
                    var mf = r.GetComponent<MeshFilter>();
                    var mc = r.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf ? mf.sharedMesh : null;
                    Object.DestroyImmediate(r);
                    if (mf) Object.DestroyImmediate(mf);
                    continue;
                }
                if (n.StartsWith("paredes"))
                {
                    // paredes a su altura real con hueco junto al jugador (Taller/ParedRecortable)
                    var sh = AssetDatabase.LoadAssetAtPath<Shader>(Raiz + "/Shaders/ParedRecortable.shader");
                    if (sh)
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            var orig = mats[i];
                            string ruta = $"{Mats}/Pared aula {(orig ? orig.name : i.ToString())}.mat".Replace(":", "");
                            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, ruta); }
                            m.shader = sh;
                            if (orig)
                            {
                                m.mainTexture = orig.HasProperty("_MainTex") ? orig.mainTexture : null;
                                m.color = orig.HasProperty("_Color") ? orig.color : Color.white;
                            }
                            // diseño de las paredes (estuco + friso del color de cada sala): solo en las paredes lisas del modelo
                            string on = orig ? orig.name.ToLower() : "";
                            bool lisa = on.Contains("paret") || on.StartsWith("white");
                            m.SetFloat("_Diseno", lisa ? 1f : 0f);
                            m.SetTexture("_Estuco", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Escenario}/Texturas/T_Pared_Estuco.png"));
                            m.SetTexture("_Peligro", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Escenario}/Texturas/T_Peligro.png"));
                            EditorUtility.SetDirty(m);
                            mats[i] = m;
                        }
                        r.sharedMaterials = mats;
                    }
                    continue;
                }
                if (n.StartsWith("planta_quarta") || n.StartsWith("Silla") || n.StartsWith("Cartel") || n.StartsWith("Planta.")) continue;
                var rb = r.bounds;
                if (rb.size.y < 0.25f || rb.size.x * rb.size.z < 0.01f) continue;
                var cg = new GameObject("Colisión " + n);
                cg.transform.SetParent(colisiones, false);
                cg.transform.position = rb.center;
                cg.AddComponent<BoxCollider>().size = rb.size;
                if (rb.max.y > 1.3f) cg.AddComponent<Ocultable>().renderers = new[] { r };
            }
            return true;
        }

        /// <summary>
        /// El aula del modelo trae 20 mesas y 43 sillas: desde arriba era una mancha de rayas que no se usa para jugar.
        /// Se dejan 12 mesas (las más cercanas al paso, al norte), sus sillas, y se quitan las sillas de oficina sueltas
        /// lejos de cualquier mesa. Los tableros y el aluminio brillaban mucho (reflejos blancos): se pasan a mate.
        /// </summary>
        static void DespejarAula(Transform aula)
        {
            var mesas = new List<Renderer>();
            foreach (var r in aula.GetComponentsInChildren<Renderer>(true))
                if (r.gameObject.name.StartsWith("Mesa_Aula")) mesas.Add(r);
            mesas.Sort((a, b) => b.bounds.center.z.CompareTo(a.bounds.center.z));   // de norte a sur
            var quedan = new List<Bounds>();
            for (int i = 0; i < mesas.Count; i++)
            {
                if (i < 12) quedan.Add(mesas[i].bounds);
                else mesas[i].gameObject.SetActive(false);
            }
            bool JuntoAMesa(Vector3 p, float margen)
            {
                foreach (var b in quedan) { var e = b; e.Expand(margen); e.center = new Vector3(e.center.x, p.y, e.center.z); if (e.Contains(p)) return true; }
                return false;
            }
            int sillas = 0;
            foreach (var r in aula.GetComponentsInChildren<Renderer>(true))
            {
                var n = r.gameObject.name;
                if (n.StartsWith("Silla") && r.bounds.center.x > 5f && r.bounds.center.x < 6.6f && r.bounds.center.z > 7.8f) { r.gameObject.SetActive(false); continue; }   // una suelta en el paso de los servidores
                if (n.StartsWith("Silla_Aula") && !JuntoAMesa(r.bounds.center, 1.2f)) { r.gameObject.SetActive(false); sillas++; }
            }
            Debug.Log($"[Taller] Aula despejada: quedan {quedan.Count} mesas, fuera {mesas.Count - quedan.Count} mesas y {sillas} sillas.");

            // mate: copia de cada material con mucho brillo (menos pantallas, cristal y agua)
            var copias = new Dictionary<Material, Material>();
            foreach (var r in aula.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name.StartsWith("paredes") || r.gameObject.name.StartsWith("colision")) continue;
                var mats = r.sharedMaterials; bool cambia = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || !m.HasProperty("_Glossiness")) continue;
                    string mn = m.name.ToLower();
                    if (mn.Contains("pantalla") || mn.Contains("cristal") || mn.Contains("agua") || mn.Contains("transp") || mn.Contains("led")) continue;
                    float brillo = m.GetFloat("_Glossiness"), metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0;
                    if (brillo <= 0.45f && metal <= 0.5f) continue;
                    if (!copias.TryGetValue(m, out var mate))
                    {
                        string ruta = $"{Mats}/Aula mate {m.name}.mat".Replace(":", "");
                        mate = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                        if (!mate) { mate = new Material(m); AssetDatabase.CreateAsset(mate, ruta); }
                        mate.CopyPropertiesFromMaterial(m);
                        mate.shader = m.shader;
                        mate.SetFloat("_Glossiness", Mathf.Min(brillo, 0.25f));
                        if (mate.HasProperty("_Metallic")) mate.SetFloat("_Metallic", Mathf.Min(metal, 0.3f));
                        EditorUtility.SetDirty(mate);
                        copias[m] = mate;
                    }
                    mats[i] = mate; cambia = true;
                }
                if (cambia) r.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// Suelo con textura por sala (el del modelo es un gris liso igual en todas partes): baldosa en el taller y el
        /// pasillo, suelo técnico perforado en los servidores, hormigón en el almacén y tarima en el aula.
        /// Son planos a 4 mm sobre el suelo del modelo; las paredes los tapan donde se meten debajo.
        /// </summary>
        static void SuelosPorSala(Transform padre)
        {
            var t = new GameObject("Suelos por sala").transform; t.SetParent(padre, false);
            void Plano(string nombre, Rect r, string textura, Color tinte, float metrosPorTextura, float brillo, float y = 0.004f)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = "Suelo " + nombre;
                go.transform.SetParent(t, false);
                go.transform.position = new Vector3(r.center.x, y, r.center.y);
                go.transform.rotation = Quaternion.Euler(90, 0, 0);
                go.transform.localScale = new Vector3(r.width, r.height, 1);
                var m = Mat("Suelo " + nombre, tinte);
                m.mainTexture = textura == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{Escenario}/Texturas/{textura}.png");
                m.mainTextureScale = new Vector2(r.width / metrosPorTextura, r.height / metrosPorTextura);
                m.SetFloat("_Glossiness", brillo);
                m.SetFloat("_Metallic", 0);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
            // (x, z, ancho, fondo) — las salas del aula: ver el comentario de "mapa" en Crear()
            // (texturas de Arte/scripts/texturas_escenario.py: el color va en la textura, el tinte solo matiza)
            Plano("taller", new Rect(-15f, -0.2f, 10.8f, 10.2f), "T_Suelo_Ceramica", new Color(1.0f, 0.98f, 0.95f), 1.2f, 0.3f);
            Plano("almacén", new Rect(-15f, -10f, 10.8f, 9.8f), "T_Suelo_Pulido", new Color(1.0f, 0.98f, 0.94f), 3f, 0.35f);
            Plano("servidores", new Rect(4.3f, 0.15f, 10.7f, 9.85f), "T_Suelo_Tecnico", Color.white, 1.2f, 0.3f);
            Plano("oficina", new Rect(4.2f, -10f, 10.8f, 10.2f), "T_Suelo_Ceramica", new Color(0.80f, 0.88f, 0.97f), 1.2f, 0.3f);
            Plano("descanso", new Rect(8.95f, -9.95f, 6.0f, 3.75f), "T_Suelo_Ceramica", new Color(1.0f, 0.93f, 0.84f), 1.2f, 0.3f, 0.006f);
            Plano("muelle", new Rect(-4.2f, -10f, 8.4f, 7.7f), "T_Suelo_Pulido", new Color(0.9f, 0.9f, 0.9f), 3f, 0.25f);
            Plano("laboratorio", new Rect(-4.2f, 3.0f, 8.5f, 7.0f), "T_Suelo_Vinilo", Color.white, 1.2f, 0.35f);
            Plano("aseo", new Rect(4.25f, -9.95f, 4.5f, 3.8f), "T_Suelo_Baldosa", new Color(0.86f, 0.95f, 0.95f), 0.6f, 0.3f, 0.007f);
            Plano("calle", new Rect(15.0f, -4.6f, 3.6f, 4.2f), "T_Suelo_Hormigon", new Color(0.62f, 0.63f, 0.66f), 3f, 0.1f);   // fuera, por la entrada de clientes
            Plano("pasillo", new Rect(-4.3f, -2.3f, 8.6f, 5.3f), "T_Suelo_Ceramica", new Color(0.86f, 0.9f, 0.97f), 1.2f, 0.3f);
            // muelle: franja de peligro delante de la persiana y la plaza de la furgoneta pintada en amarillo
            Plano("peligro persiana", new Rect(-3.85f, -9.75f, 2.9f, 0.45f), "T_Peligro", Color.white, 0.9f, 0.2f, 0.008f);
            Color linea = new Color(0.95f, 0.76f, 0.12f);
            Plano("plaza furgoneta oeste", new Rect(-3.75f, -9.3f, 0.1f, 3.9f), null, linea, 1f, 0.2f, 0.008f);
            Plano("plaza furgoneta este", new Rect(-1.15f, -9.3f, 0.1f, 3.9f), null, linea, 1f, 0.2f, 0.008f);
            Plano("plaza furgoneta fondo", new Rect(-3.75f, -5.5f, 2.7f, 0.1f), null, linea, 1f, 0.2f, 0.008f);
            // almacén: pasillo de paso marcado entre las estanterías y la puerta
            Plano("almacén línea norte", new Rect(-11.2f, -0.85f, 6.8f, 0.08f), null, linea, 1f, 0.2f, 0.008f);
            Plano("almacén línea sur", new Rect(-11.2f, -1.8f, 6.8f, 0.08f), null, linea, 1f, 0.2f, 0.008f);
        }

        /// <summary>Detalles pequeños que ayudan a leer cada sala sin llenarla: marcas en el suelo de los servidores y felpudos en los pasos.</summary>
        static void DetallesSalas(Transform d)
        {
            Color amarillo = new Color(0.95f, 0.78f, 0.15f), negro = new Color(0.1f, 0.1f, 0.12f);
            // servidores: línea amarilla de seguridad delante y detrás de cada fila de racks (pasillo frío / caliente)
            // (filas de 6: A, B y C en la misma sala)
            foreach (var (cx, z, largo) in new[] { (9.7f, 9.3f, 6.4f), (9.7f, 6.2f, 6.4f), (9.7f, 3.1f, 6.4f) })
                foreach (var lado in new[] { -0.62f, 0.62f })
                    Caja(d, new Vector3(cx, 0.008f, z + lado), new Vector3(largo, 0.006f, 0.07f), amarillo, "Línea de seguridad");
            // franja de peligro junto a los cuadros eléctricos y SAI de la pared este
            for (int i = 0; i < 12; i++)
                Caja(d, new Vector3(13.85f, 0.009f, 1.0f + i * 0.72f), new Vector3(0.12f, 0.006f, 0.36f), i % 2 == 0 ? amarillo : negro, "Franja de peligro");
            // felpudos oscuros en los pasos entre el pasillo y las salas (marcan por dónde se entra)
            foreach (var (p, tam) in new[] { (new Vector3(-3.8f, 0.007f, 0f), new Vector3(1.0f, 0.01f, 1.8f)), (new Vector3(3.8f, 0.007f, 0f), new Vector3(1.0f, 0.01f, 1.8f)) })
                Caja(d, p, tam, new Color(0.2f, 0.22f, 0.26f), "Felpudo");
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds();
            var b = rs[0].bounds;
            foreach (var r in rs) if (!r.gameObject.name.StartsWith("colision")) b.Encapsulate(r.bounds);
            return b;
        }

        static Transform BuscarHijo(Transform t, string nombre)
        {
            foreach (var h in t.GetComponentsInChildren<Transform>(true))
                if (h.name == nombre || h.name.StartsWith(nombre)) return h;
            return null;
        }

        /// <summary>El mapa como la imagen de referencia: laboratorio arriba en el centro, muelle de carga abajo (furgoneta,
        /// carretilla, palés), mostrador del taller de reparación con su cola de clientes y estanterías en el almacén.</summary>
        static void MapaNuevo(Transform d)
        {
            var r = new System.Random(37);   // siempre igual: así la escena sale idéntica en todos los ordenadores
            Color madera = new Color(0.56f, 0.43f, 0.3f), maderaClara = new Color(0.78f, 0.66f, 0.5f), gris = new Color(0.32f, 0.34f, 0.38f),
                  negro = new Color(0.08f, 0.08f, 0.1f), blanco = new Color(0.9f, 0.91f, 0.93f), carton = new Color(0.66f, 0.5f, 0.32f),
                  amarillo = new Color(0.95f, 0.78f, 0.15f), verde = new Color(0.25f, 0.55f, 0.3f), azul = new Color(0.2f, 0.45f, 0.8f),
                  azulOscuro = new Color(0.12f, 0.2f, 0.35f), pantalla = new Color(0.2f, 0.5f, 0.85f), metal = new Color(0.55f, 0.58f, 0.62f),
                  pale = new Color(0.62f, 0.48f, 0.3f), cristal = new Color(0.25f, 0.35f, 0.45f);

            Transform Hijo(Transform padre, string n, Vector3 p, float rotY = 0)
            {
                var t = new GameObject(n).transform; t.SetParent(padre, false);
                t.localPosition = p; t.localRotation = Quaternion.Euler(0, rotY, 0);
                return t;
            }
            void Colision(Transform t, Vector3 tam, Vector3 centro)
            {
                var c = t.gameObject.AddComponent<BoxCollider>(); c.size = tam; c.center = centro;
            }
            void Rueda(Transform t, Vector3 p, float diam, float ancho)
            {
                Forma(t, PrimitiveType.Cylinder, p, new Vector3(diam, ancho / 2, diam), negro, "Rueda").transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            // muebles del aula (Resources/ModelosEscenario, exportar_props.py): todos tienen el frente hacia -z local,
            // así que rotY 0 = mira a -z, 180 = a +z, 90 = a -x, 270 = a +x. Si el modelo no está, se usan los cubos de siempre.
            bool Hay(string modelo) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Raiz}/Resources/ModelosEscenario/{modelo}.fbx");
            bool Mueble(Transform padre, string modelo, Vector3 p, float rotY, Vector3? colision = null, string nombre = null)
            {
                var t = Hijo(padre, nombre ?? modelo.Replace("Prop_", ""), p, rotY);
                if (!Modelo(modelo, t, Vector3.zero)) { Object.DestroyImmediate(t.gameObject); return false; }
                if (colision is Vector3 c) Colision(t, c, new Vector3(0, c.y / 2, 0));
                return true;
            }
            void Monitor(Transform padre, Vector3 p, float rotY)   // la pantalla mira hacia -z local antes de girar
            {
                if (Mueble(padre, "Prop_Monitor", p, rotY)) return;
                var m = Hijo(padre, "Monitor", p, rotY);
                Forma(m, PrimitiveType.Cube, new Vector3(0, 0.22f, 0), new Vector3(0.52f, 0.33f, 0.04f), negro, "Marco");
                Forma(m, PrimitiveType.Cube, new Vector3(0, 0.22f, -0.022f), new Vector3(0.47f, 0.28f, 0.01f), pantalla, "Pantalla");
                Forma(m, PrimitiveType.Cube, new Vector3(0, 0.025f, 0.02f), new Vector3(0.2f, 0.05f, 0.15f), negro, "Pie");
            }
            void Silla(Transform padre, Vector3 p, float rotY)   // el respaldo queda en +z local
            {
                if (Mueble(padre, "Prop_SillaOficina", p, rotY, null, "Silla")) return;
                var s = Hijo(padre, "Silla", p, rotY);
                Forma(s, PrimitiveType.Cylinder, new Vector3(0, 0.22f, 0), new Vector3(0.06f, 0.22f, 0.06f), negro, "Pata");
                Forma(s, PrimitiveType.Cylinder, new Vector3(0, 0.03f, 0), new Vector3(0.5f, 0.02f, 0.5f), negro, "Base");
                Forma(s, PrimitiveType.Cube, new Vector3(0, 0.47f, 0), new Vector3(0.46f, 0.07f, 0.46f), gris, "Asiento");
                Forma(s, PrimitiveType.Cube, new Vector3(0, 0.78f, 0.21f), new Vector3(0.44f, 0.55f, 0.06f), gris, "Respaldo");
            }
            void Planta(Transform padre, Vector3 p)
            {
                if (Mueble(padre, "Prop_Planta", p, r.Next(360), new Vector3(0.4f, 0.5f, 0.4f))) return;
                var pl = Hijo(padre, "Planta", p);
                Forma(pl, PrimitiveType.Cylinder, new Vector3(0, 0.2f, 0), new Vector3(0.38f, 0.2f, 0.38f), new Color(0.45f, 0.3f, 0.22f), "Maceta", true);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.26f;
                    Forma(pl, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.16f, 0.62f + (i % 2) * 0.18f, Mathf.Sin(a) * 0.16f), new Vector3(0.36f, 0.42f, 0.36f),
                        Color.Lerp(verde, new Color(0.15f, 0.4f, 0.2f), i / 5f), "Hojas");
                }
            }
            Color Carton() => Color.Lerp(carton, new Color(0.8f, 0.68f, 0.5f), (float)r.NextDouble() * 0.6f);
            void Estanteria(Transform padre, Vector3 p, float rotY, float largo, float alto, int baldas, bool cajas)
            {
                // con modelo: módulos de 1,21 m uno al lado del otro, con cajas de cartón y de archivo en las baldas
                if (Hay("Prop_EstanteriaAlmacen"))
                {
                    var g = Hijo(padre, "Estantería", p, rotY);
                    int n = Mathf.Max(1, Mathf.RoundToInt(largo / 1.21f));
                    Colision(g, new Vector3(n * 1.21f, 2.0f, 0.51f), new Vector3(0, 1.0f, 0));
                    g.gameObject.AddComponent<Ocultable>();
                    for (int m = 0; m < n; m++)
                    {
                        float mx = (m - (n - 1) / 2f) * 1.21f;
                        Mueble(g, "Prop_EstanteriaAlmacen", new Vector3(mx, 0, 0), 0, null, "Módulo");
                        if (!cajas) continue;
                        foreach (var y in new[] { 0.09f, 0.51f, 0.93f, 1.35f })
                            for (int k = 0; k < 2; k++)
                                if (r.Next(5) > 0)
                                    Mueble(g, r.Next(3) == 0 ? "Prop_CajaArchivo" : "Prop_CajaCarton",
                                        new Vector3(mx - 0.28f + k * 0.56f + (float)r.NextDouble() * 0.06f, y + 0.01f, (float)r.NextDouble() * 0.06f), 180 + r.Next(-8, 9), null, "Caja");
                    }
                    return;
                }
                var e = Hijo(padre, "Estantería", p, rotY);
                Colision(e, new Vector3(largo, alto, 0.5f), new Vector3(0, alto / 2, 0));
                e.gameObject.AddComponent<Ocultable>();   // desde arriba no tapa al que pase detrás
                foreach (var sx in new[] { -largo / 2 + 0.03f, largo / 2 - 0.03f })
                    foreach (var sz in new[] { -0.22f, 0.22f })
                        Forma(e, PrimitiveType.Cube, new Vector3(sx, alto / 2, sz), new Vector3(0.05f, alto, 0.05f), azulOscuro, "Poste");
                for (int i = 0; i < baldas; i++)
                {
                    float y = 0.12f + i * (alto - 0.2f) / (baldas - 1);
                    Forma(e, PrimitiveType.Cube, new Vector3(0, y, 0), new Vector3(largo, 0.03f, 0.48f), metal, "Balda");
                    if (!cajas || i == baldas - 1) continue;
                    for (float x = -largo / 2 + 0.34f; x < largo / 2 - 0.3f; x += 0.6f)
                        if (r.Next(4) > 0)
                            Forma(e, PrimitiveType.Cube, new Vector3(x + (float)r.NextDouble() * 0.06f, y + 0.17f, 0), new Vector3(0.5f, 0.3f, 0.4f), Carton(), "Caja");
                }
            }
            void Pale(Transform padre, Vector3 p, float rotY, int alturas)
            {
                if (Hay("Prop_Pale") && Hay("Prop_CajaCarton"))
                {
                    var gp = Hijo(padre, "Palé con cajas", p, rotY);
                    Colision(gp, new Vector3(1.2f, 0.14f + alturas * 0.31f, 0.8f), new Vector3(0, (0.14f + alturas * 0.31f) / 2, 0));
                    gp.gameObject.AddComponent<Ocultable>();
                    Mueble(gp, "Prop_Pale", Vector3.zero, 0, null, "Palé");
                    for (int i = 0; i < alturas; i++)
                        foreach (var sx in new[] { -0.4f, 0f, 0.4f })
                            foreach (var sz in new[] { -0.17f, 0.17f })
                                if (i == 0 || r.Next(4) > 0)
                                    Mueble(gp, "Prop_CajaCarton", new Vector3(sx, 0.14f + i * 0.31f, sz), r.Next(-6, 7) + (r.Next(2) * 180), null, "Caja");
                    return;
                }
                var g = Hijo(padre, "Palé con cajas", p, rotY);
                Bloque(g, new Vector3(0, 0.07f, 0), new Vector3(1.2f, 0.14f, 1.0f), pale, "Palé");
                for (int i = 0; i < alturas; i++)
                    foreach (var sx in new[] { -0.29f, 0.29f })
                        foreach (var sz in new[] { -0.24f, 0.24f })
                            if (i == 0 || r.Next(4) > 0)
                                Bloque(g, new Vector3(sx, 0.34f + i * 0.4f, sz), new Vector3(0.54f, 0.38f, 0.46f), Carton(), "Caja", r.Next(-6, 7));
            }
            void Franjas(Transform padre, Vector3 a, Vector3 b, float grosor)   // banda amarilla y negra pintada en el suelo
            {
                var dir = b - a; int n = Mathf.Max(1, Mathf.RoundToInt(dir.magnitude / 0.35f));
                bool enX = Mathf.Abs(dir.x) > Mathf.Abs(dir.z);
                for (int i = 0; i < n; i++)
                {
                    var c = Vector3.Lerp(a, b, (i + 0.5f) / n); c.y = 0.011f;
                    var tam = enX ? new Vector3(dir.magnitude / n, 0.006f, grosor) : new Vector3(grosor, 0.006f, dir.magnitude / n);
                    Caja(padre, c, tam, i % 2 == 0 ? amarillo : negro, "Franja");
                }
            }
            void Barrera(Transform padre, float x0, float x1, float z)   // valla amarilla y negra (no se puede cruzar)
            {
                var v = Hijo(padre, "Valla", new Vector3((x0 + x1) / 2, 0, z));
                float largo = x1 - x0;
                Colision(v, new Vector3(largo, 1.0f, 0.15f), new Vector3(0, 0.5f, 0));
                int postes = Mathf.Max(2, Mathf.RoundToInt(largo / 1.1f) + 1);
                for (int i = 0; i < postes; i++)
                    Forma(v, PrimitiveType.Cylinder, new Vector3(-largo / 2 + largo * i / (postes - 1), 0.45f, 0), new Vector3(0.08f, 0.45f, 0.08f), amarillo, "Poste");
                int tramos = Mathf.RoundToInt(largo / 0.3f);
                foreach (var y in new[] { 0.42f, 0.82f })
                    for (int i = 0; i < tramos; i++)
                        Forma(v, PrimitiveType.Cube, new Vector3(-largo / 2 + largo * (i + 0.5f) / tramos, y, 0), new Vector3(largo / tramos, 0.09f, 0.05f), i % 2 == 0 ? amarillo : negro, "Barra");
            }
            Npc Persona(string nombre, Color c, float vel, float pausa, params float[] xz)
            {
                var n = new GameObject(string.IsNullOrEmpty(nombre) ? "Cliente" : nombre).AddComponent<Npc>();
                n.nombreVisible = nombre; n.colorCuerpo = c; n.velocidad = vel; n.pausa = pausa;
                n.ruta = Puntos(xz);
                return n;
            }

            // ================= laboratorio (arriba en el centro, antes los cubículos) =================
            var lab = Hijo(d, "Laboratorio", Vector3.zero);
            if (!Mueble(lab, "Prop_Pizarra", new Vector3(-0.9f, 0, 9.6f), 0, new Vector3(1.34f, 1.77f, 0.5f)))
            {
                var piz = Hijo(lab, "Pizarra", new Vector3(-0.9f, 0, 9.8f));
                Forma(piz, PrimitiveType.Cube, new Vector3(0, 1.45f, 0.01f), new Vector3(2.3f, 1.2f, 0.03f), gris, "Marco");
                Forma(piz, PrimitiveType.Cube, new Vector3(0, 1.45f, -0.01f), new Vector3(2.2f, 1.1f, 0.02f), Color.white, "Tablero");
                Forma(piz, PrimitiveType.Cube, new Vector3(0, 0.87f, -0.06f), new Vector3(2.0f, 0.04f, 0.1f), gris, "Repisa");
            }
            if (!Mueble(lab, "Prop_FuenteAgua", new Vector3(0.75f, 0, 9.55f), 0, new Vector3(0.36f, 1.45f, 0.4f), "Fuente de agua"))
            {
                var fuente = Hijo(lab, "Fuente de agua", new Vector3(0.75f, 0, 9.55f));
                Bloque(fuente, new Vector3(0, 0.5f, 0), new Vector3(0.36f, 1.0f, 0.36f), blanco, "Cuerpo");
                Forma(fuente, PrimitiveType.Cylinder, new Vector3(0, 1.22f, 0), new Vector3(0.3f, 0.22f, 0.3f), new Color(0.45f, 0.7f, 0.95f), "Garrafa");
            }
            Estanteria(lab, new Vector3(2.35f, 0, 9.6f), 0, 1.5f, 1.8f, 4, true);
            // grupo de cuatro puestos con mampara en medio (escritorios del aula: 1,4 x 0,7)
            bool conEscritorios = Hay("Prop_Escritorio");
            float ancho = conEscritorios ? 0.72f : 0.6f;
            foreach (var sx in new[] { -ancho, ancho })
                foreach (var (z, giro) in new[] { (6.45f, 180f), (5.35f, 0f) })
                {
                    if (conEscritorios)
                    {
                        Mueble(lab, "Prop_Escritorio", new Vector3(sx, 0, z), giro, new Vector3(1.4f, 0.74f, 0.7f), "Mesa");
                        Mueble(lab, "Prop_Teclado", new Vector3(sx, 0.74f, z + (giro == 0 ? -0.1f : 0.1f)), giro);
                        Mueble(lab, "Prop_Raton", new Vector3(sx + 0.3f, 0.74f, z + (giro == 0 ? -0.1f : 0.1f)), giro);
                        Mueble(lab, "Prop_TorrePC", new Vector3(sx - 0.5f, 0, z), giro + 90);
                    }
                    else
                    {
                        Bloque(lab, new Vector3(sx, 0.74f, z), new Vector3(1.15f, 0.05f, 0.7f), maderaClara, "Mesa");
                        foreach (var px in new[] { -0.52f, 0.52f })
                            Forma(lab, PrimitiveType.Cube, new Vector3(sx + px, 0.36f, z), new Vector3(0.05f, 0.72f, 0.62f), gris, "Pata");
                        Forma(lab, PrimitiveType.Cube, new Vector3(sx, 0.775f, z + (giro == 0 ? -0.08f : 0.08f)), new Vector3(0.4f, 0.02f, 0.14f), negro, "Teclado");
                    }
                    Monitor(lab, new Vector3(sx, conEscritorios ? 0.74f : 0.765f, z + (giro == 0 ? 0.2f : -0.2f)), giro);
                    Silla(lab, new Vector3(sx, 0, z + (giro == 0 ? -0.72f : 0.72f)), giro);
                }
            Forma(lab, PrimitiveType.Cube, new Vector3(0, 0.95f, 5.9f), new Vector3(ancho * 4f, 0.5f, 0.04f), new Color(0.35f, 0.5f, 0.6f), "Mampara");
            // bancos de trabajo a los lados: electrónica y un dron a medio montar
            var bancoE = Hijo(lab, "Banco de trabajo", new Vector3(2.5f, 0, 6.4f), 90);
            if (Modelo("Mesa_Trabajo", bancoE, Vector3.zero)) Colision(bancoE, new Vector3(1.6f, 0.9f, 0.75f), new Vector3(0, 0.45f, 0));
            else
            {
                Bloque(bancoE, new Vector3(0, 0.88f, 0), new Vector3(2.0f, 0.06f, 0.75f), madera, "Tablero");
                Forma(bancoE, PrimitiveType.Cube, new Vector3(0, 0.43f, 0.3f), new Vector3(1.9f, 0.85f, 0.05f), gris, "Faldón");
            }
            Forma(bancoE, PrimitiveType.Cube, new Vector3(-0.5f, 0.95f, 0), new Vector3(0.5f, 0.06f, 0.06f), negro, "Dron");
            Forma(bancoE, PrimitiveType.Cube, new Vector3(-0.5f, 0.95f, 0), new Vector3(0.06f, 0.06f, 0.5f), negro, "Dron");
            foreach (var (hx, hz) in new[] { (-0.25f, 0f), (-0.75f, 0f), (-0.5f, 0.25f), (-0.5f, -0.25f) })
                Forma(bancoE, PrimitiveType.Cylinder, new Vector3(hx, 0.99f, hz), new Vector3(0.18f, 0.005f, 0.18f), new Color(0.85f, 0.25f, 0.2f), "Hélice");
            Forma(bancoE, PrimitiveType.Cube, new Vector3(0.35f, 0.98f, -0.1f), new Vector3(0.3f, 0.14f, 0.22f), new Color(0.85f, 0.6f, 0.1f), "Multímetro");
            Forma(bancoE, PrimitiveType.Cube, new Vector3(0.75f, 0.96f, 0.1f), new Vector3(0.25f, 0.1f, 0.2f), new Color(0.15f, 0.35f, 0.75f), "Soldador");
            var bancoO = Hijo(lab, "Banco de electrónica", new Vector3(-2.85f, 0, 5.6f), 270);   // el frente, hacia el centro del laboratorio
            if (Modelo("Mesa_Trabajo", bancoO, Vector3.zero)) Colision(bancoO, new Vector3(1.6f, 0.9f, 0.75f), new Vector3(0, 0.45f, 0));
            else
            {
                Bloque(bancoO, new Vector3(0, 0.88f, 0), new Vector3(1.8f, 0.06f, 0.75f), madera, "Tablero");
                Forma(bancoO, PrimitiveType.Cube, new Vector3(0, 0.43f, 0.3f), new Vector3(1.7f, 0.85f, 0.05f), gris, "Faldón");
            }
            Forma(bancoO, PrimitiveType.Cube, new Vector3(-0.45f, 1.06f, 0.05f), new Vector3(0.45f, 0.3f, 0.3f), new Color(0.75f, 0.77f, 0.8f), "Osciloscopio");
            Forma(bancoO, PrimitiveType.Cube, new Vector3(-0.45f, 1.06f, -0.11f), new Vector3(0.28f, 0.2f, 0.01f), new Color(0.1f, 0.6f, 0.4f), "Pantalla");
            if (!Mueble(bancoO, "Prop_ESP32", new Vector3(0.35f, 0.9f, 0), 0, null, "Placa ESP32"))
                for (int i = 0; i < 3; i++)
                    Forma(bancoO, PrimitiveType.Cube, new Vector3(0.15f + i * 0.25f, 0.92f, 0), new Vector3(0.2f, 0.015f, 0.14f), new Color(0.1f, 0.45f, 0.25f), "Placa");
            Mueble(bancoO, "Prop_TorrePC", new Vector3(0.65f, 0, 0.1f), 0, null, "Torre");
            Planta(lab, new Vector3(2.95f, 0, 8.4f));
            Planta(lab, new Vector3(-3.1f, 0, 7.8f));

            // ================= muelle de carga (abajo en el centro, antes los aseos) =================
            var mu = Hijo(d, "Muelle de carga", Vector3.zero);
            // furgoneta aparcada marcha atrás, con las puertas de atrás abiertas
            // furgoneta del proveedor: viene marcha atrás por la persiana de la pared sur y se queda con las puertas
            // de atrás dentro del muelle. La estación (donde se pulsa E) está en las puertas; el cuerpo se mueve solo.
            var fgo = Hijo(mu, "Furgoneta del proveedor", new Vector3(-2.4f, 0, -8.05f));
            var fur = fgo.gameObject.AddComponent<Furgoneta>();
            var colF = fgo.GetComponent<BoxCollider>();
            colF.isTrigger = true; colF.size = new Vector3(1.9f, 1.6f, 0.5f); colF.center = new Vector3(0, 0.8f, 0);
            var van = Hijo(fgo, "Cuerpo", new Vector3(0, 0, -2.7f), 180);
            fur.cuerpo = van; fur.posAparcada = new Vector3(0, 0, -2.7f); fur.recorrido = new Vector3(0, 0, -14f);
            Colision(van, new Vector3(1.95f, 2.1f, 3.7f), new Vector3(0, 1.05f, 0));
            van.gameObject.AddComponent<Ocultable>();
            // (el FBX llega con el morro hacia -z: se gira 180 para que el morro quede hacia +z y las puertas de atrás en el muelle)
            var vanGo = Modelo("Furgoneta", van, Vector3.zero, 180);   // Arte/scripts/vehiculos.py
            bool vanModelo = vanGo != null;
            if (!vanModelo)
            {
                Forma(van, PrimitiveType.Cube, new Vector3(0, 1.22f, -0.45f), new Vector3(1.85f, 1.75f, 2.7f), blanco, "Caja de carga");
                Forma(van, PrimitiveType.Cube, new Vector3(0, 0.95f, 1.3f), new Vector3(1.85f, 1.25f, 0.9f), blanco, "Cabina");
                Forma(van, PrimitiveType.Cube, new Vector3(0, 1.58f, 1.1f), new Vector3(1.6f, 0.01f, 0.5f), cristal, "Luna");
                Forma(van, PrimitiveType.Cube, new Vector3(0, 1.25f, 1.755f), new Vector3(1.6f, 0.45f, 0.01f), cristal, "Parabrisas");
                Forma(van, PrimitiveType.Cube, new Vector3(0, 1.0f, -0.45f), new Vector3(1.87f, 0.16f, 2.72f), azul, "Franja");
                Forma(van, PrimitiveType.Cube, new Vector3(0, 1.2f, -1.8f), new Vector3(1.7f, 1.6f, 0.02f), negro, "Interior");
            }
            for (int kc = 0; kc < 6; kc++)   // cajas que se ven dentro
                if (!Mueble(van, "Prop_CajaCarton", new Vector3(-0.5f + (kc % 3) * 0.5f, (vanModelo ? 0.52f : 0.4f) + (kc / 3) * 0.31f, -1.45f), r.Next(-8, 9), null, "Caja") && kc < 4)
                    Forma(van, PrimitiveType.Cube, new Vector3(-0.45f + (kc % 2) * 0.9f, 0.55f + (kc / 2) * 0.4f, -1.4f), new Vector3(0.55f, 0.36f, 0.5f), Carton(), "Caja");
            var abiertas = Hijo(van, "Puertas abiertas", Vector3.zero);
            Forma(abiertas, PrimitiveType.Cube, new Vector3(-0.96f, 1.2f, -2.25f), new Vector3(0.04f, 1.6f, 0.88f), blanco, "Puerta");
            Forma(abiertas, PrimitiveType.Cube, new Vector3(0.96f, 1.2f, -2.25f), new Vector3(0.04f, 1.6f, 0.88f), blanco, "Puerta");
            fur.puertas = abiertas;
            var cerradas = Hijo(van, "Puertas cerradas", Vector3.zero);
            Forma(cerradas, PrimitiveType.Cube, new Vector3(0, 1.2f, -1.83f), new Vector3(1.8f, 1.65f, 0.03f), blanco, "Portón");
            fur.puertasCerradas = cerradas;
            if (vanModelo)
            {
                // con las puertas abiertas se quita el techo de la caja de carga: desde arriba se ve el interior con las cajas
                foreach (var nombreTecho in new[] { "Techo de carga", "Techo interior" })
                    foreach (var tt in vanGo.GetComponentsInChildren<Transform>(true))
                        if (tt.name.StartsWith(nombreTecho)) { tt.SetParent(cerradas, true); break; }
                var luzCarga = new GameObject("Luz de la caja").AddComponent<Light>();
                luzCarga.transform.SetParent(abiertas, false);
                luzCarga.transform.localPosition = new Vector3(0, 1.7f, -0.6f);
                luzCarga.type = LightType.Point; luzCarga.range = 3f; luzCarga.intensity = 1.2f;
                luzCarga.color = new Color(1f, 0.95f, 0.85f); luzCarga.shadows = LightShadows.None;
            }
            if (!vanModelo)
                foreach (var sx in new[] { -0.93f, 0.93f })
                    foreach (var sz in new[] { -1.25f, 1.2f })
                        Rueda(van, new Vector3(sx, 0.34f, sz), 0.68f, 0.2f);
            // persiana del muelle (el pivote está arriba: se encoge hacia arriba al abrir) y su caja
            var pers = Hijo(fgo, "Persiana", new Vector3(0, 2.96f, -1.9f));
            var lamas = Forma(pers, PrimitiveType.Cube, new Vector3(0, -1.48f, 0), new Vector3(2.7f, 2.96f, 0.05f), new Color(0.6f, 0.62f, 0.66f), "Lamas");
            var mPers = Mat("Persiana muelle", Color.white);
            mPers.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Escenario}/Texturas/T_Persiana.png");
            mPers.mainTextureScale = new Vector2(1, 2.96f / 2.4f);   // lamas de 30 cm
            mPers.SetFloat("_Glossiness", 0.45f); mPers.SetFloat("_Metallic", 0.35f);
            EditorUtility.SetDirty(mPers);
            lamas.GetComponent<Renderer>().sharedMaterial = mPers;
            Forma(pers, PrimitiveType.Cube, new Vector3(0, -2.92f, -0.01f), new Vector3(2.72f, 0.08f, 0.08f), new Color(0.25f, 0.26f, 0.28f), "Barra de abajo");
            Forma(pers, PrimitiveType.Cube, new Vector3(0.9f, -2.7f, -0.05f), new Vector3(0.22f, 0.05f, 0.04f), new Color(0.15f, 0.15f, 0.17f), "Tirador");
            fur.persiana = pers;
            Forma(mu, PrimitiveType.Cube, new Vector3(-2.4f, 2.82f, -9.8f), new Vector3(2.9f, 0.26f, 0.32f), gris, "Caja de la persiana");
            foreach (var sx in new[] { -1.37f, 1.37f })
                Forma(mu, PrimitiveType.Cube, new Vector3(-2.4f + sx, 1.48f, -9.85f), new Vector3(0.08f, 2.96f, 0.12f), amarillo, "Guía de la persiana");
            Colision(Hijo(mu, "Tope de la persiana", new Vector3(-2.4f, 0, -10.1f)), new Vector3(2.8f, 2.4f, 0.15f), new Vector3(0, 1.2f, 0));   // nadie sale a la calle
            Forma(mu, PrimitiveType.Cube, new Vector3(-2.4f, -0.03f, -18.5f), new Vector3(6f, 0.05f, 17f), new Color(0.2f, 0.21f, 0.23f), "Asfalto");
            // carretilla elevadora con un palé en las horquillas
            var fk = Hijo(mu, "Carretilla elevadora", new Vector3(2.5f, 0, -7.1f), 180);
            Colision(fk, new Vector3(1.1f, 2.2f, 2.4f), new Vector3(0, 1.1f, 0.15f));
            fk.gameObject.AddComponent<Ocultable>();
            if (!Modelo("Carretilla", fk, Vector3.zero, 180))   // Arte/scripts/vehiculos.py (girado como la furgoneta)
            {
                Forma(fk, PrimitiveType.Cube, new Vector3(0, 0.62f, -0.15f), new Vector3(1.0f, 0.75f, 1.4f), amarillo, "Chasis");
                Forma(fk, PrimitiveType.Cube, new Vector3(0, 0.6f, -0.95f), new Vector3(1.0f, 0.7f, 0.3f), gris, "Contrapeso");
                Forma(fk, PrimitiveType.Cube, new Vector3(0, 1.06f, -0.35f), new Vector3(0.45f, 0.12f, 0.45f), negro, "Asiento");
                Forma(fk, PrimitiveType.Cube, new Vector3(0, 1.3f, -0.56f), new Vector3(0.45f, 0.4f, 0.08f), negro, "Respaldo");
                foreach (var sx in new[] { -0.46f, 0.46f })
                    foreach (var sz in new[] { 0.35f, -0.8f })
                        Forma(fk, PrimitiveType.Cube, new Vector3(sx, 1.55f, sz), new Vector3(0.06f, 1.4f, 0.06f), negro, "Poste cabina");
                Forma(fk, PrimitiveType.Cube, new Vector3(0, 2.25f, -0.22f), new Vector3(1.0f, 0.05f, 1.25f), negro, "Techo");
                foreach (var sx in new[] { -0.3f, 0.3f })
                {
                    Forma(fk, PrimitiveType.Cube, new Vector3(sx, 1.15f, 0.62f), new Vector3(0.08f, 2.2f, 0.08f), gris, "Mástil");
                    Forma(fk, PrimitiveType.Cube, new Vector3(sx * 0.85f, 0.1f, 1.12f), new Vector3(0.1f, 0.04f, 0.95f), gris, "Horquilla");
                    Rueda(fk, new Vector3(sx * 1.7f, 0.28f, 0.35f), 0.56f, 0.22f);
                    Rueda(fk, new Vector3(sx * 1.7f, 0.25f, -0.75f), 0.5f, 0.22f);
                }
            }
            Forma(fk, PrimitiveType.Cube, new Vector3(0, 0.2f, 1.12f), new Vector3(0.9f, 0.12f, 0.8f), pale, "Palé");
            Forma(fk, PrimitiveType.Cube, new Vector3(0, 0.48f, 1.12f), new Vector3(0.6f, 0.45f, 0.55f), Carton(), "Caja");
            // palés, cajas y bidones junto a la pared este del muelle
            Pale(mu, new Vector3(0.2f, 0, -9.15f), 0, 2);
            Pale(mu, new Vector3(1.55f, 0, -9.15f), 0, 1);
            foreach (var (bx, bz, c) in new[] { (3.05f, -9.55f, new Color(0.2f, 0.4f, 0.7f)), (2.45f, -9.6f, new Color(0.2f, 0.4f, 0.7f)), (3.05f, -8.95f, new Color(0.55f, 0.4f, 0.25f)) })
                Forma(mu, PrimitiveType.Cylinder, new Vector3(bx, 0.45f, bz), new Vector3(0.55f, 0.45f, 0.55f), c, "Bidón", true);
            // material recién llegado: cajas de servidor apiladas y bobinas de cable
            if (Hay("Prop_CajaServidor"))
            {
                var pilaSrv = Hijo(mu, "Cajas de servidor", new Vector3(2.95f, 0, -5.45f), 90);
                Colision(pilaSrv, new Vector3(0.8f, 0.75f, 0.61f), new Vector3(0, 0.375f, 0));
                for (int kc = 0; kc < 3; kc++)
                    Mueble(pilaSrv, "Prop_CajaServidor", new Vector3(0, kc * 0.25f, 0), r.Next(-5, 6), null, "Caja de servidor");
            }
            foreach (var (bx, bz) in new[] { (0.75f, -8.2f), (1.05f, -8.35f) })
                Mueble(mu, "Prop_Bobina", new Vector3(bx, 0, bz), r.Next(360), null, "Bobina");
            // zona de carga pintada en el suelo y una valla a la derecha (por la izquierda queda abierto hacia el almacén)
            Franjas(mu, new Vector3(-0.5f, 0, -7.3f), new Vector3(1.9f, 0, -7.3f), 0.12f);
            Franjas(mu, new Vector3(-0.5f, 0, -9.7f), new Vector3(1.9f, 0, -9.7f), 0.12f);
            Franjas(mu, new Vector3(-0.5f, 0, -9.7f), new Vector3(-0.5f, 0, -7.3f), 0.12f);
            Franjas(mu, new Vector3(1.9f, 0, -9.7f), new Vector3(1.9f, 0, -7.3f), 0.12f);
            Franjas(mu, new Vector3(-3.55f, 0, -9.75f), new Vector3(-1.25f, 0, -9.75f), 0.18f);   // detrás de la furgoneta
            Barrera(mu, 0.6f, 2.9f, -2.6f);

            // ================= almacén: estanterías a lo largo (de norte a sur), así no tapan la vista desde arriba =================
            foreach (var z in new[] { -2.4f, -5.2f, -8.2f }) Estanteria(d, new Vector3(-14.6f, 0, z), 270, 2.4f, 1.8f, 4, true);
            foreach (var z in new[] { -5.2f, -8.2f }) Estanteria(d, new Vector3(-12.2f, 0, z), 90, 2.4f, 1.8f, 4, true);
            // cajas en el suelo, pendientes de colocar
            foreach (var (cx, cz, alto) in new[] { (-11.4f, -7.0f, 2), (-13.2f, -9.5f, 1) })
            {
                if (!Hay("Prop_CajaCarton")) break;
                var pila = Hijo(d, "Cajas sin colocar", new Vector3(cx, 0, cz), r.Next(360));
                Colision(pila, new Vector3(0.42f, alto * 0.3f, 0.34f), new Vector3(0, alto * 0.15f, 0));
                for (int kc = 0; kc < alto; kc++)
                    Mueble(pila, kc == 1 ? "Prop_CajaArchivo" : "Prop_CajaCarton", new Vector3(0, kc * 0.3f, 0), r.Next(-10, 11), null, "Caja");
            }

            // ================= taller de reparación: mostrador bajo la sala de servidores y cola de clientes =================
            var rec = Hijo(d, "Taller de reparación", Vector3.zero);
            Bloque(rec, new Vector3(10.25f, 0.5f, -1.0f), new Vector3(5.3f, 1.0f, 0.7f), madera, "Mostrador");
            Forma(rec, PrimitiveType.Cube, new Vector3(10.25f, 1.03f, -1.0f), new Vector3(5.4f, 0.06f, 0.8f), blanco, "Encimera");
            Forma(rec, PrimitiveType.Cube, new Vector3(10.25f, 0.5f, -1.36f), new Vector3(5.2f, 0.7f, 0.02f), azulOscuro, "Frontal");
            foreach (var mx in new[] { 8.4f, 10.2f, 12.0f }) Monitor(rec, new Vector3(mx, 1.06f, -0.82f), 180);
            Forma(rec, PrimitiveType.Cube, new Vector3(9.3f, 1.27f, -1.1f), new Vector3(0.22f, 0.42f, 0.44f), negro, "Torre en reparación");
            Forma(rec, PrimitiveType.Cube, new Vector3(11.1f, 1.07f, -1.15f), new Vector3(0.42f, 0.02f, 0.3f), gris, "Portátil");
            Forma(rec, PrimitiveType.Cube, new Vector3(11.1f, 1.2f, -1.02f), new Vector3(0.42f, 0.26f, 0.02f), pantalla, "Pantalla portátil");
            var cartel = Hijo(rec, "Cartel", new Vector3(10.25f, 0, -0.14f));
            Forma(cartel, PrimitiveType.Cube, new Vector3(0, 2.2f, 0), new Vector3(2.9f, 0.55f, 0.04f), azulOscuro, "Tablero");
            var tCartel = Paleta.Etiqueta(cartel, "OFICINA DE PERSONAL", new Vector3(0, 2.2f, -0.03f), 0.05f);
            Object.DestroyImmediate(tCartel.GetComponent<MirarCamara>());
            tCartel.transform.localRotation = Quaternion.identity;
            var tMostr = Paleta.Etiqueta(rec, "CONTRATAR", new Vector3(10.25f, 1.12f, -1.25f), 0.045f);
            Object.DestroyImmediate(tMostr.GetComponent<MirarCamara>());
            tMostr.transform.rotation = Quaternion.Euler(58, 0, 0);
            // ---- más muebles donde quedaba vacío (taller, oficina de personal y almacén). Sin tapar los caminos de los
            //      ayudantes (ver «nodos», más abajo) ----
            Transform Banco(Transform padre, Vector3 p, float rotY, string nombre)
            {
                var b = Hijo(padre, nombre, p, rotY);
                if (Modelo("Mesa_Trabajo", b, Vector3.zero)) Colision(b, new Vector3(1.6f, 0.9f, 0.75f), new Vector3(0, 0.45f, 0));
                else
                {
                    Bloque(b, new Vector3(0, 0.88f, 0), new Vector3(1.7f, 0.06f, 0.75f), madera, "Tablero");
                    Forma(b, PrimitiveType.Cube, new Vector3(0, 0.43f, 0.3f), new Vector3(1.6f, 0.85f, 0.05f), gris, "Faldón");
                }
                return b;
            }
            void Puesto(Transform padre, Vector3 p, float giro)   // escritorio con ordenador y silla (el que se sienta, en -z local si giro 0)
            {
                float f = giro == 0 ? -1 : 1;
                if (Mueble(padre, "Prop_Escritorio", p, giro, new Vector3(1.4f, 0.74f, 0.7f), "Mesa"))
                {
                    Mueble(padre, "Prop_Teclado", p + new Vector3(0, 0.74f, 0.1f * f), giro);
                    Mueble(padre, "Prop_Raton", p + new Vector3(0.3f, 0.74f, 0.1f * f), giro);
                    Mueble(padre, "Prop_TorrePC", p + new Vector3(-0.5f, 0, 0), giro + 90);
                }
                else Bloque(padre, p + new Vector3(0, 0.74f, 0), new Vector3(1.3f, 0.05f, 0.7f), maderaClara, "Mesa");
                Monitor(padre, p + new Vector3(0, 0.74f, -0.2f * f), giro);
                Silla(padre, p + new Vector3(0, 0, 0.72f * f), giro);
            }
            // puesto pegado a una pared, girado (rotY 0: el que se sienta queda al sur; 270: al este). Las sillas ya las trae el aula.
            void PuestoPared(Transform padre, Vector3 p, float rotY)
            {
                var g = Hijo(padre, "Puesto", p, rotY);
                if (!Mueble(g, "Prop_Escritorio", Vector3.zero, 0, new Vector3(1.4f, 0.74f, 0.7f), "Mesa")) Bloque(g, new Vector3(0, 0.74f, 0), new Vector3(1.3f, 0.05f, 0.7f), maderaClara, "Mesa");
                Mueble(g, "Prop_Teclado", new Vector3(0, 0.74f, -0.1f), 0); Mueble(g, "Prop_Raton", new Vector3(0.3f, 0.74f, -0.1f), 0); Mueble(g, "Prop_TorrePC", new Vector3(-0.5f, 0, 0), 90);
                Monitor(g, new Vector3(0, 0.74f, 0.2f), 0);
            }
            // taller: puestos de diagnóstico contra las paredes norte y oeste, los bancos de reparación en una isla y los armarios al lado de la pizarra
            var mt = Hijo(d, "Muebles del taller", Vector3.zero);
            foreach (var x in new[] { -12.0f, -10.45f, -8.5f, -6.8f }) PuestoPared(mt, new Vector3(x, 0, 9.5f), 0);
            foreach (var z in new[] { 6.6f, 4.9f, 3.1f }) PuestoPared(mt, new Vector3(-14.55f, 0, z), 270);
            var bt1 = Banco(mt, new Vector3(-10.2f, 0, 7.0f), 0, "Banco de reparación");
            Mueble(bt1, "Prop_TorrePC", new Vector3(-0.45f, 0.9f, 0), 90, null, "Torre abierta");
            Mueble(bt1, "Prop_CajaCarton", new Vector3(0.45f, 0.9f, 0.05f), 12, null, "Caja de piezas");
            var bt2 = Banco(mt, new Vector3(-8.55f, 0, 7.0f), 0, "Banco de reparación");
            Monitor(bt2, new Vector3(0.2f, 0.9f, 0.15f), 0);
            Mueble(bt2, "Prop_Teclado", new Vector3(0.2f, 0.9f, -0.12f), 0);
            Mueble(bt2, "Prop_ESP32", new Vector3(-0.5f, 0.9f, 0), 20, null, "Placa");
            Mueble(mt, "Prop_ArmarioAlto", new Vector3(-14.4f, 0, 9.55f), 0, new Vector3(0.8f, 1.9f, 0.45f), "Armario");
            Mueble(mt, "Prop_ArmarioBajo", new Vector3(-13.45f, 0, 9.55f), 0, new Vector3(0.8f, 0.9f, 0.45f), "Armario bajo");
            Mueble(mt, "Prop_CajaArchivo", new Vector3(-13.45f, 0.9f, 9.55f), 0, null, "Archivador");
            Planta(mt, new Vector3(-14.5f, 0, 8.0f));
            Planta(mt, new Vector3(-4.75f, 0, 9.4f));
            // oficina de personal: dos mesas de trabajo, armario bajo, fuente de agua y un banco con un servidor por montar
            var mo = Hijo(d, "Muebles de la oficina", Vector3.zero);
            Puesto(mo, new Vector3(9.3f, 0, -3.0f), 0);
            Puesto(mo, new Vector3(10.72f, 0, -3.0f), 0);
            Mueble(mo, "Prop_ArmarioBajo", new Vector3(12.3f, 0, -3.0f), 0, new Vector3(0.8f, 0.9f, 0.45f), "Armario bajo");
            Mueble(mo, "Prop_CajaArchivo", new Vector3(12.3f, 0.9f, -3.0f), 0, null, "Archivador");
            Planta(mo, new Vector3(13.2f, 0, -3.1f));
            Mueble(mo, "Prop_FuenteAgua", new Vector3(14.45f, 0, -4.3f), 90, new Vector3(0.4f, 1.45f, 0.36f), "Fuente de agua");
            var bo = Banco(mo, new Vector3(11.8f, 0, -6.0f), 0, "Banco de montaje");
            Mueble(bo, "Prop_CajaServidor", new Vector3(-0.2f, 0.9f, 0), 0, null, "Servidor por montar");
            Mueble(bo, "Prop_TorrePC", new Vector3(0.55f, 0.9f, 0), 90, null, "Torre");
            // sala de descanso: una mesa redonda con cuatro sillas y una planta (el café y la bebida están en la pared del fondo)
            var des = Hijo(d, "Sala de descanso", Vector3.zero);
            var mr = Hijo(des, "Mesa redonda", new Vector3(10.3f, 0, -8.0f));
            Forma(mr, PrimitiveType.Cylinder, new Vector3(0, 0.73f, 0), new Vector3(1.0f, 0.025f, 1.0f), maderaClara, "Tablero");
            Forma(mr, PrimitiveType.Cylinder, new Vector3(0, 0.36f, 0), new Vector3(0.1f, 0.36f, 0.1f), gris, "Pie");
            Forma(mr, PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0), new Vector3(0.55f, 0.02f, 0.55f), gris, "Base");
            Colision(mr, new Vector3(0.9f, 0.75f, 0.9f), new Vector3(0, 0.375f, 0));
            foreach (var g in new[] { 45, 135, 225, 315 }) Silla(mr, Quaternion.Euler(0, g, 0) * new Vector3(0, 0, 0.78f), g);
            Planta(des, new Vector3(14.5f, 0, -6.2f));
            // almacén: mesa de embalaje y palés
            var ma = Hijo(d, "Muebles del almacén", Vector3.zero);
            var emb = Banco(ma, new Vector3(-9.0f, 0, -9.35f), 180, "Mesa de embalaje");
            Mueble(emb, "Prop_CajaCarton", new Vector3(-0.4f, 0.9f, 0), 5, null, "Caja");
            Mueble(emb, "Prop_CajaCarton", new Vector3(0.35f, 0.9f, 0.05f), -10, null, "Caja");
            Pale(ma, new Vector3(-7.2f, 0, -9.35f), 0, 1);
            Pale(ma, new Vector3(-10.8f, 0, -9.35f), 0, 2);

            // la oficina de personal (antes, mostrador de reparaciones con cola de clientes): con E se contrata ayuda
            var ofi = Hijo(rec, "Oficina de personal", new Vector3(10.25f, 0, -1.0f));
            var pc = ofi.gameObject.AddComponent<PuestoContratar>();
            var colO = ofi.GetComponent<BoxCollider>();
            colO.isTrigger = true; colO.size = new Vector3(5.3f, 1.1f, 0.8f); colO.center = new Vector3(0, 0.55f, 0);
            pc.frente = Vector3.back;
            pc.entrada = new Vector3(14.4f, 0, -2.6f);   // la puerta de la calle (pared este)
            // caminos del mapa para los ayudantes: los pasos entre salas (x, z)
            var nodos = Puntos(
                0f, 0f,  0f, 4.3f,  -2.1f, -2.6f,  -0.5f, -3.4f,  -1.9f, -4.6f,                       // 0 pasillo, 1 laboratorio, 2-4 muelle
                3.8f, 0f,  6.1f, 1.6f,  6.1f, 4.65f,  6.1f, 7.75f,  13.3f, 1.7f,  13.3f, 4.65f,  13.3f, 7.75f,   // 5 paso este, 6-11 servidores
                6.9f, -1.7f,  6.9f, -4.6f,  9.7f, -4.6f,  13.4f, -4.6f,  9.7f, -6.8f,  13.4f, -7.9f,     // 12-15 oficina, 16-17 descanso
                -3.8f, 0f,  -5.4f, 1.0f,  -5.4f, -1.3f,  -10.6f, -1.3f,  -10.6f, -4.4f,                 // 18 paso oeste, 19 taller, 20-22 almacén
                -7.0f, 2.2f,  -12.5f, 2.2f,  -7.0f, 5.9f,  -12.5f, 5.9f,                                // 23-26 taller
                -5.6f, -4.2f,  6.7f, 0f,  2.0f, 1.6f,  2.0f, 3.9f);                                                // 27 entre la isla de piezas y el muelle, 28 paso a la oficina, 29-30 rodeando el puesto de control
            var enlaces = new List<Vector2Int>();
            foreach (var (ea, eb) in new[] { (0, 5), (3, 4), (2, 3), (5, 6), (5, 28), (6, 28), (28, 12), (0, 29), (29, 30), (30, 1), (6, 7), (7, 8), (6, 9), (9, 10), (10, 11), (7, 10), (8, 11),
                                             (12, 13), (13, 14), (14, 15), (14, 16), (15, 17), (16, 17), (0, 18), (18, 19), (18, 20), (18, 2), (19, 20), (20, 21), (21, 22),
                                             (22, 27), (20, 27), (27, 3), (19, 23), (23, 24), (23, 25), (24, 26), (25, 26) })
                enlaces.Add(new Vector2Int(ea, eb));
            Ayudante Contrato(string nombre, Ayudante.Oficio oficio, string puesto, string desc, int precio, Vector3 casa)
            {
                var go = new GameObject(nombre);
                var a = go.AddComponent<Ayudante>();
                a.oficio = oficio; a.puesto = puesto; a.descripcion = desc; a.precio = precio; a.casa = casa;
                a.colorCuerpo = oficio == Ayudante.Oficio.Mozo ? new Color(0.35f, 0.3f, 0.25f) : new Color(0.2f, 0.25f, 0.35f);
                a.nodos = nodos; a.enlaces = enlaces;
                go.transform.position = pc.entrada;
                go.SetActive(false);   // hasta que lo contratan
                return a;
            }
            pc.plantilla = new List<Ayudante>
            {
                Contrato("Ayudante mozo", Ayudante.Oficio.Mozo, "MOZO DE ALMACÉN", "Descarga la furgoneta cuando llega y vacía cada caja en su hueco del almacén.", 60, new Vector3(-1.9f, 0, -4.0f)),
                Contrato("Ayudante técnico", Ayudante.Oficio.Tecnico, "TÉCNICO", "Cuando pones la pieza en un equipo, él termina la reparación (no apaga fuegos ni sube escaleras).", 100, new Vector3(5.8f, 0, -1.6f)),
            };
            // la de personal, detrás del mostrador
            Persona("PERSONAL", new Color(0.2f, 0.35f, 0.55f), 0.6f, 5f, 8.4f, -0.38f, 9.4f, -0.38f);
        }

        /// <summary>Aseo (el cuartito de la esquina sureste, puerta al norte): váter, lavamanos con espejo y el patito de goma (secreto: repara un equipo).</summary>
        static void Lavabo(Transform l)
        {
            Color loza = new Color(0.93f, 0.94f, 0.95f), metal = new Color(0.7f, 0.72f, 0.75f);
            // váter en la esquina suroeste del cuarto (x 4.25..8.75, z -9.95..-6.15)
            var vater = new GameObject("Váter").transform; vater.SetParent(l, false); vater.localPosition = new Vector3(4.95f, 0, -9.25f);
            Bloque(vater, new Vector3(0, 0.2f, 0), new Vector3(0.4f, 0.4f, 0.55f), loza, "Taza");
            Forma(vater, PrimitiveType.Cylinder, new Vector3(0, 0.42f, 0.05f), new Vector3(0.42f, 0.03f, 0.5f), Color.white, "Tapa");
            Bloque(vater, new Vector3(0, 0.6f, -0.38f), new Vector3(0.5f, 0.45f, 0.2f), loza, "Cisterna");
            Forma(vater, PrimitiveType.Cube, new Vector3(0.18f, 0.86f, -0.38f), new Vector3(0.06f, 0.04f, 0.06f), metal, "Pulsador");
            Forma(l, PrimitiveType.Cube, new Vector3(5.75f, 0.6f, -9.15f), new Vector3(0.05f, 1.2f, 1.5f), new Color(0.55f, 0.65f, 0.75f), "Mampara", true);
            Forma(l, PrimitiveType.Cylinder, new Vector3(4.35f, 0.9f, -8.7f), new Vector3(0.14f, 0.06f, 0.14f), Color.white, "Rollo de papel");
            // el patito, encima de la cisterna
            var pato = new GameObject("Patito de goma");
            pato.transform.SetParent(l, false);
            pato.transform.localPosition = new Vector3(4.95f, 0.83f, -9.63f);
            pato.transform.localRotation = Quaternion.Euler(0, 200, 0);
            var colP = pato.AddComponent<BoxCollider>(); colP.size = new Vector3(0.45f, 0.4f, 0.45f); colP.center = new Vector3(0, 0.15f, 0);
            Color amarillo = new Color(1f, 0.85f, 0.1f);
            Forma(pato.transform, PrimitiveType.Sphere, new Vector3(0, 0.1f, 0), new Vector3(0.26f, 0.2f, 0.32f), amarillo, "Cuerpo");
            Forma(pato.transform, PrimitiveType.Sphere, new Vector3(0, 0.27f, 0.1f), new Vector3(0.16f, 0.16f, 0.16f), amarillo, "Cabeza");
            Forma(pato.transform, PrimitiveType.Cube, new Vector3(0, 0.26f, 0.2f), new Vector3(0.08f, 0.03f, 0.08f), new Color(1f, 0.45f, 0.05f), "Pico");
            Forma(pato.transform, PrimitiveType.Sphere, new Vector3(0.05f, 0.3f, 0.16f), Vector3.one * 0.025f, Color.black, "Ojo");
            Forma(pato.transform, PrimitiveType.Sphere, new Vector3(-0.05f, 0.3f, 0.16f), Vector3.one * 0.025f, Color.black, "Ojo");
            var pat = pato.AddComponent<Patito>();
            pat.frente = Vector3.forward;
            // dos lavamanos con espejo en la pared este (lejos de la puerta)
            for (int i = 0; i < 2; i++)
            {
                var lm = new GameObject("Lavamanos").transform; lm.SetParent(l, false);
                lm.localPosition = new Vector3(8.45f, 0, -7.9f - i * 1.2f);
                Bloque(lm, new Vector3(0, 0.82f, 0), new Vector3(0.45f, 0.14f, 0.6f), loza, "Pila");
                Forma(lm, PrimitiveType.Cylinder, new Vector3(0, 0.4f, 0), new Vector3(0.12f, 0.4f, 0.12f), loza, "Pie");
                Forma(lm, PrimitiveType.Cube, new Vector3(0.12f, 0.98f, 0), new Vector3(0.05f, 0.18f, 0.04f), metal, "Grifo");
                Forma(lm, PrimitiveType.Cube, new Vector3(0.28f, 1.05f, 0), new Vector3(0.02f, 0.3f, 0.55f), new Color(0.7f, 0.85f, 0.95f), "Espejo");
            }
            var nota = Paleta.Etiqueta(l, "Aquí no hay cobertura", new Vector3(8.7f, 1.4f, -8.5f), 0.03f, new Color(0.15f, 0.15f, 0.2f));
            Object.DestroyImmediate(nota.GetComponent<MirarCamara>());
            nota.transform.rotation = Quaternion.Euler(0, 90, 0);
        }

        /// <summary>Lo que el aula no trae: el puesto de control con sus tres pantallas de gráficas.</summary>
        static void DecorarAula(Transform d)
        {
            Color gris = new Color(0.3f, 0.32f, 0.36f), negro = new Color(0.08f, 0.08f, 0.1f);
            // en el pasillo central, con las pantallas hacia la cámara
            var noc = new GameObject("Puesto de control").transform; noc.SetParent(d, false);
            noc.localPosition = new Vector3(0, 0, 2.75f); noc.localRotation = Quaternion.Euler(0, 270, 0);
            Bloque(noc, new Vector3(0, 0.74f, 0), new Vector3(1.0f, 0.06f, 2.6f), new Color(0.42f, 0.36f, 0.3f), "Tablero");
            Bloque(noc, new Vector3(0.4f, 0.37f, 0), new Vector3(0.06f, 0.74f, 2.5f), gris, "Faldón");
            for (int i = -1; i <= 1; i++)
            {
                Forma(noc, PrimitiveType.Cube, new Vector3(0.25f, 1.08f, i * 0.8f), new Vector3(0.05f, 0.45f, 0.72f), negro, "Monitor");
                Forma(noc, PrimitiveType.Cube, new Vector3(0.22f, 1.08f, i * 0.8f), new Vector3(0.01f, 0.4f, 0.66f), new Color(0.15f, 0.45f + 0.1f * i, 0.75f), "Pantalla").AddComponent<PantallaGrafica>().dato = (PantallaGrafica.Dato)(i + 1);
                Forma(noc, PrimitiveType.Cube, new Vector3(0.3f, 0.82f, i * 0.8f), new Vector3(0.15f, 0.1f, 0.06f), negro, "Pie");
            }
            Forma(noc, PrimitiveType.Cube, new Vector3(-0.15f, 0.78f, 0), new Vector3(0.18f, 0.02f, 0.45f), negro, "Teclado");
        }

        static Material MatParticulas()
        {
            string ruta = $"{Mats}/Partículas.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                var sh = Shader.Find("Particles/Standard Unlit");
                if (!sh) sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, ruta);
            }
            return m;
        }

        // ================= modelos de Blender (carpeta Escenario) =================
        const string Escenario = Raiz + "/Escenario";
        static bool zonasDeColor = true;

        /// <summary>Pone un modelo de la carpeta Escenario (sin colisiones: las pone el juego). Null si no existe.</summary>
        static GameObject Modelo(string nombre, Transform padre, Vector3 pos, float rotY = 0)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Escenario}/{nombre}.fbx");
            if (!asset)
            {
                // muebles del aula (exportar_props.py): los mismos que usa la partida, con Paleta.Prop
                if (!AssetDatabase.LoadAssetAtPath<GameObject>($"{Raiz}/Resources/ModelosEscenario/{nombre}.fbx")) return null;
                var prop = Paleta.Prop(nombre, padre, pos, rotY);
                foreach (var r in prop.GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) ms[i] = MatEscenario(ms[i] ? ms[i].name : "");
                    r.sharedMaterials = ms;
                }
                return prop;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = "Modelo " + nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = MatEscenario(mats[i] ? mats[i].name : "");
                r.sharedMaterials = mats;
            }
            return go;
        }

        /// <summary>Hacia dónde mira una mesa (el lado por el que se usa), igual que Estacion.PuntoDeUso.</summary>
        static Vector3 Frente(Vector3 p)
        {
            float dx = AnchoX - Mathf.Abs(p.x), dz = FondoZ - Mathf.Abs(p.z);
            if (Mathf.Min(dx, dz) < 2f) return dz < dx ? new Vector3(0, 0, -Mathf.Sign(p.z)) : new Vector3(-Mathf.Sign(p.x), 0, 0);
            var d = -p; d.y = 0;
            if (d.sqrMagnitude < 0.01f) return Vector3.back;
            d.Normalize();
            return Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d.z));
        }

        // ================= guardado de datos =================
        static readonly List<(ScriptableObject, string)> pendientes = new List<(ScriptableObject, string)>();

        /// <summary>Crea en disco todos los datos rellenados en memoria y los guarda (con sus referencias).</summary>
        static void GuardarDatos()
        {
            foreach (var (a, ruta) in pendientes) AssetDatabase.CreateAsset(a, ruta);
            foreach (var (a, _) in pendientes) { EditorUtility.SetDirty(a); AssetDatabase.SaveAssetIfDirty(a); }
            AssetDatabase.SaveAssets();
            AssetDatabase.ForceReserializeAssets(pendientes.ConvertAll(p => p.Item2));
            pendientes.Clear();
        }

        // ================= materiales de los modelos (con textura) =================
        static readonly Dictionary<string, (Color color, string tex, float metal, float brillo, bool emite)> materialesEscenario =
            new Dictionary<string, (Color, string, float, float, bool)>
        {
            { "Rack_Negro", (new Color(0.05f, 0.055f, 0.065f), "T_Chapa_Negra", 0.3f, 0.5f, false) },
            { "Metal", (new Color(0.55f, 0.57f, 0.6f), "T_Metal", 0.8f, 0.6f, false) },
            { "Malla", (new Color(0.06f, 0.065f, 0.075f), "T_Chapa_Negra", 0.5f, 0.45f, false) },
            { "Servidor_Frontal", (new Color(0.14f, 0.15f, 0.17f), "T_Servidor_Frontal", 0.4f, 0.55f, false) },
            { "Bahia", (new Color(0.2f, 0.21f, 0.24f), null, 0.3f, 0.5f, false) },
            { "LED_Verde", (new Color(0.1f, 1f, 0.3f), null, 0f, 0.6f, true) },
            { "LED_Azul", (new Color(0.2f, 0.5f, 1f), null, 0f, 0.6f, true) },
            { "LED_Ambar", (new Color(1f, 0.6f, 0.1f), null, 0f, 0.6f, true) },
            { "Suelo_Baldosa", (new Color(0.36f, 0.38f, 0.42f), "T_Suelo_Baldosa", 0.1f, 0.35f, false) },
            { "Suelo_Perforada", (new Color(0.42f, 0.44f, 0.48f), "T_Suelo_Perforada", 0.5f, 0.45f, false) },
            { "Suelo_Junta", (new Color(0.1f, 0.11f, 0.13f), null, 0f, 0.2f, false) },
            { "Pared", (new Color(0.38f, 0.4f, 0.45f), "T_Pared", 0f, 0.15f, false) },
            { "Zocalo", (new Color(0.11f, 0.12f, 0.14f), null, 0f, 0.3f, false) },
            // vehículos del muelle (Arte/scripts/vehiculos.py)
            { "Veh_Blanco", (new Color(0.93f, 0.93f, 0.95f), null, 0.1f, 0.55f, false) },
            { "Veh_Azul", (new Color(0.12f, 0.35f, 0.7f), null, 0.1f, 0.5f, false) },
            { "Veh_Cristal", (new Color(0.1f, 0.14f, 0.18f), null, 0.3f, 0.9f, false) },
            { "Veh_Negro", (new Color(0.06f, 0.06f, 0.07f), null, 0f, 0.2f, false) },
            { "Veh_GrisOscuro", (new Color(0.18f, 0.19f, 0.21f), null, 0.2f, 0.35f, false) },
            { "Veh_Llanta", (new Color(0.62f, 0.64f, 0.68f), null, 0.6f, 0.5f, false) },
            { "Veh_Faro", (new Color(1f, 0.96f, 0.85f), null, 0f, 0.8f, true) },
            { "Veh_Piloto", (new Color(0.85f, 0.08f, 0.06f), null, 0f, 0.7f, true) },
            { "Veh_Interior", (new Color(0.32f, 0.33f, 0.35f), null, 0f, 0.2f, false) },
            { "Veh_Amarillo", (new Color(0.96f, 0.72f, 0.1f), null, 0.1f, 0.45f, false) },
            { "Veh_Naranja", (new Color(1f, 0.5f, 0.05f), null, 0f, 0.6f, true) },
            { "Veh_Peligro", (Color.white, "T_Peligro", 0f, 0.3f, false) },
            { "Veh_Metal", (new Color(0.45f, 0.47f, 0.5f), null, 0.7f, 0.45f, false) },
            { "Franja", (new Color(0.13f, 0.42f, 0.75f), null, 0f, 0.4f, false) },
            { "Techo", (new Color(0.62f, 0.63f, 0.65f), "T_Techo", 0f, 0.1f, false) },
            { "Techo_Perfil", (new Color(0.4f, 0.41f, 0.44f), "T_Metal", 0.6f, 0.5f, false) },
            { "Conducto", (new Color(0.62f, 0.64f, 0.67f), "T_Metal", 0.9f, 0.6f, false) },
            { "Blanco_Equipo", (new Color(0.83f, 0.85f, 0.87f), "T_Blanco_Equipo", 0.1f, 0.5f, false) },
            { "Gris_Oscuro", (new Color(0.18f, 0.19f, 0.22f), null, 0.2f, 0.45f, false) },
            { "Amarillo", (new Color(0.92f, 0.72f, 0.08f), null, 0f, 0.4f, false) },
            { "Rojo", (new Color(0.75f, 0.08f, 0.06f), null, 0f, 0.4f, false) },
            { "Encimera", (new Color(0.3f, 0.32f, 0.36f), "T_Encimera", 0.2f, 0.55f, false) },
            { "Cable_Azul", (new Color(0.1f, 0.4f, 0.95f), null, 0f, 0.4f, false) },
            { "Cable_Amarillo", (new Color(0.95f, 0.75f, 0.1f), null, 0f, 0.4f, false) },
            { "Cable_Rojo", (new Color(0.85f, 0.15f, 0.15f), null, 0f, 0.4f, false) },
            { "Cable_Verde", (new Color(0.15f, 0.7f, 0.3f), null, 0f, 0.4f, false) },
            { "Pantalla", (new Color(0.1f, 0.5f, 0.8f), null, 0f, 0.8f, true) },
            { "Contenedor", (new Color(0.16f, 0.34f, 0.62f), "T_Contenedor", 0f, 0.45f, false) },
            { "Cristal", (new Color(0.5f, 0.65f, 0.75f), null, 0f, 0.9f, false) },
            { "Madera", (new Color(0.45f, 0.33f, 0.22f), null, 0f, 0.3f, false) },
        };

        static Material MatEscenario(string nombre)
        {
            nombre = nombre.Replace(" (Instance)", "");
            int punto = nombre.IndexOf('.'); if (punto > 0) nombre = nombre.Substring(0, punto);
            if (!materialesEscenario.TryGetValue(nombre, out var d))
                d = Paleta.ColoresProps.TryGetValue(nombre, out var p) ? (p.color, null, p.metal, p.brillo, p.emite)
                                                                       : (new Color(0.5f, 0.5f, 0.52f), null, 0f, 0.4f, false);
            string ruta = $"{Mats}/Escenario {nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, ruta); }
            var tex = d.tex != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Escenario}/Texturas/{d.tex}.png") : null;
            m.mainTexture = tex;
            m.color = tex ? Color.white : d.color;
            m.SetFloat("_Metallic", d.metal);
            m.SetFloat("_Glossiness", d.brillo);
            if (d.emite)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", d.color * 2f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
#endif
