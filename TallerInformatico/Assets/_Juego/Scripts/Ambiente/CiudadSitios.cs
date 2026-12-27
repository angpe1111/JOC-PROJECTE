using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Azar = System.Random;

namespace TallerInformatico
{
    /// <summary>Las manzanas especiales de la ciudad: el taller, el centro de datos, el parque, la obra, el mercado, el aparcamiento y la playa.</summary>
    public partial class Ciudad
    {
        // ================================================================ el taller
        /// <summary>De dónde sale cada furgoneta: dos filas de tres en el patio, mirando a la calle.</summary>
        public static Vector3 Salida(int i) => new Vector3(-21 + ((i % 3 + 1) % 3 - 1) * 3.6f, Bordillo, i < 3 ? -9.4f : -3.6f);
        public const float GiroSalida = 180;
        /// <summary>La persiana del medio: en la intro está cerrada y la furgoneta la revienta.</summary>
        public Transform persiana;
        public static readonly Vector3 PuertaTaller = new Vector3(-21, Bordillo, 1.5f);

        void ElTaller(Vector2 o)
        {
            float x0 = o.x - 12.8f, x1 = o.x + 12.8f, z0 = 1.5f, z1 = 12.8f, h = 5.6f, y = Bordillo; var ladr = C(0.66f, 0.32f, 0.22f); var suelo = C(0.30f, 0.31f, 0.33f);
            det.E(Malla.Suelo).Piso(x0, o.y - 12.8f, x1, z0, y, suelo); det.Piso(x0, z1, x1, o.y + 12.8f, y, suelo); det.Piso(o.x - 2.7f, z0, o.x + 2.7f, 11.6f, y + 0.004f, C(0.52f, 0.52f, 0.50f));
            // rayas del patio: una plaza por furgoneta
            det.E(0); for (int i = 0; i < 6; i++) { var s = Salida(i); for (int q = -1; q <= 1; q += 2) det.Piso(s.x + q * 1.55f - 0.05f, s.z - 2.3f, s.x + q * 1.55f + 0.05f, s.z + 2.3f, y + 0.008f, C(0.90f, 0.88f, 0.80f)); det.Piso(s.x - 1.55f, s.z - 2.35f, s.x + 1.55f, s.z - 2.22f, y + 0.008f, Naranja); }
            // fachada: tres puertas; la del medio, abierta y con el taller dentro
            void Trozo(float a, float b, float y0, float al, float est, Color c, float u, float v) => k.E(est).Muro(new Vector3(a, y + y0, z0), new Vector3(b, y + y0, z0), al, c, u, v);
            float[] px = { o.x - 8.2f, o.x, o.x + 8.2f }; const float mp = 2.6f, hp = 4.0f;
            Trozo(x0, px[0] - mp, 0, hp, Malla.Ladrillo, ladr, (px[0] - mp - x0) / 0.42f, hp / 0.14f); Trozo(px[0] + mp, px[1] - mp, 0, hp, Malla.Ladrillo, ladr, 3 / 0.42f, hp / 0.14f); Trozo(px[1] + mp, px[2] - mp, 0, hp, Malla.Ladrillo, ladr, 3 / 0.42f, hp / 0.14f); Trozo(px[2] + mp, x1, 0, hp, Malla.Ladrillo, ladr, 2 / 0.42f, hp / 0.14f);
            Trozo(x0, x1, hp, h - hp, Malla.Ladrillo, ladr, 25.6f / 0.42f, (h - hp) / 0.14f);
            for (int i = 0; i < 3; i++)
            {
                k.E(0); foreach (int s in new[] { -1, 1 }) k.Caja(new Vector3(px[i] + s * (mp + 0.12f), y + hp / 2, z0 - 0.08f), new Vector3(0.26f, hp, 0.24f), Crema); k.Caja(new Vector3(px[i], y + hp + 0.12f, z0 - 0.08f), new Vector3(mp * 2 + 0.5f, 0.26f, 0.24f), Crema);
                if (i != 1) { k.E(Malla.Lamas).Muro(new Vector3(px[i] - mp, y, z0 + 0.1f), new Vector3(px[i] + mp, y, z0 + 0.1f), hp, Naranja, mp * 2, 22); Letrero(new Vector3(px[i], y + 2.1f, z0 + 0.05f), Vector3.back, 1.7f, i == 0 ? "mando" : "llave", Naranja, 0); }
            }
            k.E(Malla.Ladrillo).Muro(new Vector3(x1, y, z1), new Vector3(x0, y, z1), h, ladr, 25.6f / 0.42f, h / 0.14f).Muro(new Vector3(x1, y, z0), new Vector3(x1, y, z1), h, ladr, 11.3f / 0.42f, h / 0.14f).Muro(new Vector3(x0, y, z1), new Vector3(x0, y, z0), h, ladr, 11.3f / 0.42f, h / 0.14f);
            // tejado de nave: dientes de sierra con claraboyas
            for (int i = 0; i < 4; i++)
            {
                float a = x0 + i * 6.4f, b = a + 6.4f; k.E(Malla.Lamas).Cuad(new Vector3(a, y + h, z0), new Vector3(a, y + h, z1), new Vector3(b, y + h + 2, z1), new Vector3(b, y + h + 2, z0), C(0.46f, 0.50f, 0.53f), 11, 14);
                k.E(Malla.Cristal).Muro(new Vector3(b, y + h, z0), new Vector3(b, y + h, z1), 2, C(0.3f, 0.36f, 0.4f), 6, 1); k.E(0).Tri(new Vector3(a, y + h, z0), new Vector3(b, y + h + 2, z0), new Vector3(b, y + h, z0), Crema).Tri(new Vector3(a, y + h, z1), new Vector3(b, y + h, z1), new Vector3(b, y + h + 2, z1), Crema);
            }
            // dentro: paredes, estanterías, banco y luces
            float t0 = o.x - 2.7f, t1 = o.x + 2.7f, zf = 11.6f; var dentro = C(0.60f, 0.62f, 0.60f); k.E(0).Muro(new Vector3(t0, y, zf), new Vector3(t1, y, zf), 4.4f, dentro).Muro(new Vector3(t0, y, z0), new Vector3(t0, y, zf), 4.4f, dentro * 0.94f).Muro(new Vector3(t1, y, zf), new Vector3(t1, y, z0), 4.4f, dentro * 0.94f);
            k.Cuad(new Vector3(t0, y + 4.4f, zf), new Vector3(t0, y + 4.4f, z0), new Vector3(t1, y + 4.4f, z0), new Vector3(t1, y + 4.4f, zf), C(0.32f, 0.35f, 0.38f)); det.E(8); for (int i = 0; i < 3; i++) det.Caja(new Vector3(o.x, y + 4.34f, z0 + 2 + i * 3), new Vector3(3.2f, 0.08f, 0.3f), C(1.0f, 0.94f, 0.80f), null, true);
            var a1 = new Azar(9); var cajas = new[] { C(0.72f, 0.54f, 0.34f), C(0.24f, 0.46f, 0.62f), C(0.80f, 0.34f, 0.24f), C(0.86f, 0.72f, 0.30f) }; det.E(0);
            foreach (int s in new[] { -1, 1 }) for (int q = 0; q < 4; q++) { det.Caja(new Vector3(o.x + s * 2.42f, y + 0.5f + q * 0.95f, 8.2f), new Vector3(0.5f, 0.06f, 5.6f), Metal); for (int j = 0; j < 7; j++) { float w = R(a1, 0.4f, 0.65f), al = R(a1, 0.3f, 0.6f); if (Cara(a1, 0.8f)) det.Caja(new Vector3(o.x + s * 2.42f, y + 0.53f + q * 0.95f + al / 2, 5.8f + j * 0.8f), new Vector3(0.42f, al, w), cajas[a1.Next(4)]); } }
            Imagen(det, new Vector3(o.x, y + 2.7f, zf - 0.02f), Vector3.back, 3.4f, 1.7f, CiudadLetras.Cartel("furgo"), Color.white);
            // letrero grande del tejado
            for (int i = -2; i <= 2; i++) k.E(0).Barra(new Vector3(o.x + i * 3f, y + h - 0.2f, z0 + 0.3f), new Vector3(o.x + i * 3f, y + h + 2.9f, z0 + 0.1f), 0.14f, Metal); k.Caja(new Vector3(o.x, y + h + 1.75f, z0 - 0.02f), new Vector3(12.9f, 2.5f, 0.16f), Tinta); Cartel(new Vector3(o.x, y + h + 1.75f, z0 - 0.12f), Vector3.back, 12.6f, 2.36f, "taller");
            // tapias, trastos del patio y el arco de salida
            k.E(Malla.Ladrillo); foreach (int s in new[] { -1, 1 }) { k.Caja(new Vector3(o.x + s * 12.65f, y + 0.7f, o.y - 5.65f), new Vector3(0.3f, 1.4f, 14.3f), ladr * 0.95f, Crema); k.Caja(new Vector3(o.x + s * 10.2f, y + 0.7f, o.y - 12.65f), new Vector3(5.2f, 1.4f, 0.3f), ladr * 0.95f, Crema); Duro(o.x + s * 12.65f, o.y - 5.65f, 0.3f, 14.3f, 0, 1.6f); Duro(o.x + s * 10.2f, o.y - 12.65f, 5.2f, 0.3f, 0, 1.6f); }
            k.E(0); foreach (int s in new[] { -1, 1 }) { k.Caja(new Vector3(o.x + s * 7.3f, y + 3.2f, o.y - 12.65f), new Vector3(0.36f, 6.4f, 0.36f), Tinta); Duro(o.x + s * 7.3f, o.y - 12.65f, 0.36f, 0.36f); }
            k.Caja(new Vector3(o.x, y + 5.6f, o.y - 12.65f), new Vector3(14.6f, 2.0f, 0.22f), Naranja, null, true); Cartel(new Vector3(o.x, y + 5.6f, o.y - 12.78f), Vector3.back, 10.4f, 1.95f, "reparto"); Cartel(new Vector3(o.x, y + 5.6f, o.y - 12.52f), Vector3.forward, 10.4f, 1.95f, "reparto");
            Contenedor(new Vector3(o.x - 10.8f, y, -5.2f), 0, C(0.16f, 0.44f, 0.52f)); Duro(o.x - 10.8f, -5.2f, 2.4f, 6, 0, 2.6f);
            for (int i = 0; i < 5; i++) for (int j = 0; j < 2; j++) k.Cil(new Vector3(o.x + 11.4f - j * 0.95f, y + i * 0.24f, -1.2f), 0.44f, 0.44f, 0.22f, 12, Tinta, Tinta); Duro(o.x + 10.9f, -1.2f, 1.9f, 0.9f, 0, 1.2f);
            // choques: la nave es hueca por el medio
            Duro((x0 + t0) / 2, (z0 + z1) / 2, t0 - x0, z1 - z0, 0, h); Duro((x1 + t1) / 2, (z0 + z1) / 2, x1 - t1, z1 - z0, 0, h); Duro(o.x, 12.2f, 5.4f, 1.2f, 0, h); solidos.Add(new Solido { c = new Vector2(o.x, (z0 + z1) / 2), m = new Vector2(2.7f, (z1 - z0) / 2), d = Vector2.right, y0 = 4.4f, y1 = h });
            taller = Apunta(new Vector3(o.x, Bordillo, -6.5f), new Vector3(o.x + 7.6f, Bordillo, -1.0f), 180, "llave", "el taller", Naranja, Clase.Taller);
            // la persiana del medio, aparte: se abre y se rompe
            var m = new Malla(); m.E(Malla.Lamas).Muro(new Vector3(-mp, 0, 0), new Vector3(mp, 0, 0), hp, Naranja, mp * 2, 22).Muro(new Vector3(mp, 0, 0.02f), new Vector3(-mp, 0, 0.02f), hp, Naranja * 0.8f, mp * 2, 22); Imagen(m, new Vector3(0, 2.1f, -0.03f), Vector3.back, 1.7f, 1.7f, CiudadLetras.Icono("furgoneta"), Naranja, 17, 0);
            persiana = Malla.Copia(m.Hacer("Persiana"), fijo, new Vector3(o.x, y, z0 + 0.1f), Quaternion.identity).transform; Persiana(1);
        }
        /// <summary>La puerta del taller: 0 cerrada, 1 recogida arriba.</summary>
        public void Persiana(float abierta) { if (persiana) { persiana.localScale = new Vector3(1, Mathf.Max(0.02f, 1 - abierta), 1); persiana.localPosition = new Vector3(PuertaTaller.x, Bordillo + 4 * abierta, 1.6f); persiana.gameObject.SetActive(abierta < 0.99f); } }

        void Contenedor(Vector3 p, float giro, Color c)
        {
            k.En(p, giro).E(Malla.Lamas); k.Caja(new Vector3(0, 1.3f, 0), new Vector3(2.4f, 2.6f, 6), c, c * 0.9f); k.E(0); foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) k.Caja(new Vector3(s * 1.17f, 1.3f, q * 2.97f), new Vector3(0.14f, 2.66f, 0.14f), c * 0.8f); k.En(Vector3.zero);
        }

        // ================================================================ el centro de datos
        /// <summary>Dentro se puede entrar con la furgoneta. El desastre (racks por el suelo, humo, los personajes) lo pone CentroPatasArriba.</summary>
        public static readonly Vector3 SalaDatos = new Vector3(63, Bordillo, 43);
        void CentroDeDatos(Vector2 o)
        {
            float x0 = 50.2f, x1 = 75.8f, z0 = 31.5f, z1 = 54.8f, h = 7.6f, y = Bordillo; Color blanco = C(0.82f, 0.84f, 0.83f), verde = C(0.07f, 0.25f, 0.31f), marco = C(0.16f, 0.19f, 0.22f), suelo = C(0.66f, 0.69f, 0.70f);
            det.E(Malla.Baldosa).Piso(x0, o.y - 12.8f, x1, z0, y + 0.004f, C(0.58f, 0.60f, 0.60f), 0.9f); det.Piso(x0, z0, x1, z1, y + 0.004f, suelo, 0.6f);
            // paredes por fuera y por dentro
            void Pared(Vector3 a, Vector3 b, float y0, float al) { k.E(Malla.Lamas).Muro(a + Vector3.up * (y + y0), b + Vector3.up * (y + y0), al, blanco, 4, al / 0.55f); }
            Pared(new Vector3(x1, 0, z1), new Vector3(x0, 0, z1), 0, h); Pared(new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), 0, h); Pared(new Vector3(x0, 0, z1), new Vector3(x0, 0, z0), 0, h);
            float g = 0.5f; var den = C(0.40f, 0.46f, 0.49f); k.E(0).Muro(new Vector3(x0 + g, y, z1 - g), new Vector3(x1 - g, y, z1 - g), h, den).Muro(new Vector3(x0 + g, y, z0 + g), new Vector3(x0 + g, y, z1 - g), h, den * 0.94f).Muro(new Vector3(x1 - g, y, z1 - g), new Vector3(x1 - g, y, z0 + g), h, den * 0.94f);
            k.Cuad(new Vector3(x0, y + h, z1), new Vector3(x0, y + h, z0), new Vector3(x1, y + h, z0), new Vector3(x1, y + h, z1), C(0.20f, 0.24f, 0.27f)); k.E(Malla.Suelo).Piso(x0, z0, x1, z1, y + h + 0.3f, C(0.60f, 0.61f, 0.60f));
            // fachada: pilares, puerta ancha en medio y dos ventanales sin cristales (han reventado)
            void Bloq(float a, float b, float y0, float y1b, Color c, float fz = 0.6f, float dz = 0) => k.E(0).Caja(new Vector3((a + b) / 2, y + (y0 + y1b) / 2, z0 + 0.25f + dz), new Vector3(b - a, y1b - y0, fz), c, null, true);
            Bloq(x0, x0 + 0.9f, 0, h, verde); Bloq(58.0f, 58.8f, 0, h, verde); Bloq(67.2f, 68.0f, 0, h, verde); Bloq(x1 - 0.9f, x1, 0, h, verde); Bloq(x0, x1, 5.2f, h + 0.5f, verde, 0.7f, -0.05f);
            foreach (int s in new[] { -1, 1 }) { float a = s < 0 ? x0 + 0.9f : 68.0f, b = s < 0 ? 58.0f : x1 - 0.9f; Bloq(a, b, 0, 0.8f, blanco * 0.8f); for (int i = 1; i < 3; i++) Bloq(a + (b - a) * i / 3 - 0.05f, a + (b - a) * i / 3 + 0.05f, 0.8f, 5.2f, marco, 0.12f); Bloq(a, b, 3.0f, 3.1f, marco, 0.12f); }
            var az = new Azar(77); k.E(Malla.Cristal);   // trozos de cristal que aguantan en el marco
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { float a = (s < 0 ? x0 + 0.95f : 68.05f) + i * 0.77f, w = R(az, 0.3f, 0.75f), al = R(az, 0.3f, 1.3f); if (Cara(az, 0.5f)) Tri2(new Vector3(a, y + 0.8f, z0 + 0.25f), new Vector3(a + w * R(az, 0.1f, 0.9f), y + 0.8f + al, z0 + 0.25f), new Vector3(a + w, y + 0.8f, z0 + 0.25f)); else Tri2(new Vector3(a, y + 5.2f, z0 + 0.25f), new Vector3(a + w, y + 5.2f, z0 + 0.25f), new Vector3(a + w * R(az, 0.1f, 0.9f), y + 5.2f - al, z0 + 0.25f)); }
            void Tri2(Vector3 a, Vector3 b, Vector3 c) { var q = C(0.5f, 0.66f, 0.72f); k.Tri(a, b, c, q).Tri(a, c, b, q); }
            Cartel(new Vector3(o.x, y + 6.55f, z0 - 0.45f), Vector3.back, 11.6f, 2.17f, "centro"); k.E(0).Caja(new Vector3(o.x, y + 6.55f, z0 - 0.3f), new Vector3(12.0f, 2.4f, 0.2f), Tinta);
            // filas de racks que siguen en pie, a los lados y al fondo
            void Rack(float x, float z, float giro, float sem) { k.En(new Vector3(x, y, z), giro).E(0).Caja(new Vector3(0, 1.35f, 0), new Vector3(0.78f, 2.7f, 0.96f), C(0.10f, 0.12f, 0.14f)); k.E(20, sem).Cuad(new Vector3(0.35f, 0.08f, 0.49f), new Vector3(0.35f, 2.62f, 0.49f), new Vector3(-0.35f, 2.62f, 0.49f), new Vector3(-0.35f, 0.08f, 0.49f), C(0.20f, 0.23f, 0.26f), 1, 17).En(Vector3.zero); }
            for (int i = 0; i < 17; i++) { float z = 36 + i * 0.8f; if (i == 5 || i == 11) continue; Rack(x0 + 1.15f, z, 90, i); Rack(x1 - 1.15f, z, -90, i + 40); }
            for (int i = 0; i < 24; i++) if (i % 8 != 7) Rack(o.x - 9.3f + i * 0.8f, z1 - 1.15f, 180, i + 80);
            Duro(x0 + 1.0f, 43, 1.3f, 14.4f, 0, 2.4f); Duro(x1 - 1.0f, 43, 1.3f, 14.4f, 0, 2.4f); Duro(o.x, z1 - 1.0f, 19.4f, 1.3f, 0, 2.4f);
            // tubos y bandejas de cables por el techo
            for (int i = 0; i < 3; i++) k.E(0).Barra(new Vector3(x0 + 5 + i * 7.8f, y + 6.6f, z0 + 1), new Vector3(x0 + 5 + i * 7.8f, y + 6.6f, z1 - 1), 0.42f, i == 1 ? C(0.72f, 0.30f, 0.16f) : Zinc); for (int i = 0; i < 4; i++) k.Barra(new Vector3(x0 + 1, y + 7.2f, z0 + 4 + i * 5.4f), new Vector3(x1 - 1, y + 7.2f, z0 + 4 + i * 5.4f), 0.16f, marco);
            // azotea: climatizadoras y torre con antenas (se ve desde toda la ciudad)
            for (int i = 0; i < 4; i++) { var p = new Vector3(x0 + 4 + i * 5.6f, y + h + 0.3f, 50); k.E(Malla.Lamas).Caja(p + Vector3.up * 0.9f, new Vector3(3.6f, 1.8f, 3.0f), Zinc, Zinc * 0.9f); foreach (int s in new[] { -1, 1 }) k.E(0).Cil(p + new Vector3(s * 0.9f, 1.8f, 0), 0.72f, 0.72f, 0.12f, 12, Metal, Tinta); }
            var tq = new Vector3(71.5f, y + h + 0.3f, 37); for (int i = 0; i < 4; i++) { float sx = i % 2 * 2 - 1, sz = i / 2 * 2 - 1; k.E(0).Barra(tq + new Vector3(sx * 1.3f, 0, sz * 1.3f), tq + new Vector3(sx * 0.35f, 15, sz * 0.35f), 0.16f, C(0.84f, 0.30f, 0.18f)); }
            for (int i = 0; i < 6; i++) { float a = i * 2.5f, r0 = Mathf.Lerp(1.3f, 0.35f, a / 15), r1 = Mathf.Lerp(1.3f, 0.35f, (a + 2.5f) / 15); var c = i % 2 == 0 ? Crema : C(0.84f, 0.30f, 0.18f); k.Barra(tq + new Vector3(-r0, a, -r0), tq + new Vector3(r1, a + 2.5f, -r1), 0.09f, c).Barra(tq + new Vector3(r0, a, -r0), tq + new Vector3(r1, a + 2.5f, r1), 0.09f, c).Barra(tq + new Vector3(r0, a, r0), tq + new Vector3(-r1, a + 2.5f, r1), 0.09f, c).Barra(tq + new Vector3(-r0, a, r0), tq + new Vector3(-r1, a + 2.5f, -r1), 0.09f, c); }
            foreach (float a in new[] { 6.5f, 10f }) k.En(tq + new Vector3(0, a, -0.9f), Quaternion.Euler(-78, a * 20, 0)).Cil(Vector3.zero, 0.15f, 1.0f, 0.42f, 12, Crema, Crema, false).Cil(new Vector3(0, 0.02f, 0), 0.13f, 0.98f, 0.42f, 12, C(0.7f, 0.7f, 0.68f), null, false).En(Vector3.zero);
            det.E(19).Bola(tq + new Vector3(0, 15.3f, 0), Vector3.one * 0.3f, C(1, 0.12f, 0.08f), C(1, 0.12f, 0.08f), 6, 4).E(0);
            Duro(x0 + 0.25f, (z0 + z1) / 2, 0.5f, z1 - z0, 0, h); Duro(x1 - 0.25f, (z0 + z1) / 2, 0.5f, z1 - z0, 0, h); Duro(o.x, z1 - 0.25f, x1 - x0, 0.5f, 0, h);
            Duro((x0 + 58.8f) / 2, z0 + 0.25f, 58.8f - x0, 0.6f, 0, h); Duro((x1 + 67.2f) / 2, z0 + 0.25f, x1 - 67.2f, 0.6f, 0, h); solidos.Add(new Solido { c = new Vector2(o.x, (z0 + z1) / 2), m = new Vector2(12.8f, 11.65f), d = Vector2.right, y0 = 5.2f, y1 = h });
            for (int i = 0; i < 4; i++) { float x = i < 2 ? 51.6f + i * 2.4f : 72 + (i - 2) * 2.4f; k.E(0).Cil(new Vector3(x, y, 28.8f), 0.16f, 0.14f, 0.9f, 8, Naranja, Crema); }
            centro = Apunta(SalaDatos + new Vector3(0, 0, -2.5f), new Vector3(63, y, 49), 0, "red", "el centro de datos", C(0.10f, 0.58f, 0.60f), Clase.Centro);
        }

        // ================================================================ el parque
        void Parque(Vector2 o, Azar a)
        {
            float y = Bordillo; const int N = 24; var paseo = C(0.82f, 0.70f, 0.50f);
            // césped con lomas: una rejilla de cuadros que sigue el suelo
            montes.Add(new Monte { c = o + new Vector2(-8.2f, 8.2f), r = 5.2f, alto = 1.25f }); montes.Add(new Monte { c = o + new Vector2(8.4f, -8.0f), r = 5.4f, alto = 1.45f }); montes.Add(new Monte { c = o + new Vector2(8.6f, 8.6f), r = 4.2f, alto = 0.9f });
            det.E(Malla.Suelo); float L = 12.8f, d = 2 * L / N;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    float xa = o.x - L + i * d, za = o.y - L + j * d; Vector3 P(float x, float z) => new Vector3(x, Loma(x, z), z); float cx = xa + d / 2 - o.x, cz = za + d / 2 - o.y; bool camino = Mathf.Abs(cx) < 2.4f || Mathf.Abs(cz) < 2.4f || cx * cx + cz * cz < 43;
                    det.Cuad(P(xa, za), P(xa, za + d), P(xa + d, za + d), P(xa + d, za), camino ? paseo : Cesped * (0.94f + 0.12f * ((i + j) % 2)));
                }
            float Loma(float x, float z) { float h = 0; foreach (var m in montes) { float q = ((x - m.c.x) * (x - m.c.x) + (z - m.c.y) * (z - m.c.y)) / (m.r * m.r); if (q < 1) h = Mathf.Max(h, m.alto * (1 - q) * (1 - q)); } return y + 0.01f + h; }
            // la fuente
            k.E(0).Cil(new Vector3(o.x, y, o.y), 2.5f, 2.4f, 0.62f, 20, Canto, Canto).E(Malla.Agua).Cil(new Vector3(o.x, y + 0.60f, o.y), 2.12f, 2.12f, 0.04f, 20, C(0.24f, 0.52f, 0.62f)).E(0).Cil(new Vector3(o.x, y, o.y), 0.34f, 0.24f, 1.7f, 10, Canto).Cil(new Vector3(o.x, y + 1.6f, o.y), 0.3f, 1.1f, 0.3f, 16, Canto, Canto).Cil(new Vector3(o.x, y + 1.9f, o.y), 0.2f, 0.12f, 0.8f, 8, Canto);
            Duro(o.x, o.y, 4.4f, 4.4f, 0, 1.0f, 0); Duro(o.x, o.y, 4.4f, 4.4f, 0, 1.0f, 45);
            foreach (var p in new[] { new Vector2(-10.6f, 3.9f), new Vector2(-4.2f, 11.2f), new Vector2(-11, -5), new Vector2(-6.2f, -9.6f), new Vector2(4.1f, -11.3f), new Vector2(11.3f, -3.6f), new Vector2(4.0f, 10.9f), new Vector2(11.4f, 4.0f) }) ArbolGrande(new Vector3(o.x + p.x, y, o.y + p.y), a);
            var fl = new[] { C(0.90f, 0.30f, 0.24f), C(0.96f, 0.78f, 0.24f), C(0.95f, 0.93f, 0.88f), C(0.92f, 0.52f, 0.30f) };
            for (int i = 0; i < 8; i++) { float q = (i + 0.5f) * Mathf.PI / 4, x = o.x + Mathf.Cos(q) * 7.4f, z = o.y + Mathf.Sin(q) * 7.4f; if (Mathf.Abs(x - o.x) < 3.2f || Mathf.Abs(z - o.y) < 3.2f) continue; k.E(0).Cil(new Vector3(x, Loma(x, z) - 0.05f, z), 1.0f, 0.95f, 0.2f, 10, Canto, C(0.30f, 0.22f, 0.15f)); for (int j = 0; j < 9; j++) { float r = R(a, 0.1f, 0.8f), w = R(a, 0, 6.28f); det.E(0).Bola(new Vector3(x + Mathf.Cos(w) * r, Loma(x, z) + 0.26f, z + Mathf.Sin(w) * r), new Vector3(0.15f, 0.14f, 0.15f), C(0.24f, 0.42f, 0.18f), fl[(i + j) % 4], 5, 3); } }
            Apunta(new Vector3(o.x, 0, o.y - 17.5f), new Vector3(o.x + 1.6f, y, o.y - 14.0f), 180, "gente", "el parque", C(0.26f, 0.52f, 0.26f), Clase.Parque);
        }
        void ArbolGrande(Vector3 p, Azar a)
        {
            float h = R(a, 2.6f, 3.4f), r = R(a, 1.6f, 2.2f); k.E(0).Cil(p, 0.26f, 0.16f, h + 0.6f, 7, Tronco, Tronco * 0.9f, false); Color ab = C(0.17f, 0.32f, 0.15f), ar = Color.Lerp(C(0.42f, 0.60f, 0.24f), C(0.56f, 0.62f, 0.22f), R(a, 0, 1));
            k.Bola(p + new Vector3(0, h + r * 0.55f, 0), new Vector3(r, r * 0.86f, r), ab, ar, 10, 7, 0.34f, a.Next(50)); k.Bola(p + new Vector3(r * 0.6f, h + r * 0.15f, r * 0.3f), Vector3.one * r * 0.55f, ab, ar, 7, 5, 0.3f, a.Next(50)).Bola(p + new Vector3(-r * 0.5f, h + r * 0.2f, -r * 0.5f), Vector3.one * r * 0.6f, ab, ar, 7, 5, 0.3f, a.Next(50)); Duro(p.x, p.z, 0.5f, 0.5f, 0, 6);
        }

        // ================================================================ la obra
        void Obra(Vector2 o, Azar a)
        {
            float y = Bordillo; var tierra = C(0.60f, 0.46f, 0.31f); var amar = C(0.95f, 0.70f, 0.13f); det.E(Malla.Suelo).Piso(o.x - 12.8f, o.y - 12.8f, o.x + 12.8f, o.y + 12.8f, y, tierra);
            // la rampa de tierra: se entra por el sur y se sale volando hacia el norte, por encima de los aseos
            RampaDe(new Vector2(27, 30.5f), Vector2.up, 2.0f, 10, 2.35f, y, true, true);
            // edificio a medias
            float x0 = 8.6f, x1 = 18.8f, z0 = 34, z1 = 54; for (int p = 0; p < 4; p++) { k.E(0).Caja(new Vector3((x0 + x1) / 2, y + 3.2f * p + (p == 0 ? 0.08f : 0), (z0 + z1) / 2), new Vector3(x1 - x0 + 0.6f, p == 0 ? 0.16f : 0.28f, z1 - z0 + 0.6f), Hormigon, Hormigon * 1.05f, true); if (p == 3) break; for (int i = 0; i < 3; i++) for (int j = 0; j < 5; j++) k.Caja(new Vector3(x0 + 0.3f + i * (x1 - x0 - 0.6f) / 2, y + 3.2f * p + 1.6f, z0 + 0.3f + j * (z1 - z0 - 0.6f) / 4), new Vector3(0.42f, 3.0f, 0.42f), Hormigon * 0.94f); }
            for (int i = 0; i < 12; i++) k.Barra(new Vector3(x0 + 0.4f + i % 3 * 4.8f, y + 9.7f, z0 + 0.4f + i / 3 * 6.4f), new Vector3(x0 + 0.4f + i % 3 * 4.8f, y + 11, z0 + 0.4f + i / 3 * 6.4f), 0.07f, C(0.56f, 0.30f, 0.18f));
            k.E(Malla.Ladrillo).Muro(new Vector3(x1, y + 0.2f, z0 + 6), new Vector3(x1, y + 0.2f, z0 + 14), 2.9f, C(0.76f, 0.42f, 0.28f), 19, 20).Muro(new Vector3(x1 - 0.1f, y + 0.2f, z0 + 14), new Vector3(x1 - 0.1f, y + 0.2f, z0 + 6), 2.9f, C(0.76f, 0.42f, 0.28f), 19, 20); Duro((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, 0, 9.8f);
            // la grúa
            var g = new Vector3(21.6f, y, 52); k.E(0).Caja(g + Vector3.up * 0.5f, new Vector3(2.6f, 1, 2.6f), Hormigon); Duro(g.x, g.z, 2.6f, 2.6f); const float H = 27;
            for (int i = 0; i < 4; i++) { float sx = i % 2 * 2 - 1, sz = i / 2 * 2 - 1; k.Barra(g + new Vector3(sx * 0.7f, 1, sz * 0.7f), g + new Vector3(sx * 0.7f, H, sz * 0.7f), 0.15f, amar); }
            for (int i = 0; i < 13; i++) { float b = 1 + i * 2; int s = i % 2 * 2 - 1; k.Barra(g + new Vector3(-0.7f * s, b, -0.7f), g + new Vector3(0.7f * s, b + 2, -0.7f), 0.08f, amar).Barra(g + new Vector3(0.7f, b, -0.7f * s), g + new Vector3(0.7f, b + 2, 0.7f * s), 0.08f, amar).Barra(g + new Vector3(0.7f * s, b, 0.7f), g + new Vector3(-0.7f * s, b + 2, 0.7f), 0.08f, amar).Barra(g + new Vector3(-0.7f, b, 0.7f * s), g + new Vector3(-0.7f, b + 2, -0.7f * s), 0.08f, amar); }
            var brazo = Quaternion.Euler(0, 205, 0); k.En(g + Vector3.up * H, brazo); k.Caja(new Vector3(0.9f, 0.4f, 0.5f), new Vector3(1.1f, 1.5f, 1.3f), Crema, null, true); foreach (int s in new[] { -1, 1 }) k.Barra(new Vector3(s * 0.55f, 0, -7), new Vector3(s * 0.55f, 0, 21), 0.13f, amar); k.Barra(new Vector3(0, 1.3f, -7), new Vector3(0, 1.3f, 20), 0.13f, amar);
            for (int i = 0; i < 14; i++) { int s = i % 2 * 2 - 1; k.Barra(new Vector3(-0.55f, 0, -7 + i * 2), new Vector3(0, 1.3f, -6 + i * 2), 0.07f, amar).Barra(new Vector3(0, 1.3f, -6 + i * 2), new Vector3(0.55f, 0, -5 + i * 2), 0.07f, amar); }
            k.Barra(new Vector3(0, 0, 0), new Vector3(0, 5, 0), 0.3f, amar).Barra(new Vector3(0, 5, 0), new Vector3(0, 1.3f, 15), 0.05f, Tinta).Barra(new Vector3(0, 5, 0), new Vector3(0, 1.3f, -6), 0.05f, Tinta).Caja(new Vector3(0, -0.9f, -6), new Vector3(1.5f, 2, 1.8f), Hormigon, null, true); det.En(g + Vector3.up * H, brazo).E(0).Barra(new Vector3(0, 0, 14), new Vector3(0, -12, 14), 0.05f, Tinta).Caja(new Vector3(0, -12.8f, 14), new Vector3(2.2f, 0.9f, 1.1f), C(0.80f, 0.44f, 0.30f), null, true).En(Vector3.zero); k.En(Vector3.zero);
            // excavadora
            k.En(new Vector3(33.0f, y, 50.5f), 215); foreach (int s in new[] { -1, 1 }) k.Caja(new Vector3(s * 0.85f, 0.4f, 0), new Vector3(0.55f, 0.8f, 3.2f), Tinta); k.Caja(new Vector3(0, 1.35f, -0.35f), new Vector3(2.1f, 1.1f, 2.7f), amar).Caja(new Vector3(-0.5f, 2.35f, 0.35f), new Vector3(1.0f, 1.1f, 1.2f), C(0.22f, 0.32f, 0.38f), amar).Barra(new Vector3(0.45f, 1.5f, 0.8f), new Vector3(0.45f, 3.6f, 2.8f), 0.36f, amar).Barra(new Vector3(0.45f, 3.6f, 2.8f), new Vector3(0.45f, 1.5f, 4.3f), 0.28f, amar).Caja(new Vector3(0.45f, 1.05f, 4.2f), new Vector3(0.95f, 0.8f, 0.7f), Metal, null, true).En(Vector3.zero); Duro(33.0f, 50.5f, 2.4f, 4.4f, 0, 3, 215);
            Contenedor(new Vector3(34.0f, y, 33.0f), 0, C(0.80f, 0.36f, 0.18f)); Duro(34.0f, 33.0f, 2.4f, 6, 0, 2.6f); for (int i = 0; i < 6; i++) { int f = i < 3 ? 0 : i < 5 ? 1 : 2, c = i < 3 ? i : i < 5 ? i - 3 : 0; k.En(new Vector3(34.4f, y + 0.36f + f * 0.62f, 40.4f + (c + f * 0.5f) * 0.74f), Quaternion.Euler(0, 0, 90)).E(0).Cil(Vector3.zero, 0.36f, 0.36f, 2.4f, 10, Hormigon, Tinta).En(Vector3.zero); }
            Duro(33.2f, 41.2f, 2.5f, 2.3f, 0, 1.6f);
            // valla con sus carteles y dos bocas: por el sur y por el norte
            for (int lado = 0; lado < 4; lado++)
                for (int i = 0; i < 8; i++)
                {
                    float l = -11.2f + i * 3.2f; bool ns = lado < 2; float x = ns ? o.x + l : o.x + (lado == 2 ? -12.7f : 12.7f), z = ns ? o.y + (lado == 0 ? -12.7f : 12.7f) : o.y + l; if (ns && x > 21 && x < 33.5f) continue;
                    k.En(new Vector3(x, y, z), ns ? 0 : 90).E(Malla.Lamas).Caja(new Vector3(0, 1.0f, 0), new Vector3(3.15f, 1.9f, 0.08f), i % 2 == 0 ? C(0.88f, 0.86f, 0.80f) : amar).E(0).Caja(new Vector3(-1.58f, 1.05f, 0), new Vector3(0.1f, 2.1f, 0.14f), Metal).En(Vector3.zero); Duro(x, z, ns ? 3.2f : 0.2f, ns ? 0.2f : 3.2f, 0, 2);
                }
            Cartel(new Vector3(o.x - 8, y + 1.15f, o.y - 12.8f), Vector3.back, 4.4f, 1.1f, "obras"); Cartel(new Vector3(o.x + 12.8f, y + 1.15f, o.y + 1.6f), Vector3.right, 4.4f, 1.1f, "obras"); Cartel(new Vector3(o.x - 8, y + 1.15f, o.y + 12.8f), Vector3.forward, 4.4f, 1.1f, "obras");
            Apunta(new Vector3(o.x + 17.5f, 0, o.y - 4), new Vector3(o.x + 14.1f, y, o.y - 4), 90, "escalera", "la obra", C(0.90f, 0.62f, 0.12f), Clase.Obra);
        }

        // ================================================================ el mercado
        void Mercado(Vector2 o, Azar a)
        {
            float y = Bordillo; det.E(Malla.Baldosa); for (int i = 0; i < 8; i++) for (int j = 0; j < 8; j++) if ((i + j) % 2 == 0) det.Piso(o.x - 12.8f + i * 3.2f, o.y - 12.8f + j * 3.2f, o.x - 9.6f + i * 3.2f, o.y - 9.6f + j * 3.2f, y + 0.006f, C(0.80f, 0.60f, 0.46f), 0.8f);
            // la torre del reloj
            var p = new Vector3(o.x + 10, y, o.y + 10); k.E(Malla.Ladrillo).Caja(p + Vector3.up * 5, new Vector3(3.4f, 10, 3.4f), C(0.84f, 0.66f, 0.46f)); k.E(0).Caja(p + Vector3.up * 10.1f, new Vector3(4.0f, 0.4f, 4.0f), Crema).Caja(p + Vector3.up * 11.9f, new Vector3(3.2f, 3.2f, 3.2f), Crema).Caja(p + Vector3.up * 13.6f, new Vector3(3.8f, 0.3f, 3.8f), Crema); k.E(Malla.Teja).Cil(p + Vector3.up * 13.7f, 2.5f, 0.05f, 2.6f, 4, Tejado, Tejado, false).E(0);
            foreach (var n in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) { k.En(p + Vector3.up * 11.9f + n * 1.6f, Quaternion.LookRotation(n) * Quaternion.Euler(90, 0, 0)).E(9).Cil(Vector3.zero, 1.25f, 1.25f, 0.06f, 20, Tinta, C(0.97f, 0.94f, 0.84f)).En(Vector3.zero); Letrero(p + Vector3.up * 11.9f + n * 1.68f, n, 2.3f, "reloj", Tinta, 1); } Duro(p.x, p.z, 3.4f, 3.4f);
            // arcos de entrada
            foreach (int s in new[] { -1, 1 }) { float z = o.y + s * 12.6f; k.E(0); foreach (int q in new[] { -1, 1 }) { k.Caja(new Vector3(o.x + q * 5.4f, y + 2.6f, z), new Vector3(0.34f, 5.2f, 0.34f), C(0.15f, 0.44f, 0.34f)); Duro(o.x + q * 5.4f, z, 0.34f, 0.34f); } k.Caja(new Vector3(o.x, y + 4.7f, z), new Vector3(11.2f, 1.4f, 0.2f), C(0.15f, 0.52f, 0.41f), null, true); foreach (int q in new[] { -1, 1 }) Cartel(new Vector3(o.x, y + 4.7f, z + q * 0.13f), new Vector3(0, 0, q), 5.2f, 1.3f, "mercado"); }
            Apunta(new Vector3(o.x - 17.5f, 0, o.y - 3), new Vector3(o.x - 14.1f, y, o.y - 3), -90, "tienda", "el mercado", C(0.15f, 0.52f, 0.41f), Clase.Mercado); Apunta(new Vector3(o.x + 3, 0, o.y + 17.5f), new Vector3(o.x + 3, y, o.y + 14.1f), 0, "reloj", "la torre del reloj", C(0.70f, 0.44f, 0.24f), Clase.Mercado);
        }

        // ================================================================ el aparcamiento
        void Aparcamiento(Vector2 o)
        {
            float y = Bordillo, H = 3.1f; var gris = C(0.33f, 0.34f, 0.36f); det.E(Malla.Suelo).Piso(o.x - 12.8f, o.y - 12.8f, o.x + 12.8f, o.y + 12.8f, y + 0.004f, gris);
            var A = new Rect(-75.8f, -54.8f, 24, 17); var B = new Rect(-75.8f, -37.8f, 11.6f, 6.4f); llanos.Add(new Llano { r = A, alto = H, hueco = true }); llanos.Add(new Llano { r = B, alto = H, hueco = true });
            foreach (var r in new[] { A, B }) { k.E(Malla.Suelo).Caja(new Vector3(r.center.x, H - 0.2f, r.center.y), new Vector3(r.width, 0.4f, r.height), Hormigon, gris * 1.15f, true); }
            for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) { float x = -74.6f + i * 5.4f, z = -53.8f + j * 5.2f; if (j == 3 && i > 1) continue; k.E(0).Cil(new Vector3(x, y, z), 0.24f, 0.24f, H - 0.3f, 10, Hormigon, null, false); k.E(0).Cil(new Vector3(x, y + 0.6f, z), 0.255f, 0.255f, 0.5f, 10, C(0.94f, 0.72f, 0.16f), null, false); Duro(x, z, 0.4f, 0.4f, 0, H - 0.4f); }
            // la cuesta para subir (por el este) y el trampolín del borde sur
            RampaDe(new Vector2(-49.4f, -34.6f), Vector2.left, 2.5f, 14.8f, H - y, y, false, false); RampaDe(new Vector2(-64, -51.2f), Vector2.down, 2.6f, 3.6f, 0.75f, H, true, false);
            // rayas de las plazas arriba y abajo, barandillas
            det.E(0); for (int i = 0; i < 9; i++) { float x = -75 + i * 2.75f; det.Piso(x - 0.05f, -43.0f, x + 0.05f, -38.4f, H + 0.01f, Crema); if (i < 3 || i > 5) det.Piso(x - 0.05f, -54.4f, x + 0.05f, -49.8f, H + 0.01f, Crema); }
            void Baranda(Vector3 p, Vector3 q) { var d = q - p; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 2)); for (int i = 0; i <= n; i++) k.E(0).Caja(p + d * i / n + Vector3.up * 0.5f, new Vector3(0.1f, 1.0f, 0.1f), Crema); k.Barra(p + Vector3.up * 0.95f, q + Vector3.up * 0.95f, 0.1f, Crema).Barra(p + Vector3.up * 0.55f, q + Vector3.up * 0.55f, 0.08f, Crema); var m = (p + q) / 2; Duro(m.x, m.z, Mathf.Abs(d.x) + 0.2f, Mathf.Abs(d.z) + 0.2f, H - 0.3f, H + 1.1f); }
            Baranda(new Vector3(-75.7f, H, -54.7f), new Vector3(-67.2f, H, -54.7f)); Baranda(new Vector3(-60.8f, H, -54.7f), new Vector3(-51.9f, H, -54.7f)); Baranda(new Vector3(-75.7f, H, -54.7f), new Vector3(-75.7f, H, -31.5f)); Baranda(new Vector3(-51.9f, H, -54.7f), new Vector3(-51.9f, H, -37.9f)); Baranda(new Vector3(-64.2f, H, -37.9f), new Vector3(-51.9f, H, -37.9f)); Baranda(new Vector3(-75.7f, H, -31.5f), new Vector3(-64.3f, H, -31.5f));
            // el poste con la P
            var pp = new Vector3(-49.6f, y, -29.0f); k.E(0).Cil(pp, 0.12f, 0.12f, 4.4f, 8, Metal).Caja(pp + Vector3.up * 5.2f, new Vector3(1.9f, 1.9f, 0.2f), C(0.14f, 0.36f, 0.58f), null, true); foreach (int s in new[] { -1, 1 }) Letrero(pp + new Vector3(0, 5.2f, s * 0.12f), new Vector3(0, 0, s), 1.7f, "p", C(0.14f, 0.36f, 0.58f), 0); Cartel(new Vector3(-51.79f, H - 0.75f, -46), Vector3.right, 6.4f, 1.6f, "parking"); k.Caja(new Vector3(-51.86f, H - 0.75f, -46), new Vector3(0.1f, 1.66f, 6.5f), Tinta);
            Apunta(new Vector3(-70.4f, H, -34.6f), new Vector3(-74.4f, H, -33.4f), -90, "p", "el aparcamiento", C(0.14f, 0.36f, 0.58f), Clase.Aparcamiento);
        }

        /// <summary>Dos rampas de chapa espalda con espalda: se salta viniendo de cualquiera de los dos lados y nadie se queda clavado detrás.</summary>
        void Lomo(Vector2 cima, Vector2 d, float medio, float base0) { const float largo = 6, alto = 1.5f; RampaDe(cima - d * largo, d, medio, largo, alto, base0, true, false); RampaDe(cima + d * largo, -d, medio, largo, alto, base0, true, false); }

        /// <summary>Una rampa: su cuesta (para el suelo) y su dibujo, con flechas de aviso. De tierra o de chapa.</summary>
        void RampaDe(Vector2 p, Vector2 d, float medio, float largo, float alto, float base0, bool salto, bool tierra)
        {
            rampas.Add(new Rampa { p = p, d = d, medio = medio, largo = largo, alto = alto, base0 = base0, salto = salto }); const int N = 7; float giro = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; k.En(new Vector3(p.x, base0, p.y), giro);
            Color a = tierra ? C(0.52f, 0.38f, 0.25f) : salto ? Naranja : C(0.42f, 0.43f, 0.45f), b = tierra ? C(0.60f, 0.45f, 0.30f) : salto ? Tinta : a;
            for (int i = 0; i < N; i++)
            {
                float z0 = largo * i / N, z1 = largo * (i + 1) / N, h0 = alto * Perfil((float)i / N, salto) + 0.012f, h1 = alto * Perfil((i + 1f) / N, salto) + 0.012f;
                if (tierra) k.E(Malla.Suelo).Cuad(new Vector3(-medio, h0, z0), new Vector3(-medio, h1, z1), new Vector3(medio, h1, z1), new Vector3(medio, h0, z0), i % 2 == 0 ? a : b);
                else if (!salto) k.E(Malla.Suelo).Cuad(new Vector3(-medio, h0, z0), new Vector3(-medio, h1, z1), new Vector3(medio, h1, z1), new Vector3(medio, h0, z0), a);
                else k.E(14).Cuad(new Vector3(-medio, h0, z0), new Vector3(-medio, h1, z1), new Vector3(medio, h1, z1), new Vector3(medio, h0, z0), a);
                k.E(0).Cuad(new Vector3(medio, 0, z0), new Vector3(medio, h0, z0), new Vector3(medio, h1, z1), new Vector3(medio, 0, z1), a * 0.72f).Cuad(new Vector3(-medio, 0, z1), new Vector3(-medio, h1, z1), new Vector3(-medio, h0, z0), new Vector3(-medio, 0, z0), a * 0.72f);
            }
            if (salto && !tierra)   // galones que apuntan hacia donde se salta
            {
                Vector3 H(float x, float z) => new Vector3(x, alto * Perfil(Mathf.Clamp01(z / largo), true) + 0.034f, z); float g = medio * 0.55f, an = largo / 9;
                for (float z = 0.12f; z + g + an < largo; z += an * 2) for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 3; j++) { float u0 = j / 3f, u1 = (j + 1) / 3f; Vector3 A = H(s * medio * u0, z + g * (1 - u0)), B = H(s * medio * u0, z + g * (1 - u0) + an), D = H(s * medio * u1, z + g * (1 - u1) + an), E = H(s * medio * u1, z + g * (1 - u1)); if (s > 0) k.E(14).Cuad(A, B, D, E, b); else k.E(14).Cuad(E, D, B, A, b); }
            }
            float f = alto + 0.012f; k.E(0).Cuad(new Vector3(medio, 0, largo), new Vector3(medio, f, largo), new Vector3(-medio, f, largo), new Vector3(-medio, 0, largo), a * 0.6f);
            if (salto && !tierra) foreach (int s in new[] { -1, 1 }) k.E(8).Caja(new Vector3(s * (medio - 0.08f), f + 0.02f, largo - 0.12f), new Vector3(0.16f, 0.07f, 0.2f), C(1f, 0.82f, 0.36f)); k.En(Vector3.zero).E(0);
        }

        // ================================================================ la playa y el paseo
        void Playa()
        {
            k = new Malla(); det = new Malla(); var a = new Azar(31); float y = Bordillo; var c1 = C(0.86f, 0.80f, 0.68f); var c2 = C(0.72f, 0.42f, 0.30f);
            // paseo con franjas y bordillo
            det.E(0).Muro(new Vector3(LimX + 3.2f, 0, -LimZ), new Vector3(-LimX - 3.2f, 0, -LimZ), y, Canto); det.E(Malla.Baldosa).Piso(-96, -LimZ - 1.6f, 96, -LimZ, y, Losa, 0.6f).Piso(-96, -LimZ - 8.2f, 96, -LimZ - 1.6f, y, c1, 0.6f).Piso(-96, Paseo, 96, -LimZ - 8.2f, y, Losa, 0.6f);
            for (int i = 0; i < 32; i++) det.Cuad(new Vector3(-96 + i * 6, y + 0.005f, -LimZ - 8.2f), new Vector3(-93 + i * 6, y + 0.005f, -LimZ - 1.6f), new Vector3(-91.6f + i * 6, y + 0.005f, -LimZ - 1.6f), new Vector3(-94.6f + i * 6, y + 0.005f, -LimZ - 8.2f), c2, 2.3f, 11);
            // barandilla
            for (int i = 0; i <= 96; i++) k.E(0).Caja(new Vector3(-96 + i * 2, y + 0.5f, Paseo), new Vector3(0.09f, 1.0f, 0.09f), Crema); k.Caja(new Vector3(0, y + 1.0f, Paseo), new Vector3(192, 0.09f, 0.12f), Crema).Caja(new Vector3(0, y + 0.62f, Paseo), new Vector3(192, 0.05f, 0.05f), Crema).Caja(new Vector3(0, y + 0.3f, Paseo), new Vector3(192, 0.05f, 0.05f), Crema);
            // arena y mar
            det.E(Malla.Suelo).Muro(new Vector3(-200, -1.2f, Paseo), new Vector3(200, -1.2f, Paseo), 1.34f, Hormigon); float[] zs = { Paseo, -85, -92, -98 }, hs = { -0.55f, -0.75f, -1.15f, -1.75f }; for (int i = 0; i < 3; i++) det.Cuad(new Vector3(-200, hs[i + 1], zs[i + 1]), new Vector3(-200, hs[i], zs[i]), new Vector3(200, hs[i], zs[i]), new Vector3(200, hs[i + 1], zs[i + 1]), i == 2 ? Arena * 0.82f : Arena);
            det.E(Malla.Agua); Color orilla = C(0.36f, 0.68f, 0.68f), hondo = C(0.10f, 0.34f, 0.48f); float ym = -1.25f; float[] zm = { -90.5f, -97, -112, -150, -260, -420 }; for (int i = 0; i < 5; i++) for (int j = 0; j < 8; j++) { float x = -480 + j * 120; det.Cuad(new Vector3(x, ym, zm[i + 1]), new Vector3(x, ym, zm[i]), new Vector3(x + 120, ym, zm[i]), new Vector3(x + 120, ym, zm[i + 1]), Color.Lerp(orilla, hondo, i / 3f)); }
            // sombrillas, toallas y torre de vigilancia
            var tela = new[] { C(0.88f, 0.32f, 0.24f), C(0.95f, 0.74f, 0.24f), C(0.18f, 0.52f, 0.62f), C(0.93f, 0.50f, 0.22f), C(0.28f, 0.58f, 0.42f) };
            for (int i = 0; i < 26; i++)
            {
                float x = -86 + i * 6.9f + R(a, -1.6f, 1.6f), z = R(a, -88, -82), h = -0.62f; var t = tela[a.Next(5)]; k.En(new Vector3(x, h, z), Quaternion.Euler(R(a, -9, 9), R(a, 0, 90), R(a, -9, 9))).E(0).Cil(Vector3.zero, 0.04f, 0.04f, 2.2f, 5, Crema, null, false);
                for (int j = 0; j < 8; j++) { float u = j * Mathf.PI / 4, v = (j + 1) * Mathf.PI / 4; Vector3 q = new Vector3(Mathf.Cos(u) * 1.35f, 1.75f, Mathf.Sin(u) * 1.35f), w = new Vector3(Mathf.Cos(v) * 1.35f, 1.75f, Mathf.Sin(v) * 1.35f), o = new Vector3(0, 2.3f, 0); var c = j % 2 == 0 ? t : Crema; k.Tri(q, o, w, c).Tri(q, w, o, c * 0.6f); }
                det.En(new Vector3(x + 1.2f, h + 0.03f, z + 0.5f), R(a, -30, 30)).E(0).Piso(-0.4f, -0.9f, 0.4f, 0.9f, 0, tela[a.Next(5)]).En(Vector3.zero); k.En(Vector3.zero);
            }
            foreach (float x in new[] { -45f, 52f }) { var p = new Vector3(x, -0.7f, -85.5f); for (int i = 0; i < 4; i++) k.E(0).Barra(p + new Vector3((i % 2 * 2 - 1) * 1.1f, 0, (i / 2 * 2 - 1) * 1.1f), p + new Vector3((i % 2 * 2 - 1) * 0.8f, 2.6f, (i / 2 * 2 - 1) * 0.8f), 0.14f, Crema); k.Caja(p + Vector3.up * 2.65f, new Vector3(2.2f, 0.14f, 2.2f), Madera, null, true).Caja(p + new Vector3(0, 3.5f, 0.3f), new Vector3(1.6f, 1.6f, 1.3f), C(0.88f, 0.32f, 0.24f), Crema).Caja(p + new Vector3(0, 4.4f, 0.1f), new Vector3(2.1f, 0.12f, 2.0f), Crema, null, true); }
            // palmeras del paseo (macizas) y quioscos de helados
            for (int i = 0; i < 15; i++) { float x = -87.5f + i * 12.5f; Palmera(new Vector3(x, y, -LimZ - 0.95f), a); }
            foreach (float x in new[] { -56f, 6f, 68f })
            {
                var p = new Vector3(x, y, -76.6f); var c = C(0.93f, 0.47f, 0.43f); k.E(0).Caja(p + Vector3.up * 0.55f, new Vector3(3.4f, 1.1f, 2.4f), c).Caja(p + new Vector3(0, 1.7f, -1.05f), new Vector3(3.4f, 1.3f, 0.3f), c); foreach (int s in new[] { -1, 1 }) k.Caja(p + new Vector3(s * 1.6f, 1.7f, 1.05f), new Vector3(0.14f, 1.3f, 0.14f), Crema); k.Caja(p + Vector3.up * 2.42f, new Vector3(4.2f, 0.16f, 3.3f), Crema, null, true).Caja(p + new Vector3(0, 3.0f, 0.4f), new Vector3(3.7f, 1.0f, 0.16f), c, null, true); Cartel(p + new Vector3(0, 3.0f, 0.5f), Vector3.forward, 3.5f, 0.88f, "helados"); Duro(x, p.z, 3.4f, 2.4f, 0, 2.6f);
                Apunta(new Vector3(x, 0, -66.3f), new Vector3(x + 2.6f, y, -70.6f), 0, "helado", "el quiosco", c, Clase.Playa);
            }
            Lomo(new Vector2(-22, -74.0f), Vector2.right, 1.8f, y); Lomo(new Vector2(34, -74.0f), Vector2.left, 1.8f, y);
            // y las de en medio de las calles
            foreach (var q in new[] { new Vector2(0, 42), new Vector2(-42, 0), new Vector2(84, -44), new Vector2(-84, -50) }) Lomo(q, Vector2.up, 1.5f, 0); Lomo(new Vector2(15, 21), Vector2.right, 1.5f, 0); Lomo(new Vector2(55, 63), Vector2.right, 1.5f, 0);
            // espigón con el faro
            for (int i = 0; i < 46; i++) { float t = i / 45f; k.E(0).Bola(new Vector3(98 + t * 26 + R(a, -2, 2), -1.2f + R(a, -0.3f, 0.5f), -80 - t * 38 + R(a, -2, 2)), new Vector3(R(a, 1.4f, 2.6f), R(a, 0.9f, 1.6f), R(a, 1.4f, 2.6f)), C(0.40f, 0.38f, 0.35f), C(0.64f, 0.60f, 0.54f), 6, 4, 0.4f, i); }
            var f = new Vector3(124, 0, -119); k.Cil(f + Vector3.down * 1.5f, 5.5f, 4.6f, 2.2f, 14, Hormigon); for (int i = 0; i < 5; i++) { float r0 = Mathf.Lerp(2.3f, 1.5f, i / 5f), r1 = Mathf.Lerp(2.3f, 1.5f, (i + 1) / 5f); k.Cil(f + Vector3.up * (0.7f + i * 2.9f), r0, r1, 2.9f, 16, i % 2 == 0 ? Crema : C(0.82f, 0.28f, 0.20f), null, false); }
            k.Cil(f + Vector3.up * 15.2f, 2.3f, 2.3f, 0.3f, 16, Tinta).E(9).Cil(f + Vector3.up * 15.5f, 1.1f, 1.1f, 1.7f, 12, C(1, 0.92f, 0.66f)).E(0).Cil(f + Vector3.up * 17.2f, 1.6f, 0.1f, 1.3f, 14, C(0.82f, 0.28f, 0.20f));
            k.Poner("Playa", fijo); det.Poner("Arena y mar", fijo, false);
        }
        void Palmera(Vector3 p, Azar a)
        {
            float h = R(a, 5.2f, 6.6f), incl = R(a, -0.5f, 0.5f); var q = p; for (int i = 0; i < 5; i++) { var w = p + new Vector3(incl * (i + 1) * (i + 1) / 25f, h * (i + 1) / 5f, 0); k.E(0).Barra(q, w, 0.36f - i * 0.03f, Tronco * (i % 2 == 0 ? 1.15f : 1.0f)); q = w; }
            for (int j = 0; j < 9; j++)
            {
                float u = j * Mathf.PI * 2 / 9 + R(a, -0.2f, 0.2f), l = R(a, 2.0f, 2.7f); var d = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u)); var n = new Vector3(-d.z, 0, d.x) * 0.34f; Vector3 x = q, y = q + d * l * 0.5f + Vector3.up * 0.55f, z = q + d * l + Vector3.down * R(a, 0.6f, 1.2f); Color c = C(0.26f, 0.42f, 0.17f), e = C(0.46f, 0.60f, 0.24f);
                k.Cuad(x - n * 0.3f, y - n, y + n, x + n * 0.3f, e).Cuad(x + n * 0.3f, y + n, y - n, x - n * 0.3f, c).Cuad(y - n, z, z, y + n, e).Cuad(y + n, z, z, y - n, c);
            }
            for (int j = 0; j < 4; j++) k.Bola(q + new Vector3(Mathf.Cos(j * 1.57f), -1.2f, Mathf.Sin(j * 1.57f)) * 0.2f, Vector3.one * 0.14f, Tronco, Tronco, 5, 3); Duro(p.x, p.z, 0.42f, 0.42f, 0, 5);
        }

        // ================================================================ lo de alrededor
        void Fondo()
        {
            var a = new Azar(404); var m = new Malla(); int n = 0;
            void Fila(Vector3 p, Vector3 d, float largo, bool cerca)
            {
                var atras = Vector3.Cross(d, Vector3.up); float s = 0; if (Vector3.Dot(atras, p) < 0) atras = -atras; n++;
                while (s < largo)
                {
                    float w = Mathf.Min(R(a, 9, 15), largo - s); if (largo - s - w < 5) w = largo - s; int pisos = cerca ? 2 + a.Next(4) : 6 + a.Next(7); int tipo = cerca ? (Cara(a, 0.72f) ? 0 : 1) : (Cara(a, 0.35f) ? 2 : 1); float bajo = cerca ? 3.9f : 0, alto = bajo + pisos * 3.15f, f = 11; var c = tipo == 0 ? Casas[a.Next(Casas.Length)] : tipo == 1 ? Color.Lerp(C(0.78f, 0.76f, 0.71f), C(0.56f, 0.46f, 0.40f), R(a, 0, 1)) : C(0.22f, 0.27f, 0.31f); if (!cerca) c *= 0.94f;
                    Vector3 A = p + d * s + Vector3.up * Bordillo, B = A + d * w; float est = tipo == 0 ? Malla.Casa : tipo == 1 ? Malla.Oficina : Malla.Cristal, u = tipo == 2 ? 1.8f : 2.8f, sem = R(a, 0.02f, 0.98f);
                    void Cara4(Vector3 q, Vector3 r) => m.E(est, sem).Muro(q + Vector3.up * bajo, r + Vector3.up * bajo, alto - bajo, c, Mathf.Max(1, Mathf.Round((r - q).magnitude / u)), tipo == 2 ? pisos * 2 : pisos); var F = atras * f;
                    Cara4(A, B); Cara4(B, B + F); Cara4(A + F, A); m.E(0).Cuad(A + Vector3.up * alto, A + F + Vector3.up * alto, B + F + Vector3.up * alto, B + Vector3.up * alto, tipo == 0 ? C(0.74f, 0.50f, 0.38f) : Hormigon);
                    var nor = -atras; var g = Quaternion.LookRotation(nor); m.En((A + B) / 2 + Vector3.up * (alto - 0.1f), g).Caja(new Vector3(0, 0, 0.1f), new Vector3(w, 0.5f, 0.3f), Color.Lerp(c, Crema, 0.5f), null, true).En(Vector3.zero);
                    if (cerca)
                    {
                        var com = Comercios[a.Next(Comercios.Length)]; int t = Mathf.Max(1, Mathf.RoundToInt(w / 3.4f)); m.E(Malla.Tienda, sem).Muro(A, B, 3.1f, Color.white, t, 1).E(0).Muro(A + Vector3.up * 3.1f, B + Vector3.up * 3.1f, 0.8f, com.color); m.En((A + B) / 2 + Vector3.up * 3.55f, g).Caja(new Vector3(0, 0, 0.1f), new Vector3(w * 0.94f, 0.7f, 0.2f), com.color, null, true).En(Vector3.zero); Imagen(m, (A + B) / 2 + Vector3.up * 3.55f + nor * 0.22f, nor, 0.62f, 0.62f, CiudadLetras.Icono(com.icono), com.color, 17, 0);
                        for (int i = 0; i < pisos; i++) for (int j = 0; j < Mathf.RoundToInt(w / u); j++) if (tipo == 0 && (i + j + n) % 3 == 0) { float q = w / Mathf.Round(w / u); m.En(A + d * ((j + 0.5f) * q) + Vector3.up * (bajo + i * 3.15f + 0.45f), g).E(0).Caja(new Vector3(0, -0.06f, 0.35f), new Vector3(1.7f, 0.1f, 0.7f), Crema, null, true).E(Malla.Lamas).Caja(new Vector3(0, 0.4f, 0.68f), new Vector3(1.7f, 0.8f, 0.04f), Tinta).En(Vector3.zero); }
                    }
                    s += w;
                }
            }
            const float X = LimX + 3.2f, Z = LimZ + 3.2f;
            // cada fila, de izquierda a derecha según se mira desde la calle
            Fila(new Vector3(-X, 0, Z), Vector3.right, X * 2, true); Fila(new Vector3(-X, 0, -Z), Vector3.forward, Z * 2, true); Fila(new Vector3(X, 0, Z), Vector3.back, Z * 2, true);
            Fila(new Vector3(-X - 14, 0, Z + 17), Vector3.right, X * 2 + 28, false); Fila(new Vector3(-X - 17, 0, -Z + 6), Vector3.forward, Z * 2 + 8, false); Fila(new Vector3(X + 17, 0, Z + 14), Vector3.back, Z * 2 + 8, false);
            // más allá: siluetas de torres
            for (int i = 0; i < 44; i++) { float g = Mathf.Lerp(-20, 200, i / 43f) * Mathf.Deg2Rad, r = R(a, 150, 185), h = R(a, 22, 58), w = R(a, 12, 20); var c = Color.Lerp(C(0.46f, 0.53f, 0.60f), C(0.60f, 0.62f, 0.64f), R(a, 0, 1)); m.En(new Vector3(Mathf.Cos(g) * r, 0, Mathf.Sin(g) * r), R(a, 0, 90)).E(Malla.Oficina, R(a, 0, 1)); for (int q = 0; q < 4; q++) { var e = Quaternion.Euler(0, q * 90, 0); m.Muro(e * new Vector3(-w / 2, 0, -w / 2), e * new Vector3(w / 2, 0, -w / 2), h, c, Mathf.Round(w / 3), Mathf.Round(h / 3.3f)); } m.E(0).Piso(-w / 2, -w / 2, w / 2, w / 2, h, Hormigon).En(Vector3.zero); }
            // montes: por detrás de la ciudad y a los lados de la bahía
            for (int i = 0; i < 26; i++) { float g = Mathf.Lerp(-46, 226, i / 25f) * Mathf.Deg2Rad, r = 232 + i % 3 * 8, h = R(a, 26, 62) * (i < 4 || i > 21 ? 0.55f : 1); m.E(0).Bola(new Vector3(Mathf.Cos(g) * r, -4, Mathf.Sin(g) * r), new Vector3(R(a, 34, 52), h, R(a, 34, 52)), C(0.40f, 0.50f, 0.44f), C(0.50f, 0.58f, 0.52f), 12, 8, 0.34f, i); }
            m.Poner("Fondo", fijo, false);
        }

        /// <summary>Vallas de anuncio al final de las calles y en las azoteas: siempre hay una delante.</summary>
        void Vallas()
        {
            k = new Malla(); det = new Malla(); string[] v = { "v_joan", "v_raul", "v_patata", "v_albert", "v_rumanos", "v_9life", "v_artem", "v_clemente", "v_wifi", "v_cafe" }; int i = 0;
            void Una(Vector3 p, Vector3 n, float w = 9) { var g = Quaternion.LookRotation(n); k.En(p, g).E(0).Caja(new Vector3(0, 0, -0.12f), new Vector3(w + 0.4f, w / 2 + 0.4f, 0.22f), Tinta, null, true); foreach (int s in new[] { -1, 1 }) k.Barra(new Vector3(s * w * 0.3f, -w / 4 - 1.6f, -0.3f), new Vector3(s * w * 0.3f, w / 4, -0.3f), 0.18f, Metal); for (int j = -1; j <= 1; j++) k.Barra(new Vector3(j * w * 0.32f, w / 4 + 0.1f, 0), new Vector3(j * w * 0.32f, w / 4 + 0.35f, 0.9f), 0.06f, Metal).E(9).Caja(new Vector3(j * w * 0.32f, w / 4 + 0.33f, 0.95f), new Vector3(0.5f, 0.12f, 0.2f), C(1, 0.93f, 0.74f), null, true).E(0); k.En(Vector3.zero); Cartel(p + n * 0.02f, n, w, w / 2, v[i++ % v.Length]); }
            foreach (float x in new[] { -42f, 0f, 42f }) Una(new Vector3(x, 8.6f, LimZ + 2.9f), Vector3.back); foreach (float z in new[] { -21f, 21f }) { Una(new Vector3(-LimX - 2.9f, 8.6f, z), Vector3.right); Una(new Vector3(LimX + 2.9f, 8.6f, z), Vector3.left); }
            Una(new Vector3(-LimX - 2.9f, 8.6f, -58), Vector3.right); Una(new Vector3(LimX + 2.9f, 8.6f, -58), Vector3.left); k.Poner("Vallas", fijo); det.Poner("Anuncios", fijo, false);
        }
    }
}
