using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>El Prop Hunt en pantalla: quién soy, cuánto queda y cuántos faltan; su final y su tarjeta en la lista de turnos.</summary>
    public partial class HUD
    {
        static string PapelDe(PropHunt.Quien q) => q == null ? "" : !q.cazador ? "Te escondes" : q.pillado ? "Pillado: ahora cazas" : "Cazas";

        /// <summary>Mientras los demás se esconden, el cazador no ve la sala.</summary>
        void VendaPropHunt(float W, float H)
        {
            var ph = PropHunt.Instancia; var yo = ph.Yo;
            if (yo == null || !yo.cazador || !PropHunt.Escondiendose) return;
            EstilosContrarreloj();
            CajaLisa(new Rect(0, 0, W, H), Tema.Fondo);
            Tema.Icono(new Rect(W / 2 - 45, H / 2 - 210, 90, 90), "candado", Tema.Acento);
            Etiq(new Rect(0, H / 2 - 100, W, 50), "Se están escondiendo", finSt);
            tiempoFinSt.normal.textColor = Tema.Tinta;
            GUI.Label(new Rect(0, H / 2 - 50, W, 120), Mathf.CeilToInt(ph.QuedaEsconderse).ToString(), tiempoFinSt);
            Etiq(new Rect(0, H / 2 + 80, W, 34), "Apunta a un mueble sospechoso y pulsa", centroNormal);
            Etiq(new Rect(0, H / 2 + 116, W, 34), $"Si es un mueble de verdad, pierdes {PropHunt.Fallo:0} segundos", centroNormal);
        }

        void PanelPropHunt(GestorPartida gp, float rx)
        {
            EstilosContrarreloj();
            var ph = PropHunt.Instancia; var yo = ph.Yo;
            bool escondiendose = gp.Aguantado < PropHunt.Esconderse;
            float queda = escondiendose ? PropHunt.Esconderse - gp.Aguantado : gp.Restante;
            // lo que quita un fallo se ve igual en todos: sale de cómo cambia la duración
            if (!gp.Jugando || escondiendose) { duracionVista = gp.duracion; cuandoCambio = -9; }
            else if (Mathf.Abs(gp.duracion - duracionVista) > 0.4f) { ultimoCambio = gp.duracion - duracionVista; duracionVista = gp.duracion; cuandoCambio = Time.unscaledTime; }
            float hace = Time.unscaledTime - cuandoCambio;
            int seg = Mathf.CeilToInt(Mathf.Max(0, queda));
            bool apuro = gp.Jugando && !escondiendose && queda < 20f;
            Tema.Placa(new Rect(rx - 10, 14, 340, 214), Tema.Panel, apuro);
            Tema.Ranura(new Rect(rx, 24, 320, 84));
            Tema.Icono(new Rect(rx + 14, 48, 36, 36), "reloj", apuro ? Tema.Peligro : Tema.Acento);
            relojGrandeSt.normal.textColor = hace < 0.6f ? Color.Lerp(Tema.Peligro, Tema.Tinta, hace / 0.6f) : apuro ? Tema.Peligro : Tema.Tinta;
            GUI.Label(new Rect(rx + 62, 24, 170, 84), $"{seg / 60}:{seg % 60:00}", relojGrandeSt);
            if (hace < 1.6f) { sumaSt.normal.textColor = Tema.ConAlfa(Tema.Peligro, Mathf.Clamp01((1.6f - hace) / 0.4f)); GUI.Label(new Rect(rx + 190, 24, 118, 84), $"−{Mathf.Abs(ultimoCambio):0} s", sumaSt); }
            Barra(new Rect(rx, 116, 320, 10), queda / (escondiendose ? PropHunt.Esconderse : PropHunt.Buscar), escondiendose ? Tema.Info : apuro ? Tema.Peligro : Tema.Acento);
            Etiq(new Rect(rx, 132, 320, 30), escondiendose ? "A esconderse" : "A buscar", normal);
            Etiq(new Rect(rx + 120, 132, 200, 30), PapelDe(yo), derechaPeq);
            // un dibujo por cada uno que se escondía: encendido el que sigue libre
            float x = rx + 16, y = 192;
            foreach (var q in ph.Todos)
            {
                if (q.cazador && !q.pillado) continue;
                Tema.Insignia(new Vector2(x, y), 32, q.pillado ? "cruz" : q.Muneco ? "caja" : "persona", q.pillado ? Tema.Apagado : Tema.Ok);
                x += 40;
            }
            Etiq(new Rect(rx + 200, 176, 120, 30), $"Quedan {ph.Quedan}", derechaPeq);
        }

        /// <summary>Las teclas de este modo, con dibujos, en la fila de abajo.</summary>
        void TeclasPropHunt(Jugador j)
        {
            var ph = PropHunt.Instancia; var q = ph.De(j);
            if (q == null || q.cazador && PropHunt.Escondiendose) return;
            if (q.cazador)
            {
                bool algo = ph.Apunta(j, out _);
                teclasAhora.Add(new TeclaAyuda { tecla = Teclas.Nombre(Teclas.Tecla(0, Teclas.Accion.Reparar)), raton = true, que = "mano", apagada = !algo || ph.CazarEn > 0 });
                return;
            }
            Mas(j, Teclas.Accion.Coger, "caja", (IconoDe.Cosa)"repetir");
            teclasAhora.Add(new TeclaAyuda { tecla = Teclas.Nombre(Teclas.Tecla(0, Teclas.Accion.Reparar)), raton = true, que = q.quieto ? "mover" : "candado" });
            Mas(j, Teclas.Accion.Habilidad, "nota", default, ph.SilbarEn > 0, ph.SilbarEn > 0 ? Mathf.CeilToInt(ph.SilbarEn).ToString() : null);
            Mas(j, Teclas.Accion.Vista, "mapa");
        }

        // ------------------------------------------------------------------ el final
        void FinPropHunt(GestorPartida gp, float W, float H)
        {
            EstilosContrarreloj();
            var ph = PropHunt.Instancia; var yo = ph.Yo;
            CajaLisa(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.35f));
            float alto = 340 + 50 * ph.Todos.Count(q => !q.Muneco);
            var p = new Rect(60, (H - alto) / 2, 560, alto);
            Tema.Placa(p, Tema.Panel, true);
            float x = p.x + 40, an = p.width - 80, y = p.y + 30;
            Etiq(new Rect(x, y, an, 50), ph.Resultado == PropHunt.Final.Escondidos ? "¡Ganan los escondidos!" : "¡Ganan los cazadores!", finSt); y += 60;
            Etiq(new Rect(x, y, an, 32), ph.Resultado == PropHunt.Final.Escondidos ? $"Quedan {ph.Quedan} sin encontrar" : $"Encontrados a falta de {Contrarreloj.Reloj(gp.Restante)}", oscuroClaroSt); y += 46;
            foreach (var q in ph.Todos.Where(q => !q.Muneco).OrderBy(q => q.id))
            {
                var j = Jugador.Todos.FirstOrDefault(z => z && z.numeroLocal == 0 && z.IdPartida == q.id);
                if (!j) continue;
                var r = new Rect(x, y, an, 44);
                Tema.Ranura(r);
                CajaLisa(new Rect(r.x + 12, r.y + 13, 18, 18), ColorJugador.De(j));
                Etiq(new Rect(r.x + 40, r.y + 6, 220, 32), j.red ? j.red.NombreMostrado : "Tú", normal);
                Tema.Icono(new Rect(r.x + 268, r.y + 10, 24, 24), q.Escondido ? "caja" : q.pillado ? "cruz" : "mano", q.Escondido ? Tema.Ok : Tema.Apagado);
                if (q.pillados > 0) Etiq(new Rect(r.x + 300, r.y + 8, 80, 30), $"x{q.pillados}", normal);
                Etiq(new Rect(r.x + 360, r.y + 8, an - 372, 30), $"+{ph.Paga(q)} €", derechaPeq);
                y += 50;
            }
            y = p.yMax - 164;
            if (Red.EsCliente) Etiq(new Rect(x, y, an, 130), "Esperando a que el anfitrión elija qué hacer...", centroNormal);
            else
            {
                if (Boton(new Rect(x, y, an, 64), "Otra ronda (R)", botonGrande, "repetir")) gp.Repetir();
                if (Boton(new Rect(x, y + 74, an, 56), Red.Activa ? "Volver a la sala (M)" : "Menú principal (M)", null, "casa")) gp.Menu();
            }
        }

        // ------------------------------------------------------------------ dónde se elige
        void TarjetaPropHunt(GestorPartida gp, Rect r)
        {
            bool puede = !JugadoresLocales.Segundo;   // dos en la misma pantalla se verían esconderse
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && puede) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); gp.ElegirNivel(GestorPartida.IndicePropHunt); }
            bool encima = puede && r.Contains(Event.current.mousePosition);
            Tema.Placa(r, !puede ? Tema.ConAlfa(Tema.Panel, 0.6f) : encima ? Tema.PanelAlto : Tema.Panel); if (encima) Tema.Marco(r, Color.clear, Tema.Acento);
            var h = new Rect(r.x + 14, r.y + 12, 60, r.height - 24);
            Tema.Ranura(h); Tema.Icono(new Rect(h.center.x - 20, h.center.y - 20, 40, 40), "caja", puede ? Tema.Acento : Tema.Apagado);
            var n = GestorPartida.NivelPropHunt;
            Etiq(new Rect(r.x + 90, r.y + 5, 260, 34), n.nombre, titulo);
            Etiq(new Rect(r.x + 90, r.y + 41, 500, 30), puede ? "Solo: encuentra cinco muñecos. En red: esconderse o cazar." : "Con dos jugadores en la misma pantalla no se puede", pequeno);
            GUI.Box(new Rect(r.x + 600, r.y + 13, 180, r.height - 26), Idioma.T(puede ? "Jugar" : "Bloqueado"), encima ? botonGrande : boton);
        }
    }
}
