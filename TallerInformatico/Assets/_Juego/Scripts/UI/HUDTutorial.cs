using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El nivel del tutorial en pantalla: arriba a la derecha, donde en un turno van el reloj y los puntos, el paso de ahora con un dibujo
    /// animado hecho con las mismas fotos, teclas y aros de la partida. También su final y su tarjeta en la lista de turnos.
    /// </summary>
    public partial class HUD
    {
        /// <summary>Título y explicación de cada paso, con las teclas que tenga puestas el jugador.</summary>
        static (string titulo, string texto) TextoPaso(Tutorial.Paso p, Servidor equipo)
        {
            string coger = Tecla1(Teclas.Accion.Coger), reparar = Tecla1(Teclas.Accion.Reparar);
            switch (p)
            {
                case Tutorial.Paso.Moverse: return ("Muévete", $"Da una vuelta. La rueda del ratón acerca la cámara y con {Tecla1(Teclas.Accion.Vista)} cambias de vista.");
                case Tutorial.Paso.Ver: return ("Algo se rompe", "Acércate. El cartel enseña lo que pide el equipo y el aro, el tiempo que le queda.");
                case Tutorial.Paso.Coger: return ("Coge la pieza", $"Sigue la luz hasta el almacén y cógela con {coger}. También sale en el minimapa.");
                case Tutorial.Paso.Reparar: return ("Métela y repara", $"Ponla en el equipo con {coger}. Luego mantén {reparar}, o el clic izquierdo, hasta que se cierre el aro.");
                case Tutorial.Paso.Tirar: return ("Tira la rota", $"Te quedas con la pieza vieja en la mano. Tírala con {coger} en la papelera verde de reciclaje.");
                case Tutorial.Paso.Preparar: return ("Prepara un USB", "Este tiene un virus. Deja un USB vacío en la mesa de grabar, espera a que acabe y recógelo.");
                case Tutorial.Paso.Limpiar: return ("Limpia el virus", $"Con el USB en la mano, mantén {reparar} delante del equipo. No se gasta: te sirve para otros virus.");
                case Tutorial.Paso.Fuego:
                    return !equipo || equipo.EnLlamas ? ("¡Fuego!", $"Coge un extintor y mantén {reparar} delante de las llamas hasta apagarlas.")
                        : ("Ahora, repáralo", $"El fuego lo ha dejado averiado. Mantén {reparar} otra vez en el equipo.");
                case Tutorial.Paso.Bailar: return ("¡Todo funciona!", $"Celébralo: mantén {Tecla1(Teclas.Accion.Bailes)}, señala un baile con el ratón y suelta.");
                default: return ("¡Hecho!", "Echa una mano a los demás mientras acaban.");
            }
        }
        static string Tecla1(Teclas.Accion a) => Teclas.Nombre(Teclas.Tecla(0, a));

        GUIStyle tituloLeccionSt, textoLeccionSt, teclaChicaSt, rotuloLeccionSt, pieTeclaSt, cuentaPasoSt;
        void EstilosLeccion()
        {
            EstilosMenu(); EstilosTeclas();
            if (tituloLeccionSt != null) return;
            tituloLeccionSt = Tema.Texto(25, Tema.Tinta, true, TextAnchor.MiddleLeft);
            textoLeccionSt = Tema.Texto(18, Tema.Hex(0xD3DEDF), false, TextAnchor.UpperLeft, true);
            teclaChicaSt = Tema.Texto(17, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            rotuloLeccionSt = Tema.Texto(15, Tema.Apagado, true, TextAnchor.MiddleCenter);
            pieTeclaSt = Tema.Texto(17, Tema.Apagado, false, TextAnchor.MiddleLeft);
            cuentaPasoSt = Tema.Texto(18, Tema.Apagado, true, TextAnchor.MiddleRight);
        }

        // ------------------------------------------------------------------ el paso de ahora
        const float AnchoPaso = 446;
        void PanelTutorial(GestorPartida gp, float W)
        {
            var tut = Tutorial.Instancia; var yo = tut ? tut.Yo : null;
            if (yo == null) return;
            EstilosLeccion();
            bool listo = yo.paso == Tutorial.Paso.Listo;
            float hace = Time.time - yo.desde, x = W - AnchoPaso - 20, an = AnchoPaso - 44;
            var r = new Rect(x, 14, AnchoPaso, listo ? 206 + 38 * tut.Alumnos.Count : 436);
            Tema.Placa(r, Tema.Panel, true);
            if (hace < 0.9f) Tema.Marco(r, Color.clear, Tema.ConAlfa(Tema.Acento, 1 - hace / 0.9f));   // paso nuevo
            x += 22;
            Tema.Etiqueta(new Rect(x, r.y + 14, 132, 28), Idioma.T("TUTORIAL"), etiquetaSt, Tema.Acento);
            GUI.Label(new Rect(x, r.y + 14, an, 28), listo ? $"{Tutorial.Pasos} / {Tutorial.Pasos}" : $"{(int)yo.paso + 1} / {Tutorial.Pasos}", cuentaPasoSt);
            var (titulo, texto) = TextoPaso(yo.paso, tut.Equipo);
            Etiq(new Rect(x, r.y + 48, an, 38), titulo, tituloLeccionSt);
            if (listo) { EsperaTutorial(tut, x, r.y + 88, an); PieTutorial(x, r.yMax - 48, an, Red.EsCliente ? null : "Terminar ya", -1); return; }
            var d = new Rect(x, r.y + 90, an, 184);
            Tema.Ranura(d, Tema.Hex(0x0E2630));
            DibujoPaso(yo.paso, tut.Equipo, new Rect(d.x + 4, d.y + 4, d.width - 8, d.height - 8), hace);
            Etiq(new Rect(x, d.yMax + 10, an, 98), texto, textoLeccionSt);
            PieTutorial(x, r.yMax - 48, an, "Saltar paso", (int)yo.paso);
        }

        /// <summary>La tecla de saltar y, a la derecha, un piloto por paso.</summary>
        void PieTutorial(float x, float y, float an, string saltar, int paso)
        {
            if (saltar != null)
            {
                Tema.Tecla(new Rect(x, y, 36, 34), false);
                GUI.Label(new Rect(x, y - 2, 36, 32), Teclas.Nombre(Tutorial.TeclaSaltar), teclaChicaSt);
                Etiq(new Rect(x + 46, y, 180, 34), saltar, pieTeclaSt);
            }
            if (paso < 0) return;
            float cx = x + an - (Tutorial.Pasos - 1) * 17 - 30;
            for (int i = 0; i < Tutorial.Pasos; i++)
            {
                bool este = i == paso;
                Tema.Caja(new Rect(cx, y + 12, este ? 30 : 11, 11), i < paso ? Tema.Ok : este ? Tema.Acento : Tema.Linea, 5.5f);
                cx += este ? 36 : 17;
            }
        }

        /// <summary>En el multijugador, por dónde va cada uno.</summary>
        void EsperaTutorial(Tutorial tut, float x, float y, float an)
        {
            Etiq(new Rect(x, y, an, 28), "Echa una mano a los demás mientras acaban.", textoLeccionSt); y += 40;
            foreach (var a in tut.Alumnos)
            {
                if (a.quienes.Count == 0 || !a.quienes[0]) continue;
                var j = a.quienes[0]; bool ya = a.paso == Tutorial.Paso.Listo;
                Tema.Caja(new Rect(x, y + 9, 14, 14), ColorJugador.De(j), 7);
                Etiq(new Rect(x + 24, y, 200, 32), j.red ? j.red.NombreMostrado : "Tú", normal);
                Barra(new Rect(x + 232, y + 11, an - 270, 10), (float)a.paso / Tutorial.Pasos, ya ? Tema.Ok : Tema.Info);
                if (ya) Tema.Icono(new Rect(x + an - 26, y + 4, 24, 24), "hecho", Tema.Ok);
                y += 38;
            }
        }

        // ------------------------------------------------------------------ el final
        void FinTutorial(GestorPartida gp, float W, float H)
        {
            EstilosLeccion();
            CajaLisa(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.35f));
            var p = new Rect(60, H / 2 - 344, 560, 688);
            Tema.Placa(p, Tema.Panel, true);
            float x = p.x + 40, an = p.width - 80, y = p.y + 30;
            Etiq(new Rect(x, y, an, 50), "¡Tutorial completado!", finSt); y += 66;
            Etiq(new Rect(x, y, an, 34), "Y si se complica…", tituloLeccionSt); y += 42;
            var d = new Rect(x, y, an, 218);
            Tema.Ranura(d, Tema.Hex(0x0E2630));
            Lienzo(new Rect(d.x + 4, d.y + 4, d.width - 8, d.height - 8), DibujoApuros, Time.unscaledTime); y += 230;
            Etiq(new Rect(x, y, an, 78), "Cada apuro tiene su arreglo. Reparar da puntos y, con ellos, estrellas y dinero. Si el uptime llega a cero, toca pasar por Recursos Rumanos.", textoLeccionSt); y += 92;
            if (Red.EsCliente) { Etiq(new Rect(x, y, an, 130), "Esperando a que el anfitrión elija qué hacer...", centroNormal); return; }
            if (gp.niveles.Count > 0 && Boton(new Rect(x, y, an, 66), $"Empezar: {gp.niveles[0].nombre}", botonGrande, "jugar")) gp.Empezar(0); y += 76;
            float medio = an / 2 - 5;
            if (Boton(new Rect(x, y, medio, 56), "Repetir (R)", null, "repetir")) gp.Repetir();
            if (Boton(new Rect(x + medio + 10, y, medio, 56), Red.Activa ? "A la sala (M)" : "Al menú (M)", null, "casa")) gp.Menu();
        }

        // ------------------------------------------------------------------ dónde se elige
        /// <summary>Su tarjeta en la lista de turnos: la primera, pero sin número ni estrellas.</summary>
        void TarjetaTutorial(GestorPartida gp, Rect r)
        {
            EstilosLeccion();
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); gp.ElegirNivel(GestorPartida.IndiceTutorial); }
            bool encima = r.Contains(Event.current.mousePosition);
            Tema.Placa(r, encima ? Tema.PanelAlto : Tema.Panel); if (encima) Tema.Marco(r, Color.clear, Tema.Acento);
            var h = new Rect(r.x + 14, r.y + 12, 60, r.height - 24);
            Tema.Ranura(h); Tema.Icono(new Rect(h.center.x - 20, h.center.y - 20, 40, 40), "ayuda", Tema.Acento);
            var n = GestorPartida.NivelTutorial;
            Etiq(new Rect(r.x + 90, r.y + 7, 200, 34), n.nombre, titulo);
            float at = titulo.CalcSize(new GUIContent(Idioma.T(n.nombre))).x;
            Tema.Etiqueta(new Rect(r.x + 104 + at, r.y + 12, 116, 25), Idioma.T("OPCIONAL"), etiquetaSt, Tema.Crema);
            Etiq(new Rect(r.x + 90, r.y + 43, 490, 30), n.descripcion, pequeno);
            if (!Opciones.TutorialHecho) Tema.Insignia(new Vector2(r.x + 4, r.y + 4), 30, "estrella", Tema.Acento);   // aún no lo ha hecho
            GUI.Box(new Rect(r.x + 600, r.y + 13, 180, r.height - 26), Idioma.T("Jugar"), encima ? botonGrande : boton);
        }

        // ------------------------------------------------------------------ los dibujos
        readonly Dictionary<string, ObjetoDef> piezaLeccion = new Dictionary<string, ObjetoDef>();
        ObjetoDef PiezaDe(string nombre)
        {
            if (piezaLeccion.TryGetValue(nombre, out var d) && d) return d;
            var gp = GestorPartida.Instancia;
            if (gp) foreach (var o in gp.catalogoObjetos) if (o && o.nombre == nombre) return piezaLeccion[nombre] = o;
            return null;
        }

        static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        /// <summary>De 0 a 1 entre dos momentos.</summary>
        static float Entre(float t, float a, float b) => Suave((t - a) / (b - a));

        /// <summary>El dibujo animado del paso.</summary>
        void DibujoPaso(Tutorial.Paso p, Servidor equipo, Rect r, float t)
        {
            switch (p)
            {
                case Tutorial.Paso.Moverse: Lienzo(r, DibujoMoverse, t); break;
                case Tutorial.Paso.Ver: Lienzo(r, DibujoAveria, t); break;
                case Tutorial.Paso.Coger: Lienzo(r, DibujoAlmacen, t); break;
                case Tutorial.Paso.Reparar: Lienzo(r, DibujoReparar, t); break;
                case Tutorial.Paso.Tirar: Lienzo(r, DibujoReciclar, t); break;
                case Tutorial.Paso.Preparar: Lienzo(r, DibujoPreparar, t); break;
                case Tutorial.Paso.Limpiar: Lienzo(r, DibujoLimpiar, t); break;
                case Tutorial.Paso.Fuego: if (!equipo || equipo.EnLlamas) Lienzo(r, DibujoFuego, t); else Lienzo(r, DibujoRematar, t); break;
                case Tutorial.Paso.Bailar: Lienzo(r, DibujoBailar, t); break;
            }
        }

        /// <summary>Un lienzo de 406 × 176 que se ajusta al hueco.</summary>
        static void Lienzo(Rect r, System.Action<float> dibujo, float t)
        {
            if (Event.current.type != EventType.Repaint) return;
            const float an = 406, al = 176;
            float k = Mathf.Min(r.width / an, r.height / al);
            var antes = GUI.matrix;
            GUI.matrix = antes * Matrix4x4.TRS(new Vector3(r.center.x - an * k / 2, r.center.y - al * k / 2), Quaternion.identity, new Vector3(k, k, 1));
            dibujo(t);
            GUI.matrix = antes;
        }

        // Un armario con un equipo en rojo y su cartel: el aro se vacía y cambia de color, como en la partida
        void DibujoAveria(float t)
        {
            float queda = 1 - Mathf.Repeat(t / 7f, 1f) * 1.08f;
            bool caido = queda <= 0, luce = Mathf.Repeat(t * (queda < 0.25f ? 4f : 2f), 1f) < 0.55f;
            Color c = queda < 0.25f ? Tema.Peligro : queda < 0.55f ? Tema.Acento : Tema.Ok;
            Tema.Carril(new Rect(26, 6, 14, 164)); Tema.Carril(new Rect(186, 6, 14, 164));
            for (int i = 0; i < 4; i++)
            {
                bool este = i == 1;
                EquipoLeccion(new Rect(42 + (este && luce && !caido ? Mathf.Sin(t * 50) * 0.7f : 0), 10 + i * 40, 142, 34), !este ? Tema.Ok : luce ? Tema.Peligro : Tema.Hex(0x4A1D19), este && caido);
            }
            for (int i = 0; i < 5; i++) Tema.Caja(new Rect(206 + i * 10, 65 + i * 4, 5, 5), Tema.ConAlfa(c, 0.8f), 2.5f);
            var p = new Vector2(316, 88);
            AroLeccion(p, 62, queda, c);
            Tema.Disco(p, 100, PiezaDe("RAM"), Tema.Hex(0x12303C), 1);
            if (caido) Tema.Insignia(p + new Vector2(38, 34), 40, "aviso", Tema.Peligro);
        }

        // La estantería del almacén: se coge la RAM y la tecla se hunde
        void DibujoAlmacen(float t)
        {
            float c = Mathf.Repeat(t, 3.4f), sube = Entre(c, 0.7f, 1.3f) * (1 - Entre(c, 2.7f, 3.1f));
            for (int i = 0; i < 2; i++) Tema.Placa(new Rect(30 + i * 208, 14, 12, 150), Tema.Hex(0x4C6672));
            Tema.Placa(new Rect(22, 122, 236, 14), Tema.Hex(0x5F7D8A));
            string[] cosas = { "Ventilador", "RAM", "Fuente" };
            for (int i = 0; i < 3; i++)
            {
                float y = i == 1 ? 58 - 34 * sube : 58;
                if (i == 1) Tema.Caja(new Rect(104, 60, 72, 62), Tema.ConAlfa(Tema.Acento, 0.13f), 6);
                Tema.Foto(new Rect(44 + i * 64, y, 66, 66), PiezaDe(cosas[i]), i == 1 ? 1 : 0.5f);
            }
            if (sube > 0) Tema.Icono(new Rect(122, 74 - 14 * sube, 36, 36), "mano", Tema.ConAlfa(Tema.Tinta, sube));
            PistaLeccion(new Vector2(334, 40), Teclas.Accion.Coger, false, c > 0.6f && c < 0.9f, -1, "mano", PiezaDe("RAM"));
        }

        // Entra la pieza, se mantiene la tecla y el aro se cierra en azul
        void DibujoReparar(float t)
        {
            float c = Mathf.Repeat(t, 5.4f), entra = Entre(c, 0.5f, 1.2f), hecho = Mathf.Clamp01((c - 1.7f) / 2.3f);
            bool listo = c > 4.05f;
            EquipoLeccion(new Rect(28, 118, 230, 46), listo ? Tema.Ok : Mathf.Repeat(t * 2, 1f) < 0.55f ? Tema.Peligro : Tema.Hex(0x4A1D19));
            var p = new Vector2(143, 60);
            AroLeccion(p, 46, listo ? 1 : c < 1.7f ? 0.62f : hecho, listo ? Tema.Ok : c < 1.7f ? Tema.Acento : Tema.Info);
            if (c < 1.35f) Tema.Disco(p, 74, PiezaDe("RAM"), Tema.Hex(0x12303C), 1); else Tema.Disco(p, 74, listo ? IconoDe.Dibujo("hecho", Tema.Ok) : "llave", Tema.Hex(0x12303C), 1);
            if (entra < 1 && c > 0.15f) Tema.Foto(new Rect(12 + 101 * entra, 104 + 6 * entra, 60, 60), PiezaDe("RAM"), 1 - Entre(entra, 0.75f, 1f));
            var q = new Vector2(334, 40);
            if (c < 1.35f) PistaLeccion(q, Teclas.Accion.Coger, false, c > 0.4f && c < 0.8f, -1, "meter", PiezaDe("RAM"));
            else PistaLeccion(q, Teclas.Accion.Reparar, true, c > 1.6f && !listo, hecho, "llave");
        }

        // Ya sin llamas: lo mismo, pero sin pieza
        void DibujoRematar(float t) => DibujoReparar(1.4f + Mathf.Repeat(t, 3.8f));

        // La rota, a la papelera
        void DibujoReciclar(float t)
        {
            float c = Mathf.Repeat(t, 2.8f), v = Entre(c, 0.6f, 1.5f), bote = Entre(c, 1.45f, 1.6f) * (1 - Entre(c, 1.6f, 1.9f));
            Vector2 a = new Vector2(58, 108), b = new Vector2(214, 96);
            Vector2 En(float x) => Vector2.Lerp(a, b, x) - new Vector2(0, Mathf.Sin(x * Mathf.PI) * 58);
            for (int i = 1; i < 10; i++) { var q = En(i / 10f); Tema.Caja(new Rect(q.x - 2.5f, q.y - 2.5f, 5, 5), Tema.ConAlfa(Tema.Apagado, i / 10f < v ? 0.15f : 0.5f), 2.5f); }
            Tema.Disco(b + new Vector2(0, 8), 92 + 8 * bote, IconoDe.Dibujo("reciclar", Tema.Ok), Tema.Ok, 4);
            Tema.Icono(new Rect(a.x - 20, a.y + 20, 40, 40), "mano", Tema.Tinta);
            if (v < 1) { var q = En(v); float l = 70 - 26 * v; Tema.Foto(new Rect(q.x - l / 2, q.y - l / 2, l, l), PiezaDe("RAM rota"), 1 - Entre(v, 0.85f, 1f)); }
            PistaLeccion(new Vector2(334, 40), Teclas.Accion.Coger, false, c > 0.45f && c < 0.8f, -1, "reciclar");
        }

        // El USB vacío entra en la mesa, se graba solo y sale el bueno
        void DibujoPreparar(float t)
        {
            float c = Mathf.Repeat(t, 5.6f), entra = Entre(c, 0.5f, 1.1f), f = Mathf.Clamp01((c - 1.2f) / 2.4f), sale = Entre(c, 3.7f, 3.95f), pop = sale * (1 - Entre(c, 3.95f, 4.3f));
            Tema.Placa(new Rect(24, 132, 240, 14), Tema.Hex(0x5F7D8A));
            for (int i = 0; i < 2; i++) Tema.Placa(new Rect(40 + i * 196, 146, 12, 24), Tema.Hex(0x4C6672));
            var maquina = new Rect(92, 82, 104, 50);
            Tema.Placa(maquina, Tema.Hex(0x31464F));
            Tema.Ranura(new Rect(maquina.x + 12, maquina.y + 10, 58, 22), Tema.Hex(0x0A1B23));
            Barra(new Rect(maquina.x + 16, maquina.y + 17, 50, 8), f, f >= 1 ? Tema.Ok : Tema.Info);
            Tema.Caja(new Rect(maquina.xMax - 20, maquina.y + 17, 8, 8), sale > 0 ? Tema.Ok : f > 0 && Mathf.Repeat(t * 5, 1) < 0.5f ? Tema.Info : Tema.Linea, 4);
            var p = new Vector2(144, 44);
            AroLeccion(p, 32, sale > 0 ? 1 : f, sale > 0 ? Tema.Ok : Tema.Info);
            Tema.Disco(p, 52 + 8 * pop, PiezaDe("USB de seguridad"), Tema.Hex(0x12303C), 1, 0.4f + 0.6f * sale);
            if (entra < 1) Tema.Foto(new Rect(18 + 92 * entra, 74 - 26 * Mathf.Sin(entra * Mathf.PI) + 10 * entra, 58, 58), PiezaDe("USB vacío"), 1 - Entre(entra, 0.8f, 1f));
            var q = new Vector2(334, 40);
            if (c < 1.2f) PistaLeccion(q, Teclas.Accion.Coger, false, c > 0.4f && c < 0.8f, -1, "meter", PiezaDe("USB vacío"));
            else if (sale < 0.5f) { Tema.Icono(new Rect(q.x - 26, q.y + 22, 52, 52), "reloj", Tema.Apagado); }
            else PistaLeccion(q, Teclas.Accion.Coger, false, c > 4.5f && c < 4.9f, -1, "mano", PiezaDe("USB de seguridad"));
        }

        // Con la herramienta en la mano se mantiene la tecla: no se gasta
        void DibujoLimpiar(float t)
        {
            float c = Mathf.Repeat(t, 4.6f), hecho = Mathf.Clamp01((c - 0.8f) / 2.6f), tiembla = c > 0.8f && hecho < 1 ? Mathf.Sin(t * 30) * 1.2f : 0;
            bool listo = c > 3.45f;
            EquipoLeccion(new Rect(28, 118, 230, 46), listo ? Tema.Ok : Mathf.Repeat(t * 2, 1f) < 0.55f ? Tema.Peligro : Tema.Hex(0x4A1D19));
            var p = new Vector2(176, 60);
            AroLeccion(p, 46, listo ? 1 : c < 0.8f ? 0.7f : hecho, listo ? Tema.Ok : c < 0.8f ? Tema.Ok : Tema.Info);
            Tema.Disco(p, 74, listo ? IconoDe.Dibujo("hecho", Tema.Ok) : IconoDe.Dibujo("hackear", Tema.Peligro), Tema.Hex(0x12303C), 1);
            Tema.Foto(new Rect(34 + tiembla, 38, 72, 72), PiezaDe("USB de seguridad"));
            Tema.Icono(new Rect(52 + tiembla, 92, 34, 34), "mano", Tema.Tinta);
            PistaLeccion(new Vector2(334, 40), Teclas.Accion.Reparar, true, c > 0.7f && !listo, hecho, PiezaDe("USB de seguridad"));
        }

        // Espuma del extintor a las llamas, que van bajando
        void DibujoFuego(float t)
        {
            float c = Mathf.Repeat(t, 4.6f), hecho = Mathf.Clamp01((c - 0.8f) / 2.4f), arde = 1 - Entre(hecho, 0.55f, 1f);
            bool rocia = c > 0.7f && c < 3.3f;
            EquipoLeccion(new Rect(120, 118, 150, 46), arde > 0 ? Tema.Peligro : Tema.Acento, arde > 0);
            for (int i = 0; i < 3; i++)
            {
                float a = (62 + 14 * Mathf.Sin(t * 9 + i * 2.1f)) * arde * (i == 1 ? 1.15f : 0.85f);
                if (a > 8) Tema.Icono(new Rect(156 + i * 40 - a / 2, 122 - a, a, a), "llama", Tema.Hex(i == 1 ? 0xFFB03A : 0xFF7A24));
            }
            if (rocia)
                for (int i = 0; i < 14; i++)
                {
                    float k = Mathf.Repeat(t * 1.7f + i / 14f, 1f), g = 5 + 11 * k;
                    Tema.Caja(new Rect(88 + 104 * k - g / 2, 80 + 24 * k + Mathf.Sin(i * 5.3f) * 20 * k - g / 2, g, g), Tema.ConAlfa(Color.white, 0.75f * (1 - k)), g / 2);
                }
            Tema.Foto(new Rect(18, 62, 84, 84), PiezaDe("Extintor"));
            PistaLeccion(new Vector2(334, 40), Teclas.Accion.Reparar, true, rocia, hecho, IconoDe.Dibujo("llama", Tema.Hex(0xFF8A2A)), PiezaDe("Extintor"));
        }

        // Las teclas de andar, la que toca hundida, y uno que da la vuelta a la mesa
        void DibujoMoverse(float t)
        {
            var teclas = new[] { Teclas.Accion.Arriba, Teclas.Accion.Derecha, Teclas.Accion.Abajo, Teclas.Accion.Izquierda };
            var sitio = new[] { new Vector2(77, 34), new Vector2(128, 86), new Vector2(77, 86), new Vector2(26, 86) };
            float c = Mathf.Repeat(t / 1.1f, 4f); int cual = (int)c; float k = Suave(Mathf.Clamp01((c - cual) * 1.25f));
            for (int i = 0; i < 4; i++)
            {
                float baja = i == cual ? 3 : 0;
                var r = new Rect(sitio[i].x, sitio[i].y + baja, 46, 46 - baja);
                if (i == cual) Tema.Caja(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Tema.ConAlfa(Tema.Acento, 0.7f), 7);
                Tema.Tecla(r, false);
                string n = Tecla1(teclas[i]);
                GUI.Label(new Rect(r.x, r.y - 2, r.width, r.height - 2), n, n.Length < 3 ? teclaSt : teclaChicaSt);
            }
            var suelo = new Rect(206, 10, 150, 156);
            Tema.Ranura(suelo, Tema.Hex(0x17353F));
            Tema.Placa(new Rect(suelo.center.x - 25, suelo.center.y - 27, 50, 54), Tema.Hex(0x4C6672));
            var esquinas = new[] { new Vector2(232, 140), new Vector2(232, 36), new Vector2(330, 36), new Vector2(330, 140) };
            for (int i = 0; i < 4; i++) for (int n = 1; n < 6; n++) { var q = Vector2.Lerp(esquinas[i], esquinas[(i + 1) % 4], n / 6f); Tema.Caja(new Rect(q.x - 2, q.y - 2, 4, 4), Tema.ConAlfa(Tema.Apagado, 0.35f), 2); }
            var p = Vector2.Lerp(esquinas[cual], esquinas[(cual + 1) % 4], k) - new Vector2(0, Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3)) * 5);
            Tema.Disco(p, 38, "persona", Tema.Acento, 3);
            Tema.Icono(new Rect(366, 66, 34, 34), "raton", Tema.Tinta);
            for (int s = -1; s <= 1; s += 2) Tema.Girar(s * 90, new Vector2(383, 83 + s * 34 + s * 3 * Mathf.Sin(t * 5)));
        }

        // La ruleta: se mantiene la tecla, se señala uno y a bailar
        void DibujoBailar(float t)
        {
            float c = Mathf.Repeat(t, 4.4f), abre = Entre(c, 0.3f, 0.6f) * (1 - Entre(c, 1.9f, 2.1f)); int n = 8, cual = Mathf.Min(3, (int)(Mathf.Max(0, c - 0.6f) / 0.32f));
            bool baila = c > 2.1f; var o = new Vector2(136, 88);
            for (int i = 0; i < n && abre > 0.02f; i++)
            {
                float a = i * Mathf.PI * 2 / n; bool este = i == cual;
                var p = o + new Vector2(Mathf.Sin(a) * 92, -Mathf.Cos(a) * 66) * abre;
                var r = new Rect(p.x - 25, p.y - 13, 50, 26);
                Tema.Caja(r, Tema.ConAlfa(este ? Tema.Acento : Tema.Linea, abre), 6);
                Tema.Icono(new Rect(p.x - 9, p.y - 9, 18, 18), "nota", Tema.ConAlfa(este ? Tema.TintaOscura : Tema.Apagado, abre));
            }
            float bote = baila ? Mathf.Abs(Mathf.Sin(t * 7.5f)) : 0;
            var antes = GUI.matrix;
            Tema.Girar(baila ? Mathf.Sin(t * 7.5f) * 13 : 0, o);
            Tema.Disco(o - new Vector2(0, bote * 12), baila ? 84 : 58, "persona", Tema.Acento, 4);
            GUI.matrix = antes;
            for (int i = 0; i < 4 && baila; i++)
            {
                float k = Mathf.Repeat(t * 0.7f + i * 0.25f, 1f), l = 26 + 8 * (i % 2);
                Tema.Icono(new Rect(o.x + (i % 2 == 0 ? -1 : 1) * (58 + 26 * k + 8 * (i / 2)) - l / 2, o.y + 30 - 96 * k + Mathf.Sin(t * 4 + i) * 5, l, l), "nota", Tema.ConAlfa(i % 2 == 0 ? Tema.Acento : Tema.Info, Mathf.Sin(k * Mathf.PI)));
            }
            PistaLeccion(new Vector2(334, 40), Teclas.Accion.Bailes, false, c > 0.2f && c < 1.95f, -1, "nota");
        }

        // Lo que puede pasar y con qué se arregla; se van encendiendo por turnos
        void DibujoApuros(float t)
        {
            int cual = Mathf.FloorToInt(t / 1.8f) % 4;
            Apuro(0, cual, IconoDe.Dibujo("llama", Tema.Hex(0xFF8A2A)), PiezaDe("Extintor"), "Fuego");
            Apuro(1, cual, IconoDe.Dibujo("tienda", Tema.Peligro), IconoDe.Dibujo("furgoneta", Tema.Tinta), "Sin piezas");
            Apuro(2, cual, IconoDe.Dibujo("rayo", Tema.Hex(0x5B6F77)), IconoDe.Dibujo("rayo", Tema.Acento), "Apagón");
            Apuro(3, cual, IconoDe.Dibujo("escalera", Tema.Peligro), PiezaDe("Escalera"), "Está en alto");
        }
        void Apuro(int i, int cual, IconoDe.Cosa malo, IconoDe.Cosa bueno, string nombre)
        {
            float x = 4 + i % 2 * 202, y = i / 2 * 88; bool este = i == cual;
            if (este) Tema.Caja(new Rect(x + 2, y + 2, 194, 84), Tema.ConAlfa(Tema.Acento, 0.1f), 6);
            Tema.Disco(new Vector2(x + 46, y + 34), 54, malo, este ? Tema.Peligro : Tema.Linea, 3);
            Tema.Icono(new Rect(x + 87, y + 23, 22, 22), "flecha", este ? Tema.Acento : Tema.Linea);
            Tema.Disco(new Vector2(x + 150, y + 34), este ? 58 : 54, bueno, este ? Tema.Ok : Tema.Linea, 3);
            Etiq(new Rect(x, y + 63, 198, 22), nombre, rotuloLeccionSt);
        }

        // ------------------------------------------------------------------ piezas de los dibujos
        /// <summary>El frontal de un servidor: rejilla y dos pilotos.</summary>
        static void EquipoLeccion(Rect r, Color led, bool apagado = false)
        {
            Tema.Placa(r, apagado ? Tema.Hex(0x1C2A31) : Tema.Hex(0x31464F));
            for (float x = r.x + 12; x < r.xMax - 48; x += 9) Tema.Caja(new Rect(x, r.y + 8, 5, r.height - 16), Tema.Hex(0x0B161B), 1.5f);
            float y = r.center.y - 4;
            Tema.Caja(new Rect(r.xMax - 36, y, 8, 8), led, 4);
            Tema.Caja(new Rect(r.xMax - 22, y, 8, 8), Tema.ConAlfa(led, 0.35f), 4);
        }

        /// <summary>El aro de los carteles: encendido hasta donde llega f, en el sentido del reloj.</summary>
        static void AroLeccion(Vector2 c, float radio, float f, Color color)
        {
            const float g = 9;
            float d = radio * 2 + g;
            GUI.DrawTexture(new Rect(c.x - d / 2, c.y - d / 2, d, d), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tema.Hex(0x05090B, 0.75f), g, d / 2);
            int n = Mathf.CeilToInt(radio * 1.15f), luz = Mathf.CeilToInt(Mathf.Clamp01(f) * n);
            for (int i = 0; i < luz; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                Tema.Caja(new Rect(c.x + Mathf.Sin(a) * radio - g / 2, c.y - Mathf.Cos(a) * radio - g / 2, g, g), color, g / 2);
            }
        }

        /// <summary>La pista de la partida en dos pisos: la tecla (y el clic) y, debajo, lo que hace. mantenida = lo que se lleva hecho, o -1.</summary>
        void PistaLeccion(Vector2 p, Teclas.Accion a, bool raton, bool pulsada, float mantenida, IconoDe.Cosa que, ObjetoDef con = null)
        {
            string t = Tecla1(a);
            float baja = pulsada ? 3 : 0, at = Mathf.Min(Mathf.Max(48, teclaSt.CalcSize(new GUIContent(t)).x + 22), raton ? 82 : 124), total = at + (raton ? 48 : 0), x = p.x - total / 2, y = p.y + baja;
            Tema.Tecla(new Rect(x, y, at, 46 - baja), false);
            GUI.Label(new Rect(x, y - 2, at, 44 - baja), t, at < 82 ? teclaSt : teclaChicaSt);
            if (raton)
            {
                Tema.Tecla(new Rect(x + at + 4, y, 44, 46 - baja), false);
                Tema.Icono(new Rect(x + at + 12, y + 7, 28, 28), "raton", Tema.TintaOscura);
            }
            if (mantenida >= 0)
            {
                Tema.Caja(new Rect(x, p.y + 52, total, 8), Tema.Fondo, 4);
                Tema.Caja(new Rect(x + 1.5f, p.y + 53.5f, (total - 3) * Mathf.Clamp01(mantenida), 5), Tema.Info, 2.5f);
            }
            float w = 36 + (con ? 56 : 0); x = p.x - w / 2; y = p.y + (mantenida >= 0 ? 72 : 66);
            Tema.Icono(new Rect(x, y, 36, 36), que.icono, que.color);
            if (con) Tema.Foto(new Rect(x + 42, y - 8, 52, 52), con);
        }
    }
}
