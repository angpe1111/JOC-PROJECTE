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
    public static class CreadorEscena
    {
        const int VERSION = 10;
        const string Raiz = "Assets/_Juego";
        const string Datos = Raiz + "/Datos";
        const string Mats = Raiz + "/Materiales";
        public const string EscenaRuta = Raiz + "/Escenas/Taller.unity";
        static string ClaveVersion => "Taller.version." + Application.dataPath;

        // tamaño de la sala (x: -AnchoX..AnchoX, z: -FondoZ..FondoZ)
        const float AnchoX = 14f, FondoZ = 9f;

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
            var empalme = Obj("Empalmadora", new Color(0.95f, 0.5f, 0.1f), ObjetoDef.Forma.Pieza, new Vector3(0.22f, 0.12f, 0.16f));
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
                Niv("Turno de mañana", "Tranquilo para empezar: usuarios con tickets, cables por el suelo y el jefe paseando.", 300, 9f, 4.5f, 6, 0, 0, 60, 70, 35, true, false, 1f, 150, 300, 450),
                Niv("Turno de noche", "Poca luz, apagones, goteras y el becario suelto. Vigila los SAI.", 300, 8f, 4f, 7, 75, 55, 50, 0, 35, false, true, 0.55f, 150, 300, 450),
                Niv("Black Friday", "Todo a la vez y el doble de rápido. Suerte.", 300, 5f, 2.2f, 10, 90, 60, 35, 40, 25, true, true, 1f, 250, 450, 700),
            };

            // ================= misiones =================
            var misiones = new List<MisionDef>
            {
                Mis("Parchea 4 servidores", "Graba un USB de seguridad y pásalo por los servidores marcados.", TipoMision.ArreglarEquipos, 4, parche, 0, 130f, 60, 20),
                Mis("Instala 2 servidores", "Trae servidores del muelle a los racks vacíos con RAM y SSD con SO.", TipoMision.InstalarServidores, 2, null, 0, 160f, 80, 20),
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
            luz.type = LightType.Directional; luz.intensity = 0.85f; luz.shadows = LightShadows.Soft;
            luz.color = new Color(0.85f, 0.92f, 1f);
            luz.transform.rotation = Quaternion.Euler(62, -25, 0);
            luz.transform.position = new Vector3(0, 25, 0);   // fuera de la vista (su icono no tapa la cámara)
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.38f, 0.47f);



            // ---- suelo y zonas ----
            var suelo = new GameObject("Suelo").transform;
            var col = suelo.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(AnchoX * 2 + 1, 0.1f, FondoZ * 2 + 1); col.center = new Vector3(0, -0.05f, 0);
            bool hayModelos = Modelo("Sala_Suelo", suelo, Vector3.zero) != null;
            if (!hayModelos)
            {
                Caja(suelo, new Vector3(0, -0.05f, 0), new Vector3(AnchoX * 2 + 1, 0.1f, FondoZ * 2 + 1), new Color(0.22f, 0.24f, 0.29f), "Suelo técnico");
                for (float x = -AnchoX; x <= AnchoX; x += 2f)   // juntas de las baldosas
                    Caja(suelo, new Vector3(x, 0.002f, 0), new Vector3(0.03f, 0.004f, FondoZ * 2 + 1), new Color(0.17f, 0.19f, 0.23f), "Junta");
                for (float z = -FondoZ; z <= FondoZ; z += 2f)
                    Caja(suelo, new Vector3(0, 0.002f, z), new Vector3(AnchoX * 2 + 1, 0.004f, 0.03f), new Color(0.17f, 0.19f, 0.23f), "Junta");
            }
            zonasDeColor = !hayModelos;
            Zona(suelo, "ALMACÉN", new Rect(-14.5f, -9.5f, 3.5f, 19f), new Color(0.2f, 0.3f, 0.45f));
            Zona(suelo, "TALLER", new Rect(-10f, -9.5f, 11f, 3f), new Color(0.35f, 0.28f, 0.45f));
            Zona(suelo, "RED", new Rect(10.5f, -1.5f, 4f, 11f), new Color(0.2f, 0.4f, 0.3f));
            Zona(suelo, "MUELLE", new Rect(10f, -9.5f, 4.5f, 4.5f), new Color(0.45f, 0.38f, 0.15f));
            Zona(suelo, "OFICINA", new Rect(5f, -9.5f, 4.5f, 3f), new Color(0.4f, 0.25f, 0.2f));
            Zona(suelo, "CLIMA", new Rect(-3.5f, 7.6f, 7f, 1.9f), new Color(0.25f, 0.4f, 0.5f));
            Rotulo(suelo, "PASILLO A", new Vector3(0, 0.02f, 7f));
            Rotulo(suelo, "PASILLO B", new Vector3(0, 0.02f, 3f));
            Rotulo(suelo, "PASILLO C", new Vector3(0, 0.02f, -1f));
            Rotulo(suelo, "RACKS NUEVOS", new Vector3(-5.5f, 0.02f, -2.6f));

            Pared(new Vector3(0, 1, FondoZ + 0.7f), new Vector3(AnchoX * 2 + 2, 2, 0.4f));
            Pared(new Vector3(0, 1, -FondoZ - 0.7f), new Vector3(AnchoX * 2 + 2, 2, 0.4f));
            Pared(new Vector3(AnchoX + 0.7f, 1, 0), new Vector3(0.4f, 2, FondoZ * 2 + 2));
            Pared(new Vector3(-AnchoX - 0.7f, 1, 0), new Vector3(0.4f, 2, FondoZ * 2 + 2));
            // paredes de verdad (en primera persona se ven), con zócalo y franja
            Color pared = new Color(0.27f, 0.29f, 0.34f), zocalo = new Color(0.15f, 0.16f, 0.19f), franja = new Color(0.2f, 0.5f, 0.75f);
            if (Modelo("Sala_Paredes", suelo, Vector3.zero) == null)
            foreach (var (pos, tam) in new[] {
                (new Vector3(0, 1.6f, FondoZ + 0.6f), new Vector3(AnchoX * 2 + 1.4f, 3.2f, 0.2f)),
                (new Vector3(0, 1.6f, -FondoZ - 0.6f), new Vector3(AnchoX * 2 + 1.4f, 3.2f, 0.2f)),
                (new Vector3(AnchoX + 0.6f, 1.6f, 0), new Vector3(0.2f, 3.2f, FondoZ * 2 + 1.4f)),
                (new Vector3(-AnchoX - 0.6f, 1.6f, 0), new Vector3(0.2f, 3.2f, FondoZ * 2 + 1.4f)) })
            {
                Caja(suelo, pos, tam, pared, "Pared visible");
                var hacia = -new Vector3(Mathf.Sign(pos.x) * (tam.x < 1 ? 1 : 0), 0, Mathf.Sign(pos.z) * (tam.z < 1 ? 1 : 0)) * 0.11f;
                Caja(suelo, new Vector3(pos.x, 0.12f, pos.z) + hacia, new Vector3(Mathf.Max(tam.x, 0.04f), 0.24f, Mathf.Max(tam.z, 0.04f)), zocalo, "Zócalo");
                Caja(suelo, new Vector3(pos.x, 1.9f, pos.z) + hacia, new Vector3(Mathf.Max(tam.x, 0.04f), 0.12f, Mathf.Max(tam.z, 0.04f)), franja, "Franja");
            }
            Modelo("Puerta_Doble", suelo, new Vector3(12.5f, 0, -FondoZ - 0.42f), 180);
            Decorar(new GameObject("Decoración").transform);

            var sala = new GameObject("Sala de servidores").transform;
            Color colMesa = new Color(0.33f, 0.35f, 0.41f);

            // ---- pasillos de racks ----
            int n = 1;
            var filas = new[] { ("A", 7f), ("B", 3f), ("C", -1f) };
            foreach (var (letra, z) in filas)
                foreach (var x in new[] { -7, -6, -5, -4, 4, 5, 6, 7 })
                    Rack(sala, new Vector3(x, 0, z), $"SRV-{letra}{n++}", false, null, null);
            // nombres claros por fila: SRV-A1..A8, SRV-B1..B8, SRV-C1..C8
            int k = 0;
            foreach (var s in sala.GetComponentsInChildren<Servidor>()) { s.nombreServidor = $"SRV-{"ABC"[k / 8]}{k % 8 + 1}"; s.gameObject.name = "Servidor " + s.nombreServidor; k++; }
            // racks vacíos para instalar servidores nuevos
            int v = 1;
            foreach (var x in new[] { -7, -6, -5, -4 })
                Rack(sala, new Vector3(x, 0, -4), $"NUEVO-{v++}", true, new List<ObjetoDef> { srvNuevo, ram, ssdSO }, null);

            // mesas para dejar cosas en el pasillo central
            foreach (var z in new[] { 5f, 1f })
                for (int x = -1; x <= 1; x++) Mesa<Estacion>(sala, new Vector3(x, 0, z), colMesa, "");

            // ---- red: switches en la pared este ----
            int sw = 1;
            foreach (var z in new[] { 7, 5, 3, 1 })
                Switch(sala, new Vector3(13, 0, z), $"SW-{sw++}");

            // ---- climatización en la pared norte ----
            Clima(sala, new Vector3(-2, 0, 8.4f), "CLIMA-1");
            Clima(sala, new Vector3(2, 0, 8.4f), "CLIMA-2");

            // ---- almacén: cajas de piezas en la pared oeste ----
            var almacen = new (ObjetoDef, float)[] { (ram, 7), (ssd, 5), (fuente, 3), (vent, 1), (usb, -1), (bobina, -3), (filtro, -5), (extintor, -7) };
            foreach (var (def, z) in almacen) Disp(sala, new Vector3(-13, 0, z), def);
            var almacen2 = new (ObjetoDef, float)[] { (bateria, 8), (fregona, 6), (dest, 4), (diag, 2), (empalme, 0), (escalera, -2) };
            foreach (var (def, z) in almacen2) Disp(sala, new Vector3(-13, 0, z), def);
            foreach (var z in new[] { -4, -6, -8 }) Mesa<Estacion>(sala, new Vector3(-13, 0, z), colMesa, "");

            // ---- taller: estaciones en la pared sur ----
            Proceso(sala, new Vector3(-9, 0, -8.3f), "Clonar SO", TipoEstacion.Clonar, pClonar, false, new Color(0.55f, 0.3f, 0.85f));
            Proceso(sala, new Vector3(-8, 0, -8.3f), "Clonar SO", TipoEstacion.Clonar, pClonar, false, new Color(0.55f, 0.3f, 0.85f));
            Proceso(sala, new Vector3(-6, 0, -8.3f), "Grabar USB", TipoEstacion.GrabarUSB, pGrabar, false, new Color(0.85f, 0.3f, 0.35f));
            Proceso(sala, new Vector3(-5, 0, -8.3f), "Grabar USB", TipoEstacion.GrabarUSB, pGrabar, false, new Color(0.85f, 0.3f, 0.35f));
            Proceso(sala, new Vector3(-3, 0, -8.3f), "Crimpadora", TipoEstacion.Crimpar, pCrimpar, true, new Color(0.25f, 0.55f, 0.9f));
            Proceso(sala, new Vector3(-2, 0, -8.3f), "Crimpadora", TipoEstacion.Crimpar, pCrimpar, true, new Color(0.25f, 0.55f, 0.9f));
            Proceso(sala, new Vector3(-7, 0, -8.3f), "Cargador", TipoEstacion.Cargar, pCargar, false, new Color(0.95f, 0.75f, 0.15f));
            foreach (var x in new[] { -4, -1, 0, 1, 2, 3 }) Mesa<Estacion>(sala, new Vector3(x, 0, -8.3f), colMesa, "");

            // ---- reciclaje ----
            Mesa<Papelera>(sala, new Vector3(-10.5f, 0, -8.3f), new Color(0.2f, 0.5f, 0.25f), "Reciclaje");
            Mesa<Papelera>(sala, new Vector3(10.5f, 0, -1f), new Color(0.2f, 0.5f, 0.25f), "Reciclaje");
            Mesa<Papelera>(sala, new Vector3(-9.5f, 0, 8.4f), new Color(0.2f, 0.5f, 0.25f), "Reciclaje");

            // ---- oficina y muelle ----
            Mesa<Telefono>(sala, new Vector3(7, 0, -8.3f), new Color(0.55f, 0.35f, 0.25f), "Teléfono del jefe");
            Mesa<Estacion>(sala, new Vector3(6, 0, -8.3f), new Color(0.45f, 0.3f, 0.22f), "");
            Mesa<Estacion>(sala, new Vector3(8, 0, -8.3f), new Color(0.45f, 0.3f, 0.22f), "");
            Disp(sala, new Vector3(12f, 0, -8.3f), srvNuevo);
            Disp(sala, new Vector3(13f, 0, -8.3f), srvNuevo);
            Disp(sala, new Vector3(13f, 0, -5.5f), extintor);
            foreach (var x in new[] { 11f }) Mesa<Estacion>(sala, new Vector3(x, 0, -8.3f), colMesa, "");

            // ---- SAI (pared este) ----
            SAI(sala, new Vector3(13, 0, -1.5f), "SAI-1");
            SAI(sala, new Vector3(13, 0, -3f), "SAI-2");
            // ---- cuadro eléctrico ----
            var cuadro = new GameObject("Cuadro eléctrico");
            cuadro.transform.SetParent(sala, false);
            cuadro.transform.localPosition = new Vector3(-11.5f, 0, -9.1f);
            cuadro.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var colC = cuadro.AddComponent<BoxCollider>(); colC.size = new Vector3(0.9f, 1.9f, 0.5f); colC.center = new Vector3(0, 0.95f, 0);
            if (Modelo("Cuadro_Electrico", cuadro.transform, Vector3.zero) == null)
            {
                Caja(cuadro.transform, new Vector3(0, 0.95f, 0), new Vector3(0.85f, 1.85f, 0.4f), new Color(0.55f, 0.57f, 0.6f), "Armario");
                Caja(cuadro.transform, new Vector3(0, 1.5f, -0.21f), new Vector3(0.4f, 0.25f, 0.02f), new Color(0.95f, 0.8f, 0.1f), "Aviso");
            }
            cuadro.AddComponent<CuadroElectrico>();
            // ---- fibra en el techo (hace falta la escalera) ----
            Fibra(sala, new Vector3(-5.5f, 2.35f, 5f), "FIBRA-1");
            Fibra(sala, new Vector3(5.5f, 2.35f, 5f), "FIBRA-2");
            Fibra(sala, new Vector3(5.5f, 2.35f, 1f), "FIBRA-3");
            // ---- mostrador de soporte ----
            var mostr = Equipo(sala, new Vector3(3.5f, 0, -5.5f), "SOPORTE", TipoDispositivo.Portatil, 0.95f, new Vector3(1.4f, 0.95f, 0.8f), 180);
            mostr.discreto = true;
            Caja(mostr.transform, new Vector3(0, 0.45f, 0), new Vector3(1.38f, 0.9f, 0.78f), new Color(0.35f, 0.25f, 0.5f), "Mostrador");
            Caja(mostr.transform, new Vector3(0, 0.92f, 0.05f), new Vector3(0.45f, 0.02f, 0.3f), new Color(0.2f, 0.2f, 0.22f), "Portátil");
            var pantallaP = Caja(mostr.transform, new Vector3(0, 1.07f, 0.2f), new Vector3(0.45f, 0.3f, 0.02f), new Color(0.15f, 0.3f, 0.6f), "Pantalla portátil");
            pantallaP.transform.localRotation = Quaternion.Euler(-15, 0, 0);
            EtiquetaFija(mostr.transform, "SOPORTE", new Vector3(0, 0.55f, -0.41f));
            // ---- techo, conductos y luces ----
            var techo = Techo();

            // ---- personajes ----
            var jefe = new GameObject("Jefe").AddComponent<Jefe>();
            jefe.ruta = new List<Vector3> { new Vector3(-2.5f, 0, -6.3f), new Vector3(-2.5f, 0, 5.2f), new Vector3(2.5f, 0, 5.2f), new Vector3(8.5f, 0, 5.2f), new Vector3(8.5f, 0, -6.3f), new Vector3(2.5f, 0, -6.3f) };
            var becario = new GameObject("Becario").AddComponent<Becario>();
            becario.ruta = new List<Vector3> { new Vector3(-10f, 0, -6.3f), new Vector3(-10f, 0, 5.2f), new Vector3(-2.5f, 0, 5.2f), new Vector3(-2.5f, 0, -2.5f), new Vector3(2.5f, 0, -2.5f), new Vector3(2.5f, 0, 5.2f), new Vector3(8.5f, 0, 5.2f), new Vector3(8.5f, 0, -2.5f), new Vector3(-10f, 0, -2.5f) };
            becario.desenchufado = desenchufado;
            becario.piezasQueDeja = new List<ObjetoDef> { ram, fuente, vent, bobina };
            becario.gameObject.SetActive(false);

            // ---- jugador: Poxe en primera persona ----
            var jugadorSolo = Jugador("Poxe", new Vector3(0, 0, -3f));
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
            gp.niveles = niveles;
            gp.materialParticulas = MatParticulas();
            gp.prefabJugadorRed = prefabRed;
            gp.catalogoObjetos = catalogoObjetos;
            gp.catalogoAverias = catalogoAverias;
            ga.averiaQuemado = quemadoVecino;
            var ge = gestores.AddComponent<GestorEnergia>();
            ge.luzPrincipal = luz; ge.sinCorriente = sinCorriente;
            ge.lucesEmergencia = techo.emergencia; ge.panelesTecho = techo.paneles;
            var gev = gestores.AddComponent<GestorEventos>();
            gev.fregona = fregona; gev.cortocircuito = corto;
            gev.puntosFuga = new List<Vector3> { new Vector3(-5.5f, 0, 5f), new Vector3(5.5f, 0, 5f), new Vector3(-5.5f, 0, 1f), new Vector3(5.5f, 0, 1f), new Vector3(-5.5f, 0, -2.5f), new Vector3(5.5f, 0, -2.5f), new Vector3(0, 0, -3.5f) };
            gev.puntosCable = new List<Vector3> { new Vector3(-2.5f, 0, 3f), new Vector3(2.5f, 0, -1f), new Vector3(8.5f, 0, 0f), new Vector3(-10f, 0, -2f), new Vector3(0, 0, -6.3f), new Vector3(8.5f, 0, -4f), new Vector3(-2.5f, 0, -4.5f) };
            gev.puntosCarrito = new List<Vector3> { new Vector3(-10.8f, 0, 2.5f), new Vector3(1.8f, 0, -2.6f) };
            var gt = gestores.AddComponent<GestorTickets>();
            gt.portatil = mostr; gt.averiasTicket = tickets;
            gt.camino = new List<Vector3> { new Vector3(8.6f, 0, -6.7f), new Vector3(3.5f, 0, -6.7f) };
            var son = gestores.AddComponent<GestorSonido>();
            son.puntosZumbido = new List<Vector3> { new Vector3(-5.5f, 1, 7f), new Vector3(5.5f, 1, 7f), new Vector3(-5.5f, 1, 3f), new Vector3(5.5f, 1, 3f), new Vector3(-5.5f, 1, -1f), new Vector3(5.5f, 1, -1f) };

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

        static T Mesa<T>(Transform padre, Vector3 pos, Color c, string etiqueta) where T : Estacion
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1f, 0.9f, 1f);
            col.center = new Vector3(0, 0.45f, 0);
            var frente = Frente(pos);
            var modelo = Modelo(typeof(T) == typeof(Dispensador) ? "Estanteria" : "Mesa_Trabajo", go.transform, Vector3.zero,
                Quaternion.LookRotation(-frente).eulerAngles.y);
            if (modelo) Caja(go.transform, new Vector3(0, 0.905f, 0), new Vector3(0.9f, 0.012f, 0.9f), c, "Tapete");
            else
            {
                Caja(go.transform, new Vector3(0, 0.42f, 0), new Vector3(0.96f, 0.84f, 0.96f), new Color(0.18f, 0.19f, 0.23f), "Cuerpo");
                Caja(go.transform, new Vector3(0, 0.865f, 0), new Vector3(1f, 0.07f, 1f), c, "Tablero");
            }
            if (!string.IsNullOrEmpty(etiqueta))
            {
                // rótulo en la cara que da al centro de la sala
                var haciaCentro = -pos; haciaCentro.y = 0;
                var lado = Mathf.Abs(haciaCentro.x) > Mathf.Abs(haciaCentro.z) * 1.5f
                    ? new Vector3(Mathf.Sign(haciaCentro.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(haciaCentro.z == 0 ? -1 : haciaCentro.z));
                var tm = Paleta.Etiqueta(go.transform, etiqueta, new Vector3(0, 0.3f, 0) + lado * 0.52f, 0.045f);
                Object.DestroyImmediate(tm.GetComponent<MirarCamara>());
                tm.transform.rotation = Quaternion.LookRotation(-lado);
            }
            return go.AddComponent<T>();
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

        static void Clima(Transform padre, Vector3 pos, string nombre)
        {
            var s = Equipo(padre, pos, nombre, TipoDispositivo.Climatizacion, 2.2f, new Vector3(1.6f, 2.2f, 0.9f), 0);
            var t = s.transform;
            if (Modelo("Clima_CRAC", t, Vector3.zero) != null) return;
            Caja(t, new Vector3(0, 1.1f, 0.05f), new Vector3(1.56f, 2.2f, 0.78f), new Color(0.82f, 0.84f, 0.86f), "Carcasa");
            for (int i = 0; i < 5; i++)
                Caja(t, new Vector3(0, 0.6f + i * 0.18f, -0.36f), new Vector3(1.3f, 0.05f, 0.04f), new Color(0.55f, 0.58f, 0.62f), "Rejilla");
        }

        static void Disp(Transform padre, Vector3 pos, ObjetoDef def)
        {
            var d = Mesa<Dispensador>(padre, pos, Color.Lerp(def.color, Color.white, 0.2f), def.nombre);
            d.objeto = def;
        }

        static void Proceso(Transform padre, Vector3 pos, string etiqueta, TipoEstacion tipo, ProcesoDef proc, bool manual, Color c)
        {
            var e = Mesa<EstacionProceso>(padre, pos, c, etiqueta);
            e.tipo = tipo; e.manual = manual;
            e.procesos = new List<ProcesoDef> { proc };
        }

        const string ModeloPoxe = Raiz + "/Modelos/Poxe/Poxe.fbx";
        const string TexturaPoxe = Raiz + "/Modelos/Poxe/Poxe_color.png";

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
            cam.fieldOfView = 70; cam.nearClipPlane = 0.05f; cam.farClipPlane = 120;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
            cam.gameObject.AddComponent<AudioListener>();

            var j = go.AddComponent<Jugador>();
            j.ojos = ojos; j.camara = cam;
            var mano = new GameObject("Mano").transform;
            mano.SetParent(ojos, false);
            mano.localPosition = new Vector3(0.32f, -0.38f, 0.75f);
            j.mano = mano;

            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ModeloPoxe);
            if (modelo)
            {
                var poxe = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
                poxe.name = "Poxe (modelo)";
                poxe.transform.SetParent(go.transform, false);
                poxe.transform.localPosition = Vector3.zero;
                poxe.transform.localScale = Vector3.one * 0.85f;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturaPoxe);
                var mat = Mat("Poxe", Color.white);
                mat.mainTexture = tex;
                mat.SetFloat("_Glossiness", 0.35f);
                foreach (var r in poxe.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                var anim = poxe.GetComponent<Animator>();
                if (!anim) anim = poxe.AddComponent<Animator>();
                anim.applyRootMotion = false;
                anim.runtimeAnimatorController = Controlador();
                j.animator = anim;
            }
            else
            {
                Debug.LogWarning("[Taller] No encuentro " + ModeloPoxe + "; uso una cápsula.");
                var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
                cuerpo.transform.SetParent(go.transform, false);
                cuerpo.transform.localPosition = new Vector3(0, 0.85f, 0);
                cuerpo.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
            }
            return go;
        }

        /// <summary>Animator: parado / andar / correr según la velocidad, más el resto de clips sueltos.</summary>
        static RuntimeAnimatorController Controlador()
        {
            const string ruta = Raiz + "/Modelos/Poxe/Poxe.controller";
            AssetDatabase.DeleteAsset(ruta);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ModeloPoxe))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) clips[c.name] = c;

            var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(ruta);
            ctrl.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Trabajando", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var estado = ctrl.CreateBlendTreeInController("Moverse", out var arbol, 0);
            arbol.blendParameter = "Velocidad";
            arbol.useAutomaticThresholds = false;
            if (clips.TryGetValue("Quieto", out var q)) arbol.AddChild(q, 0f);
            if (clips.TryGetValue("Andar", out var a)) arbol.AddChild(a, 3.6f);
            if (clips.TryGetValue("Correr", out var r)) arbol.AddChild(r, 6f);
            sm.defaultState = estado;
            if (clips.TryGetValue("Saludar", out var s))
            {
                var trabajar = sm.AddState("Trabajando");
                trabajar.motion = s;
                var ida = estado.AddTransition(trabajar); ida.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Trabajando"); ida.duration = 0.15f; ida.hasExitTime = false;
                var vuelta = trabajar.AddTransition(estado); vuelta.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Trabajando"); vuelta.duration = 0.2f; vuelta.hasExitTime = false;
            }
            AssetDatabase.SaveAssets();
            if (clips.Count == 0) Debug.LogWarning("[Taller] El modelo de Poxe no trae animaciones.");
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
            var d = new DatosTecho();
            var t = new GameObject("Techo").transform;
            var techoModelo = Modelo("Sala_Techo", t, Vector3.zero);
            if (techoModelo) foreach (var r in techoModelo.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            else
            {
                var losa = Caja(t, new Vector3(0, 3.25f, 0), new Vector3(AnchoX * 2 + 1.4f, 0.1f, FondoZ * 2 + 1.4f), new Color(0.16f, 0.17f, 0.2f), "Losa");
                losa.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var mPanel = Mat("Panel techo", new Color(0.95f, 0.97f, 1f));
            mPanel.EnableKeyword("_EMISSION");
            mPanel.SetColor("_EmissionColor", new Color(0.9f, 0.95f, 1f) * 1.3f);
            mPanel.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            for (float x = -12; x <= 12; x += 4)
                for (float z = -7; z <= 8; z += 3)
                {
                    var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(p.GetComponent<Collider>());
                    p.name = "Panel de luz"; p.transform.SetParent(t, false);
                    p.transform.localPosition = new Vector3(x, 3.18f, z); p.transform.localScale = new Vector3(1.2f, 0.03f, 0.6f);
                    var r = p.GetComponent<Renderer>(); r.sharedMaterial = mPanel; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    d.paneles.Add(r);
                }
            foreach (var z in techoModelo ? new float[0] : new[] { -2.2f, 5.8f })
            {
                var c = Caja(t, new Vector3(0, 2.95f, z), new Vector3(AnchoX * 2, 0.35f, 0.5f), new Color(0.5f, 0.52f, 0.56f), "Conducto de aire");
                c.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var p in new[] { new Vector3(-8, 2.9f, -4), new Vector3(8, 2.9f, -4), new Vector3(-8, 2.9f, 5), new Vector3(8, 2.9f, 5), new Vector3(0, 2.9f, 1) })
            {
                Caja(t, p + Vector3.up * 0.12f, new Vector3(0.3f, 0.1f, 0.15f), new Color(0.8f, 0.1f, 0.1f), "Luz de emergencia");
                var l = new GameObject("Luz emergencia").AddComponent<Light>();
                l.transform.SetParent(t, false); l.transform.localPosition = p;
                l.type = LightType.Point; l.color = new Color(1f, 0.25f, 0.2f); l.range = 9f; l.intensity = 1.6f; l.shadows = LightShadows.None;
                l.enabled = false;
                d.emergencia.Add(l);
            }
            return d;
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
            if (!asset) return null;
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
            if (!materialesEscenario.TryGetValue(nombre, out var d)) d = (new Color(0.5f, 0.5f, 0.52f), null, 0f, 0.4f, false);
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
