using UnityEngine;

namespace TallerInformatico
{
    /// <summary>El contrarreloj en pantalla: el reloj grande con lo que suma y resta, las medallas, su final y su tarjeta en la lista de turnos.</summary>
    public partial class HUD
    {
        GUIStyle relojGrandeSt, tiempoFinSt, sumaSt, medallaSt;
        void EstilosContrarreloj()
        {
            EstilosMenu();
            if (relojGrandeSt != null) return;
            relojGrandeSt = Tema.Texto(66, Tema.Tinta, true, TextAnchor.MiddleLeft);
            tiempoFinSt = Tema.Texto(92, Tema.Tinta, true, TextAnchor.MiddleCenter);
            sumaSt = Tema.Texto(34, Tema.Ok, true, TextAnchor.MiddleRight);
            medallaSt = Tema.Texto(18, Tema.Apagado, true, TextAnchor.MiddleCenter);
        }

        static readonly Color[] ColoresMedalla = { Tema.Hex(0xC9814B), Tema.Hex(0xC3CCD2), Tema.Hex(0xF2B632) };   // bronce, plata y oro
        /// <summary>Las tres medallas, con el tiempo que pide cada una debajo.</summary>
        void Medallas(Rect r, float segundos, float lado)
        {
            for (int i = 0; i < 3; i++)
            {
                bool ya = segundos >= Contrarreloj.Medallas[i];
                float cx = r.x + r.width * (i + 0.5f) / 3f;
                Tema.Icono(new Rect(cx - lado / 2, r.y, lado, lado), "trofeo", ya ? ColoresMedalla[i] : Tema.ConAlfa(ColoresMedalla[i], 0.22f));
                medallaSt.normal.textColor = ya ? ColoresMedalla[i] : Tema.Apagado;
                GUI.Label(new Rect(cx - 50, r.y + lado + 1, 100, 24), Contrarreloj.Reloj(Contrarreloj.Medallas[i]), medallaSt);
            }
        }

        // lo que acaba de sumar o restar: se saca de cómo cambia la duración, así se ve igual en todos los ordenadores
        float duracionVista = -1, ultimoCambio, cuandoCambio = -9;
        void PanelContrarreloj(GestorPartida gp, float rx)
        {
            EstilosContrarreloj();
            if (!gp.Jugando && !gp.EnPausa) { duracionVista = gp.duracion; cuandoCambio = -9; }
            else if (Mathf.Abs(gp.duracion - duracionVista) > 0.4f)
            {
                float d = gp.duracion - duracionVista;
                ultimoCambio = Time.unscaledTime - cuandoCambio < 0.5f && ultimoCambio * d > 0 ? ultimoCambio + d : d;   // dos seguidas se ven juntas
                duracionVista = gp.duracion; cuandoCambio = Time.unscaledTime;
            }
            float hace = Time.unscaledTime - cuandoCambio;
            bool apuro = gp.Jugando && gp.Restante < Contrarreloj.Apuro;
            var r = new Rect(rx - 10, 14, 340, 246);
            Tema.Placa(r, Tema.Panel, apuro);
            int seg = Mathf.Max(0, Mathf.CeilToInt(gp.Restante));
            var c = hace < 0.6f ? Color.Lerp(ultimoCambio > 0 ? Tema.Ok : Tema.Peligro, Tema.Tinta, hace / 0.6f)
                : apuro ? Color.Lerp(Tema.Peligro, Tema.Tinta, Mathf.PingPong(Time.unscaledTime * 3f, 1f) * 0.6f) : Tema.Tinta;
            Tema.Ranura(new Rect(rx, 24, 320, 84));
            Tema.Icono(new Rect(rx + 14, 48, 36, 36), "reloj", apuro ? Tema.Peligro : Tema.Acento);
            relojGrandeSt.normal.textColor = c;
            GUI.Label(new Rect(rx + 62, 24, 170, 84), $"{seg / 60}:{seg % 60:00}", relojGrandeSt);
            if (hace < 1.6f)
            {
                sumaSt.normal.textColor = Tema.ConAlfa(ultimoCambio > 0 ? Tema.Ok : Tema.Peligro, Mathf.Clamp01((1.6f - hace) / 0.4f));
                GUI.Label(new Rect(rx + 190, 24, 118, 84), $"{(ultimoCambio > 0 ? "+" : "−")}{Mathf.Abs(ultimoCambio):0} s", sumaSt);
            }
            Barra(new Rect(rx, 116, 320, 10), gp.Restante / Contrarreloj.Tope, apuro ? Tema.Peligro : gp.Restante < 30f ? Tema.Acento : Tema.Info);
            Etiq(new Rect(rx, 134, 200, 30), $"Aguantado  {Contrarreloj.Reloj(gp.Aguantado)}", normal);
            Etiq(new Rect(rx + 150, 134, 170, 30), $"{gp.Puntos} puntos", derechaPeq);
            Medallas(new Rect(rx + 10, 172, 300, 74), gp.Aguantado, 44);
            if (gp.Racha > 1)
            {
                Tema.Caja(new Rect(rx + 226, 28, 88, 20), Oro, 3);
                Etiq(new Rect(rx + 226, 28, 88, 20), $"racha x{gp.Racha}", oscuroSt);
            }
        }

        // ------------------------------------------------------------------ el final
        void FinContrarreloj(GestorPartida gp, GestorAverias ga, float W, float H)
        {
            EstilosContrarreloj();
            CajaLisa(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.35f));
            var p = new Rect(60, H / 2 - 330, 560, 640);
            Tema.Placa(p, Tema.Panel, true);
            float x = p.x + 40, an = p.width - 80, y = p.y + 30;
            Etiq(new Rect(x, y, an, 50), "¡Se acabó el tiempo!", finSt); y += 58;
            Tema.Ranura(new Rect(x, y, an, 122));
            tiempoFinSt.normal.textColor = gp.EstrellasFinales > 0 ? ColoresMedalla[gp.EstrellasFinales - 1] : Tema.Tinta;
            GUI.Label(new Rect(x, y, an, 118), Contrarreloj.Reloj(gp.Aguantado), tiempoFinSt); y += 132;
            Medallas(new Rect(x + 40, y, an - 80, 90), gp.Aguantado, 58); y += 90;
            int est = gp.EstrellasFinales, falta = est < 3 ? Mathf.CeilToInt(Contrarreloj.Medallas[est] - gp.Aguantado) : 0;
            string pista = est >= 3 ? "¡Medalla de oro!" : est == 2 ? $"A {falta} segundos de la medalla de oro" : est == 1 ? $"A {falta} segundos de la medalla de plata" : $"A {falta} segundos de la medalla de bronce";
            Etiq(new Rect(x, y, an, 40), pista, oroPistaSt); y += 48;
            Etiq(new Rect(x, y, an, 32), $"{(ga ? ga.Reparados : 0)} averías reparadas  ·  {gp.Puntos} puntos", oscuroClaroSt); y += 32;
            Etiq(new Rect(x, y, an, 32), (gp.EsRecord ? "¡NUEVO RÉCORD!  " : $"Récord: {Contrarreloj.Reloj(Progreso.RecordContrarreloj(gp.DificultadPartida))}  ")
                + (Red.Activa ? $"· +{gp.Puntos} € para cada uno" : $"· Dinero para la tienda: {Progreso.Dinero}"), gp.EsRecord ? oroCentroPeq : oscuroClaroSt);
            y = p.yMax - 164;
            if (Red.EsCliente) Etiq(new Rect(x, y, an, 130), "Esperando a que el anfitrión elija qué hacer...", centroNormal);
            else
            {
                if (Boton(new Rect(x, y, an, 64), "Otra vuelta (R)", botonGrande, "repetir")) gp.Repetir();
                if (Boton(new Rect(x, y + 74, an, 56), Red.Activa ? "Volver a la sala (M)" : "Menú principal (M)", null, "casa")) gp.Menu();
            }
            Arreglado(ga, gp, W, H);
            Resumen(W, H);
        }

        // ------------------------------------------------------------------ dónde se elige
        void TarjetaContrarreloj(GestorPartida gp, Rect r)
        {
            EstilosContrarreloj();
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); gp.ElegirNivel(GestorPartida.IndiceContrarreloj); }
            bool encima = r.Contains(Event.current.mousePosition);
            Tema.Placa(r, encima ? Tema.PanelAlto : Tema.Panel); if (encima) Tema.Marco(r, Color.clear, Tema.Acento);
            var h = new Rect(r.x + 14, r.y + 12, 60, r.height - 24);
            Tema.Ranura(h); Tema.Icono(new Rect(h.center.x - 20, h.center.y - 20, 40, 40), "reloj", Tema.Acento);
            var n = GestorPartida.NivelContrarreloj; var d = Dificultad.Elegida;
            Etiq(new Rect(r.x + 90, r.y + 7, 260, 34), n.nombre, titulo);
            Etiq(new Rect(r.x + 90, r.y + 43, 500, 30), n.descripcion, pequeno);
            int record = Progreso.RecordContrarreloj(d), med = Progreso.MedallasContrarreloj(d);   // los de la dificultad elegida
            for (int i = 0; i < 3; i++) Tema.Icono(new Rect(r.x + 366 + i * 34, r.y + 10, 28, 28), "trofeo", i < med ? ColoresMedalla[i] : Tema.ConAlfa(ColoresMedalla[i], 0.22f));
            if (record > 0) Etiq(new Rect(r.x + 480, r.y + 11, 116, 28), $"Récord {Contrarreloj.Reloj(record)}", pequeno);
            GUI.Box(new Rect(r.x + 600, r.y + 13, 180, r.height - 26), Idioma.T("Jugar"), encima ? botonGrande : boton);
        }
    }
}
