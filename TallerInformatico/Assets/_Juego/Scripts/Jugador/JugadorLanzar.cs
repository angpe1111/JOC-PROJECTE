using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Lanzar la pieza que se lleva (clic derecho o X; en el mando, pulsar la palanca izquierda) y caerse al suelo si te dan
    /// en la cabeza. Lo decide el anfitrión; la caída la ve todo el mundo.
    /// </summary>
    public partial class Jugador
    {
        public KeyCode lanzar = KeyCode.X;
        const float EsperaLanzar = 0.45f, SegundosTumbado = 2.3f, SegundosASalvo = 2f;
        float lanzarListoEn, aSalvoHasta;
        bool correrPuesto;   // correr sin mantener la tecla (Opciones.CorrerFijo)

        /// <summary>Compañeros que ha tirado al suelo este turno.</summary>
        public int StatPiezazos { get; set; }
        public int PiezazosTotal => StatsDeRed ? red.statPiezazos.Value : StatPiezazos;

        /// <summary>¿Lleva algo que se pueda tirar? (la escalera, no)</summary>
        public bool PuedeLanzar => Lleva && !Lleva.Def.solidoEnSuelo && !PropHunt.Activo;

        /// <summary>El aceite de las carreras: unos momentos sin poder dirigir el carrito.</summary>
        public void Patinar(float s) { if (Aturdido > 0) return; Aturdido = s; AnimarTropiezo(); }

        bool PulsaLanzar => Input.GetKeyDown(lanzar) || (usaRaton && Input.GetMouseButtonDown(1)) || MandoPulsado(8);

        /// <summary>Tira la pieza hacia donde mira. Desde arriba se apunta solo al compañero que quede delante.</summary>
        public void Lanzar()
        {
            if (Aturdido > 0 || Time.time < lanzarListoEn || !Lleva) return;
            if (!PuedeLanzar) { GestorPartida.Instancia?.AvisoLocal($"[p:{Lleva.Def.nombre}] [cruz]"); return; }
            lanzarListoEn = Time.time + EsperaLanzar;
            float rumbo = transform.eulerAngles.y;
            // dos números pequeños en uno: rumbo en décimas de grado e inclinación en grados (200 = que apunte el anfitrión)
            int dato = Mathf.RoundToInt(Mathf.Repeat(rumbo, 360f) * 10f) * 1000 + (vistaCenital ? 200 : Mathf.RoundToInt(Mathf.Clamp(Pitch, -80f, 80f)) + 90);
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.Lanzar, dato); return; }
            using (Red.Como(this)) EjecutarLanzar(dato);
        }

        public void EjecutarLanzar(int dato)
        {
            var gp = GestorPartida.Instancia;
            if (gp && !gp.Jugando || Aturdido > 0 || !PuedeLanzar) return;
            float rumbo = dato / 1000 * 0.1f; int incl = dato % 1000;
            var dir = Quaternion.Euler(0, rumbo, 0) * Vector3.forward;
            var salida = transform.position + Vector3.up * 1.45f + dir * 0.35f;
            Vector3 v;
            if (incl == 200)
            {
                var blanco = BlancoDelante(dir);
                if (blanco) v = PiezaVoladora.Hacia(salida, blanco.CentroCabeza, blanco.velHorizontalVista);
                else v = dir * 9f + Vector3.up * 2.2f;
            }
            else v = Quaternion.Euler(incl - 90, rumbo, 0) * Vector3.forward * 12f + Vector3.up * 1.4f;
            var o = Soltar();
            if (!o) return;
            PiezaVoladora.Lanzar(o, this, salida, v);
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Zas, transform.position);
        }

        /// <summary>A qué altura tiene la cabeza (para acertarle).</summary>
        public Vector3 CentroCabeza => transform.position + Vector3.up * 1.62f;
        Vector3 velHorizontalVista => EsPropio ? new Vector3(velHorizontal.x, 0, velHorizontal.z) : transform.forward * velActual;

        /// <summary>El compañero que queda delante (cono de 28° y 9 m).</summary>
        Jugador BlancoDelante(Vector3 dir)
        {
            Jugador mejor = null; float nota = float.MaxValue;
            foreach (var x in Todos)
            {
                if (!x || x == this || !x.isActiveAndEnabled || x.Tumbado) continue;
                var d = x.transform.position - transform.position; d.y = 0; float m = d.magnitude;
                if (m > 9f || m < 0.05f) continue;
                float ang = Vector3.Angle(d, dir);
                if (ang > 28f) continue;
                float n = ang * 0.12f + m; if (n < nota) { nota = n; mejor = x; }
            }
            return mejor;
        }

        // ------------------------------------------------------------------ al suelo
        float caidaT = -1, caidaDura;
        Vector3 caidaHacia;
        Transform modeloCaido; Vector3 basePos; Quaternion baseRot;
        GameObject estrellas;
        public bool Tumbado => caidaT >= 0;
        /// <summary>0 de pie, 1 tumbado del todo.</summary>
        public float Tumbando { get; private set; }

        /// <summary>Le han dado en la cabeza: al suelo con lo que lleve. Lo decide quien lleva la partida. Devuelve si ha caído.</summary>
        public bool Tumbar(Jugador quien, Vector3 hacia, ObjetoDef con)
        {
            if (Tumbado || Time.time < aSalvoHasta || Celebrando) return false;
            hacia.y = 0; if (hacia.sqrMagnitude < 0.01f) hacia = -transform.forward;
            aSalvoHasta = Time.time + SegundosTumbado + SegundosASalvo;
            using (Red.Como(this))
            {
                if (ConCarrito) EjecutarDejarCarrito();
                var o = Soltar();
                if (o) EnSuelo.Crear(o, PuntoSuelo(), transform.rotation);   // al suelo, no a las manos del que tenga al lado
            }
            if (quien) quien.StatPiezazos++;
            float rumbo = Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg;
            if (red && red.IsSpawned) red.TumbarRpc(rumbo, SegundosTumbado); else CaerAlSuelo(rumbo, SegundosTumbado);
            if (con) Red.AvisarATodos($"{(quien ? quien.NombrePartida : "")} [p:{con.nombre}] [flecha] {NombrePartida}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Clonc, transform.position);
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Golpe, transform.position);
            return true;
        }

        /// <summary>La caída, en cada ordenador.</summary>
        public void CaerAlSuelo(float rumbo, float segundos)
        {
            LevantarDeGolpe();
            aSalvoHasta = Time.time + segundos + SegundosASalvo;
            Aturdido = Mathf.Max(Aturdido, segundos);
            if (EsPropio) { Bailar(0); velHorizontal = movSuave = Vector3.zero; }
            caidaT = 0; caidaDura = segundos;
            caidaHacia = Quaternion.Euler(0, rumbo, 0) * Vector3.forward;
            if (animator)
            {
                modeloCaido = animator.transform; basePos = modeloCaido.localPosition; baseRot = modeloCaido.localRotation;
            }
            estrellas = PiezaVoladora.Estrellas(transform);
            TextoFlotante.Crear(transform.position + Vector3.up * 2.1f, "¡CLONC!", Tema.Acento);
        }

        void LevantarDeGolpe()
        {
            if (modeloCaido) { modeloCaido.localPosition = basePos; modeloCaido.localRotation = baseRot; }
            modeloCaido = null; caidaT = -1; Tumbando = 0;
            if (estrellas) Destroy(estrellas);
        }

        /// <summary>Cae tieso como una tabla, rebota un poco, ve las estrellas y se levanta.</summary>
        void MoverCaida()
        {
            if (caidaT < 0) return;
            caidaT += Time.deltaTime;
            const float cae = 0.3f, sube = 0.55f;
            float k;
            if (caidaT < cae) { k = caidaT / cae; k *= k; }
            else if (caidaT < caidaDura - sube) { float u = caidaT - cae; k = 1f - 0.1f * Mathf.Abs(Mathf.Sin(u * 11f)) * Mathf.Exp(-u * 6f); }
            else k = 1f - Mathf.SmoothStep(0, 1, (caidaT - (caidaDura - sube)) / sube);
            if (caidaT >= caidaDura || (GestorPartida.Instancia && GestorPartida.Instancia.Fase == GestorPartida.Estado.Fin)) { LevantarDeGolpe(); return; }
            Tumbando = k;
            if (animator && modeloCaido != animator.transform)   // ha cambiado de personaje tumbado
            {
                modeloCaido = animator.transform; basePos = modeloCaido.localPosition; baseRot = modeloCaido.localRotation;
            }
            if (modeloCaido)
            {
                var eje = Vector3.Cross(Vector3.up, transform.InverseTransformDirection(caidaHacia));
                var giro = Quaternion.AngleAxis(88f * k, eje);
                modeloCaido.localRotation = giro * baseRot;
                modeloCaido.localPosition = giro * basePos + Vector3.up * 0.16f * k;   // el grosor del cuerpo: que no se hunda en el suelo
            }
            if (estrellas)
            {
                bool ver = caidaT > cae && caidaT < caidaDura - 0.2f;
                if (estrellas.activeSelf != ver) estrellas.SetActive(ver);
                estrellas.transform.position = transform.position + caidaHacia * 1.55f * k + Vector3.up * Mathf.Lerp(1.9f, 0.6f, k);
                estrellas.transform.rotation = Quaternion.Euler(0, Time.time * 260f, 0);
            }
        }

        /// <summary>En primera persona la cámara cae con la cabeza.</summary>
        void CamaraCaida()
        {
            if (Tumbando <= 0 || !camara) return;
            float k = Tumbando * (Opciones.SinSacudidas ? 0.35f : 1f);
            var eje = Vector3.Cross(Vector3.up, caidaHacia);
            var giro = Quaternion.AngleAxis(80f * k, eje);
            var pie = transform.position + Vector3.up * 0.2f * k;
            camara.transform.SetPositionAndRotation(pie + giro * (ojos.position - transform.position), giro * ojos.rotation);
        }
    }
}
