using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// La furgoneta de reparto de un jugador. Quien la conduce hace aquí las cuentas (velocidad, derrapes, turbo, saltos y choques);
    /// en los demás ordenadores se dibuja mirando solo por dónde va el jugador, que ya viaja por la red.
    /// La posición, en metros de la ciudad: <see cref="Ciudad.ALocal"/>.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public partial class Furgo : MonoBehaviour
    {
        public static readonly List<Furgo> Todas = new List<Furgo>();
        public Jugador j;
        public static Furgo De(Jugador j) { for (int i = 0; i < Todas.Count; i++) if (Todas[i] && Todas[i].j == j) return Todas[i]; return null; }
        public bool Mia => j && j.EsPropio;

        // ================================================================ conducir
        public const float Max = 17.5f, ConTurbo = 26f, EnLoco = 23.5f, Atras = 8f, Gravedad = 17f, DuraTurbo = 1.35f, EsperaTurbo = 8f, Gigante = 1.75f;
        /// <summary>Medio largo y medio ancho.</summary>
        public static readonly Vector2 Talla = new Vector2(2.12f, 1.0f);

        public Vector3 pos; public Vector2 vel; public float rumbo, sube, volante, turbo, carga = 1, tAire, tDerrape, gas;
        public bool aire, derrapa, frena; /// <summary>Acelerando sin moverse: humo en las ruedas de atrás.</summary>
        public bool Quema; int lado; float sinControl, giroAire;
        // lo del garaje: lo que corre, lo que gira, el golpe que aguanta la cadena de trucos, lo que tarda en rellenarse y los turbos que caben
        public float motorMas = 1, giroMas = 1, aguante = 6, recarga = 1, agarraTurbo = 1; public int Deposito = 2;
        /// <summary>Lo que le queda, en segundos, de cada cosa que lleva puesta. En las de otros jugadores lo va diciendo la red.</summary>
        public float tLoco, tGigante, tEscudo, tIman, tOver, tDoble;
        public float escala = 1; float velEscala; public Vector2 TallaYa => Talla * escala;
        /// <summary>Nada la para: ni los coches ni los golpes.</summary>
        public bool Fuerte => tLoco > 0 || tGigante > 0 || tEscudo > 0;
        /// <summary>Los coches que toca salen volando.</summary>
        public bool Lanza => Fuerte || turbo > 0 && Avance > 11;
        public bool SinFin => tLoco > 0 || tOver > 0;
        /// <summary>Echa turbo en el depósito.</summary>
        public void Llena(float k) => carga = Mathf.Min(Deposito, carga + k);
        public Vector2 Frente => new Vector2(Mathf.Sin(rumbo * Mathf.Deg2Rad), Mathf.Cos(rumbo * Mathf.Deg2Rad));
        public float Rapidez => vel.magnitude;
        public float Avance => Vector2.Dot(vel, Frente);
        public Vector2 Plano => new Vector2(pos.x, pos.z);
        /// <summary>Lo que va pasando, para quien lleva las propinas: cuánto dura un salto o un derrape, lo fuerte del golpe, qué se rompe.</summary>
        public System.Action<float> AlCaer, AlDerrapar, AlChocar, AlTrompo; public System.Action<Ciudad.Cosa> AlRomper; public System.Action AlRozar, AlCarambola; public System.Action<bool> AlTurbo, AlLanzar; public System.Action<Ciudad.Auto, float> AlEmbestir;

        public void Colocar(Vector3 local, float giro)
        {
            pos = local; rumbo = giro; vel = Vector2.zero; sube = volante = turbo = tAire = tDerrape = giroAire = 0; tLoco = tGigante = tEscudo = tIman = tOver = tDoble = 0; carga = Deposito; aire = derrapa = false; velVista = Vector3.zero; altoVista = local.y; inclina = cabecea = velInclina = velCabecea = muelle = velMuelle = 0; giroSuelo = Quaternion.identity; antes = local; Escribir();
        }
        void Escribir() { if (j) j.transform.SetPositionAndRotation(Ciudad.AlMundo(pos), Quaternion.Euler(0, rumbo, 0)); }

        /// <summary>Un fotograma al volante. 'mando': x gira, y acelera o frena. En trocitos, para no atravesar nada yendo rápido.</summary>
        public void Conducir(Vector2 mando, bool derrape, bool pideTurbo, float dt)
        {
            if (!Ciudad.Instancia || dt <= 0) return; dt = Mathf.Min(dt, 0.1f);
            // cada turbo gasta uno del depósito; si se pide antes de que acabe el anterior, se encadenan
            if (pideTurbo && !SinFin && carga >= 1 && turbo < DuraTurbo * 0.7f) { bool seguido = turbo > 0; turbo = DuraTurbo + (seguido ? 0.3f : 0); carga -= 1; if (!aire) vel += Frente * 4.5f; Suena(GestorSonido.Sonido.Zas); AlTurbo?.Invoke(seguido); }
            if (SinFin) turbo = Mathf.Max(turbo, 0.15f); if (turbo > 0) turbo -= dt; else Llena(dt / (EsperaTurbo * recarga));
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(vel.magnitude * dt / 0.3f, dt / 0.017f)), 1, 9); for (int i = 0; i < n; i++) Paso(mando, derrape, dt / n);
            Escribir();
        }

        void Paso(Vector2 mando, bool derrape, float dt)
        {
            var c = Ciudad.Instancia; var f = Frente; var l = new Vector2(f.y, -f.x); float va = Vector2.Dot(vel, f), vl = Vector2.Dot(vel, l); sinControl -= dt; if (sinControl > 0) mando *= 0.25f;
            volante = Mathf.MoveTowards(volante, mando.x, (Mathf.Abs(mando.x) > Mathf.Abs(volante) && mando.x * volante >= 0 ? 5.5f : 10) * dt); gas = mando.y; frena = false; float w;
            if (!aire)
            {
                float mas = Max * (motorMas - 1), tope = turbo > 0 ? (SinFin ? EnLoco : ConTurbo) + mas * 0.6f : Max + mas, a = mando.y;
                // con el turbo sin fin se sigue pudiendo frenar
                if (turbo > 0 && !(SinFin && a < -0.3f)) va = Mathf.MoveTowards(va, tope, 26 * dt);
                else if (a > 0.05f) { if (va < -0.3f) { va = Mathf.MoveTowards(va, 0, 36 * dt); frena = true; } else va = va < tope * a ? Mathf.MoveTowards(va, tope * a, Mathf.Lerp(17, 5.5f, va / tope) * motorMas * dt) : Mathf.MoveTowards(va, tope * a, 7 * dt); }
                else if (a < -0.05f) { if (va > 0.4f) { va = Mathf.MoveTowards(va, 0, 31 * dt); frena = true; } else va = Mathf.MoveTowards(va, Atras * a, 13 * dt); }
                else va = Mathf.MoveTowards(va, 0, 5.5f * dt);
                // el derrape empieza al girar con la tecla puesta y dura mientras no se suelte
                if (derrape && !derrapa && va > 6.5f && Mathf.Abs(volante) > 0.22f) { derrapa = true; lado = volante > 0 ? 1 : -1; tDerrape = 0; Suena(GestorSonido.Sonido.Frenazo); }
                if (derrapa && (!derrape || va < 3.2f)) Soltar(ref va);
                float r = Mathf.Abs(va); w = Mathf.Min(r / 3.3f, Mathf.Lerp(2.6f, 1.6f, Mathf.InverseLerp(8, 21, r))) * giroMas; float agarre = 11;
                if (derrapa) { tDerrape += dt; w = lado * 1.55f + volante * 1.4f; agarre = Mathf.Abs(vl) > r * 1.15f ? 6 : 2.3f; } else w *= volante * Mathf.Sign(va);
                agarre *= Ciudad.Agarre; float antesL = Mathf.Abs(vl); vl *= Mathf.Exp(-agarre * dt); if (derrapa) va += (antesL - Mathf.Abs(vl)) * 0.62f;
                vel = f * va + l * vl;
            }
            // en el aire, con la tecla de derrapar puesta, da vueltas como una peonza
            else { w = volante * (derrape ? 7.4f : 1.3f); giroAire += w * Mathf.Rad2Deg * dt; if (derrapa) { derrapa = false; tDerrape = 0; } }
            rumbo += w * Mathf.Rad2Deg * dt;

            var p = Plano + vel * dt; f = Frente; var dir = vel.sqrMagnitude > 0.04f ? vel.normalized : f;
            // un escalón alto delante (el lateral de una rampa, el borde del aparcamiento) es una pared
            var talla = TallaYa; if (Lanza && c.LanzarAparcados(p, f, talla, pos.y, new Vector3(vel.x, 0, vel.y), this) is int fueraYa && fueraYa > 0) for (int i = 0; i < fueraYa; i++) Porrazo(true);
            if (c.Escalon(p + f * (va >= 0 ? Talla.x : -Talla.x) * 0.92f, dir, pos.y)) { float g = Vector2.Dot(vel, f); p = Plano; Golpe(Mathf.Abs(g), -dir); vel = -dir * Mathf.Min(4, Mathf.Abs(g) * 0.3f); }
            if (c.Sacar(ref p, f, talla, pos.y, out var nn, out int cual))
            {
                float vn = Vector2.Dot(vel, nn);
                if (vn < 0)
                {
                    float g = -vn; vel -= nn * vn * (g > 5 ? 1.32f : 1.02f); if (g > 1.5f) { Golpe(g, nn); if (cual >= 0) c.GolpeAparcado(cual, new Vector3(-nn.x, 0, -nn.y) * g); }
                    // de refilón, la furgoneta se endereza sola con la pared
                    var tg = new Vector2(-nn.y, nn.x); if (Vector2.Dot(tg, f) * Mathf.Sign(va) < 0) tg = -tg; float an = Mathf.DeltaAngle(rumbo, Mathf.Atan2(tg.x, tg.y) * Mathf.Rad2Deg + (va < 0 ? 180 : 0)); if (Mathf.Abs(an) < 55 && Mathf.Abs(va) > 2) rumbo += Mathf.Sign(an) * Mathf.Min(Mathf.Abs(an), 150 * dt + Mathf.Abs(an) * 0.10f);
                }
            }
            // los coches en marcha y las otras furgonetas
            var co = c.ChocaTrafico(p, f, talla, pos.y, out var fu);
            if (co != null && co.movil > 0) { var n2 = fu.normalized; float g = -Vector2.Dot(vel - co.dir * co.v, n2); if (!Fuerte) { p += fu * 1.02f; if (g > 0) vel += n2 * g * 0.9f; } if (g > 0 && co.golpe > 0.7f && (g > 5 || Fuerte)) { co.golpe = 0; co.empuje = -n2 * Mathf.Min(2.4f, 0.4f + g * 0.13f); Golpe(Mathf.Min(g, 5.5f), n2); Agita(0.6f); AlEmbestir?.Invoke(co, g); } }
            else if (co != null && Lanza) { c.LanzarAuto(co, new Vector3(vel.x, 0, vel.y), this); Porrazo(false); }
            else if (co != null)
            {
                p += fu * 1.02f; var n2 = fu.normalized; float g = -Vector2.Dot(vel - co.dir * co.v, n2); if (g > 0) { vel += n2 * g * 1.12f; if (co.golpe > 0.5f) { co.golpe = 0; co.empuje = -n2 * Mathf.Min(2.4f, 0.4f + g * 0.13f); Golpe(g, n2); if (g > 3) Suena(GestorSonido.Sonido.Bocina); } }
            }
            for (int i = 0; i < Todas.Count; i++)
            {
                var o = Todas[i]; if (!o || o == this || Mathf.Abs(o.pos.y - pos.y) > 1.8f || (o.Plano - p).sqrMagnitude > 50 || !Ciudad.Chocan(p, f, talla, o.Plano, o.Frente, o.TallaYa, out var f2)) continue;
                p += f2 * (o.Mia ? 0.55f : 1.02f); var n2 = f2.normalized; if (o.Fuerte && !Fuerte && !aire) { vel += n2 * 8; sube = 6.5f; aire = true; Agita(0.7f); } float g = -Vector2.Dot(vel - o.vel, n2); if (g > 0) { vel += n2 * g * 0.95f; if (o.Mia) o.vel -= n2 * g * 0.6f; if (g > 1.5f) Golpe(g * 0.7f, n2); }
            }
            foreach (var o in c.Embestir(p, f, talla, pos.y, new Vector3(vel.x, 0, vel.y))) { if (!Fuerte) vel *= 1 - o.tipo.frena; Suena(o.tipo.suena); Agita(o.tipo.frena * 2.4f); AlRomper?.Invoke(o); }

            // arriba y abajo: se sigue el suelo, y al acabarse una rampa se sale volando con lo que se subía
            float s = c.Suelo(p.x, p.y, pos.y), y = pos.y; sube -= Gravedad * dt; float y1 = y + sube * dt;
            if (y1 <= s)
            {
                if (aire && tAire > 0.18f) Aterriza(-sube); aire = false; tAire = giroAire = 0; sube = Mathf.Clamp(c.Pendiente(p.x, p.y, dir, y) * vel.magnitude, -7, 10.5f); y = s > y ? Mathf.MoveTowards(y, s, (Mathf.Abs(sube) + 3) * dt) : s; if (s - y > 0.4f) y = s - 0.4f;
            }
            else { y = y1; if (y1 - s > 0.14f) aire = true; if (aire) tAire += dt; }
            pos = new Vector3(p.x, y, p.y);
        }
        void Soltar(ref float va)
        {
            derrapa = false; if (tDerrape > 0.65f) { va += Mathf.Min(5.5f, 2 + tDerrape * 2); llama = 0.35f; } AlDerrapar?.Invoke(tDerrape); tDerrape = 0;
        }
        void Aterriza(float v)
        {
            velMuelle -= Mathf.Min(7, v * 0.9f); Agita(Mathf.Clamp01(v / 16) * 0.8f); if (v > 3) { Suena(GestorSonido.Sonido.Golpe); for (int i = 0; i < 4; i++) Efectos.Polvo(Pisada(i), new Vector3(vel.x, 0, vel.y) * 0.3f, 4, PolvoDe(pos), 0.9f); }
            if (Mathf.Abs(giroAire) > 290) AlTrompo?.Invoke(giroAire); if (tAire > 0.45f) AlCaer?.Invoke(tAire);
        }
        /// <summary>Se ha llevado un coche por delante sin despeinarse.</summary>
        void Porrazo(bool quieto) { vel *= Fuerte ? 1 : 0.975f; Agita(0.42f); Suena(GestorSonido.Sonido.Golpe); GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Clonc, transform.position + Vector3.up); AlLanzar?.Invoke(quieto); }
        /// <summary>Por los aires: le ha explotado lo que llevaba.</summary>
        public void Revienta() { sube = 9.5f; aire = true; tAire = 0; vel *= 0.35f; sinControl = 0.9f; Agita(1); velInclina += 160 * (Random.value < 0.5f ? -1 : 1); velCabecea -= 90; }
        float ultimoGolpe = -9;
        void Golpe(float g, Vector2 n)
        {
            if (g < 1.5f) return; if (derrapa && g > 5) { derrapa = false; tDerrape = 0; } var p = Ciudad.AlMundo(pos + new Vector3(-n.x * 1.4f, 0.8f, -n.y * 1.4f)); Efectos.Chispas(p, new Vector3(n.x, 0.4f, n.y) * g * 0.4f, (int)Mathf.Min(26, 3 + g * 1.6f), 0.8f); velInclina += Vector2.Dot(n, new Vector2(Frente.y, -Frente.x)) * g * 7; velCabecea += Vector2.Dot(n, Frente) * g * 6;
            if (Time.time - ultimoGolpe < 0.18f) return; ultimoGolpe = Time.time; Agita(Mathf.Clamp01(g / 15)); Suena(g > 7 ? GestorSonido.Sonido.Madera : GestorSonido.Sonido.Golpe); if (g > 4.5f) { Efectos.Trozos(p, new Vector3(vel.x, 1, vel.y) * 0.4f, 4, new Color(0.8f, 0.8f, 0.78f)); AlChocar?.Invoke(g); } if (g > 13) sinControl = 0.25f;
        }
        void Suena(GestorSonido.Sonido s) => GestorSonido.Instancia?.TocarLocal(s, transform.position + Vector3.up);
        /// <summary>Lo que tiembla la cámara de quien va dentro.</summary>
        public float Temblor { get; private set; }
        public void Agita(float k) { Temblor = Mathf.Min(1, Mathf.Max(Temblor, k)); }

        // ================================================================ verla: la carrocería, las ruedas y los efectos
        Transform cuerpo, puertaI, puertaD; readonly Transform[] ruedas = new Transform[4]; Renderer pintura, freno, cristal, haz; AudioSource motor; public Transform Cuerpo => cuerpo;
        static readonly Vector3[] Ejes = { new Vector3(-0.90f, 0.42f, 1.30f), new Vector3(0.90f, 0.42f, 1.30f), new Vector3(-0.90f, 0.42f, -1.28f), new Vector3(0.90f, 0.42f, -1.28f) };
        float inclina, cabecea, velInclina, velCabecea, muelle, velMuelle, rueda, altoVista, llama, tEfecto, abre, hastaAbre; Vector3 velVista, antes; Quaternion giroSuelo = Quaternion.identity; Vector2 velAntes; Color color;
        /// <summary>En la intro la mueve la cámara: ni red, ni jugador.</summary>
        public bool DeCine;

        public static Furgo Crear(Jugador j, Color color)
        {
            var g = new GameObject("Furgoneta de reparto"); var f = g.AddComponent<Furgo>(); f.j = j; f.Montar(color); Todas.Add(f); return f;
        }
        void OnDestroy() { Todas.Remove(this); }
        void OnDisable() { if (motor) motor.volume = 0; }
        public void Pintar(Color c) { if (c == color) return; color = c; if (tLoco <= 0) Tintar(c); }
        void Tintar(Color c) { foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial == Malla.Pintura) Malla.Pintar(r, c); }

        void Montar(Color c)
        {
            Mallas(); cuerpo = new GameObject("Cuerpo").transform; cuerpo.SetParent(transform, false); pintura = Malla.Copia(mCuerpo, cuerpo, Vector3.zero, Quaternion.identity); freno = Malla.Copia(mFreno, cuerpo, Vector3.zero, Quaternion.identity, false); freno.enabled = false;
            puertaI = Malla.Copia(mPuertaI, cuerpo, new Vector3(-0.93f, 0, -2.055f), Quaternion.identity).transform; puertaD = Malla.Copia(mPuertaD, cuerpo, new Vector3(0.93f, 0, -2.055f), Quaternion.identity).transform;
            for (int i = 0; i < 4; i++) ruedas[i] = Malla.Copia(mRueda, transform, Ejes[i], Quaternion.identity).transform;
            cristal = Suelto("Cristales", mCristal, Efectos.Transparente, cuerpo); haz = Suelto("Faros", mHaz, Efectos.Suma, transform); Ciudad.Mancha(transform, 2.5f, 5.0f); Pintar(c);
            motor = gameObject.AddComponent<AudioSource>(); motor.clip = GestorSonido.Instancia ? GestorSonido.Instancia.ClipDe(GestorSonido.Sonido.Motor) : null; motor.loop = true; motor.volume = 0; motor.spatialBlend = 1; motor.minDistance = 6; motor.maxDistance = 42; motor.rolloffMode = AudioRolloffMode.Linear; motor.dopplerLevel = 0; if (motor.clip) motor.Play();
        }
        static Renderer Suelto(string n, Mesh m, Material mat, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return r; }

        /// <summary>Las puertas de atrás: se abren un momento al cargar y descargar.</summary>
        public void AbrirPuertas(float segundos) { hastaAbre = Time.time + segundos; Suena(GestorSonido.Sonido.Portazo); }
        public float Puertas { get => abre; set { abre = value; Bisagras(); } }
        void Bisagras() { puertaI.localRotation = Quaternion.Euler(0, 112 * abre, 0); puertaD.localRotation = Quaternion.Euler(0, -112 * abre, 0); }
        /// <summary>Punto en el suelo debajo de cada rueda.</summary>
        Vector3 Pisada(int i) { var p = transform.TransformPoint(Ejes[i]); return new Vector3(p.x, transform.position.y + 0.08f, p.z); }
        static Color PolvoDe(Vector3 p) => p.z < -70 || p.x > 8 && p.x < 34 && p.z > 29 && p.z < 55 ? new Color(0.80f, 0.68f, 0.48f, 0.55f) : new Color(0.74f, 0.74f, 0.73f, 0.42f);

        void LateUpdate()
        {
            if (DeCine) return; if (!j) { Destroy(gameObject); return; }
            float dt = Time.deltaTime; if (dt <= 0) return;
            if (!Mia)
            {
                // la de otro jugador: todo sale de por dónde va
                var p = Ciudad.ALocal(j.transform.position); var v = (p - pos) / dt; if (v.sqrMagnitude > 60 * 60) v = Vector3.zero; velVista = Vector3.Lerp(velVista, v, 1 - Mathf.Exp(-14 * dt)); pos = p; rumbo = j.transform.eulerAngles.y; vel = new Vector2(velVista.x, velVista.z); sube = velVista.y;
                aire = Ciudad.Instancia && p.y > Ciudad.Instancia.Suelo(p.x, p.z, p.y) + 0.35f; if (Lanza && Ciudad.Instancia) Ciudad.Instancia.Barrer(Plano, Frente, TallaYa, pos.y, velVista, this); float va = Avance, vl = Vector2.Dot(vel, new Vector2(Frente.y, -Frente.x)); derrapa = !aire && va > 5 && Mathf.Abs(vl) > va * 0.27f; turbo = va > Max + 1.5f ? 0.1f : 0; frena = va > 2 && Vector2.Dot(vel - velAntes, Frente) < -9 * dt;
                // lo que rompe también se rompe en este ordenador
                if (Ciudad.Instancia && vel.sqrMagnitude > 4) foreach (var o in Ciudad.Instancia.Embestir(Plano, Frente, TallaYa, pos.y, velVista)) Suena(o.tipo.suena);
            }
            Dibujar(dt); if (escondida != RepartoIntro.Esconde) { escondida = !escondida; foreach (Transform h in transform) h.gameObject.SetActive(!escondida); }   // en la intro sale otra
        }
        bool escondida;

        /// <summary>Coloca la carrocería: cuestas, balanceo, ruedas, humo, llamas y huellas.</summary>
        public void Dibujar(float dt)
        {
            tLoco -= dt; tGigante -= dt; tEscudo -= dt; tIman -= dt; tOver -= dt; tDoble -= dt; Aspecto(dt);
            var c = Ciudad.Instancia; var f = Frente; var l = new Vector2(f.y, -f.x); float va = Avance, vl = Vector2.Dot(vel, l), r = vel.magnitude; var ac = (vel - velAntes) / Mathf.Max(dt, 0.004f); velAntes = vel;
            altoVista = aire || Mathf.Abs(pos.y - altoVista) > 0.6f ? pos.y : Mathf.Lerp(altoVista, pos.y, 1 - Mathf.Exp(-26 * dt)); transform.SetPositionAndRotation(Ciudad.AlMundo(new Vector3(pos.x, altoVista, pos.z)), Quaternion.Euler(0, rumbo, 0));
            // el suelo debajo de cada eje da la cuesta; en el aire el morro sigue la curva del salto
            Quaternion g = Quaternion.identity;
            if (aire) g = Quaternion.Euler(-Mathf.Atan2(sube, Mathf.Max(6, r)) * Mathf.Rad2Deg * 0.75f, 0, 0);
            else if (c) { float S(float x, float z) { var q = Plano + f * z + l * x; return c.Suelo(q.x, q.y, pos.y + 0.5f); } float d = S(0, 1.3f), t = S(0, -1.28f), a = S(-0.9f, 0), b = S(0.9f, 0); if (Mathf.Abs(d - t) < 1.7f && Mathf.Abs(a - b) < 0.9f) g = Quaternion.Euler(-Mathf.Atan2(d - t, 2.58f) * Mathf.Rad2Deg, 0, Mathf.Atan2(b - a, 1.8f) * Mathf.Rad2Deg); }
            giroSuelo = Quaternion.Slerp(giroSuelo, g, 1 - Mathf.Exp(-(aire ? 5 : 15) * dt)); transform.rotation *= giroSuelo;
            // muelles: se levanta al acelerar, se clava al frenar y se vence en las curvas
            float aa = Mathf.Clamp(Vector2.Dot(ac, f), -30, 26), al = Mathf.Clamp(Vector2.Dot(ac, l), -34, 34); if (aire) aa = al = 0; Muelle(ref cabecea, ref velCabecea, -aa * 0.17f, 95, 9, dt); Muelle(ref inclina, ref velInclina, al * 0.20f + (derrapa ? vl * -0.35f : 0), 80, 8, dt); Muelle(ref muelle, ref velMuelle, aire ? 0.10f : 0, 150, 11, dt); muelle = Mathf.Clamp(muelle, -0.22f, 0.2f);
            float tiembla = r > 1 ? Mathf.Sin(Time.time * 47) * 0.004f * Mathf.Min(1, r / 10) : Mathf.Sin(Time.time * 38) * 0.0035f; cuerpo.localPosition = new Vector3(0, muelle + tiembla, 0); cuerpo.localRotation = Quaternion.Euler(Mathf.Clamp(cabecea, -11, 11), 0, Mathf.Clamp(inclina, -13, 13));
            rueda = Mathf.Repeat(rueda + va * dt / 0.42f * Mathf.Rad2Deg, 360); for (int i = 0; i < 4; i++) { ruedas[i].localPosition = Ejes[i] + Vector3.down * (aire ? 0.13f : 0); ruedas[i].localRotation = Quaternion.Euler(0, i < 2 ? (Mia ? volante * 27 : 0) - (derrapa ? Mathf.Sign(vl) * -14 : 0) : 0, 0) * Quaternion.Euler(rueda, 0, 0); }
            if (!DeCine && Mathf.Abs(abre - (Time.time < hastaAbre ? 1 : 0)) > 0.001f) { bool cierra = Time.time >= hastaAbre; abre = Mathf.MoveTowards(abre, cierra ? 0 : 1, dt * (cierra ? 4.5f : 6)); Bisagras(); if (cierra && abre <= 0) Suena(GestorSonido.Sonido.Portazo); }
            if (freno.enabled != frena) freno.enabled = frena; bool noche = Ciudad.Noche > 0.35f; if (haz.enabled != (noche && !aire)) haz.enabled = noche && !aire;
            Humos(dt, r, va); llama -= dt; Temblor = Mathf.MoveTowards(Temblor, 0, dt * 2.4f);
            if (motor) { float k = Mathf.Clamp01(r / Max), marcha = r < 0.5f ? 0 : Mathf.Repeat(r / 5.8f, 1); motor.volume = Mathf.Lerp(motor.volume, (GestorSonido.Instancia ? GestorSonido.Instancia.volumenEfectos : 0) * (Time.timeScale > 0 ? Mathf.Lerp(0.20f, 0.46f, k) : 0), 1 - Mathf.Exp(-8 * dt)); motor.pitch = Mathf.Lerp(motor.pitch, 0.85f + k * 0.75f + marcha * 0.42f + (turbo > 0 ? 0.5f : 0) + (aire ? 0.35f : 0), 1 - Mathf.Exp(-9 * dt)); }
        }
        static void Muelle(ref float x, ref float v, float meta, float k, float d, float dt) { for (float t = dt; t > 0; t -= 0.012f) { float h = Mathf.Min(t, 0.012f); v += ((meta - x) * k - v * d) * h; x += v * h; } }

        void Humos(float dt, float r, float va)
        {
            tEfecto += dt; if (tEfecto < 0.028f) return; tEfecto = 0; var atras = -transform.forward;
            bool quema = !aire && (Quema || derrapa || gas > 0.5f && va > 0.5f && va < 6 && Mia || frena && r > 7);
            if (quema) for (int i = 2; i < 4; i++) Efectos.Polvo(Pisada(i), new Vector3(vel.x, 0, vel.y) * 0.22f, derrapa ? 2 : 1, derrapa ? ColorHumo : PolvoDe(pos), derrapa ? 1.25f : 0.7f, derrapa ? 1.1f : 0.6f);
            else if (!aire && r > 9 && Random.value < 0.4f) Efectos.Polvo(Pisada(2 + Random.Range(0, 2)), atras * 2, 1, PolvoDe(pos), 0.7f, 0.6f);
            if (Ciudad.Llueve && !aire && r > 5) for (int i = 2; i < 4; i++) Efectos.Gotas(Pisada(i), atras * r * 0.3f + Vector3.up * 2.2f, 2, 1);
            if (tLoco > 0 && !aire) foreach (float x in new[] { -0.9f, 0.9f }) Efectos.Llama(transform.TransformPoint(new Vector3(x, 0.25f, -1.5f)), atras * 2 + Vector3.up * 1.6f, 1);
            if (turbo > 0 || llama > 0) foreach (float x in new[] { -0.5f, 0.5f }) { var p = cuerpo.TransformPoint(new Vector3(x, 0.44f, -2.28f)); Efectos.Llama(p, atras * (6 - r * 0.0f) + new Vector3(vel.x, 0, vel.y) * 0.8f, 3); }
            if (!aire && (derrapa || frena && r > 6)) for (int i = derrapa ? 0 : 2; i < 4; i++) Huellas.Marca(this, i, Pisada(i)); else Huellas.Corta(this);
        }
    }

    /// <summary>Las marcas de goma en el asfalto: una sola malla para todas las furgonetas, que se va reescribiendo por el principio.</summary>
    public static class Huellas
    {
        const int N = 700; static Mesh malla; static readonly Vector3[] v = new Vector3[N * 4]; static readonly Color32[] c = new Color32[N * 4]; static int sig; static bool sucia; static GameObject go;
        static readonly Dictionary<Furgo, Vector3?[]> ultimas = new Dictionary<Furgo, Vector3?[]>();
        static void Hacer()
        {
            go = new GameObject("Huellas"); malla = new Mesh { name = "Huellas" }; malla.MarkDynamic(); var t = new int[N * 6]; for (int i = 0; i < N; i++) { int a = i * 4; t[i * 6] = a; t[i * 6 + 1] = a + 1; t[i * 6 + 2] = a + 2; t[i * 6 + 3] = a; t[i * 6 + 4] = a + 2; t[i * 6 + 5] = a + 3; } malla.vertices = v; malla.colors32 = c; malla.triangles = t; malla.bounds = new Bounds(Ciudad.Centro, Vector3.one * 400);
            go.AddComponent<MeshFilter>().sharedMesh = malla; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Efectos.Transparente; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
        public static void Marca(Furgo f, int rueda, Vector3 p)
        {
            if (!go) Hacer(); if (!ultimas.TryGetValue(f, out var u)) u = ultimas[f] = new Vector3?[4]; p.y -= 0.045f; if (!u[rueda].HasValue) { u[rueda] = p; return; } var a = u[rueda].Value; var d = p - a; d.y = 0; if (d.sqrMagnitude < 0.09f) return; u[rueda] = p; if (d.sqrMagnitude > 16) return;
            var l = Vector3.Cross(Vector3.up, d.normalized) * 0.12f; a -= d.normalized * 0.05f; int i = sig * 4; v[i] = a - l; v[i + 1] = p - l; v[i + 2] = p + l; v[i + 3] = a + l; var k = new Color32(14, 14, 16, 118); c[i] = c[i + 1] = c[i + 2] = c[i + 3] = k; sig = (sig + 1) % N;
            for (int q = 0; q < 40; q++) { int z = (sig + q) % N * 4; byte b = (byte)(118 * q / 40); if (c[z].a > b) c[z].a = c[z + 1].a = c[z + 2].a = c[z + 3].a = b; } sucia = true;
        }
        public static void Corta(Furgo f) { if (ultimas.TryGetValue(f, out var u)) for (int i = 0; i < 4; i++) u[i] = null; }
        public static void Subir() { if (!sucia || !go) return; sucia = false; malla.vertices = v; malla.colors32 = c; }
        public static void Limpiar() { ultimas.Clear(); for (int i = 0; i < c.Length; i++) c[i] = default; sucia = true; Subir(); if (go) Object.Destroy(go); go = null; }
    }
}
