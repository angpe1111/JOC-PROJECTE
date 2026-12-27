// La música de «Reparto loco»: surf, punk y ska de una furgoneta con prisa.
using System;
using System.Linq;
using static System.Math;
using static Musica.Ins;

namespace Musica;

public static partial class Temas
{
    static readonly string[] Doce = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
    static string Nombre(double m) => Doce[(int)Round(m) % 12] + ((int)Round(m) / 12 - 1);
    /// Cada nota de la frase, con su quinta y su octava: acordes de guitarra eléctrica.
    static string Quintas(string s) => string.Join(" ", s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(tk =>
    {
        if (tk[0] == '|' || tk[0] == '-') return tk; var p = tk.Split(':'); string n = p[0].TrimEnd('!', '?'); double m = Dsp.Midi(n);
        return n + "+" + Nombre(m + 7) + "+" + Nombre(m + 12) + p[0].Substring(n.Length) + (p.Length > 1 ? ":" + p[1] : "");
    }));
    /// El claxon de la furgoneta, que también toca.
    static float[] Claxon(string a, string b, double seg, double v)
    {
        double p = 0, q = 0, d1 = Dsp.Frec(Dsp.Midi(a)) / Dsp.SR, d2 = Dsp.Frec(Dsp.Midi(b)) / Dsp.SR; var x = new float[(int)((seg + 0.03) * Dsp.SR)]; var pico = Biquad.Pico(1700, 1.2, 9); var lp = Biquad.Lp(5200);
        for (int i = 0; i < x.Length; i++) { double t = i / (double)Dsp.SR; p = Dsp.Frac(p + d1); q = Dsp.Frac(q + d2); x[i] = (float)(v * 0.3 * lp.Paso(pico.Paso(Dsp.Pulso(p, d1, 0.34) + Dsp.Pulso(q, d2, 0.34))) * Min(1, t / 0.005) * (t < seg ? 1 : Max(0, 1 - (t - seg) / 0.025))); }
        return x;
    }

    // ------------------------------------------------------------------ Reparto: 87 s a 160 ppm
    // Los 15 primeros (40 pulsos) van con los planos de la intro: 5 cargan, 10 portazo, 12 al volante, 16 revientan la persiana, 20 derrape,
    // 21,6 las cajas, 24 el salto, 30 aterriza, y en 32, 34,67 y 37,33 el tres, dos, uno. En el 40 arranca la vuelta, que son 48 compases.
    public static Tema Reparto()
    {
        var t = new Tema("Reparto", 2730, 1, 91 / 0.375, 51) { Fin = 232, VuelveA = 40, RevCola = 0.45, RevTalla = 1.1, EcoPulsos = 0.75, EcoVuelta = 0.25, Meta = -13.5 };
        const double A = 40, B = 72, A2 = 104, C = 136, B2 = 168, D = 200, F = 232;
        var bo = t.G("bombo", -17.5); var ca = t.G("caja", -18, 0.14); var ch = t.G("charles", -27.5); var pl = t.G("platos", -23, 0.15); var to = t.G("toms", -20.5, 0.18); var pa = t.G("palmas", -24, 0.2); var pn = t.G("pandereta", -30, 0.1);
        var kick = Bombo(52, 190, 0.022, 0.2, 0.5, 1.8); var caja = Caja(198, 0.13, 0.85); var plato = Plato(1.1); var ride = Plato(0.22, 5200);
        void Golpazo(double b, double v = 1) { t.Pon(pl, plato(v), b, 1, -0.25); t.Pon(bo, kick(1.15 * v), b); t.Bombos.Add(b); }
        void Baja(double b, double v = 1) { for (int i = 0; i < 8; i++) { t.Pon(to, Tom(220 - 17 * i, 0.15, 0.25)((0.65 + 0.05 * i) * v), b + i * 0.25, 1, -0.5 + i * 0.14); if (i % 2 == 0) t.Pon(ca, caja(0.6 * v), b + i * 0.25); } }

        // ---- la entrada
        t.Bat(bo, kick, "x...x...", 0.5, 0, 10, bombo: true); t.Bat(to, Tom(92, 0.18, 0.2), "x..x..x.x.", 0.5, 0, 10, pan: -0.2); t.Bat(to, Tom(138, 0.14, 0.2), "..x..x...x", 0.5, 0, 10, pan: 0.25); t.Bat(ch, Madera(1900), "x.", 0.5, 0, 10, gan: 0.5);
        t.Bat(pa, Palmada(), ".x", 1, 5, 10); t.Bat(pn, Pandereta(0.05), "xoxo", 0.5, 5, 10);
        Golpazo(10); t.Pon(ca, caja(1.2), 10); t.Bat(ch, Charles(0.03), "x-", 0.5, 10.5, 14); t.Bat(bo, kick, "x", 1, 12, 14, bombo: true);
        for (int i = 0; i < 16; i++) t.Pon(ca, caja(0.25 + 0.055 * i), 14 + i * 0.125, 1, (i & 1) == 0 ? -0.1 : 0.1);
        Golpazo(16, 1.2); Golpazo(20, 1.1); t.Pon(pl, plato(0.9), 21.6, 1, 0.4); t.Pon(ca, caja(1.2), 21.6); t.Bat(bo, kick, "x..x.x..", 0.5, 16, 24, bombo: true); t.Bat(ca, caja, "..x...x.", 0.5, 16, 24); t.Bat(ch, Charles(0.07), "xoxo", 0.5, 16, 24, pan: 0.3);
        Golpazo(24, 1.1); t.Pon(pl, PlatoReves(1.5)(1), 26); Baja(28); t.Pon(t.G("asombro", -22, 0.45), Grito("oh", 13, 1, 1.5), 24.3);
        Golpazo(30, 1.3); t.Pon(ca, caja(1.2), 30); foreach (double x in new[] { 30.5, 31, 31.25, 31.5, 31.75 }) t.Pon(ca, caja(0.7), x);
        // el tres, dos, uno: a cada número, golpe y redoble. El último es el mismo que cierra la vuelta
        void Uno(double b, double fuerza, bool doble) { t.Pon(pl, plato(0.8 * fuerza), b, 1, 0.2); t.Pon(bo, kick(1.1), b); t.Bombos.Add(b); int n = doble ? 16 : 8; for (int i = 0; i < n; i++) t.Pon(ca, caja((0.22 + 0.75 * i / n) * fuerza), b + i * (8 / 3.0) / n, 1, (i & 1) == 0 ? -0.12 : 0.12); }
        Uno(32, 0.7, false); Uno(32 + 8 / 3.0, 0.85, false); var sube = t.G("subida", -25, 0.2); foreach (double b in new[] { A, F }) { Uno(b - 8 / 3.0, 1.05, true); t.Pon(sube, Subida(1, 0.9, 400, 8000, 0.3), b - 8 / 3.0); t.Pon(pl, PlatoReves(0.9)(0.9), b - 2.4); }

        // ---- la batería de la vuelta
        foreach (var (a, b) in new[] { (A, B), (A2, C), (D, F - 8 / 3.0) }) { t.Bat(bo, kick, a == D ? "x.xx.xx." : "x..x.x..", 0.5, a, b, bombo: true); t.Bat(ca, caja, "..x...x.", 0.5, a, b - (a == D ? 0 : 2)); t.Bat(ch, a == A ? Charles(0.05) : ride, a == A ? "xoxo" : "xo", a == A ? 0.5 : 1, a, b, pan: 0.3); }
        foreach (double a in new[] { B, B2 }) { t.Bat(bo, kick, "x...x.x.", 0.5, a, a + 32, bombo: true); t.Bat(ca, caja, "..x...x.", 0.5, a, a + 30); t.Bat(ch, Charles(0.10, 6800), ".x", 0.5, a, a + 32, pan: 0.3); t.Bat(pn, Pandereta(0.05), "o-x-", 0.25, a, a + 32, pan: -0.4); }
        t.Bat(bo, kick, "x...x.x.", 0.5, C, C + 24, bombo: true); t.Bat(to, Tom(92, 0.2, 0.2), "x..x..x.", 0.5, C, C + 24, pan: -0.25); t.Bat(to, Tom(140, 0.15, 0.2), ".x....xx", 0.5, C, C + 24, pan: 0.3); t.Bat(pa, Palmada(), "..x...x.", 0.5, C, C + 24);
        t.Bat(ca, caja, "3344556677889999", 0.5, C + 24, C + 32); t.Bat(ca, caja, "4567", 0.25, C + 30, C + 32, gan: 0.8); t.Bat(bo, kick, "x", 1, C + 24, C + 32, bombo: true);
        foreach (double b in new[] { B, A2, C, D }) { Golpazo(b, 1.1); if (b != D + 1) Baja(b - 2, 0.9); } foreach (double b in new[] { A, A + 16, B + 16, A2 + 16, B2, B2 + 16, D + 16 }) Golpazo(b);

        // ---- bajo
        var ba = t.G("bajo", -16.5, 0, 0, 0.3).Con(Fx.Satura(1.7, 0.6)); var dedo = BajoDedo(0.7, 1.1);
        string Corre(string r) => string.Join(" ", r.Split(' ').Select(n => $"{n}!:.5 {n} {n} {n} {n}! {n} {Nombre(Dsp.Midi(n) + 12)} {n}"));
        string Camina(string r) => string.Join(" ", r.Split(' ').Select(x => { bool m = x[0] == 'm'; double n = Dsp.Midi(x.TrimStart('m')); return $"{Nombre(n)}!:1 {Nombre(n + (m ? 3 : 4))} {Nombre(n + 7)} {Nombre(n + (m ? 10 : 9))}"; }));
        const string rA = "E2 G2 A2 C2 E2 G2 F2 B1", rB = "G2 mE2 C2 D2 G2 mE2 mA2 D2";
        t.Mel(ba, "E2!:.5 E2 G2 E2 A2 E2 G2 A2 B2! -:.5 E2!:.5 E2 G2 E2 A2 E2 G2 A2 B2! B2", dedo, 0, largo: 0.7, espera: 10); t.Mel(ba, "E2!:1.5 -:.5 E2:.5 G2 A2 A#2 B2! B2 B2 B2", dedo, 10, largo: 0.8, espera: 6);
        t.Mel(ba, Corre("E2 G2") + " C2!:3 D2!:1 D2:.5 D2 D2 D2 E2!:.5 -:1.5", dedo, 16, espera: 16); t.Mel(ba, "E2!:8/3 G2!:8/3", dedo, 32, espera: 16 / 3.0); foreach (double b in new[] { A, F }) t.Mel(ba, "A2!:1/3 A2 A2 A2 A#2 A#2 B2 B2", dedo, b - 8 / 3.0, espera: 8 / 3.0);
        t.Mel(ba, Corre(rA), dedo, A, espera: 32); t.Mel(ba, Camina(rB), dedo, B, largo: 0.8, espera: 32); t.Mel(ba, Corre(rA), dedo, A2, espera: 32); t.Mel(ba, Camina(rB), dedo, B2, sube: 2, largo: 0.8, espera: 32);
        const string grave = "E2!:.5 E2 G2 E2 A2 G2 E2 D2 E2!:.5 E2 G2 A2 A#2! A2 G2 E2"; t.Mel(ba, grave + " " + grave + " " + grave + " " + Corre("C2 D2"), dedo, C, espera: 32); t.Mel(ba, Corre("E2 F2 G2 A2 B2 C3 D3") + " B1!:.5 B1 -:1/3", dedo, D, espera: 32 - 8 / 3.0);

        // ---- dos guitarras eléctricas, una a cada lado
        string Rasca(string r) => Quintas(string.Join(" ", r.Split(' ').Select(n => $"{n}!:.5 {n}?:.5 {n}?:.5 {n}!:1 {n}?:.5 {n}!:.5 {n}:.5")));
        for (int lado = -1; lado <= 1; lado += 2)
        {
            var g = t.G(lado < 0 ? "eléctrica izq" : "eléctrica der", -20, 0.1, 0, 0.2).Con(Fx.Hp(110), Fx.Satura(5, 0.92), Fx.Pico(2300, 1, 4), Fx.Lp(5400), Fx.Lp(6500)); var corta = Cuerda(0.62, 0.35, 0.16, 0.3, 0.04); var suena = Cuerda(0.7, 2.4, 0.2, 0.3, 0.07); double pan = 0.75 * lado;
            t.Mel(g, "E2!:.5 E2? G2 E2? A2 E2? G2 A2 B2! -:.5 E2!:.5 E2? G2 E2? A2 E2? G2 A2 B2! -:.5", corta, 0, pan: pan, largo: 0.6, espera: 10); t.Mel(g, Quintas("E2!:1.5 -:2.5 A2!:.5 A#2 B2! B2"), suena, 10, pan: pan, espera: 6);
            t.Mel(g, Rasca("E2 G2") + " " + Quintas("C3!:3 D3!:3 E2!:1 -:1"), suena, 16, pan: pan, espera: 16); t.Mel(g, Quintas("E2!:4/3 -:4/3 G2!:4/3 -:4/3"), suena, 32, pan: pan, espera: 16 / 3.0); foreach (double b in new[] { A, F }) t.Mel(g, Quintas("A2!:4/3 A#2!:2/3 B2!:2/3"), suena, b - 8 / 3.0, pan: pan, espera: 8 / 3.0);
            t.Mel(g, Rasca("E2 G2 A2 C3 E2 G2 F2 B2"), corta, A, pan: pan, espera: 32); t.Mel(g, Rasca("E2 G2 A2 C3 E2 G2 F2 B2"), suena, A2, pan: pan, largo: 0.8, espera: 32); t.Mel(g, Quintas("C3!:4 D3!:4"), suena, C + 24, pan: pan, espera: 8);
            t.Mel(g, Quintas(string.Join(" ", "E2 F2 G2 A2 B2 C3 D3".Split(' ').Select(n => $"{n}!:.5 {n} {n} {n}! {n} {n} {n}! {n}")) + " B2!:1 -:1/3"), suena, D, pan: pan, largo: 0.8, espera: 32 - 8 / 3.0);
        }
        // el rasgueo a contratiempo y el órgano del ska
        const string pB = "G:4 Em:4 C:4 D:4 G:4 Em:4 Am:4 D:4 ", pB2 = "A:4 F#m:4 D:4 E:4 A:4 F#m:4 Bm:4 E:4 "; var sk = t.G("contratiempo", -21.5, 0.12).Con(Fx.Hp(350)); var og = t.G("órgano", -25, 0.15);
        foreach (var (b, q) in new[] { (B, pB), (B2, pB2) }) { t.Aco(sk, q, ".x", 0.5, 62, Rasgueo(Cuerda(0.88, 0.2, 0.12, 0.12, 0.03), 4, 0.4), b, largo: 0.4, espera: 32); t.Aco(og, q, "..xo", 0.25, 60, Bloque(Organo("86800030"), 0.6), b, largo: 0.6, espera: 32); }

        // ---- la guitarra surfera, que lleva el tema
        var su = t.G("surf", -15.5, 0.34, 0.1).Con(Fx.Satura(2.2, 0.6), Fx.Tremolo(8.6, 0.32), Fx.Pico(2600, 1, 3)); var pua = Cuerda(0.93, 1.2, 0.12, 0.1, 0.05);
        const string mA = "E5!:.5 E5 D5 E5!:1 B4:.5 D5 E5 | G5!:1 F#5:.5 E5 D5:1 B4 | C#5!:.5 C#5 B4 C#5!:1 A4:.5 B4 C#5 | E5!:.5 D5 C5 B4 C5:1 D5 | E5!:.5 E5 D5 E5!:1 B4:.5 D5 E5 | G5!:1 A5:.5 B5 A5:1 G5 | A5!:.5 G5 F5 E5 F5:1 A5 | B5!:1.5 A5:.5 F#5 D#5 B4:1";
        t.Mel(su, "E4!:.5 E4 G4 E4 A4 E4 G4 A4 B4! -:.5", pua, 5, espera: 5); t.Mel(su, "E5!:.5 E5 D5 E5!:1 B4:.5 D5 E5 | G5!:1 F#5:.5 E5 D5:1 B4", pua, 16, sube: -12, espera: 8);
        // en el aire, púa a toda velocidad y cada vez más arriba
        t.Mel(su, string.Join(" ", new[] { 64, 67, 71, 72, 74, 76, 78, 79, 81, 83, 84, 86 }.Select(m => $"{Nombre(m)}:.25 {Nombre(m)}")), pua, 24, gan: 0.8, espera: 6);
        t.Mel(su, mA, pua, A, sube: -12, espera: 32); t.Mel(su, mA, pua, A2, sube: -12, espera: 32);
        t.Mel(su, "E4!:.5 E4 G4 E4 A4 G4 E4 D4 | E4!:.5 E4 G4 A4 A#4! A4 G4 E4", pua, C, espera: 8); t.Mel(su, "E4!:.5 E4 G4 E4 A4 G4 E4 D4 | E4!:.5 G4 A4 A#4 B4! D5 B4 A4", pua, C + 16, espera: 8);
        int[] dibujo = { 0, 0, 0, 0, 3, 3, 0, 0, 5, 5, 3, 3, 0, 0, -2, -2 }; t.Mel(su, string.Join(" ", new[] { 64, 65, 67, 69, 71, 72, 74 }.SelectMany((r, i) => dibujo.Select((d, j) => Nombre(r + (i == 1 || i == 5 ? new[] { 0, 0, 0, 0, 4, 4, 0, 0, 7, 7, 4, 4, 0, 0, -1, -1 }[j] : d)) + (j % 8 == 0 ? "!" : "") + ":.25"))) + " B5!:1 -:1/3", pua, D, gan: 0.9, espera: 32 - 8 / 3.0);

        // ---- metales
        const string mB = "B4!:.5 D5 G5 G5!:1 F#5:.5 E5 D5 | E5!:1 B4:.5 E5!:1.5 -:1 | C5!:.5 E5 G5 A5!:1 G5:.5 E5 C5 | D5!:1.5 F#5:.5 A5!:1 -:1 | B4!:.5 D5 G5 G5!:1 F#5:.5 E5 D5 | E5!:1 G5:.5 B5!:1.5 -:1 | C6!:.5 B5 A5 G5!:1 E5:.5 G5 A5 | F#5!:.5 F#5! -:.5 A5!:.5 -:2";
        const string resp = "-:1 B4:.5 D5 E5!:1 D5:.5 B4 | G5!:.5 F#5 E5 D5 E5!:1 -:1", saltos = "G5!:.5 -:1 G5!:.5 -:2 | A5!:.5 -:1 A5!:.5 -:1 B5!:.5 B5!";
        var tr = t.G("trompetas", -17, 0.22, 0.05); var tb = t.G("trombones", -21, 0.2); var sx = t.G("saxo", -20.5, 0.2); var mt = Metal(8, 0.016, 0.006, 6800); var mb = Metal(5, 0.024, 0.004, 3800);
        foreach (var (b, s) in new[] { (B, 0), (B2, 2) }) { t.Mel(tr, mB, mt, b, pan: -0.2, sube: s, largo: 0.84, espera: 32); t.Mel(tb, mB, mb, b, pan: 0.35, sube: s - 12, largo: 0.82, espera: 32); if (b == B2) t.Mel(sx, "D5!:.5 G5 B5 B5!:1 A5:.5 G5 F#5 | G5!:1 E5:.5 G5!:1.5 -:1 | E5!:.5 G5 C6 C6!:1 B5:.5 G5 E5 | F#5!:1.5 A5:.5 D6!:1 -:1 | D5!:.5 G5 B5 B5!:1 A5:.5 G5 F#5 | G5!:1 B5:.5 E6!:1.5 -:1 | E6!:.5 D6 C6 B5!:1 G5:.5 B5 C6 | A5!:.5 A5! -:.5 D6!:.5 -:2", Saxo, b, pan: 0.15, sube: s - 12, largo: 0.86, espera: 32); }
        t.Mel(tr, mA, mt, A2, gan: 0.75, pan: -0.2, largo: 0.8, espera: 32); t.Mel(tb, mA, mb, A2, gan: 0.8, pan: 0.35, sube: -12, largo: 0.8, espera: 32); foreach (double b in new[] { C + 8, C + 16 }) { t.Mel(tr, resp, mt, b, pan: -0.2, largo: 0.8, espera: 8); t.Mel(tb, resp, mb, b, pan: 0.35, sube: -12, largo: 0.8, espera: 8); } t.Mel(tr, saltos, mt, C + 24, pan: -0.2, espera: 8); t.Mel(tb, saltos, mb, C + 24, pan: 0.35, sube: -8, espera: 8);
        t.Mel(tr, "B4!:.5 -:1 B4!:.5 -:2 C5!:.5 -:1 C5!:.5 -:2 D5!:.5 -:1 D5!:.5 -:2 E5!:.5 -:1 E5!:.5 -:2 F#5!:.5 -:1 F#5!:.5 -:2 G5!:.5 -:1 G5!:.5 -:2 A5!:.5 -:1 A5!:.5 A5! A5! A5! A5! B5!:1 -:1/3", mt, D, pan: -0.2, espera: 32 - 8 / 3.0);
        t.Mel(tr, "E5!:1 -:1 | -:4 | G5!:1 -:1", mt, 16, gan: 0.8, pan: -0.2, espera: 8); t.Mel(tr, "E5!:2 G5:1 F#5!:2 A5:1 B5!:1 -:1", mt, 24, pan: -0.2, espera: 8); t.Mel(tb, "C4!:3 D4!:3 E4!:1 -:1", mb, 24, pan: 0.35, espera: 8);

        // ---- el equipo grita y la furgoneta pita
        var gr = t.G("equipo", -22.5, 0.25); foreach (double b in new[] { 9.0, 16, 30, C + 7, C + 15, C + 23, C + 30, C + 31, B + 28.5, B2 + 28.5, A2 + 31 }) t.Pon(gr, Grito("hey", 9), b);
        var cl = t.G("claxon", -23, 0.12); foreach (var (b, x, y) in new[] { (B, "G4", "B4"), (B2, "A4", "C#5") }) foreach (double q in new[] { 7.0, 15, 23 }) { t.Pon(cl, Claxon(x, y, 0.07, 0.9), b + q, 1, 0.1); t.Pon(cl, Claxon(x, y, 0.13, 1), b + q + 0.5, 1, 0.1); }
        t.Pon(cl, Claxon("E4", "G#4", 0.07, 0.9), 11); t.Pon(cl, Claxon("E4", "G#4", 0.16, 1), 11.5);
        return t;
    }

    // ------------------------------------------------------------------ Se acabó el tiempo: 9 s. El sello del carné cae en el pulso 8 (2,86 s)
    public static Tema RepartoFin()
    {
        var t = new Tema("RepartoFin", 330, 1, 11 / 0.3575, 52) { Fin = 9 / 0.3575, RevCola = 0.6, RevTalla = 1.2, EcoPulsos = 0.75, EcoVuelta = 0.25 };
        var bo = t.G("bombo", -18); var ca = t.G("caja", -19, 0.16); var pl = t.G("platos", -21, 0.2); var to = t.G("toms", -20, 0.2); var kick = Bombo(52, 190, 0.022, 0.22, 0.5, 1.8); var caja = Caja(198, 0.13, 0.85);
        void Golpazo(double b, double v = 1) { t.Pon(pl, Plato(1.5)(v), b, 1, -0.2); t.Pon(bo, kick(1.2 * v), b); t.Pon(ca, caja(v), b); t.Bombos.Add(b); }
        Golpazo(0, 1.2); for (int i = 0; i < 16; i++) t.Pon(ca, caja(0.18 + 0.045 * i), 4 + i * 0.25, 1, (i & 1) == 0 ? -0.12 : 0.12); t.Pon(pl, PlatoReves(1.1)(0.9), 8 - 1.1 / 0.3575); Golpazo(8, 1.3);
        t.Bat(bo, kick, "x..x.x..", 0.5, 10, 16, bombo: true); t.Bat(ca, caja, "..x...x.", 0.5, 10, 15); t.Bat(t.G("charles", -28), Charles(0.09, 6800), ".x", 0.5, 10, 16, pan: 0.3); for (int i = 0; i < 4; i++) t.Pon(to, Tom(200 - 28 * i, 0.16, 0.25)(0.8), 15 + i * 0.25, 1, -0.3 + 0.2 * i); Golpazo(16, 1.3);
        t.Mel(t.G("bajo", -17, 0, 0, 0.3).Con(Fx.Satura(1.7, 0.6)), "E2!:2 -:2 D2!:.5 D2 D2 D2 D2 D2 E2 F#2 G2!:2 G2!:1 B2 D3 E3 D3 B2 G2!:3 -:1", BajoDedo(0.7, 1.4), espera: 20);
        for (int lado = -1; lado <= 1; lado += 2) t.Mel(t.G(lado < 0 ? "eléctrica izq" : "eléctrica der", -20.5, 0.12).Con(Fx.Hp(110), Fx.Satura(5, 0.92), Fx.Pico(2300, 1, 4), Fx.Lp(5400)), Quintas("E2!:3 -:1 D3!:.5 D3? D3? D3! D3? D3? D3! D3! G2!:2 -:6 G2!:4"), Cuerda(0.7, 2.6, 0.2, 0.3, 0.08), pan: 0.75 * lado, espera: 20);
        t.Aco(t.G("contratiempo", -22, 0.12).Con(Fx.Hp(350)), "G:4 G:2", ".x", 0.5, 62, Rasgueo(Cuerda(0.88, 0.2, 0.12, 0.12, 0.03), 4, 0.4), 10, largo: 0.4);
        const string m = "G5!:1 F#5:.5 E5!:1.5 -:1 A4:.5 B4 C5 D5 E5 F#5 G5 A5 B5!:2 G5:.5 B5 D6!:1 B5:.5 G5 E5 F#5 G5!:.5 F#5 G5 A5 B5!:3 -:1";
        t.Mel(t.G("trompetas", -16, 0.24, 0.05), m, Metal(8, 0.016, 0.006, 6800), pan: -0.2, largo: 0.86, espera: 20); t.Mel(t.G("trombones", -20, 0.2), m, Metal(5, 0.024, 0.004, 3800), pan: 0.35, sube: -12, largo: 0.86, espera: 20);
        t.Aco(t.G("acorde", -21, 0.3), "G:2 G:6 G:3", "x...............", 0.5, 62, Bloque(Metal(7, 0.02, 0.005, 5600), 0.8), 8, largo: 0.9);
        t.Pon(t.G("equipo", -21, 0.3), Grito("hey", 11), 8); var cl = t.G("claxon", -21, 0.15); t.Pon(cl, Claxon("G4", "B4", 0.07, 0.9), 18.5); t.Pon(cl, Claxon("G4", "B4", 0.2, 1), 19);
        return t;
    }
}
