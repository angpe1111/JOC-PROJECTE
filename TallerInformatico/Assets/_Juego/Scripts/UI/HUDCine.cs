using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Página «Cine» de la portada: la cartelera con todas las cinemáticas del juego.</summary>
    public partial class HUD
    {
        void PaginaCine(float W, float H)
        {
            EstilosMenu();
            ModoCine.Siguiente();
            Cabecera(W, H, "CINE", "jugar");
            float an = 800, x = W / 2 - an / 2, y = 146;
            Etiq(new Rect(x, y, 220, 44), "Quiénes salen", deslizTexto);
            for (int i = 1; i <= Personajes.Cantidad && i <= 6; i++)
                if (Boton(new Rect(x + 230 + (i - 1) * 84, y, 78, 44), i.ToString(), ModoCine.Reparto == i ? botonPeqSel : botonPeq)) ModoCine.Reparto = i;
            y += 62;
            foreach (var c in ModoCine.Cartelera)
            {
                var r = new Rect(x, y, an, 92);
                bool hay = ModoCine.Se(c.peli), encima = hay && r.Contains(Event.current.mousePosition);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && hay) { ModoCine.Parar(); ModoCine.Ver(c.peli); }
                Tema.Placa(r, encima ? Tema.PanelAlto : Tema.Panel); if (encima) Tema.Marco(r, Color.clear, Tema.Acento);
                Tema.Ranura(new Rect(r.x + 14, r.y + 10, 72, 72));
                Tema.Icono(new Rect(r.x + 29, r.y + 25, 42, 42), c.icono, hay ? Tema.Acento : Tema.Apagado);
                Etiq(new Rect(r.x + 106, r.y + 8, 480, 48), c.titulo, titulo);
                Etiq(new Rect(r.x + 106, r.y + 50, 480, 40), c.de, pequeno);
                if (c.estrellas > 0) Estrellas(new Rect(r.x + 590, r.y + 22, 120, 44), c.estrellas, titulo, 36);
                Tema.Icono(new Rect(r.xMax - 66, r.y + 26, 40, 40), "jugar", encima ? Tema.Acento : Tema.Crema);
                y += 98;
            }
            if (Boton(new Rect(x, y + 10, an / 2 - 8, 62), "Ver todas seguidas", null, "repetir")) ModoCine.VerTodas();
            if (Boton(new Rect(x + an / 2 + 8, y + 10, an / 2 - 8, 62), "Volver")) { ModoCine.Parar(); pagina = Pagina.Inicio; }
        }

        /// <summary>Mientras se proyecta una: solo ella, sin el menú. Devuelve si hay alguna puesta.</summary>
        bool Proyeccion(float W, float H)
        {
            if (RecursosRumanos.EnCine)
            {
                if (RecursosRumanos.EnCurso) RecursosRumanos.Instancia.Dibujar(W, H);
                return true;
            }
            if (RepartoIntro.EnCine) { RepartoIntro.Instancia.Dibujar(W, H); return true; }
            var f = Furgoneta.Instancia;
            if (!f || !Furgoneta.EnCine) return false;
            if (Event.current.type == EventType.KeyDown || Event.current.type == EventType.MouseDown) { f.CortarCine(); Event.current.Use(); return true; }
            Tema.Caja(new Rect(0, 0, W, H), Color.black, 0);
            if (f.Imagen) GUI.DrawTexture(new Rect(0, 0, W, H), f.Imagen, ScaleMode.ScaleAndCrop, false);
            Tema.Caja(new Rect(0, 0, W, H * 0.1f), Color.black, 0); Tema.Caja(new Rect(0, H * 0.9f, W, H * 0.1f), Color.black, 0);
            return true;
        }
    }
}
