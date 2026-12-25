// Pantallazo azul, Reiniciar, El pollo, El gusano, Robot y Giro.
// Cada pista dura un número exacto de vueltas de su animación; los momentos en segundos son los de la animación.
using System;
using System.Linq;
using static System.Math;
using static Musica.Ins;

namespace Musica;

public static partial class Temas
{
    /// Se queda atascada: repite un trocito, cada vez más corto.
    static Action<Grupo> Atasco(double desde, double hasta, double trozo) => g =>
    {
        int a = (int)(desde * Dsp.SR), b = (int)(hasta * Dsp.SR), n = (int)(trozo * Dsp.SR), i = a; var o = g.Copia();
        while (i < b) { for (int k = 0; k < n && i < b; k++, i++) { float e = Min(1, Min(k, n - k) / 60f); g.L[i] = o.L[a + k] * e; g.R[i] = o.R[a + k] * e; } if (i > a + (b - a) / 2) n = Max((int)(trozo * Dsp.SR / 2), n / 2); }
    };

    // ------------------------------------------------------------------ 1. Pantallazo azul: 4,7 s x 3
    // Una canción de consola que se cuelga: se atasca (0-0,8), cae como una cinta (0,8-1,42), se estampa, recibe dos calambres y vuelve a arrancar.
    public static Tema Pantallazo()
    {
        var t = new Tema("Baile_Pantallazo", 141, 3, 10, 1) { RevCola = 0.42, EcoPulsos = 0.5, EcoVuelta = 0.3 };
        const double V = 4.7;
        Action<Grupo>[] rota =
        {
            Fx.Barrido(t, p => { double u = p % 10; return u < 2.4 ? 16000 : u < 3 ? 900 : u < 6.4 ? 240 : 240 * Pow(66, Dsp.Suave((u - 6.4) / 0.9)); }, 0.8),
            g => { for (int c = 0; c < 3; c++) { Atasco(c * V, c * V + 0.8, 0.1175)(g); Cinta(c * V + 0.8, c * V + 1.42, 1, 0.04, 0.8)(g); } },
        };
        var bom = t.G("bombo", -19.5).Con(rota); t.Bat(bom, Bombo(52, 210, 0.02, 0.2, 0.35), "x...x...x...x...x...x...x...x...x...x.x.", bombo: true);
        var caj = t.G("caja", -22, 0.06).Con(rota); t.Bat(caj, ChipRuido(0.05, 2), "....x.......x.......x.......x......xx.xx");
        var cha = t.G("charles", -30).Con(rota); t.Bat(cha, ChipRuido(0.012, 1), "x.o.x.o.x.o.x.o.x.o.x.o.x.o.x.o.x.o.xoxo");
        var baj = t.G("bajo", -19, 0, 0, 0.35).Con(rota);
        t.Mel(baj, "C3:.5 C3 G2 C3 C3 G2 | -:1 C3:.5 -:.5 C3:.5 -:.5 G2:.5 -:.5 C3:.5 -:.5 | C3:.5 C3:.5 E3:.5 G3:.5", ChipBajo, 0, espera: 10);
        t.Mel(baj, "A2:.5 A2 E3 A2 A2 E3 | -:1 A2:.5 -:.5 A2:.5 -:.5 E2:.5 -:.5 A2:.5 -:.5 | F2:.5 F2:.5 A2:.5 C3:.5", ChipBajo, 10, espera: 10);
        t.Mel(baj, "F2:.5 F2 C3 F2 F2 C3 | -:1 F2:.5 -:.5 G2:.5 -:.5 D2:.5 -:.5 G2:.5 -:.5 | G2:.5 G2:.5 B2:.5 D3:.5", ChipBajo, 20, espera: 10);
        var mel = t.G("consola", -17, 0.1, 0.16).Con(rota); var con = t.G("arpegio", -24, 0.1).Con(rota);
        t.Mel(mel, "E5+G5:.25 -:.25 G5+C6:.5 C5+E5+G5+C6:2 -:4 C5:1/6 E5 G5 C6 E6 G6 | E6!:.25 D6:.25 C6:.5 G5:.25 A5:.25 C6:.5", Chip(0.25), espera: 10);
        t.Mel(mel, "C5+E5:.25 -:.25 E5+A5:.5 A4+C5+E5+A5:2 -:4 A4:1/6 C5 E5 A5 C6 E6 | D6!:.25 C6:.25 A5:.5 C6:.25 A5:.25 F5:.5", Chip(0.25), 10, espera: 10);
        t.Mel(mel, "A4+C5:.25 -:.25 C5+F5:.5 F4+A4+C5+F5:2 -:4 G4:1/6 B4 D5 G5 B5 D6 | F6!:.25 E6:.25 D6:.5 B5:.25 D6:.25 G6:.5", Chip(0.25), 20, espera: 10);
        t.Arp(con, "C:10 Am:3 Am:5 F:2 F:3 G:7", "01230123", 0.25, 60, Chip(0.125, 0.08, 0.1), largo: 0.8, espera: 30);
        // lo que le pasa: esto no se cuelga
        var gol = t.G("trompazo", -17, 0.22); var luz = t.G("calambre", -22, 0.1); var err = t.G("error", -23, 0.12); var red = t.G("zumbido", -34);
        for (int c = 0; c < 3; c++)
        {
            double P(double seg) => t.Pul(c * V + seg);
            t.Pon(gol, Bombo(40, 150, 0.035, 0.5, 0.6, 2.2)(1), P(1.42)); t.Pon(gol, Tom(86, 0.16, 0.5)(0.8), P(1.42)); t.Pon(gol, Plato(0.35, 2600)(0.35), P(1.42), 1, 0.2);
            t.Pon(gol, Tom(98, 0.1, 0.3)(0.42), P(1.70), 1, -0.2); t.Pon(gol, Tom(110, 0.07, 0.3)(0.22), P(1.99), 1, 0.2);
            t.Pon(err, Chip(0.5, 5, 0.9, 0)(233, 0.13, 0.8), P(1.52)); t.Pon(err, Chip(0.5, 5, 0.9, 0)(185, 0.3, 0.8), P(1.68));
            t.Pon(luz, Calambre(0.42), P(1.99), 1, -0.45); t.Pon(luz, Zap(0.12, 5200, 300, 0.7), P(2.0), 1, 0.3); t.Pon(luz, Calambre(0.32), P(2.74), 1, 0.45); t.Pon(luz, Zap(0.1, 6200, 420, 0.7), P(2.75), 1, -0.3);
            t.Pon(red, Zumbido(1.9), P(1.45)); t.Pon(gol, Subida(0.55, 0.32, 500, 6000, 0.3), P(3.2)); t.Pon(gol, Plato(0.6)(0.4), P(3.76), 1, -0.25);
        }
        return t;
    }
    static float[] Zumbido(double seg) => Voz(seg, _ => 100, new[] { (0.0, 'u'), (seg, 'o') }, 0, 0.02, 0.9);

    // ------------------------------------------------------------------ 2. Reiniciar: 5,1 s x 3
    // Musiquilla de llamada en espera; dos tirones, fuera el enchufe (1,26), se apaga, duerme, cuatro empujones (2,9 3,18 3,46 3,74) y arranca (4,08).
    public static Tema Reiniciar()
    {
        var t = new Tema("Baile_Reiniciar", 153, 3, 9, 2) { RevCola = 0.55, EcoPulsos = 0.75, EcoVuelta = 0.32 };
        const double V = 5.1; double Vol(double p) { double s = t.Seg(p) % V; return s < 2.02 || s > 4.0 ? 1 : 0; }
        Action<Grupo>[] apaga = { Fx.Volumen(t, Vol), g => { for (int c = 0; c < 3; c++) Cinta(c * V + 1.28, c * V + 2.02, 1, 0.02, 0.7)(g); } };
        var bom = t.G("bombo", -20.5).Con(apaga); t.Bat(bom, Bombo(52, 160, 0.024, 0.22, 0.25), "x.....x...x....................x...", swing: 0.12, bombo: true);
        var caj = t.G("caja", -23, 0.12).Con(apaga); t.Bat(caj, Caja(196, 0.12, 0.7), "....x..-....x...............-...x.-.", swing: 0.12);
        var cha = t.G("charles", -30).Con(apaga); t.Bat(cha, Charles(0.03), "x-o-x-o-x-o-x-o-x-o-x-o-x-o-x-o-x-o-", swing: 0.12, pan: 0.2);
        var baj = t.G("bajo", -18.5, 0, 0, 0.3).Con(apaga); var ep = t.G("piano eléctrico", -21, 0.18, 0.05).Con(Fx.Tremolo(4.7, 0.25, true), Fx.Coro(12, 2.5, 0.6, 0.35)).Con(apaga);
        var mel = t.G("vibráfono", -20, 0.22, 0.22).Con(apaga); var pad = t.G("arranque", -20, 0.35);
        string[] ac = { "G13", "Cmaj9", "Fmaj9" }, sale = { "Cmaj9", "Fmaj9", "G13" }, siete = { "G7", "C7", "D7" };
        string[] b1 = { "G2:.75 G2:.25 B2:.5 D3:.75 F3:.75", "C3:.75 C3:.25 E3:.5 G3:.75 A3:.75", "F2:.75 F2:.25 A2:.5 C3:.75 D3:.75" }, b2 = { "C3:.75 C3:.25 E2:.5 G2:.5", "F2:.75 F2:.25 A2:.5 C3:.5", "G2:.75 G2:.25 D3:.5 F2:.5" };
        string[] m1 = { "B5:.5 D6:.25 >B5:.75 A5:.5 F5:1", "G5:.5 B5:.25 G5:.75 E5:.5 D5:1", "A5:.5 C6:.25 A5:.75 G5:.5 E5:1" }, m2 = { "E5:.25 G5:.25 B5:.5 D6:.5 C6:.5", "A5:.25 C6:.25 E6:.5 G6:.5 E6:.5", "F6:.25 E6:.25 D6:.5 B5:.5 A5:.5" };
        var tir = t.G("tirones", -23, 0.1); var emp = t.G("empujones", -18.5, 0.15); var dor = t.G("dormido", -30, 0.25); int[][] sube = { new[] { 55, 59, 62, 65 }, new[] { 60, 64, 67, 70 }, new[] { 62, 66, 69, 72 } };
        for (int c = 0; c < 3; c++)
        {
            double b = c * 9; double P(double seg) => t.Pul(c * V + seg);
            t.Aco(ep, $"{ac[c]}:3", "x..o..x..o..", 0.25, 57, Bloque(PianoElectrico), b); t.Aco(ep, $"{sale[c]}:2", "x..o..x.", 0.25, 57, Bloque(PianoElectrico), b + 7.2);
            t.Mel(baj, b1[c], BajoDedo(), b, espera: 3); t.Mel(baj, b2[c], BajoDedo(), b + 7.2); t.Mel(mel, m1[c], Campanita, b, espera: 3, swing: 0.06); t.Mel(mel, m2[c], Campanita, b + 7.2);
            t.Pon(tir, Tiron(0.26, 210, 420), P(0.6), 1, -0.15); t.Pon(tir, Tiron(0.27, 240, 560), P(0.9), 1.15, 0.15); t.Pon(tir, Tapon(1.2), P(1.26)); t.Pon(tir, Zap(0.7, 1400, 45, 0.55), P(1.3));
            // duerme: el piloto y la respiración
            for (int k = 0; k < 2; k++) t.Pon(dor, Campanita(1245, 0.1, 0.5), P(2.16 + k * 0.42), 1, 0.3); t.Pon(dor, Aire(0.75, 260, 700, 0.7, 2.2, 0.9), P(2.1), 1, -0.3);
            double[] cuando = { 2.9, 3.18, 3.46, 3.74 };
            for (int k = 0; k < 4; k++)
            {
                double f = Dsp.Frec(sube[c][k]), v = 0.7 + 0.13 * k; t.Pon(emp, Metal(5, 0.012)(f, 0.13, v), P(cuando[k]), 0.8, -0.2); t.Pon(emp, Pellizco(700, 5000, 0.07)(f * 2, 0.16, v), P(cuando[k]), 0.7, 0.2);
                t.Pon(emp, Caja(170 + 14 * k, 0.09, 0.7)(v), P(cuando[k]), 0.7); t.Pon(emp, Bombo(55, 130, 0.02, 0.14)(v), P(cuando[k]), 0.8);
            }
            var no = Dsp.Acorde(sale[c], 57); t.Pon(pad, Supersierra(900, 3800, 0.5, 0.012, 0.55, 0.5, 0.12)(no, 0.85, 1, 0), P(4.08)); t.Pon(pad, Plato(0.8)(0.35), P(4.08), 1, 0.2); t.Pon(pad, Bombo(48, 170, 0.03, 0.35)(1), P(4.08), 0.9);
            for (int k = 0; k < 5; k++) t.Pon(pad, Campanita(Dsp.Frec(no[k % no.Count] + 24 + 12 * (k / no.Count)), 0.4, 0.34), P(4.08 + k * 0.055), 1, -0.5 + k * 0.25);
        }
        return t;
    }

    // ------------------------------------------------------------------ 3. El pollo: 8 pasos x 4 vueltas
    // Verbena de corral en sol: tuba, banjo y una gallina de solista; la trompeta con sordina le contesta.
    public static Tema Pollo()
    {
        var t = new Tema("Baile_Pollo", 101, 4, 8, 3) { RevCola = 0.36, RevTalla = 0.8, EcoPulsos = 0.5, EcoVuelta = 0.2 };
        t.Bat(t.G("bombo", -20.5), Bombo(58, 150, 0.02, 0.18, 0.35), "x...x... x...x.x.", 0.5, bombo: true);
        t.Bat(t.G("caja", -22.5, 0.12), Caja(215, 0.1, 0.65), "..x...x. ..x..-x- ..x...x. ..x.oxxo", 0.5);
        t.Bat(t.G("tabla de lavar", -30, 0.05), Maraca(0.022, 5200, 0.004), "xoxoxoxoxoxoxoxo", 0.25, pan: -0.35, swing: 0.1);
        t.Bat(t.G("pandereta", -31, 0.1), Pandereta(), ".x.x.x.x", 0.5, pan: 0.4);
        t.Bat(t.G("cencerro", -31, 0.1), Cencerro(640), "x.......x.......x.......x.x.x...", 0.5, pan: 0.25);
        t.Mel(t.G("tuba", -18.5, 0.08), "G2:1 - D2 - | G2 - D2 - | C3 - G2 - | G2 - B2 D3 | G2 - D2 - | E2 - B2 - | A2 - D2 F#2 | G2 D2 G2 -", Tuba, largo: 0.72, espera: 32);
        var ban = t.G("banjo", -22, 0.1).Con(Fx.Hp(220), Fx.Pico(720, 1.4, 5), Fx.Pico(2600, 1.2, 4));
        t.Arp(ban, "G:4 G:4 C:4 G:4 G:4 Em:4 A7:2 D7:2 G:4", "02130213", 0.5, 55, Cuerda(0.82, 0.55, 0.12, 0.15), largo: 1.3, pan: -0.3, swing: 0.08, espera: 32);
        t.Aco(ban, "G:4 G:4 C:4 G:4 G:4 Em:4 A7:2 D7:2 G:4", "..x...x.", 0.5, 60, Rasgueo(Cuerda(0.82, 0.3, 0.12, 0.15), 6, 0.3), largo: 0.6, gan: 0.7, espera: 32);
        var co = t.G("gallina", -16.5, 0.12, 0.08);
        t.Mel(co, "G4:.5 G4 B4 G4 D5!:1 -:1 | B4:.5 B4 D5 B4 G5!:1 -:1 | -:8 | G4:.5 G4 B4 G4 D5!:1 -:1 | G4:.5 B4 E5 B4 G5!:1 -:1 | -:3 D5:.5 D5:.5 | G4:.5 -:1 -:2.5", Cacareo, espera: 32);
        t.Mel(co, "-:10 C5?:.5 E5?:.5 -:1 G5?:.5 -:3.5 | -:16", Cacareo, gan: 0.8, pan: 0.5, espera: 32);
        t.Pon(co, Gallo(1), 29.5, 1.05, 0.1);
        var so = t.G("sordina", -18, 0.16);
        t.Mel(so, "-:8 | E5!:.5 - E5 D5 C5 E5 G5!:1 | D5:.5 B4 G4 A4 B4:1 -:1 | -:8 | E5!:.5 C#5 A4 C#5 D5 C5 A4 F#4 | G4!:1 B4:.5 -:2.5", Sordina, pan: 0.2, espera: 32);
        return t;
    }
    /// Quiquiriquí
    static float[] Gallo(double v)
    {
        double[] d = { 0.11, 0.1, 0.12, 0.58 }, f = { 620, 700, 780, 930 }; double b = 0; var r = new float[(int)(1.05 * Dsp.SR)];
        for (int k = 0; k < 4; k++)
        {
            double s = d[k], g = f[k]; bool fin = k == 3; var x = Voz(s, t => g * (fin ? Dsp.Curva(t / s, 0, 0.82, 0.15, 1.08, 0.5, 1.02, 1, 0.6) * (1 + 0.025 * Sin(2 * PI * 24 * t)) : Dsp.Curva(t / s, 0, 0.9, 0.5, 1.05, 1, 0.92)), new[] { (0.0, 'i'), (s * 0.7, 'i'), (s, fin ? 'o' : 'i') }, 0.004, 0.18, 1.35, t => Min(1, t / 0.006) * Dsp.Suave((s - t) / (s * 0.3)));
            int o = (int)(b * Dsp.SR); for (int i = 0; i < x.Length && o + i < r.Length; i++) r[o + i] += (float)(x[i] * v * (fin ? 1 : 0.75)); b += s + 0.018;
        }
        return r;
    }

    // ------------------------------------------------------------------ 4. El gusano: 1,5 s x 8 (dos pulsos por ola, a 80)
    // Breakdance de cartón en el suelo: batería rota con swing y un bajo que abre la boca una vez por ola.
    public static Tema Gusano()
    {
        var t = new Tema("Baile_Gusano", 45, 8, 2, 4) { RevCola = 0.5, EcoPulsos = 0.75, EcoVuelta = 0.42 };
        t.Bat(t.G("bombo", -18), Bombo(48, 190, 0.026, 0.3, 0.4, 2), "x..x......x..... x..x......x..x.. x..x......x..... x..x..x...x..x..", swing: 0.2, bombo: true);
        t.Bat(t.G("caja", -19.5, 0.14).Con(Fx.Satura(1)), Caja(180, 0.17, 0.85), "....X..-.-..X... ....X..-.-..X..- ....X..-.-..X... ....X..-.o..X.xx", swing: 0.2);
        var cha = t.G("charles", -28, 0.03); t.Bat(cha, Charles(0.035), "x-o-x-o-x-o-x-o- x-o-x-o-x-o-x...", swing: 0.2, pan: 0.22); t.Bat(cha, Charles(0.2, 6500), "................ ..............x.", swing: 0.2, pan: 0.22);
        t.Bat(t.G("congas", -27, 0.12), Conga(230), "......x..o....x. ...x..x..o.x....", swing: 0.2, pan: -0.4);
        var baj = t.G("bajo gusano", -16.5, 0.02, 0, 0.3);
        t.Linea(baj, "E2:.5 >E3:.25 >D3 E2:.5 G2:.25 A2 E2:.5 B2:.25 >A2 G2:.5 D2 | A2:.5 >A3:.25 >G3 A2:.5 C3:.25 >C#3 E3:.5 D3 C#3 >B2 | E2:.5 >E3:.25 >D3 E2:.5 G2:.25 A2 E2:.5 B2:.25 >A2 G2:.5 D2 | A2:.5 >A3:.25 >G3 A2:.5 G2:.25 A2 B2 B2 >D3 >B2 A2 F#2 D#2:.5",
            Uau(s => 240 + 1750 * Pow(0.5 - 0.5 * Cos(2 * PI * s / 1.5), 1.6)), resbala: 0.09, ataque: 0.006, suelta: 0.05, espera: 16);
        t.Aco(t.G("órgano", -23.5, 0.16, 0.1).Con(Fx.Coro(8, 1.6, 5.8, 0.5)), "Em7:4 A9:4 Em7:4 A9:2 B7#9:2", "x.....x.......o. x..x......x.....", 0.25, 57, Bloque(Organo("80860040")), largo: 0.55, swing: 0.2, espera: 16);
        t.Aco(t.G("metales", -21, 0.2, 0.12), "Em7:4 A9:4 Em7:4 A9:2 B7#9:2", "x............... ..........x..x..", 0.25, 62, Bloque(Metal(6, 0.014), 0.6), largo: 0.4, swing: 0.2, espera: 16);
        t.Linea(t.G("solista", -18.5, 0.16, 0.3), "-:4 | -:.5 E5:.25 >G5 A5:.75 >G5:.25 E5:.5 D5 >E5:1 | -:4 | -:.5 B5:.25 >D6 B5:.5 A5:.25 G5 F#5:.5 A5 >B5:1", Solista(2600, 0.6, 0.012), resbala: 0.08, suelta: 0.09, espera: 16);
        // el DJ rasca donde el solista descansa
        var ras = t.G("rasca", -21.5, 0.08, 0.1); var ah = Voz(0.6, _ => 245, new[] { (0.0, 'a'), (0.6, 'e') }, 0.03, 0.2, 1.05);
        double s4 = t.Seg(0.25), s8 = s4 / 2;
        var r1 = Rasca(ah, (s4, 0.02, 0.24), (s4, 0.24, 0.02), (s8, 0.02, 0.15), (s8, 0.15, 0.02), (s4, 0.02, 0.3)); var r2 = Rasca(ah, (s8, 0.02, 0.18), (s8, 0.18, 0.02), (s8, 0.02, 0.18), (s8, 0.18, 0.02), (s4, 0.02, 0.26), (s4, 0.26, 0.02));
        t.Pon(ras, r1, 2.5, 1, 0.3); t.Pon(ras, r2, 10.5, 1, -0.3); t.Pon(ras, r1, 1, 0.5, -0.3);
        t.Pon(t.G("surcos", -40), Surcos(12), 0);
        return t;
    }

    // ------------------------------------------------------------------ 5. Robot: 8 posturas de medio segundo x 4
    // Electro de los primeros robots: caja de ritmos, secuencia en re menor, voz metálica y un motorcito en cada cambio de postura.
    public static Tema Robot_()
    {
        var t = new Tema("Baile_Robot", 120, 4, 8, 5) { RevCola = 0.5, EcoPulsos = 0.75, EcoVuelta = 0.4, RevBrillo = 7000 };
        t.Bat(t.G("bombo", -18.5), Bombo(46, 150, 0.03, 0.4, 0.3, 1.8), "x.....x...x..... x.....x...x.x...", bombo: true);
        var caj = t.G("caja", -20.5, 0.16); t.Bat(caj, Caja(205, 0.13, 0.9, 5200), "....x.......x... ....x.......x..o"); t.Bat(caj, Palmada(1350, 0.1), "....x.......x...", gan: 0.6);
        var cha = t.G("charles", -28); t.Bat(cha, Charles(0.028, 8000), "xoxoxoxoxo.oxoxo", pan: 0.15); t.Bat(cha, Charles(0.18, 7000), "..........x.....", pan: 0.15);
        t.Bat(t.G("cencerro", -29, 0.1, 0.1), Cencerro(), "..x..x..x..x..x.", pan: -0.35); t.Bat(t.G("bloques", -30, 0.12, 0.15), Madera(1900, 0.014), "x..x..x...x.x...", pan: 0.45);
        string s = "D2:.25 - D2 D3 - D2 - C3 D2 - F2 - G2 - A2 C3 | "; string sib = "Bb1:.25 - Bb1 Bb2 - Bb1 - A2 Bb1 - D2 - F2 - G2 A2 | ", doo = "C2:.25 - C2 C3 - C2 - Bb2 C2 - E2 - G2 - A2 B2 | ", la = "A1:.25 - A1 A2 - A1 - G2 A1 - C#2 - E2 - G2 A2 | ";
        t.Mel(t.G("secuencia", -18.5, 0.02, 0, 0.35), s + s + sib + sib + doo + doo + s + la, BajoSinte(380, 2300, 0.075, 2.6, 1.7, 0.45, 0.3, 0.03), largo: 0.8, hum: 0, espera: 32);
        string ru = "Dm:8 Bb:8 C:8 Dm:4 A7:4";
        t.Aco(t.G("robots", -18.5, 0.14, 0.14).Con(Fx.Coro(9, 1.2, 0.8, 0.4)), ru, "x.x..xx. x.x.x... x.x..xx. x..xx...", 0.5, 53, (n, d, v, k) => Bloque(Robot(k % 4 == 3 ? "ei" : k % 2 == 0 ? "o" : "a"), 0.5)(n, d, v, k), largo: 0.62, hum: 0, espera: 32);
        var pit = t.G("pitidos", -19.5, 0.16, 0.26);
        t.Mel(pit, "D5:.5 - F5 - A5:.25 G5 F5:.5 D5 - | C5 - D5 -:1.5 A4:.5 C5 | D5:.5 - F5 - Bb5:.25 A5 F5:.5 D5 - | F5 - G5 -:1.5 A5:.5 Bb5 | C6:.5 - G5 - E5:.25 F5 G5:.5 C5 - | E5 - G5 -:1.5 Bb5:.5 G5 | A5:.5 - F5 - D5:.25 E5 F5:.5 A5 - | G5 - E5 - C#5:.25 E5 G5 Bb5 A5:1", Chip(0.5, 0.3, 0.5, 0.004), largo: 0.6, hum: 0, espera: 32);
        t.Aco(t.G("colchón", -28, 0.3, 0, 0.3), ru, "x...............", 0.5, 58, Colchon(1100, 0.3, 0.5), largo: 1, espera: 32);
        // una articulación por pulso
        var se = t.G("servos", -28, 0.08); double[] f = { 220, 310, 180, 400, 260, 350, 200, 290 };
        for (int i = 0; i < 32; i++) t.Pon(se, Servo(0.13, f[i % 8], f[(i * 3 + 1) % 8] * 1.3), i - t.Pul(0.02), 1, i % 2 == 0 ? -0.5 : 0.5);
        t.Pon(se, Zap(0.5, 3200, 90, 0.8), 28, 1, 0.3);
        return t;
    }

    // ------------------------------------------------------------------ 6. Giro: 3,1 s x 4
    // Número de circo: redoble al coger carrerilla, remolino en las dos vueltas (0,62-1,7) y ¡ta (1,70) chán (1,95)!
    public static Tema Giro()
    {
        var t = new Tema("Baile_Giro", 93, 4, 8, 6) { RevCola = 0.62, RevAntes = 0.025, EcoPulsos = 0.5 };
        const double V = 3.1; string[] sept = { "G7", "C7", "D7", "G7" }, res = { "C", "F", "G", "C" };
        double[] raizS = { 43, 48, 50, 43 }, raizR = { 48, 53, 55, 48 }, arriba = { 76, 81, 83, 84 };   // la nota de arriba del «chán»: mi, la, si, do
        string[] corre = { "G4 A4 B4 C5 D5 E5 F5 G5 A5 B5 C6 D6", "C5 D5 E5 F5 G5 A5 Bb5 C6 D6 E6 F6 G6", "D5 E5 F#5 G5 A5 B5 C6 D6 E6 F#6 G6 A6", "G5 F5 E5 F5 G5 A5 B5 A5 B5 C6 D6 F6" };
        string[] pica = { "G4:.5 G4 G4 G4 C5:.5", "C5:.5 C5 C5 C5 D5:.5", "D5:.5 D5 B4 D5 G5:.5", "G4:.5 G4 A4 B4 G4:.5" };
        var bom = t.G("bombo", -20, 0.12); var caj = t.G("redoble", -22, 0.16); var pla = t.G("platos", -26, 0.2); var tim = t.G("timbales", -22, 0.25);
        var tub = t.G("tuba", -19.5, 0.12); var pah = t.G("contratiempo", -24, 0.14); var cor = t.G("carrerilla", -19, 0.2, 0.08); var met = t.G("metales", -15.5, 0.24); var sil = t.G("silbato", -24, 0.2); var air = t.G("remolino", -26, 0.1); var tro = t.G("trompetas", -19, 0.2);
        for (int c = 0; c < 4; c++)
        {
            double b = c * 8; double P(double s) => t.Pul(c * V + s);
            // carrerilla: el redoble crece hasta el salto
            for (int k = 0; k < 13; k++) t.Pon(caj, Caja(200, 0.07, 0.8)(0.25 + 0.06 * k), b + k * 0.125, 1, 0.1 * Sin(k)); for (int k = 0; k < 22; k++) t.Pon(caj, Caja(200, 0.06, 0.8)(0.35 + 0.02 * k), b + 1.625 + k * 0.125, 0.7);
            t.Pon(tim, Timbal(Dsp.Frec(raizS[c]))(0.8), b); t.Pon(tim, Timbal(Dsp.Frec(raizR[c]))(1), P(1.95)); t.Pon(tim, Timbal(Dsp.Frec(raizS[c]))(0.7), P(1.70));
            // chim-pum de circo por debajo
            for (int k = 0; k < 4; k++) { if (k % 2 == 0) { t.Pon(tub, Tuba(Dsp.Frec(k == 0 ? raizS[c] : raizS[c] + (raizS[c] > 46 ? -5 : 7)), 0.26, 0.9), b + k); t.Pon(bom, Bombo(54, 120, 0.02, 0.2)(0.8), b + k); } else t.Pon(pah, Bloque(Acordeon)(Dsp.Acorde(sept[c], 60), 0.13, 0.8, 0), b + k); }
            t.Mel(cor, string.Join(" ", corre[c].Split(' ').Select(n => n + ":" + "2.79/12")), Acordeon, b + 1.6, 0.8, -0.2, largo: 0.95); t.Mel(cor, string.Join(" ", corre[c].Split(' ').Select(n => n + ":" + "2.79/12")), Campanita, b + 1.6, 0.5, 0.35, sube: 12);
            t.Linea(sil, "C5:.6 >C5:1 >G6:2.7", Silbido(0.004), b + 0.1, resbala: 0.95, ataque: 0.05, suelta: 0.03); t.Pon(air, Aire(0.62, 350, 2600, 0.6), P(0.62), 1, -0.7); t.Pon(air, Aire(0.62, 500, 3600, 0.6), P(1.12), 1, 0.7);
            // ¡ta-chán!
            var no = Dsp.Acorde(res[c], 60); no.Add(arriba[c]); no.Insert(0, no[0] - 12);
            t.Pon(met, Bloque(Metal(6.5, 0.012), 0.7)(no, 0.12, 0.95, 0), P(1.70)); t.Pon(met, Bloque(Metal(7.5, 0.016, 0.008), 0.7)(no, 0.98, 1.1, 0), P(1.95));
            t.Pon(tub, Tuba(Dsp.Frec(raizR[c] - 12), 0.14, 0.9), P(1.70)); t.Pon(tub, Tuba(Dsp.Frec(raizR[c] - 12), 0.8, 1.1), P(1.95)); t.Pon(bom, Bombo(50, 140, 0.025, 0.25, 0.4)(0.8), P(1.70)); t.Pon(bom, Bombo(46, 160, 0.03, 0.42, 0.4)(1.1), P(1.95));
            t.Pon(pla, Plato(0.3)(0.6), P(1.70), 1, -0.2); t.Pon(pla, Plato(1.1)(1), P(1.95), 1, 0.2); t.Pon(caj, Caja(190, 0.16, 0.9)(1), P(1.70)); t.Pon(caj, Caja(180, 0.2, 0.95)(1.15), P(1.95));
            // para enganchar con el siguiente
            t.Mel(tro, pica[c], Sordina, b + 6.5, 1, 0.25, largo: 0.7); t.Bat(caj, Caja(210, 0.09, 0.75), "o.oxx.", 0.25, b + 6.5, b + 8, 0.8);
        }
        return t;
    }
}
