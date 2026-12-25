// Cosaco, Onda, Tornillo, Flamenco, Sardana y DJ.
using System;
using System.Linq;
using static System.Math;
using static Musica.Ins;

namespace Musica;

public static partial class Temas
{
    // ------------------------------------------------------------------ 13. Cosaco: 8 patadas x 4, a 143
    // Fiesta de pueblo con acordeón y balalaicas, y la gente gritando en cada vuelta.
    public static Tema Cosaco()
    {
        var t = new Tema("Baile_Cosaco", 101, 4, 8, 13) { RevCola = 0.5, EcoPulsos = 0.5, EcoVuelta = 0.15 };
        const string rueda = "Dm:4 A7:4 Dm:4 A7:2 Dm:2 F:4 C:4 Gm:2 A7:2 Dm:4";
        t.Bat(t.G("bombo", -19.5), Bombo(54, 140, 0.024, 0.22, 0.35, 1.6), "x.x.x.x.", 0.5, bombo: true);
        t.Bat(t.G("caja", -23, 0.1), Caja(220, 0.09, 0.7), ".x.x.x.x.x.x.xoo", 0.5);
        t.Bat(t.G("pandereta", -27, 0.1), Pandereta(), "x-o-x-o-x-o-xxoo", 0.25, pan: 0.35);
        var pal = t.G("palmas", -24, 0.16); t.Bat(pal, Palmada(1150, 0.1), "................ .x.x.x.x.x.x.x.x", 0.5);
        t.Mel(t.G("contrabajo", -18.5, 0.04), "D2:1 A2 D2 A2 | A1 E2 A1 C#2 | D2 A2 D2 F2 | A1 E2 D2 A1 | F2 C2 F2 A2 | C2 G2 C2 E2 | G1 D2 A1 E2 | D2 A1 D2:.5 A2 D2:1", Contrabajo(0.6), largo: 0.7, espera: 32);
        t.Aco(t.G("contratiempo", -23, 0.12), rueda, ".x", 0.5, 57, Bloque(Acordeon, 0.3), largo: 0.45, espera: 32);
        string mel = "D5:.5 E5 F5 D5 A5!:1 F5 | E5:.5 F5 G5 E5 C#5!:1 A4 | D5:.5 E5 F5 G5 A5 Bb5 A5 F5 | G5:.5 E5 C#5 E5 D5!:1 -:1 | A5:.25 A5 A5:.5 C6 A5 F5!:1 C5 | G5:.25 G5 G5:.5 Bb5 G5 E5!:1 C5 | Bb5:.5 A5 G5 F5 E5 D5 C#5 E5 | D5:.5 A4 D5 F5 D5!:1 -:1";
        t.Mel(t.G("acordeón", -17, 0.16), mel, Acordeon, pan: -0.15, largo: 0.85, espera: 32);
        // las balalaicas repiten cada nota con la púa
        var bal = t.G("balalaicas", -18.5, 0.16).Con(Fx.Hp(260), Fx.Pico(2400, 1, 4)); var cu = Cuerda(0.78, 0.7, 0.13, 0.15, 0.05);
        foreach (var n in Tema.Leer(mel)) { int veces = (int)Round(n.Dura / 0.125); for (int k = 0; k < veces; k++) t.Pon(bal, cu(Dsp.Frec(n.Midi) * (1 + 0.0015 * (k % 2)), t.Seg(0.12), n.Fuerza * (k == 0 ? 1 : 0.62)), n.Pulso + k * 0.125, 1, k % 2 == 0 ? 0.25 : 0.5); }
        t.Mel(t.G("segunda voz", -23, 0.18), "-:16 | F5:.25 F5 F5:.5 A5 F5 C5:1 A4 | E5:.25 E5 E5:.5 G5 E5 C5:1 G4 | G5:.5 F5 D5 D5 C#5 A4 A4 C#5 | A4:.5 F4 A4 D5 A4:1 -:1", Acordeon, pan: 0.45, largo: 0.85, espera: 32);
        var gri = t.G("gritos", -18.5, 0.24); t.Pon(gri, Grito("hey", 13, 1.1, 0.3), 15); t.Pon(gri, Grito("hey", 15, 1.25, 0.32), 31); t.Pon(gri, Grito("hey", 7, 0.6, 0.24), 7); t.Pon(gri, Grito("hey", 7, 0.7, 0.24), 23); for (int k = 0; k < 4; k++) t.Pon(gri, Grito("oh", 6, 0.35 + 0.1 * k, 0.2), 27 + k);
        t.Pon(t.G("plato", -29, 0.2), Plato(0.9)(1), 0, 1, 0.25);
        return t;
    }

    // ------------------------------------------------------------------ 14. La onda: 4 s x 4 (ocho pulsos, a 120)
    // Eléctrica y líquida: el arpegio cruza de una mano a la otra y vuelve.
    public static Tema Onda()
    {
        var t = new Tema("Baile_Onda", 120, 4, 8, 14) { RevCola = 0.66, RevBrillo = 6500, EcoPulsos = 0.75, EcoVuelta = 0.44 };
        const string rueda = "Fm9:8 Dbmaj7:8 Bbm9:8 C7#9:8"; double Lado(double p) => -0.85 * Cos(PI * p / 4);   // de izquierda a derecha en cuatro pulsos y vuelta
        t.Bat(t.G("bombo", -18.5), Bombo(47, 160, 0.028, 0.34, 0.35, 1.8), "x.....x...x..... x..x......x..x..", bombo: true);
        var caj = t.G("caja", -20.5, 0.18); t.Bat(caj, Palmada(1300, 0.12), "....x.......x..."); t.Bat(caj, Caja(200, 0.13, 0.8), "....x.......x..o ....x..-....x.-.", gan: 0.6);
        var ch = t.G("charles", -28); t.Bat(ch, Charles(0.026, 8000), "x-xox-xox-xox-xo", pan: 0.15); t.Bat(ch, Charles(0.17, 7000), "..............x.", pan: 0.15);
        t.Bat(t.G("dedos", -29, 0.3, 0.2), Chasquido(), "..........x..... ......x.........", pan: -0.4);
        string B(string a, string b, string c, string d, string e, string f) => $"{a}:.5 -:.25 {a}:.25 {b} {c} {d}:.5 -:.5 {e}:.25 {f} {d} {b} {c} -:.25 ";
        string b1 = B("F2", "Ab2", "Bb2", "C3", "Eb3", "F3"), b2 = B("Db2", "F2", "Gb2", "Ab2", "C3", "Db3"), b3 = B("Bb1", "Db2", "Eb2", "F2", "Ab2", "Bb2"), b4 = B("C2", "E2", "F2", "G2", "Bb2", "C3");
        t.Mel(t.G("bajo", -17.5, 0, 0, 0.25), b1 + b1 + b2 + b2 + b3 + b3 + b4 + b4, BajoSinte(300, 1500, 0.12, 2.1, 1.7, 0.65, 0.45, 0.04), largo: 0.85, espera: 32);
        // sube de izquierda a derecha y baja de derecha a izquierda
        t.Arp(t.G("cristal", -18, 0.26, 0.22), rueda, "0123 4567 4567 8989 9898 7654 7654 3210", 0.25, 65, Cristal, largo: 0.8, espera: 32, donde: Lado);
        t.Aco(t.G("colchón", -23.5, 0.3, 0, 0.3).Con(Fx.Barrido(t, p => 700 + 1900 * (0.5 - 0.5 * Cos(PI * p / 4)), 1.1), Fx.Paneo(t, p => 0.7 * Lado(p))), rueda, "x...............", 0.5, 56, Colchon(3500, 0.3, 0.5, 0.13), largo: 1, espera: 32);
        t.Aco(t.G("golpes", -23, 0.2, 0.14), rueda, "..........x..x.. ..............x.", 0.25, 60, Bloque(Pellizco(700, 4200, 0.1), 0.7), largo: 0.6, espera: 32);
        // la boca eléctrica
        t.Linea(t.G("boca", -18, 0.18, 0.22), "-:8 | -:1 C5:.5 >Eb5 F5:1 >Eb5:.5 C5 Ab4:1 -:3 | -:8 | -:1 G5:.5 >Bb5 C6:1 >Bb5:.5 G5 E5:.75 >Eb5:.25 >C5:1 -:2", Uau(s => 420 + 1500 * Pow(0.5 - 0.5 * Cos(2 * PI * s * 2), 1.3), 4.5, 1.1), resbala: 0.08, suelta: 0.08, espera: 32);
        var ai = t.G("aire", -30, 0.2).Con(Fx.Paneo(t, Lado)); for (int k = 0; k < 8; k++) t.Pon(ai, k % 2 == 0 ? Aire(t.Seg(3.8), 400, 3000, 0.75, 1.3) : Aire(t.Seg(3.8), 3000, 400, 0.25, 1.3), k * 4);
        var za = t.G("chispas", -29, 0.25, 0.3); for (int k = 0; k < 8; k++) t.Pon(za, Zap(0.14, 5200, 900, 0.6), k * 4 + 3.75, 1, k % 2 == 0 ? 0.85 : -0.85);
        return t;
    }

    // ------------------------------------------------------------------ 15. El tornillo: 8 pulsos x 6 = doce compases de blues, a 136
    // Guateque: batería de baile suelto, piano machacón y saxo.
    public static Tema Tornillo()
    {
        var t = new Tema("Baile_Tornillo", 106, 6, 8, 15) { RevCola = 0.4, RevTalla = 0.8, EcoPulsos = 0.25, EcoVuelta = 0.12 };
        const string rueda = "A7:16 D7:8 A7:8 E7:4 D7:4 A7:4 E7:4";
        t.Bat(t.G("bombo", -20), Bombo(58, 120, 0.022, 0.18, 0.35), "x...x...", 0.5, bombo: true);
        t.Bat(t.G("caja", -21, 0.14), Caja(200, 0.13, 0.75), "..xx..x...xx..x...xx..x...xx.oxo", 0.5);
        t.Bat(t.G("plato", -28.5, 0.05), Charles(0.16, 5200, 0.7), "xoxoxoxo", 0.5, pan: 0.25); t.Bat(t.G("palmas", -24, 0.16), Palmada(1100, 0.1), "..xx..x.", 0.5, 32, 48); t.Bat(t.G("pandereta", -30, 0.1), Pandereta(0.05), "..x...x.", 0.5, 16, 48, pan: -0.4);
        string A = "A1:.5 C#2 E2 F#2 G2 F#2 E2 C#2 ", D = "D2:.5 F#2 A2 B2 C3 B2 A2 F#2 ", E = "E2:.5 G#2 B2 C#3 D3 C#3 B2 G#2 ";
        t.Mel(t.G("bajo", -18.5, 0.03), A + A + A + A + D + D + A + A + E + D + A + "E2:.5 E2 F#2 F#2 G2 G2 G#2 B1", BajoDedo(0.5, 1.1), largo: 0.85, espera: 48);
        t.Aco(t.G("piano", -21, 0.12), rueda, "xoxoxoxo", 0.5, 64, Bloque(Piano, 0.5), largo: 0.55, espera: 48);
        t.Aco(t.G("guitarra", -23, 0.12).Con(Fx.Hp(220), Fx.Satura(0.9, 0.5)), rueda, "..x...x.", 0.5, 57, Rasgueo(Cuerda(0.7, 0.35, 0.14, 0.25), 6, 0.3), largo: 0.35, espera: 48);
        t.Mel(t.G("saxo", -16, 0.16, 0.04), "-:1 E4:.5 G4 A4!:1 C5:.5 C#5 | A4!:1 G4:.5 E4 -:2 | -:1 E4:.5 G4 A4!:1 C5:.5 C#5 | E5!:1 C#5:.5 A4 -:2 | -:1 F#4:.5 A4 C5!:1 D5:.5 C5 | A4!:1 F#4:.5 D4 -:2 | -:1 E4:.5 G4 A4!:1 C5:.5 C#5 | A4!:1 G4:.5 E4 -:2 | E5:.5 E5 D5 B4 G#4!:1 B4 | D5:.5 D5 C5 A4 F#4!:1 A4 | A4:.5 C5 C#5 E5 A4!:1 -:1 | -:.5 E4 G#4 B4 E5!:1 -:1", Saxo, largo: 0.88, espera: 48);
        // el piano contesta al saxo en los huecos
        t.Mel(t.G("respuesta", -20.5, 0.14), "-:6 C#6+E6:.25 -:.25 C#6+E6:.5 A5:.5 -:.5 | -:6 G5+C6:.25 -:.25 G5+C6:.5 A5:.5 -:.5 | -:6 F#5+C6:.25 -:.25 F#5+C6:.5 D6:.5 -:.5 | -:6 C#6+E6:.25 -:.25 C#6+E6:.5 A5:.5 -:.5 | -:16", Piano, pan: 0.35, espera: 48);
        t.Aco(t.G("coro", -24, 0.25), "A7:16 D7:8 A7:8 E7:4 D7:4 A7:4 E7:4", "................ ............x.x.", 0.5, 60, (ns, d, v, k) => Junta(ns.Take(3).Select((m, i) => (Voz(Max(0.16, d), _ => Dsp.Frec(m), new[] { (0.0, 'u'), (0.05, 'a'), (d, 'a') }, 0.01, 0.12, 1.08), 0.0, 0.5 * v, -0.4 + 0.4 * i)).ToArray()), largo: 0.6, espera: 48);
        t.Pon(t.G("final", -27, 0.2), Plato(0.9, 3000)(1), 0, 1, -0.25);
        return t;
    }

    // ------------------------------------------------------------------ 16. Flamenco: 8 pulsos x 4, a 143 (rumba en mi frigio)
    // Tablao: guitarra rasgueada y punteada, cajón, palmas, tacones y castañuelas.
    public static Tema Flamenco()
    {
        var t = new Tema("Baile_Flamenco", 101, 4, 8, 16) { RevCola = 0.56, RevAntes = 0.022, EcoPulsos = 0.5, EcoVuelta = 0.12 };
        const string rueda = "Am:4 G:4 F:4 E:4 Am:4 G:4 F:4 E7:4";
        var caj = t.G("cajón", -18.5, 0.12); t.Bat(caj, CajonGrave(), "x.....x...x..... x.....x...x...x.", bombo: true); t.Bat(caj, CajonAgudo(), "..o.x..ox...x.oo ..o.x..ox..ox.xx", gan: 0.75);
        var pal = t.G("palmas", -22.5, 0.2); t.Bat(pal, Palmada(1550, 0.06, 2, 1.2), "..x...x...x...xo", pan: 0.35); t.Bat(pal, Palmada(620, 0.07, 2), "x..o..x.x..o..x.", gan: 0.7, pan: -0.35); t.Bat(pal, Palmada(1500, 0.055, 2, 1.2), "...x..x....x..x.", 0.25, 16, 32, 0.8, 0.55);
        // los tacones van a medio pulso, como los pies
        var ta = t.G("tacones", -21, 0.12); t.Bat(ta, Tacon(), "x.x.x.x.", 0.5, pan: -0.1); t.Bat(ta, Tacon(true), ".x.x.x.x", 0.5, pan: 0.15, gan: 0.8); t.Bat(ta, Tacon(true), "x.xxx.xxx.xxxxxx", 0.25, 28, 32, 0.9);
        var ra = t.G("rasgueo", -18.5, 0.16).Con(Fx.Hp(95), Fx.Pico(230, 1, 3)); var nylon = Cuerda(0.5, 1.2, 0.2, 0.42, 0.06);
        t.Aco(ra, rueda, "X..x..x.X.x.x.xo", 0.25, 52, Rasgueo(nylon, 12, 0.3, true), largo: 0.8, espera: 32);
        t.Mel(t.G("bajo", -21, 0.05), "A2:1.5 E2 A2:1 | G2:1.5 D2 G2:1 | F2:1.5 C2 F2:1 | E2:1.5 B1 E2:.5 G#2 | A2:1.5 E2 A2:1 | G2:1.5 D2 G2:1 | F2:1.5 C2 F2:1 | E2:1.5 B1 E2:1", Contrabajo(0.7), espera: 32);
        var pi = t.G("punteo", -16, 0.2, 0.06).Con(Fx.Hp(140), Fx.Pico(2600, 1, 3)); var pua = Cuerda(0.66, 1.3, 0.13, 0.22, 0.05);
        t.Mel(pi, "A4:.5 B4 C5 B4 A4 G4 A4!:1 | G4:.5 A4 B4 A4 G4 F4 G4!:1 | F4:.5 G4 A4 G4 F4 E4 F4!:1 | E4:.5 F4 G#4 F4 E4!:2 | A4:.25 B4 C5 D5 E5 D5 C5 B4 A4 C5 B4 A4 A4!:1 | G4:.25 A4 B4 C5 D5 C5 B4 A4 G4 B4 A4 G4 G4!:1 | F4:.25 G4 A4 B4 C5 B4 A4 G4 F4 A4 G4 F4 F4!:1 | E4:1/3 F4 G#4 B4 D5 F5 E5!:2", pua, espera: 32);
        t.Mel(pi, "-:16 | C5:.5 - G5 - E5 - C5:1 | B4:.5 - F5 - D5 - B4:1 | A4:.5 - E5 - C5 - A4:1 | G#4:1 B4 -:2", pua, gan: 0.5, pan: 0.4, espera: 32);
        // castañuelas: carretilla y golpe
        var cas = t.G("castañuelas", -24, 0.16); for (int c = 0; c < 8; c++) { for (int k = 0; k < 5; k++) t.Pon(cas, Castanuela()(0.45 + 0.08 * k), c * 4 + 3.2 + k * 0.12, 1, -0.4 + 0.2 * k); t.Pon(cas, Castanuela()(1.1), c * 4 + 4, 1, 0.4); if (c >= 4) { t.Pon(cas, Castanuela()(0.8), c * 4 + 1.5, 1, -0.4); t.Pon(cas, Castanuela()(0.8), c * 4 + 2, 1, 0.4); } }
        var ole = t.G("olé", -18.5, 0.3); t.Pon(ole, Grito("ole", 9, 1, 0.55), 13.9); t.Pon(ole, Grito("ole", 12, 1.2, 0.6), 29.9);
        return t;
    }

    // ------------------------------------------------------------------ 17. Sardana: 8 pulsos x 4 en seis por ocho, a 131
    // Cobla de plaza: flabiol y tamborí, tenora con la melodía, tibles que contestan, metales y contrabajo pellizcado.
    public static Tema Sardana()
    {
        var t = new Tema("Baile_Sardana", 110, 4, 8, 17) { RevCola = 0.6, RevAntes = 0.03, RevTalla = 1.1, EcoPulsos = 1, EcoVuelta = 0.1 };
        const string rueda = "F:2 C7:2 C7:2 F:2 Bb:2 F:2 C7:2 F:2 Dm:2 Gm:2 C7:2 F:2 Bb:2 F:2 C7:2 F:2"; const double T = 1 / 3.0;
        t.Bat(t.G("tamborí", -25, 0.2), Tambori(), "x..x.ox..x.o", T, pan: 0.45);
        t.Mel(t.G("contrabajo", -19, 0.08), "F2:1 C2 | C2 G2 | C2 G2 | F2 A2 | Bb2 F2 | F2 C2 | C2 E2 | F2 F2 | D2 A2 | G2 D2 | C2 G2 | F2 C2 | Bb2 F2 | F2 C2 | C2 E2 | F2 F2", Contrabajo(0.55), largo: 0.6, espera: 32);
        // um-pa-pa
        t.Aco(t.G("fiscornos", -24, 0.2), rueda, ".xo", T, 53, Bloque(Metal(4.5, 0.02, 0.003, 3600), 0.5), largo: 0.5, espera: 32);
        t.Aco(t.G("trompetas", -26, 0.22), rueda, "x..... ...... x..... ...xox", T, 65, Bloque(Metal(6, 0.014, 0.004, 5200), 0.6), largo: 0.35, espera: 32);
        string a = "C5:2/3 F5:1/3 A5!:2/3 F5:1/3 | G5:1/3 A5 G5 F5!:1 | E5:2/3 G5:1/3 Bb5!:2/3 G5:1/3 | A5:1/3 Bb5 G5 A5!:1 | D6!:2/3 C6:1/3 Bb5:2/3 D5:1/3 | C6!:2/3 A5:1/3 F5:1 | G5:1/3 A5 Bb5 G5:2/3 E5:1/3 | F5!:1 -:1 | ", b = "A5!:2/3 F5:1/3 D5:2/3 F5:1/3 | Bb5!:2/3 G5:1/3 D5:1 | C6:1/3 Bb5 A5 G5:2/3 E5:1/3 | F5:2/3 A5:1/3 C6!:1 | D6!:2/3 Bb5:1/3 F5:2/3 Bb5:1/3 | C6!:2/3 A5:1/3 F5:2/3 A5:1/3 | G5:1/3 A5 Bb5 C6!:2/3 E5:1/3 | F5!:1 -:2/3 C5:1/3";
        t.Mel(t.G("tenora", -16, 0.26), a + b, Cobla(1100, 0.01), pan: -0.12, largo: 0.94, espera: 32);
        var ti = t.G("tibles", -19.5, 0.26); t.Mel(ti, "-:16 | F5:2/3 D5:1/3 A4:2/3 D5:1/3 | G5:2/3 D5:1/3 Bb4:1 | E5:1/3 G5 F5 E5:2/3 C5:1/3 | A4:2/3 F5:1/3 A5:1 | Bb5:2/3 F5:1/3 D5:2/3 F5:1/3 | A5:2/3 F5:1/3 C5:2/3 F5:1/3 | E5:1/3 F5 G5 G5:2/3 Bb4:1/3 | A4:1 -:1", Cobla(1500, 0.011), pan: 0.4, espera: 32);
        t.Mel(ti, "-:1 F5:1/3 E5 F5 | -:2 | -:1 C5:1/3 D5 E5 | -:2 | -:1 F5:1/3 G5 A5 | -:2 | -:2 | -:1 F5:1/3 C5 F5 | -:16", Cobla(1500, 0.011), gan: 0.75, pan: 0.4, espera: 32);
        t.Mel(t.G("flabiol", -23, 0.24), "-:7 C6:1/3 D6 E6 | -:7 C6:1/3 Bb5 G5 | " + b, Flabiol, sube: 12, pan: 0.55, largo: 0.8, espera: 32);
        return t;
    }

    // ------------------------------------------------------------------ 18. DJ: 8 pulsos x 4, a 127
    // Dos vueltas de subida y dos de fiesta; en cada una rasca con el disco (1-2, 3-4 y 5-5,6) y levanta el brazo (5,6-8).
    public static Tema Dj()
    {
        var t = new Tema("Baile_DJ", 113, 4, 8, 18) { RevCola = 0.58, EcoPulsos = 0.75, EcoVuelta = 0.38 };
        const string rueda = "Am:4 F:4 C:4 G:4 Am:4 F:4 C:4 G:4";
        // subida
        double Abre(double p) => p < 16 ? 260 * Pow(38, Pow(p / 16, 1.5)) : 16000;
        t.Bat(t.G("bombo", -17.5), Bombo(49, 190, 0.024, 0.26, 0.45, 1.9), "x...x...x...x...", 0.25, 16, 32, bombo: true); t.Bat(t.G("bombo lejos", -25), Bombo(55, 90, 0.03, 0.16, 0), "x...", 0.25, 0, 14);
        var re = t.G("redoble", -22, 0.16).Con(Fx.Barrido(t, p => 180 + 900 * Clamp(p / 16, 0, 1), 0.8, 'h'), Fx.Volumen(t, p => p < 16 ? 0.25 + 0.75 * p / 16 : 0)); t.Bat(re, Caja(200, 0.1, 0.85), "x", 1, 0, 8); t.Bat(re, Caja(205, 0.09, 0.85), "x", 0.5, 8, 12); t.Bat(re, Caja(215, 0.08, 0.85), "x", 0.25, 12, 14.5); t.Bat(re, Caja(225, 0.06, 0.85), "x", 0.125, 14.5, 15.5);
        var su = t.G("subida", -22, 0.2); t.Pon(su, Subida(t.Seg(15.5), 1, 250, 9000, 0.2), 0); t.Pon(su, Aire(t.Seg(3), 6000, 300, 0.05, 0.9, 0.6), 16);
        var ac = t.G("acordes", -18, 0.14, 0.05, 0.55).Con(Fx.Barrido(t, Abre, 1)); var ss = Supersierra(1500, 6500, 0.2, 0.003, 0.55, 0.07, 0.16); t.Aco(ac, rueda, "x..x..x...x..x..", 0.25, 57, ss, largo: 0.62, espera: 32); t.Aco(ac, "Am:4 F:4 C:4 G:4", "x..x..x...x..x..", 0.25, 69, ss, 16, largo: 0.62, gan: 0.6, espera: 16);
        // fiesta
        t.Bat(t.G("palmas", -20.5, 0.16), Palmada(1350, 0.12), "....x.......x...", 0.25, 16, 32); var ch = t.G("charles", -26.5); t.Bat(ch, Charles(0.13, 7000), "..x...x...x...x.", 0.25, 16, 32, 1, 0.2); t.Bat(ch, Charles(0.022, 8500), "x-ox-xo-x-ox-xo-", 0.25, 16, 32, 0.55, -0.2); t.Bat(ch, Charles(0.022, 8500), "o.-.", 0.25, 8, 15.5, 0.5, 0.2);
        string Q(string n, string o) => $"-:.25 {n} {n} {o} - {n} {n} {o} - {n} {n} {o} - {n} {o} {n} "; string largas = "A1:3.5 -:.5 F1:3.5 -:.5 C2:3.5 -:.5 G1:3 -:1 ";
        var ba = BajoSinte(330, 2600, 0.07, 2, 1.9, 0.7, 0.4, 0.03); var gba = t.G("bajo", -17.5, 0, 0, 0.6).Con(Fx.Volumen(t, p => p < 16 ? 0.5 : 1)); t.Mel(gba, largas, BajoSinte(220, 200, 0.4, 0.9, 1.2, 0.8, 0.2, 0.1), espera: 16); t.Mel(gba, Q("A1", "A2") + Q("F1", "F2") + Q("C2", "C3") + Q("G1", "G2"), ba, 16, largo: 0.8, espera: 16);
        t.Mel(t.G("gancho", -16.5, 0.18, 0.2, 0.35), "E5!:.5 E5:.25 -:.25 E5:.5 D5:.25 E5:.5 G5:.5 E5:.25 D5:.5 C5 | A5!:.5 A5:.25 -:.25 A5:.5 G5:.25 A5:.5 C6:.5 A5:.25 G5:.5 E5 | G5!:.5 G5:.25 -:.25 G5:.5 E5:.25 G5:.5 C6:.5 G5:.25 E5:.5 D5 | B5!:.5 B5:.25 -:.25 B5:.5 A5:.25 B5:.5 D6:.5 B5:.25 G5:.5 B5", Pellizco(1200, 6500, 0.14, 1.5, 0.4), 16, largo: 0.9, espera: 16);
        t.Arp(t.G("arpegio", -24, 0.2, 0.25, 0.4).Con(Fx.Barrido(t, Abre, 1.2)), rueda, "0213", 0.25, 69, Pellizco(900, 4200, 0.07), donde: p => 0.6 * Sin(p * PI / 2), espera: 32);
        // el disco
        var ras = t.G("rasca", -17.5, 0.06, 0.05); var ah = Voz(0.7, _ => 262, new[] { (0.0, 'a'), (0.35, 'a'), (0.7, 'e') }, 0.03, 0.22, 1.05); var no = Dsp.Acorde("Am", 57); var (ml, _) = Supersierra(3000, 3000, 0.3)(no, 0.6, 1, 0); var mu = ah.Select((x, i) => (float)(x * 0.75 + (i < ml.Length ? ml[i] * 1.4 : 0))).ToArray();
        double c = t.Seg(0.25), o = c / 2, tr = t.Seg(1) / 6;
        for (int v = 0; v < 4; v++)
        {
            double b = v * 8;
            t.Pon(ras, Rasca(mu, (c, 0.03, 0.26), (c, 0.26, 0.03), (o, 0.03, 0.17), (o, 0.17, 0.03), (o, 0.03, 0.17), (o, 0.17, 0.03)), b + 1, 1, -0.25);
            t.Pon(ras, v % 2 == 0 ? Rasca(mu, (tr, 0.03, 0.2), (tr, 0.2, 0.03), (tr, 0.03, 0.22), (tr, 0.22, 0.03), (tr, 0.03, 0.25), (tr, 0.25, 0.03)) : Rasca(mu, (c, 0.03, 0.3), (o, 0.3, 0.12), (o, 0.12, 0.3), (c, 0.3, 0.05), (c, 0.05, 0.35)), b + 3, 1, 0.25);
            t.Pon(ras, Rasca(mu, (o, 0.03, 0.18), (o, 0.18, 0.03), (o * 1.4, 0.03, 0.4)), b + 5, 1, -0.1);
        }
        var gen = t.G("gente", -24, 0.25); t.Pon(gen, Publico(t.Seg(32), s => { double p = t.Pul(s) % 8; return 0.25 + 0.75 * Dsp.Suave((p - 5.4) / 0.8) * Dsp.Suave((8 - p) / 0.4); }), 0); foreach (double b in new[] { 16.0, 24 }) t.Pon(gen, Grito("hey", 12, 1, 0.34), b); foreach (double b in new[] { 21.6, 29.6 }) t.Pon(gen, Grito("oh", 10, 0.8, 0.8), b);
        t.Pon(t.G("plato", -25, 0.25), Plato(1.4)(1), 16, 1, 0.2);
        return t;
    }
}
