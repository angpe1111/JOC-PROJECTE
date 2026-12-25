// Saludar, Celebrar, el 67, Caballito, Rebote y Lunar.
using System;
using System.Linq;
using static System.Math;
using static Musica.Ins;

namespace Musica;

public static partial class Temas
{
    // ------------------------------------------------------------------ 7. Saludar: 2,4 s x 8 (cuatro pulsos por saludo, a 100)
    // Paseo por el barrio: ukelele, contrabajo, dedos y un silbido.
    public static Tema Saludar()
    {
        var t = new Tema("Saludar", 72, 8, 4, 7) { RevCola = 0.45, RevBrillo = 6000, EcoPulsos = 0.5, EcoVuelta = 0.22 };
        const string rueda = "C:4 G:4 Am:4 F:4 C:4 G:4 F:2 G7:2 C:4";
        t.Bat(t.G("bombo", -24), Bombo(62, 90, 0.018, 0.13, 0.15), "x.....o.x.......", bombo: true);
        t.Bat(t.G("dedos", -25, 0.2), Chasquido(), "..x...x...x...x...x...x...x...xo", 0.5, pan: 0.15);
        t.Bat(t.G("maraca", -32, 0.05), Maraca(0.03, 6200), "x-o-x-o-x-o-x-o-", swing: 0.18, pan: -0.4);
        t.Bat(t.G("pandereta", -33, 0.1), Pandereta(0.05), "................................ ..x...x...x...x...x...x...x...x.", 0.5, pan: 0.45);
        var uke = t.G("ukelele", -20.5, 0.12).Con(Fx.Hp(160), Fx.Pico(480, 1, 3));
        t.Aco(uke, rueda, "x.xo.oxo", 0.5, 60, Rasgueo(Cuerda(0.55, 0.6, 0.18, 0.5), 9, 0.25), largo: 0.85, swing: 0.06, espera: 32);
        t.Mel(t.G("contrabajo", -20, 0.04), "C2:1.5 G2:.5 C3:1 G2 | G2:1.5 D2:.5 B2:1 D2 | A2:1.5 E2:.5 A2:1 G2 | F2:1.5 C3:.5 F2:1 G2 | C2:1.5 G2:.5 E2:1 C2 | G2:1.5 D2:.5 B2:1 G2 | F2:1 C3 G2 B2 | C2:1.5 G2:.5 C2:1 -", Contrabajo(), espera: 32);
        t.Linea(t.G("silbido", -18, 0.24, 0.1), "G5:.5 >C6 E6:1 D6:.5 >C6 -:1 | D6:.5 >E6 D6:1 >B5 -:1 | C6:.5 >D6 E6:1 C6:.5 >A5 -:1 | A5:.5 >C6 A5:1 >G5:1.5 -:.5 | G5:.5 >C6 E6:1 >G6:.5 E6 -:1 | F6:.5 >E6 D6:1 B5 >G5 | A5:.5 >B5 C6 >D6 E6 >D6 B5:1 | C6:2 -:.5 G5:.5 >A5 >B5", Silbido(), resbala: 0.05, ataque: 0.035, suelta: 0.07, espera: 32);
        var ch = t.G("campanitas", -26, 0.25, 0.2);
        t.Mel(ch, "-:3 E6:.25 G6 C7:.5 | -:3 D6:.25 G6 B6:.5 | -:3 C6:.25 E6 A6:.5 | -:3 A5:.25 C6 F6:.5 | -:3 G6:.25 E6 C7:.5 | -:4 | -:4 | C6:.25 E6 G6 C7 E7:.5 -:2.5", Campanita, pan: 0.35, espera: 32);
        // la segunda mitad crece: otra guitarra por debajo y coros de «uh»
        var pic = t.G("punteo", -25, 0.15).Con(Fx.Hp(180)); t.Arp(pic, "C:4 G:4 F:2 G7:2 C:4", "02120212", 0.5, 55, Cuerda(0.45, 1.1, 0.2, 0.55), 16, pan: -0.45, swing: 0.06, espera: 16);
        t.Aco(t.G("coro", -29, 0.35), "C:4 G:4 F:2 G7:2 C:4", "x.......", 0.5, 60, Colchon(1300, 0.18, 0.35), 16, largo: 0.95, espera: 16);
        return t;
    }

    // ------------------------------------------------------------------ 8. Celebrar: 8 pulsos x 4, a 133
    // Sintonía de levantar una copa: tres trompetas, tambores grandes y la grada.
    public static Tema Celebrar()
    {
        var t = new Tema("Celebrar", 108, 4, 8, 8) { RevCola = 0.68, RevAntes = 0.028, EcoPulsos = 0.5, EcoVuelta = 0.2 };
        const string rueda = "C:4 F:2 C:2 Am:4 G:4 C:4 F:4 Dm:2 G:2 C:4";
        t.Bat(t.G("bombo", -19), Bombo(50, 170, 0.026, 0.28, 0.4, 1.8), "x...x...x...x.x.", 0.5, bombo: true);
        var caj = t.G("caja", -20.5, 0.18); t.Bat(caj, Caja(190, 0.17, 0.85), "..x...x...x...x...x...x...x..xx.", 0.5); t.Bat(caj, Caja(200, 0.08, 0.7), "............o-o- ............o-oo", gan: 0.5);
        t.Bat(t.G("palmas", -23.5, 0.2), Palmada(1200, 0.13), "..x...x.", 0.5);
        t.Bat(t.G("pandereta", -28, 0.12), Pandereta(), "xoxoxoxo", 0.5, pan: 0.35);
        var pla = t.G("platos", -26, 0.2); foreach (double b in new[] { 0.0, 16 }) t.Pon(pla, Plato(1.3)(1), b, 1, 0.25); t.Pon(pla, Plato(0.9)(0.7), 8, 1, -0.3); t.Pon(pla, Plato(0.9)(0.7), 24, 1, -0.3); t.Pon(pla, PlatoReves(0.9)(0.8), 32 - t.Pul(0.9));
        t.Mel(t.G("bajo", -19.5, 0, 0, 0.3), "C2:.5 C2 C3 C2 C2 C2 G2 C3 | F2 F2 F3 F2 C2 C2 E2 G2 | A1 A1 A2 A1 A1 A1 E2 A2 | G1 G1 G2 G1 G1 G1 B1 D2 | C2 C2 C3 C2 C2 C2 G2 C3 | F2 F2 F3 F2 F2 F2 C3 F2 | D2 D2 A2 D2 G1 G1 D2 G2 | C2 C2 G2 C2 C2:1 G1:.5 B1", BajoDedo(0.6), espera: 32);
        var tim = t.G("timbales", -23, 0.3); foreach (var (b, n) in new[] { (0.0, "C2"), (4.0, "F2"), (6.0, "C2"), (8.0, "A2"), (12.0, "G2"), (16.0, "C2"), (20.0, "F2"), (24.0, "D2"), (26.0, "G2"), (28.0, "C2") }) t.Pon(tim, Timbal(Dsp.Frec(Dsp.Midi(n)))(0.9), b); for (int k = 0; k < 8; k++) t.Pon(tim, Timbal(Dsp.Frec(43))(0.35 + 0.07 * k), 30 + k * 0.25);
        // la melodía, a tres voces
        var tr = t.G("trompetas", -15.5, 0.24, 0.05); var me = Metal(8, 0.018, 0.007, 7500);
        t.Mel(tr, "G4:.5 C5 E5 C5 G5!:1.5 -:.5 | A5:1 F5:.5 A5 G5!:1.5 -:.5 | E5:.5 A5 C6!:1 B5:.5 A5 G5:1 | G5:.5 A5 B5:1 D6!:1 -:1 | G5:.5 C6 C6 G5 E6!:1.5 -:.5 | D6:1 C6:.5 A5 C6!:1.5 -:.5 | A5:.5 C6 D6 C6 B5 G5 A5 B5 | C6!:1 G5:.5 E5 C6!:1 -:1", me, pan: -0.1, espera: 32);
        t.Mel(tr, "E4:.5 G4 C5 G4 E5:1.5 -:.5 | F5:1 C5:.5 F5 E5:1.5 -:.5 | C5:.5 E5 A5:1 G5:.5 E5 E5:1 | D5:.5 F5 G5:1 B5:1 -:1 | E5:.5 G5 G5 E5 C6:1.5 -:.5 | A5:1 A5:.5 F5 A5:1.5 -:.5 | F5:.5 A5 A5 A5 G5 D5 F5 G5 | E5:1 E5:.5 C5 G5:1 -:1", me, gan: 0.62, pan: 0.4, espera: 32);
        t.Mel(tr, "C4:.5 E4 G4 E4 C5:1.5 -:.5 | C5:1 A4:.5 C5 C5:1.5 -:.5 | A4:.5 C5 E5:1 E5:.5 C5 B4:1 | B4:.5 D5 D5:1 G5:1 -:1 | C5:.5 E5 E5 C5 G5:1.5 -:.5 | F5:1 F5:.5 C5 F5:1.5 -:.5 | D5:.5 F5 F5 F5 D5 B4 D5 D5 | C5:1 C5:.5 G4 E5:1 -:1", me, gan: 0.58, pan: -0.45, espera: 32);
        t.Aco(t.G("trombones", -21.5, 0.2), rueda, "x..x..x.", 0.5, 48, Bloque(Metal(5, 0.022, 0.003, 4200), 0.5), largo: 0.6, espera: 32);
        t.Aco(t.G("cuerdas", -26, 0.3, 0, 0.25), rueda, "xx", 1, 64, Colchon(2600, 0.06, 0.2), largo: 0.95, espera: 32);
        // la grada
        var gra = t.G("grada", -20, 0.28); foreach (double b in new[] { 7.0, 15, 23, 31 }) t.Pon(gra, Grito("hey", 14, 1, 0.32), b);
        t.Pon(t.G("público", -33, 0.2), Publico(t.Seg(32), s => 0.6 + 0.4 * Sin(2 * PI * s / t.Seg(16) - 1.2)), 0);
        return t;
    }

    // ------------------------------------------------------------------ 9. El 67: 1,667 s x 8 (cuatro pulsos por balanceo, a 144)
    // Trap a media velocidad con campanas que suben y bajan como las manos: una alta, una baja.
    public static Tema SesentaYSiete()
    {
        var t = new Tema("Baile_67", 50, 8, 4, 9) { RevCola = 0.55, EcoPulsos = 0.75, EcoVuelta = 0.4 };
        t.Bat(t.G("bombo", -19), Bombo(47, 200, 0.022, 0.2, 0.5, 2), "x.....x.....x... x..x........x.x. x.....x.....x... x..x......x.x..x", bombo: true);
        var pal = t.G("palmas", -19.5, 0.16); t.Bat(pal, Palmada(1400, 0.12), "........X......."); t.Bat(pal, Caja(210, 0.12, 0.9, 5500), "........x....... ........x......o ........x....... ........x...o.oo", gan: 0.6);
        // charles con sus redobles de tresillos y fusas
        var ch = t.G("charles", -27); var c = Charles(0.024, 8200); t.Bat(ch, c, "x.o.x.o.x.o.x.o.", pan: 0.18);
        foreach (var (b, n, d) in new[] { (3.0, 6, 1.0), (7.5, 4, 0.5), (11.0, 6, 1.0), (14.0, 8, 1.0), (19.0, 6, 1.0), (23.5, 4, 0.5), (27.0, 12, 1.0), (30.0, 6, 1.0), (31.0, 8, 1.0) }) for (int k = 0; k < n; k++) t.Pon(ch, c(0.4 + 0.5 * k / n), b + d * k / n, 0.9, -0.25 + 0.5 * k / n);
        t.Bat(ch, Charles(0.22, 7000), "......x......... ................ ..............x. ................", pan: 0.18, gan: 0.8);
        t.Bat(t.G("percusión", -28, 0.2, 0.2), Madera(820, 0.03), "...x......x..... ..........x..x..", pan: -0.45);
        t.Linea(t.G("808", -17.5, 0, 0, 0.45), "F1!:1.5 F1:.5 -:1 F1:.5 >Ab1 | F1!:.75 F1:1.25 -:1 C2:.5 >F2 | F1!:1.5 F1:.5 -:1 Ab1:.5 >F1 | F1!:.75 F1:1.25 C2:1 F1:.5 >C1 | Db1!:1.5 Db1:.5 -:1 Db1:.5 >F1 | Db1!:.75 Db1:1.25 -:1 Ab1:.5 >Db2 | Eb1!:1.5 Eb1:.5 -:1 Eb1:.5 >G1 | Eb1!:.75 Eb1:.75 G1:1 >Bb1:.75 >C2:.75", Ocho(0.62), resbala: 0.09, ataque: 0.004, suelta: 0.05, largo: 0.98, espera: 32);
        // alta y baja, a cada lado
        const string sube = "C6:1 - Eb6 - | C6 - Bb5 - | C6 - Eb6 - | C6 - F6 - | Db6 - C6 - | Db6 - F6 - | Bb5 - G5 - | Bb5 - Db6 C6:.5 Bb5", baja = "-:1 F5 - F5 | - F5 - Ab5 | - F5 - F5 | - F5 - Ab5 | - F5 - F5 | - F5 - Ab5 | - Eb5 - Bb4 | - Eb5 - -";
        var ca = t.G("campanas", -17, 0.24, 0.24); t.Mel(ca, sube, Cristal, pan: 0.55, espera: 32); t.Mel(ca, baja, Cristal, pan: -0.55, gan: 0.9, espera: 32); t.Mel(ca, sube, Campanita, sube: 12, pan: 0.55, gan: 0.25);
        // una sola palabra que no dice nada, cada cuatro
        var fl = t.G("flauta", -23, 0.3, 0.2); t.Linea(fl, "-:14 F5:.5 >Eb5 C5:1 | -:14 C5:.5 >Db5 >Bb4:1", Silbido(0.014), resbala: 0.06, ataque: 0.04, suelta: 0.1, espera: 32);
        t.Aco(t.G("colchón", -27, 0.35, 0, 0.35), "Fm:16 Db:8 Eb:8", "x...............", 0.5, 53, Colchon(700, 0.5, 0.6, 0.13), largo: 1, espera: 32);
        var gr = t.G("gritos", -25, 0.25, 0.15); foreach (double b in new[] { 2.0, 18 }) t.Pon(gr, Grito("hey", 6, 0.8, 0.22), b); t.Pon(gr, Grito("oh", 9, 1, 0.5), 15); t.Pon(gr, Subida(t.Seg(2), 0.5, 400, 8000, 0.1), 30);
        return t;
    }

    // ------------------------------------------------------------------ 10. El caballito: 8 pulsos x 4, a 136
    // Del oeste a la verbena: galope de madera, guitarra de película, silbido, lazo que da vueltas y un relincho.
    public static Tema Caballito()
    {
        var t = new Tema("Baile_Caballito", 106, 4, 8, 10) { RevCola = 0.55, EcoPulsos = 0.75, EcoVuelta = 0.3 };
        t.Bat(t.G("bombo", -19), Bombo(50, 180, 0.024, 0.24, 0.4, 1.8), "x...x...x...x...", bombo: true);
        var pal = t.G("palmas", -21, 0.15); t.Bat(pal, Palmada(1250, 0.12), "....x.......x... ....x.......x.oo"); t.Bat(pal, Caja(195, 0.1, 0.7), "....x.......x...", gan: 0.5);
        t.Bat(t.G("charles", -29), Charles(0.14, 7000), "..x...x...x...x.", pan: 0.2, gan: 0.9);
        // cascos: talán, talán
        var cas = t.G("cascos", -23, 0.14); t.Bat(cas, Madera(760, 0.024), "x.......x.......", pan: -0.3); t.Bat(cas, Madera(930, 0.02), "..o.......o.....", pan: 0.1); t.Bat(cas, Madera(1080, 0.018), "...x.......x....", pan: 0.3); t.Bat(cas, Madera(760, 0.024), "....x.......x...", pan: -0.3); t.Bat(cas, Madera(930, 0.02), "......o.......o.", pan: 0.1); t.Bat(cas, Madera(1080, 0.018), ".......x.......x", pan: 0.3);
        string G(string n, string o) => $"{n}:.5 {n}:.25 {n}:.25 {o}:.5 {n}:.25 {n}:.25 ";
        t.Mel(t.G("bajo", -18.5, 0, 0, 0.35), G("E2", "E3") + G("E2", "B2") + G("E2", "E3") + G("E2", "D3") + G("G2", "G3") + G("G2", "D3") + G("D2", "D3") + G("D2", "F#2") + G("E2", "E3") + G("E2", "B2") + G("E2", "E3") + G("E2", "D3") + G("C2", "C3") + G("C2", "G2") + G("D2", "D3") + "B1:.5 B1:.25 B1 D#2:.5 F#2",
            BajoSinte(420, 1500, 0.09, 1.5, 1.6, 0.6, 0.5, 0.03), largo: 0.8, espera: 32);
        var tw = t.G("guitarra", -16.5, 0.2, 0.16).Con(Fx.Tremolo(6.5, 0.28), Fx.Pico(1800, 1, 4), Fx.Satura(0.8, 0.5)); var cu = Cuerda(0.72, 2.6, 0.11, 0.25);
        t.Mel(tw, "E3!:.5 G3 A3 B3!:1 A3:.5 G3 E3 | D3:.5 E3!:1.5 -:2 | -:8 | E3!:.5 G3 A3 B3!:1 A3:.5 G3 E3 | D3:.5 E3!:1.5 -:2 | -:6 B3:.5 A3 F#3 D#3", cu, espera: 32); t.Mel(tw, "E3!:.5 G3 A3 B3!:1 A3:.5 G3 E3 | D3:.5 E3!:1.5 -:2 | -:8 | E3!:.5 G3 A3 B3!:1 A3:.5 G3 E3 | D3:.5 E3!:1.5 -:2 | -:8", cu, sube: 12, gan: 0.45, pan: 0.35, espera: 32);
        t.Aco(t.G("rasgueo", -26, 0.12).Con(Fx.Hp(250)), "Em:8 G:4 D:4 Em:8 C:4 D:2 B7:2", "..x-..x-", 0.5, 57, Rasgueo(Cuerda(0.7, 0.4, 0.15, 0.3), 7, 0.5), largo: 0.4, espera: 32);
        t.Linea(t.G("silbido", -18.5, 0.32, 0.18), "-:8 | B5:.5 >D6 G6:1 F#6:.5 >D6 E6:1 | A5:.5 >B5 D6:1 >B5:2 | -:8 | G5:.5 >B5 E6:1 D6:.5 >B5 C6:1 | A5:.5 >D6 F#6:1 >D#6:1.5 -:.5", Silbido(0.014), resbala: 0.06, ataque: 0.04, suelta: 0.12, espera: 32);
        // el lazo gira en la segunda mitad de cada vuelta y acaba en latigazo
        var la = t.G("lazo", -24, 0.1); double giro = t.Seg(0.5);
        for (int v = 0; v < 4; v++) { for (int k = 0; k < 7; k++) t.Pon(la, Aire(giro * 1.25, 380, 900 + 60 * k, 0.5, 2.4, 0.6 + 0.06 * k), v * 8 + 4 + k * 0.5 - 0.12, 1, 0.75 * Sin(PI * k)); t.Pon(la, Latigo(1.5), v * 8 + 7.5 - t.Pul(0.2), 1, v % 2 == 0 ? 0.4 : -0.4); for (int k = 0; k < 7; k++) t.Pon(la, Aire(giro * 0.6, 700, 420, 0.5, 2.4, 0.4), v * 8 + 4.25 + k * 0.5, 1, k % 2 == 0 ? 0.75 : -0.75); }
        var gr = t.G("relincho", -21, 0.25, 0.1); t.Pon(gr, Relincho(1), 30.1, 1, -0.3); t.Pon(gr, Grito("hey", 9, 0.9, 0.25), 15); t.Pon(gr, Grito("hey", 9, 0.7, 0.25), 7);
        return t;
    }

    // ------------------------------------------------------------------ 11. Rebote: 1,833 s x 8 (cuatro botes por vuelta, a 131)
    // Pop de goma: un muelle en cada bote y una marimba que salta entre ellos.
    public static Tema Rebote()
    {
        var t = new Tema("Baile_Rebote", 55, 8, 4, 11) { RevCola = 0.45, EcoPulsos = 0.75, EcoVuelta = 0.32 };
        const string rueda = "F:8 Dm:8 Bb:8 C:8";
        t.Bat(t.G("bombo", -18.5), Bombo(51, 170, 0.024, 0.24, 0.4, 1.7), "x...x...x...x...", bombo: true);
        t.Bat(t.G("palmas", -21.5, 0.14), Palmada(1300, 0.11), "....x.......x... ....x.......x..o");
        var ch = t.G("charles", -28); t.Bat(ch, Charles(0.13, 7200), "..x...x...x...x.", pan: 0.2); t.Bat(ch, Charles(0.02, 8000), "x.-xo.-xx.-xo.-x", pan: -0.2, gan: 0.6);
        t.Bat(t.G("congas", -26, 0.12), Conga(300), "...x..o....x..xo", pan: -0.4); t.Bat(t.G("bloque", -30, 0.12), Madera(1450, 0.016), "..x..x....x..x..", pan: 0.5);
        string O(string a, string b) => $"{a}:.5 {b} {a} {b} {a} {b} {a} {b} ";
        t.Mel(t.G("bajo", -18.5, 0, 0, 0.4), O("F2", "F3") + "F2:.5 F3 F2 F3 F2 F3 E2 E3 " + O("D2", "D3") + "D2:.5 D3 D2 D3 D2 D3 C2 C3 " + O("Bb1", "Bb2") + "Bb1:.5 Bb2 Bb1 Bb2 Bb1 Bb2 B1 B2 " + O("C2", "C3") + "C2:.5 C3 C2 C3 E2 E3 G2 C3", BajoSinte(520, 1900, 0.08, 1.8, 1.4, 0.6, 0.35, 0.03), largo: 0.72, espera: 32);
        // boing: la nota del acorde, un bote por pulso
        var mu = t.G("muelle", -21.5, 0.08); double[] raiz = { 57, 57, 58, 60 }; for (int b = 0; b < 32; b++) t.Pon(mu, Muelle(Dsp.Frec(raiz[b / 8] + (b % 4 == 3 ? 5 : 0)), b % 2 == 0 ? 1 : 0.75), b, 1, b % 2 == 0 ? -0.35 : 0.35);
        t.Aco(t.G("pellizcos", -21.5, 0.16, 0.16, 0.35), rueda, "..x...x...x..xx.", 0.25, 60, Bloque(Pellizco(600, 5200, 0.08), 0.6), largo: 0.7, espera: 32);
        string a1 = "C5!:.5 F5:.25 A5:.5 F5:.25 C6!:.5 A5 F5 G5 A5 | ", a2 = "D5!:.5 F5:.25 A5:.5 F5:.25 D6!:.5 A5 F5 G5 A5 | ", a3 = "D5!:.5 F5:.25 Bb5:.5 F5:.25 D6!:.5 Bb5 A5 G5 F5 | ", a4 = "E5!:.5 G5:.25 C6:.5 G5:.25 E6!:.5 D6 C6 Bb5 G5 | ";
        string b1 = "C5!:.5 F5:.25 A5:.5 F5:.25 C6!:.5 F6 E6 C6 A5 | ", b2 = "D5!:.5 F5:.25 A5:.5 F5:.25 D6!:.5 F6 D6 A5 F5 | ", b3 = "D5!:.5 F5:.25 Bb5:.5 F5:.25 D6!:.5 F6 D6 Bb5 F5 | ", b4 = "E5!:.5 G5:.25 C6:.5 G5:.25 E6!:.5 G6 E6 C6 Bb5 | ";
        string mel = a1 + b1 + a2 + b2 + a3 + b3 + a4 + b4; t.Mel(t.G("marimba", -16.5, 0.16, 0.12), mel, Marimba, espera: 32); t.Mel(t.G("campanitas", -25, 0.2, 0.2), mel, Campanita, 16, sube: 12, pan: 0.3, espera: 32);
        for (int k = 0; k < 2; k++) t.Pon(t.G("subidas" + k, -28, 0.2), k == 0 ? PlatoReves(1.1)(1) : Subida(t.Seg(4), 0.8, 500, 9000, 0.15), k == 0 ? 16 - t.Pul(1.1) : 28);
        t.Pon(t.G("plato", -30, 0.2), Plato(1)(1), 0, 1, 0.2);
        return t;
    }

    // ------------------------------------------------------------------ 12. Paso lunar: 8 pulsos x 4, a 114
    // Noche de neón: caja con la reverberación cortada, bajo que se queda en el aire y un sintetizador que patina.
    public static Tema Lunar()
    {
        var t = new Tema("Baile_Lunar", 126, 4, 8, 12) { RevCola = 0.62, RevBrillo = 6000, EcoPulsos = 0.75, EcoVuelta = 0.42 };
        const string rueda = "Dm9:8 Bbmaj7:4 C:4 Dm9:8 Gm9:4 A7:4";
        t.Bat(t.G("bombo", -18.5), Bombo(50, 170, 0.024, 0.22, 0.4, 1.7), "x.......x....... x.......x.x..... x.......x....... x.....x.x.......", bombo: true);
        t.Bat(t.G("caja", -19).Con(Fx.Puerta(0.75, 0.2)), Caja(185, 0.14, 0.9), "....x.......x... ....x.......x... ....x.......x... ....x.......x.oo");
        var ch = t.G("charles", -28); t.Bat(ch, Charles(0.03, 7600), "xoxoxoxoxoxoxo.o", pan: 0.2); t.Bat(ch, Charles(0.16, 7000), "..............x.", pan: 0.2);
        t.Bat(t.G("pandereta", -31, 0.1), Pandereta(0.05), "....x.......x...", pan: -0.4); t.Bat(t.G("dedos", -28, 0.3), Chasquido(), "....x.......x...", pan: -0.15);
        string B(string r, string o, string s, string q, string u, string v) => $"{r}:.25 - {r} -:.5 {o}:.25 {s} - {q} - {s} {o} -:.5 {u}:.25 {v} ";
        var ba = BajoSinte(330, 1300, 0.11, 1.7, 1.6, 0.6, 0.45, 0.04); t.Mel(t.G("bajo", -17.5, 0, 0, 0.25), B("D2", "D3", "C3", "A2", "F2", "G2") + B("D2", "D3", "C3", "A2", "C2", "A1") + B("Bb1", "Bb2", "A2", "F2", "D2", "F2") + B("C2", "C3", "Bb2", "G2", "A1", "C2") + B("D2", "D3", "C3", "A2", "F2", "G2") + B("D2", "D3", "C3", "A2", "F2", "F#2") + B("G2", "G3", "F3", "D3", "Bb2", "D3") + B("A1", "A2", "G2", "E2", "C#2", "E2"), ba, largo: 0.78, espera: 32);
        t.Aco(t.G("piano eléctrico", -21, 0.18).Con(Fx.Coro(11, 2.6, 0.7, 0.5)), rueda, "x..x......x..x..", 0.25, 57, Bloque(PianoElectrico, 0.5), largo: 0.7, espera: 32);
        t.Aco(t.G("guitarra", -24.5, 0.08, 0.1).Con(Fx.Hp(350), Fx.Pico(2200, 1.2, 4)), rueda, "..x...xx..x..x.x", 0.25, 64, Rasgueo(Cuerda(0.7, 0.16, 0.12, 0.25, 0.03), 4, 0.2), largo: 0.32, espera: 32);
        t.Linea(t.G("solista", -17.5, 0.2, 0.26), "-:8 | -:.5 F5:.5 A5:.75 >G5:.25 F5:.5 D5 F5 >A5 | G5:1.5 E5:.5 >C5:.75 >D5:.25 -:1 | -:8 | -:.5 Bb5:.5 D6:.75 >C6:.25 Bb5:.5 A5 G5 >Bb5 | A5:1 >C#6 E6:.75 >D6:.25 >C#6:.5 -:.5", Solista(3000, 0.55, 0.012), resbala: 0.09, suelta: 0.12, espera: 32);
        t.Aco(t.G("colchón", -26, 0.3, 0, 0.2).Con(Fx.Fase(0.12)), rueda, "x...............", 0.25, 60, Colchon(1500, 0.35, 0.6), largo: 1, espera: 32);
        // el patinazo: aire que cruza de lado a lado en cada vuelta
        var ai = t.G("patinazo", -28, 0.15).Con(Fx.Paneo(t, p => 0.85 * Cos(2 * PI * p / 8)), Fx.Fase(0.25)); for (int v = 0; v < 4; v++) { t.Pon(ai, Aire(t.Seg(3.2), 500, 3200, 0.7, 1.2), v * 8 + 0.4); t.Pon(ai, Aire(t.Seg(3.2), 3200, 500, 0.3, 1.2), v * 8 + 4.2); }
        var br = t.G("brillos", -28, 0.35, 0.3); t.Arp(br, "Dm9:4 Bbmaj7:4", "01234567", 0.125, 74, Campanita, 14, espera: 8, donde: p => Sin(p * 3)); t.Pon(br, Plato(1.2)(0.6), 0, 1, -0.2);
        return t;
    }
}
