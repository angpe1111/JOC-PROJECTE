// Los quince temas de la segunda tanda de la tienda. Cada uno dura justo las vueltas de su baile (Arte/scripts/bailes_tienda2.py).
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Musica.Ins;

namespace Musica;

public static partial class Temas
{
    // ------------------------------------------------------------------ 19. El zombi: 3 s x 4, 80 ppm. Órgano de cripta, bajo que se arrastra y un theremín
    public static Tema Zombi()
    {
        var t = new Tema("Baile_Zombi", 90, 4, 4, 19) { RevCola = 0.72, RevBrillo = 4200, EcoPulsos = 0.75, EcoVuelta = 0.35 };
        const string rueda = "Em:4 C:4 Am:4 B7:4";
        t.Bat(t.G("bombo", -18.5, 0.06), Bombo(46, 150, 0.026, 0.26, 0.3, 1.8), "x.....x.x.......", bombo: true);
        t.Bat(t.G("caja", -21, 0.2), Caja(170, 0.2, 0.8), "....x.......x..o"); t.Bat(t.G("huesos", -26, 0.18), Madera(900, 0.03), "..x..x.x..x.x.xx", pan: 0.35); t.Bat(t.G("maraca", -31), Maraca(0.05), "x.o.x.o.", pan: -0.3);
        t.Mel(t.G("bajo", -17.5, 0, 0, 0.25), "E2:.75 E2:.25 G2:.5 E2 B1:1 D2:.5 D#2 | C2:.75 C2:.25 E2:.5 G2 C2:1 B1:.5 C2 | A1:.75 A1:.25 C2:.5 E2 A1:1 G#1:.5 A1 | B1:.75 B1:.25 D#2:.5 F#2 A2:1 F#2:.5 D#2", BajoSinte(300, 900, 0.18, 1.6), largo: 0.85, espera: 16);
        t.Aco(t.G("órgano", -20.5, 0.35), rueda, "x.......x.x.....", 0.25, 57, Bloque(Organo("86800030"), 0.5), largo: 0.9, espera: 16);
        t.Linea(t.G("theremín", -17, 0.4, 0.25), "B4:1.5 >C5:.5 >B4:1 >G4 | E5:1.5 >D#5:.5 >E5:1 >C5 | A4:1 >C5:.5 >B4 >A4:1 >E5 | D#5:1.5 >F#5:.5 >D#5:1 >B4", Silbido(0.022), resbala: 0.16, ataque: 0.09, suelta: 0.12, espera: 16);
        t.Mel(t.G("coro", -25, 0.45), "E3:4 C3 A2 B2", (f, d, v) => Voz(d, s => f * (1 + 0.004 * Sin(s * 30)), new[] { (0.0, 'u'), (d * 0.5, 'o'), (d, 'u') }, 0.2, 0.2, v), espera: 16);
        return t;
    }

    // ------------------------------------------------------------------ 20. Nadar: 4 s x 4, 120 ppm. Guitarra surfera y, al bucear, todo suena bajo el agua
    public static Tema Nadar()
    {
        var t = new Tema("Baile_Nadar", 120, 4, 8, 20) { RevCola = 0.6, RevTalla = 1.1, EcoPulsos = 0.5, EcoVuelta = 0.25 };
        var agua = Fx.Barrido(t, p => { double u = p % 8; double k = u < 4 ? 0 : u < 4.7 ? (u - 4) / 0.7 : u < 7.3 ? 1 : 1 - (u - 7.3) / 0.7; return 15000 * Pow(0.05, k); }, 0.9);
        const string rueda = "Am:4 G:4 F:4 E7:4 Am:4 C:4 Dm:4 E7:4";
        t.Bat(t.G("bombo", -19).Con(agua), Bombo(54, 150, 0.022, 0.18, 0.35), "x.....x.x.......", bombo: true); t.Bat(t.G("caja", -20, 0.2).Con(agua), Caja(200, 0.15, 0.8), "....x..x....x.x."); t.Bat(t.G("plato", -28, 0.05).Con(agua), Charles(0.12, 5600, 0.7), "x.x.x.x.", pan: 0.25);
        string B(string a, string b, string c) => $"{a}:.5 {a} {b} {a} {c} {c} {b} {a} ";
        t.Mel(t.G("bajo", -18.5).Con(agua), B("A1", "C2", "E2") + B("G1", "B1", "D2") + B("F1", "A1", "C2") + B("E1", "G#1", "B1") + B("A1", "C2", "E2") + B("C2", "E2", "G2") + B("D2", "F2", "A2") + B("E2", "G#1", "B1"), BajoDedo(0.6, 1), largo: 0.8, espera: 32);
        t.Aco(t.G("rítmica", -23.5, 0.2).Con(Fx.Hp(250), agua), rueda, "..x...x...x...xx", 0.25, 60, Rasgueo(Cuerda(0.75, 0.2, 0.12, 0.25, 0.04), 5, 0.2), largo: 0.4, espera: 32);
        string tr(string n, int k) => string.Concat(Enumerable.Repeat(n + ":.25 ", k));
        t.Mel(t.G("surf", -16, 0.32, 0.15).Con(Fx.Tremolo(8, 0.25), agua), tr("A4", 6) + tr("B4", 2) + tr("C5", 4) + tr("E5", 4) + tr("D5", 6) + tr("C5", 2) + tr("B4", 8) + tr("A4", 6) + tr("G4", 2) + tr("F4", 4) + tr("A4", 4) + tr("G#4", 8) + tr("B4", 8) + tr("E5", 6) + tr("D5", 2) + tr("C5", 4) + tr("A4", 4) + tr("G4", 6) + tr("A4", 2) + tr("C5", 8) + tr("F5", 6) + tr("E5", 2) + tr("D5", 4) + tr("F5", 4) + tr("E5", 8) + tr("G#4", 4) + tr("B4", 4), Cuerda(0.8, 0.8, 0.3, 0.15), largo: 1.1, espera: 32);
        var bu = t.G("burbujas", -25, 0.3); var z = new Random(3); for (int v = 0; v < 4; v++) for (int i = 0; i < 14; i++) { double f = 300 + 700 * z.NextDouble(); t.Pon(bu, Zap(0.06 + 0.05 * z.NextDouble(), f, f * 2.2, 0.5), v * 8 + 4.5 + i * 0.2 + 0.1 * z.NextDouble(), 0.5 + 0.5 * z.NextDouble(), z.NextDouble() * 1.4 - 0.7); }
        var ch = t.G("chapuzón", -23, 0.3); for (int v = 0; v < 4; v++) { t.Pon(ch, Aire(0.6, 3500, 500, 0.15), v * 8 + 4.1); t.Pon(ch, Aire(0.45, 700, 4000, 0.6), v * 8 + 7.2); }
        return t;
    }

    // ------------------------------------------------------------------ 21. La batidora: 4 s x 4, 120 ppm. Funk de pista con metales
    public static Tema Batidora()
    {
        var t = new Tema("Baile_Batidora", 120, 4, 8, 21) { RevCola = 0.45, EcoPulsos = 0.75, EcoVuelta = 0.25 };
        const string rueda = "Dm7:4 G7:4 Dm7:4 G7:4 Bbmaj7:4 C7:4 Dm7:4 A7:4";
        t.Bat(t.G("bombo", -18), Bombo(50, 190, 0.022, 0.2, 0.45), "x...x...", bombo: true); t.Bat(t.G("palmas", -21, 0.15), Palmada(), "....x.......x..."); t.Bat(t.G("charles", -27), Charles(0.1, 7000), "..x...x.", pan: 0.2); t.Bat(t.G("charles corto", -30), Charles(0.025, 8200), "xoxx", pan: -0.2);
        t.Bat(t.G("conga", -25, 0.12), Conga(230), "..x..x....xx.x..", pan: 0.4);
        string O(string a, string b, string c) => $"{a}:.25 - {b} - {a} {a} {b} - {c} - {b} {a} -:.5 {c}:.25 {b} ";
        t.Mel(t.G("bajo", -17.5, 0, 0, 0.3), O("D2", "D3", "C3") + O("G1", "G2", "F2") + O("D2", "D3", "C3") + O("G1", "G2", "B2") + O("Bb1", "Bb2", "A2") + O("C2", "C3", "Bb2") + O("D2", "D3", "C3") + O("A1", "A2", "C#3"), BajoSinte(420, 1500, 0.1, 1.5), largo: 0.8, espera: 32);
        t.Aco(t.G("guitarra", -23.5, 0.08).Con(Fx.Hp(400), Fx.Fase(0.4)), rueda, "x.xx.x.xx.xx.xx.", 0.25, 62, Rasgueo(Cuerda(0.8, 0.12, 0.12, 0.2, 0.03), 4, 0.2), largo: 0.35, espera: 32);
        t.Aco(t.G("piano", -22, 0.15), rueda, "x..x..x...x..x..", 0.25, 58, Bloque(PianoElectrico, 0.5), largo: 0.7, espera: 32);
        t.Mel(t.G("metales", -17.5, 0.2), "-:1 A4+D5!:.25 -:.25 A4+D5:.5 F4+C5:1 D4+A4 | -:2 B4+F5!:.5 -:.5 G4+D5:1 | -:1 A4+D5!:.25 -:.25 C5+F5:.5 D5+A5:2 | G5:.5 F5 D5 F5 G5!:1 -:1 | F5!:.75 D5:.25 Bb4:1 D5:.5 F5 A5:1 | G5!:.75 E5:.25 C5:1 E5:.5 G5 Bb5:1 | A5:.5 F5 D5 A4 D5!:1 -:1 | E5:.5 C#5 A4 C#5 E5!:1 A5:.5 -:.5", Metal(7, 0.016), largo: 0.8, espera: 32);
        var ba = t.G("batidora", -27, 0.1); for (int v = 0; v < 4; v++) t.Pon(ba, Servo(t.Seg(3.6), 90, 260, 0.8), v * 8 + 4);
        return t;
    }

    // ------------------------------------------------------------------ 22. Solo de guitarra: 3,2 s x 4, 150 ppm. Rock de estadio
    public static Tema Guitarra()
    {
        var t = new Tema("Baile_Guitarra", 96, 4, 8, 22) { RevCola = 0.55, RevTalla = 1.15, EcoPulsos = 1, EcoVuelta = 0.28 };
        const string rueda = "E5p:8 G5p:4 A5p:4 E5p:8 C5p:4 D5p:4";
        t.Bat(t.G("bombo", -18), Bombo(54, 200, 0.02, 0.2, 0.55, 1.9), "x...x...x.x.x...", 0.5, bombo: true); t.Bat(t.G("caja", -18, 0.22), Caja(190, 0.2, 0.85), "..x...x.", 0.5); t.Bat(t.G("plato", -26, 0.08), Charles(0.2, 5200, 0.75), "xoxoxoxo", 0.5, pan: 0.3); var cr = t.G("crash", -23, 0.15); for (int v = 0; v < 4; v++) t.Pon(cr, Plato(1.3)(1), v * 8, 1, v % 2 == 0 ? -0.3 : 0.3);
        string R(string a, string b) => $"{a}:.5 {a} {b} {a} {a} {b} {a} {a} ";
        string riff = R("E2", "G2") + R("E2", "D2") + R("G2", "B2") + R("A2", "C3") + R("E2", "G2") + R("E2", "D2") + R("C2", "E2") + R("D2", "F#2");
        t.Mel(t.G("bajo", -18.5), riff, BajoDedo(0.7, 1), largo: 0.8, espera: 32);
        string Q(string s) => string.Join(" ", s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => { var p = x.Split(':'); var f = new Dictionary<string, string> { ["E2"] = "E3+B3", ["G2"] = "G3+D4", ["D2"] = "D3+A3", ["B2"] = "G3+D4", ["A2"] = "A3+E4", ["C3"] = "C4+G4", ["C2"] = "C3+G3", ["F#2"] = "D3+A3" }; return f[p[0]] + (p.Length > 1 ? ":" + p[1] : ""); }));
        foreach (var (pan, g) in new[] { (-0.75, 1.0), (0.75, 0.95) }) t.Mel(t.G("rítmica " + (pan < 0 ? "izq" : "der"), -22, 0.06).Con(Fx.Hp(120), Fx.Satura(4, 0.9), Fx.Lp(4200)), Q(riff), Cuerda(0.7, 0.5, 0.2, 0.2, 0.06), pan: pan, gan: g, largo: 0.75, espera: 32);
        t.Linea(t.G("solo", -15.5, 0.25, 0.22).Con(Fx.Satura(1.6, 0.6)), "B4:1 >D5:.5 E5 >G5:1.5 E5:.5 | D5:.5 E5 >B4:1 G4:.5 A4 >B4:1 | D5:.5 E5 G5 >A5 B5:1 >A5 | G5:.5 A5 >C6:1 B5:.5 A5 G5 E5 | B5:1.5 >D6:.5 E6:2 | D6:.5 B5 A5 G5 >E5:1 G5 | E5:.5 G5 C6 >E6 D6:1 >C6 | A5:.5 D6 F#6:1 >E6:.5 D6 B5 A5", Solista(3800, 0.7, 0.012, 1800), resbala: 0.06, espera: 32);
        t.Aco(t.G("órgano", -26, 0.15), rueda.Replace("E5p", "Em").Replace("G5p", "G").Replace("A5p", "A").Replace("C5p", "C").Replace("D5p", "D"), "x.......", 0.5, 59, Bloque(Organo("88800000"), 0.5), largo: 0.95, espera: 32);
        t.Bat(t.G("público", -25, 0.35), _ => Grito("hey", 9).Item1, "......x.", 0.5, 16);
        return t;
    }

    // ------------------------------------------------------------------ 23. El egipcio: 4 s x 4, 120 ppm. Escala de serpiente, darbuka y cascabeles
    public static Tema Egipcio()
    {
        var t = new Tema("Baile_Egipcio", 120, 4, 8, 23) { RevCola = 0.6, EcoPulsos = 0.75, EcoVuelta = 0.25 };
        t.Bat(t.G("bombo", -20), Bombo(56, 130, 0.022, 0.2, 0.2), "x.....x.x.......", bombo: true); t.Bat(t.G("darbuka", -19, 0.12), Conga(150), "x.....x.x......."); t.Bat(t.G("darbuka aguda", -21, 0.12), Conga(340, true), "..x.x.o...xox.oo", pan: 0.2); t.Bat(t.G("cascabeles", -28, 0.15), Pandereta(0.06), "x.xxx.xx", pan: -0.35); t.Bat(t.G("palmas", -26, 0.2), Palmada(1100, 0.1), "....x.......x.x.", pan: 0.35);
        t.Mel(t.G("bajo", -18.5, 0, 0, 0.2), string.Concat(Enumerable.Repeat("E2:.75 E2:.25 B2:.5 E2 F2:.75 F2:.25 G#2:.5 F2 ", 4)) + string.Concat(Enumerable.Repeat("A2:.75 A2:.25 E2:.5 A2 F2:.75 F2:.25 C3:.5 F2 E2:.75 E2:.25 B2:.5 E2 F2 G#2 F2 D2 ", 2)), BajoDedo(0.4, 1.2), largo: 0.85, espera: 32);
        string a = "B4:.5 >C5:.25 >B4 A4:.5 G#4 A4:.5 B4 >G#4:1 | F4:.5 G#4 A4 B4 >C5:.25 >B4 >A4 >G#4 F4:1 | ", b = "E5:.5 >F5:.25 >E5 D5:.5 C5 D5:.5 E5 >C5:1 | B4:.5 C5 D5 C5 B4:.25 A4 G#4 F4 E4:1 | ";
        t.Mel(t.G("laúd", -21, 0.15), (a + a + b + b).Replace(">", ""), Cuerda(0.7, 0.5, 0.18, 0.2, 0.06), pan: -0.25, largo: 0.8, espera: 32);
        t.Linea(t.G("flauta", -16.5, 0.3, 0.12), a + "B4:.5 >C5:.25 >B4 A4:.5 G#4 A4:.5 B4 >E5:1 | F5:.5 E5 D5 C5 >B4:.25 >A4 >G#4 >F4 E4:1 | " + b + b, Solista(2600, 0.25, 0.018, 700), resbala: 0.05, ataque: 0.03, espera: 32);
        t.Aco(t.G("cuerdas", -25, 0.35), "E:8 E:8 Am:4 E:4 Am:4 E:4", "x...............", 0.25, 57, Colchon(1700, 0.2, 0.4), largo: 1, espera: 32);
        var go = t.G("gong", -24, 0.4); t.Pon(go, Plato(2.4, 900)(1), 0); t.Pon(go, Plato(2.0, 900)(0.7), 16);
        return t;
    }

    // ------------------------------------------------------------------ 24. Boxeo de sombra: 3,2 s x 4, 150 ppm. Fanfarria de entrenamiento con su campana
    public static Tema Boxeo()
    {
        var t = new Tema("Baile_Boxeo", 96, 4, 8, 24) { RevCola = 0.6, RevTalla = 1.2, EcoPulsos = 0.5, EcoVuelta = 0.2 };
        const string rueda = "Am:8 F:4 G:4 Am:8 Dm:4 E7:4";
        t.Bat(t.G("bombo", -18), Bombo(52, 180, 0.024, 0.22, 0.4, 1.7), "x.x.x.xxx.x.x.x.", 0.5, bombo: true); t.Bat(t.G("caja", -20, 0.2), Caja(195, 0.16, 0.8), "..x...x...x...xx", 0.5); t.Bat(t.G("charles", -28), Charles(0.03), "xoxoxoxo", 0.25, pan: 0.2);
        var pu = t.G("golpes", -19.5, 0.15); foreach (var v in new[] { 0, 8, 16, 24 }) foreach (var (b, g) in new[] { (0.4, 0.8), (1.4, 0.8), (2.45, 1.0), (3.55, 1.1), (5.4, 0.8), (6.45, 1.1) }) { t.Pon(pu, Tom(92, 0.12, 0.6)(g), v + b); t.Pon(pu, Aire(0.12, 900, 2600, 0.5, 1.2, 0.5), v + b - 0.28); }
        t.Mel(t.G("bajo", -18.5, 0, 0, 0.25), string.Concat(new[] { "A1", "A1", "F1", "G1", "A1", "A1", "D2", "E2" }.Select(n => string.Concat(Enumerable.Repeat(n + ":.5 ", 8)))), BajoSinte(380, 1100, 0.1), largo: 0.7, espera: 32);
        t.Aco(t.G("piano", -22.5, 0.15), rueda, "x..x..x.", 0.5, 57, Bloque(Piano, 0.5), largo: 0.8, espera: 32);
        t.Mel(t.G("trompetas", -16.5, 0.28), "A4!:.5 -:.25 A4:.25 C5!:.5 -:.25 C5:.25 E5!:2 | -:1 D5:.5 C5 D5 E5 C5:1 | A4!:.5 -:.25 A4:.25 C5!:.5 -:.25 C5:.25 F5!:2 | -:1 E5:.5 D5 E5 F5 G5:1 | A5!:1.5 G5:.5 E5:2 | C5:.5 D5 E5 G5 E5:2 | F5!:1 D5:.5 F5 A5:2 | G#5!:1 F5:.5 E5 B4:2", Metal(8, 0.018, 0.005, 6800), largo: 0.88, espera: 32);
        t.Aco(t.G("cuerdas", -24, 0.35), rueda, "xoxoxoxo", 0.5, 62, Colchon(2600, 0.02, 0.08), largo: 0.6, espera: 32);
        var ca = t.G("campana", -22, 0.35); foreach (var b in new[] { 0.0, 0.25, 0.5 }) { t.Pon(ca, Cencerro(880)(1), b); t.Pon(ca, Campanita(1760, 1.2, 1), b); }
        return t;
    }

    // ------------------------------------------------------------------ 25. La marioneta: 4 s x 4, 120 ppm. Caja de música; al soltarle los hilos se cae y rebota
    public static Tema Marioneta()
    {
        var t = new Tema("Baile_Marioneta", 120, 4, 8, 25) { RevCola = 0.55, EcoPulsos = 0.5, EcoVuelta = 0.18 };
        const string rueda = "C:2 G7:2 C:4 F:2 C:2 G7:4 Am:2 E7:2 Am:4 F:2 G7:2 C:4";
        t.Aco(t.G("tuba", -20, 0.1), rueda, "x...", 0.5, 36, (n, d, v, k) => { var x = Tuba(Dsp.Frec(n[k % 2 == 0 ? 0 : n.Count - 1]), Min(d, 0.3), v); return (x, x); }, largo: 0.4, espera: 32);
        t.Aco(t.G("pizzicato", -23, 0.18), rueda, "..x.", 0.5, 60, Rasgueo(Cuerda(0.45, 0.2, 0.2, 0.5, 0.03), 3, 0.2), largo: 0.4, espera: 32);
        t.Mel(t.G("caja de música", -17, 0.3, 0.12), "E5:.5 G5 C6 G5 F5 D5 B4:1 | C5:.5 E5 G5 E5 C5:1 -:1 | A5:.5 C6 F5 A5 G5 E5 C5:1 | D5:.5 F5 B4 D5 G4:1 -:1 | C6:.5 A5 E5 A5 B5 G#5 E5:1 | A5:.5 C6 E6 C6 A5:1 -:1 | F5:.5 A5 C6 A5 G5 F5 D5 B4 | C5:.5 E5 G5 C6 C5:1 -:1", Campanita, espera: 32);
        t.Mel(t.G("clarinete", -20.5, 0.2), "-:8 | -:8 | E4:1.5 A4:.5 G#4:1 B4 | C5:2 A4:1 -:1 | A4:1 F4 B4 G4 | E4:2 C4:1 -:1", Marimba, espera: 32);
        t.Bat(t.G("maderas", -24, 0.15), Madera(1300), "x..xx.x.", 0.5, pan: 0.35); t.Bat(t.G("platillo", -30, 0.1), Charles(0.06), "..x...x.", 0.5, pan: -0.3); t.Bat(t.G("bombo", -23), Bombo(64, 120, 0.02, 0.14, 0.2), "x...x...", 0.5, bombo: true);
        var hi = t.G("hilos", -21, 0.2); for (int v = 0; v < 4; v++) { t.Pon(hi, Tiron(0.4, 900, 160, 0.8), v * 8 + 5.0); t.Pon(hi, Muelle(180, 0.9), v * 8 + 5.5); t.Pon(hi, Tiron(0.35, 200, 900, 0.6), v * 8 + 7.3); }
        return t;
    }

    // ------------------------------------------------------------------ 26. Batería de aire: 3,2 s x 4, 150 ppm. La canción es la batería; los platillazos caen con los brazos
    public static Tema Bateria()
    {
        var t = new Tema("Baile_Bateria", 96, 4, 8, 26) { RevCola = 0.5, RevTalla = 1.1 };
        t.Bat(t.G("bombo", -17), Bombo(50, 210, 0.022, 0.22, 0.6, 2), "x.x...x.x.xx..x.x.x...x.x.x.....", 0.25, bombo: true); t.Bat(t.G("caja", -16.5, 0.2), Caja(200, 0.18, 0.85), "....x..o.o..x..oo...x..o......xx", 0.25);
        t.Bat(t.G("charles", -25), Charles(0.03, 7400), "xoxoxoxoxoxoxo..", 0.25, pan: 0.3); var to = t.G("timbales", -18.5, 0.2); var pl = t.G("platos", -20, 0.2);
        for (int v = 0; v < 4; v++) { double b = v * 8; for (int i = 0; i < 10; i++) t.Pon(to, Tom(new[] { 190.0, 190, 150, 150, 150, 118, 118, 92, 92, 92 }[i], 0.26, 0.2)(i % 2 == 0 ? 1 : 0.8), b + 4.0 + i * 0.25, 1, -0.5 + i * 0.11); t.Pon(pl, Plato(1.4)(1), b + 7.0, 1, -0.4); t.Pon(pl, Plato(1.2, 4200)(0.9), b + 7.5, 1, 0.4); if (v % 2 == 0) t.Pon(pl, Plato(1.6)(0.8), b, 1, 0.3); }
        string M(string a, string c) => $"{a}:.5 -:.5 {a}:.25 {a} {c}:.5 -:1 {a}:.5 {c} | ";
        t.Mel(t.G("bajo", -19.5), M("E2", "G2") + "-:3 E2:.5 G2 | " + M("A1", "C2") + "-:3 A1:.5 B1 | " + M("E2", "G2") + "-:3 E2:.5 D2 | " + M("C2", "D2") + "-:3 D2:.5 D#2", BajoSinte(480, 1800, 0.12, 1.7), largo: 0.8, espera: 32);
        t.Aco(t.G("guitarra", -21.5, 0.12).Con(Fx.Hp(150), Fx.Satura(3.5, 0.85), Fx.Lp(4500)), "Em:4 Em:4 Am:4 Am:4 Em:4 Em:4 C:4 D:4", "x..x..x...x..... ................", 0.25, 52, Rasgueo(Cuerda(0.7, 0.4, 0.2, 0.2, 0.05), 4, 0.3), largo: 0.4, espera: 32);
        var gr = t.G("público", -24, 0.35); for (int v = 0; v < 4; v++) t.Pon(gr, Grito("hey", 11), v * 8 + 7.5);
        return t;
    }

    // ------------------------------------------------------------------ 27. El molino: 4 s x 4, 120 ppm. Eurobaile de los noventa; el viento da la vuelta con los brazos
    public static Tema Molino()
    {
        var t = new Tema("Baile_Molino", 120, 4, 8, 27) { RevCola = 0.55, EcoPulsos = 0.75, EcoVuelta = 0.35 };
        const string rueda = "Fm:4 Db:4 Ab:4 Eb:4 Fm:4 Db:4 Bbm:4 C:4";
        t.Bat(t.G("bombo", -17), Bombo(50, 220, 0.022, 0.24, 0.5, 1.8), "x...", bombo: true); t.Bat(t.G("palmas", -20.5, 0.18), Palmada(), "....x..."); t.Bat(t.G("charles", -26), Charles(0.1, 7400), "..x.", pan: 0.15); t.Bat(t.G("charles corto", -31), Charles(0.02), "xoxo", pan: -0.25);
        t.Aco(t.G("bajo", -18, 0, 0, 0.4), rueda, "..xx..xx", 0.25, 36, (n, d, v, k) => { var x = BajoSinte(500, 1500, 0.09)(Dsp.Frec(n[0]), d, v); return (x, x); }, largo: 0.8, espera: 32);
        t.Aco(t.G("piano house", -19.5, 0.18, 0.05, 0.25), rueda, "x..x..x.x..x.x..", 0.25, 60, Bloque(Piano, 0.6), largo: 0.6, espera: 32);
        t.Linea(t.G("solista", -17, 0.2, 0.25, 0.2), "C5:.75 F5 Ab5:.5 G5:.75 F5 Eb5:.5 | F5:1.5 >Db5:.5 -:.5 Ab4 Db5 F5 | Eb5:.75 Ab5 C6:.5 Bb5:.75 Ab5 G5:.5 | Bb5:1.5 >G5:.5 -:.5 Eb5 G5 Bb5 | C6:.75 Ab5 F5:.5 Ab5:.75 C6 Ab5:.5 | Db6:1.5 >Ab5:.5 -:.5 F5 Ab5 Db6 | Db6:.75 Bb5 F5:.5 Bb5:.75 Db6 F6:.5 | E6:1.5 >C6:.5 G5 Bb5 C6 E6", Solista(4200, 0.6, 0.008, 2200), resbala: 0.03, espera: 32);
        t.Aco(t.G("colchón", -25, 0.3, 0, 0.5), rueda, "x...............", 0.25, 58, Colchon(2200, 0.05, 0.3), largo: 1, espera: 32);
        var vi = t.G("viento", -27, 0.2).Con(Fx.Paneo(t, p => 0.9 * Cos(2 * PI * p / 4))); for (int v = 0; v < 8; v++) t.Pon(vi, Aire(t.Seg(3.6), 500, 2400, 0.5, 1.3), v * 4 + 0.2);
        return t;
    }

    // ------------------------------------------------------------------ 28. La comba: 3,6 s x 4, 133 ppm. Corro de patio con la cuerda dando en el suelo
    public static Tema Comba()
    {
        var t = new Tema("Baile_Comba", 108, 4, 8, 28) { RevCola = 0.35, RevTalla = 0.7, EcoPulsos = 0.5, EcoVuelta = 0.12 };
        const string rueda = "G:4 D7:4 D7:4 G:4 C:4 G:4 D7:4 G:4";
        t.Bat(t.G("palmas", -19, 0.12), Palmada(1300, 0.09, 3), "x.x.x.xx", 0.5); t.Bat(t.G("bombo", -20), Bombo(60, 140, 0.02, 0.16, 0.3), "x...x...", 0.5, bombo: true); t.Bat(t.G("pandereta", -28, 0.1), Pandereta(0.05), "oxox", 0.5, pan: 0.3);
        var cu = t.G("cuerda", -23, 0.06); for (int i = 0; i < 32; i++) { t.Pon(cu, Latigo(0.6), i, 0.7, i % 2 == 0 ? 0.1 : -0.1); t.Pon(cu, Aire(0.3, 500, 2300, 0.75, 1.3, 0.8), i + 0.25, 0.7); }
        t.Aco(t.G("ukelele", -21, 0.1), rueda, "x.xox.xo", 0.5, 64, Rasgueo(Cuerda(0.6, 0.35, 0.15, 0.4), 6, 0.3), largo: 0.6, espera: 32);
        t.Aco(t.G("contrabajo", -20, 0.05), rueda, "x.x.", 0.5, 36, (n, d, v, k) => { var x = Contrabajo(0.5)(Dsp.Frec(n[k % 2 == 0 ? 0 : n.Count - 1]), d, v); return (x, x); }, largo: 0.6, espera: 32);
        string m = "G4:.5 G4 E4 G4 A4:1 G4 | F#4:.5 F#4 D4 F#4 A4:1 F#4 | A4:.5 A4 F#4 A4 C5:1 A4 | B4:.5 B4 A4 B4 G4:1 -:1 | C5:.5 C5 E5 C5 B4:1 G4 | B4:.5 B4 D5 B4 A4:1 G4 | F#4:.5 A4 C5 A4 D5:1 F#4 | G4:.5 B4 A4 F#4 G4:1 -:1";
        t.Linea(t.G("silbido", -17, 0.18, 0.08), m, Silbido(0.010), sube: 12, resbala: 0.03, espera: 32); t.Mel(t.G("xilófono", -20.5, 0.14), m, Marimba, sube: 12, pan: -0.25, espera: 32);
        return t;
    }

    // ------------------------------------------------------------------ 29. El vals: 3 s x 4, 120 ppm a tres. Acordeón, piano y violines
    public static Tema Vals()
    {
        var t = new Tema("Baile_Vals", 90, 4, 6, 29) { RevCola = 0.65, RevTalla = 1.2, RevAntes = 0.03, EcoPulsos = 1, EcoVuelta = 0.08 };
        const string rueda = "Am:3 E7:3 E7:3 Am:3 Dm:3 Am:3 E7:3 Am:3";
        t.Mel(t.G("contrabajo", -19, 0.1), "A1:3 E2 B1 A1 D2 A1 E2 A1:2 G#1:1", Contrabajo(0.9), largo: 0.4, espera: 24);
        t.Aco(t.G("piano", -20.5, 0.2), rueda, ".xx", 1, 57, Bloque(Piano, 0.5), largo: 0.45, espera: 24);
        t.Mel(t.G("acordeón", -16.5, 0.22), "E5:2 D#5:.5 E5 | B4:2 C5:.5 B4 | G#4:1 B4 D5 | C5:2 A4:1 | F5:2 E5:.5 D5 | E5:1.5 C5:.5 A4:1 | B4:.5 C5 D5 B4 G#4 E4 | A4:2 -:1", Acordeon, largo: 0.95, espera: 24);
        t.Mel(t.G("violines", -22, 0.4), "C5:3 D5 E5 E5 A5 A5 G#5 A5", (f, d, v) => Colchon(3200, 0.12, 0.25)(new List<double> { Dsp.Midi("A4") + 12 * Log2(f / 440) }, d, v, 0).Item1, espera: 24);
        t.Bat(t.G("escobillas", -29, 0.12), Maraca(0.09, 5200), "xoo", 1, pan: 0.25); t.Bat(t.G("triángulo", -31, 0.3), v => Campanita(2637, 0.6, v), "x.....", 1, pan: -0.4);
        t.Arp(t.G("arpa", -25, 0.35), rueda, "012345", 0.5, 57, Cuerda(0.45, 1.4, 0.25, 0.6), pan: 0.35, espera: 24);
        return t;
    }

    // ------------------------------------------------------------------ 30. En línea: 3,6 s x 4, 133 ppm. Banjo, tacones y silbido de vaquero
    public static Tema Country()
    {
        var t = new Tema("Baile_Country", 108, 4, 8, 30) { RevCola = 0.4, RevTalla = 0.8, EcoPulsos = 0.5, EcoVuelta = 0.12 };
        const string rueda = "G:4 C:4 G:4 D7:4 G:4 C:4 D7:4 G:4";
        t.Bat(t.G("bombo", -19.5), Bombo(58, 130, 0.022, 0.17, 0.25), "x.x.", 0.5, bombo: true); t.Bat(t.G("caja", -23, 0.12), Caja(210, 0.1, 0.8), ".xoxoxox.xoxoxxx", 0.25, gan: 0.9); t.Bat(t.G("tacones", -20.5, 0.1), Tacon(), "x.x...x.", 0.5, pan: 0.15); t.Bat(t.G("palmada", -20, 0.14), Palmada(1200, 0.1), ".......x", 0.5);
        t.Aco(t.G("contrabajo", -18.5, 0.04), rueda, "x.x.", 0.5, 36, (n, d, v, k) => { var x = Contrabajo(0.5)(Dsp.Frec(n[k % 2 == 0 ? 0 : n.Count - 1]), d, v); return (x, x); }, largo: 0.6, espera: 32);
        t.Arp(t.G("banjo", -18.5, 0.08), rueda, "02134213", 0.25, 62, Cuerda(0.9, 0.22, 0.08, 0.05, 0.06), pan: -0.3, espera: 32);
        t.Aco(t.G("guitarra", -23.5, 0.1), rueda, "..x...xo", 0.5, 57, Rasgueo(Cuerda(0.65, 0.4, 0.14, 0.3), 6, 0.3), largo: 0.5, espera: 32);
        t.Mel(t.G("violín", -17.5, 0.2), "D5:.5 E5:.25 D5 B4:.5 D5 G5:1 D5 | E5:.5 G5:.25 E5 C5:.5 E5 G5:1 E5 | D5:.5 E5:.25 D5 B4:.5 G4 A4 B4 D5:1 | C5:.5 B4 A4 F#4 A4:1 -:1 | G5:.5 A5:.25 G5 D5:.5 B4 D5:1 G5 | E5:.5 G5 C6 G5 E5:1 C5 | F#5:.5 A5 F#5 D5 C5 A4 F#4 A4 | G4:.5 B4 D5 B4 G4:1 -:1", Cobla(1900, 0.012), largo: 0.88, espera: 32);
        var gr = t.G("yija", -25, 0.25); foreach (var b in new[] { 15.0, 31.0 }) t.Pon(gr, Grito("hey", 6), b);
        return t;
    }

    // ------------------------------------------------------------------ 31. Buscando wifi: 4 s x 4, 120 ppm. Bips que se acercan a la señal; en el sexto pulso, conectado
    public static Tema Wifi()
    {
        var t = new Tema("Baile_Wifi", 120, 4, 8, 31) { RevCola = 0.5, EcoPulsos = 0.75, EcoVuelta = 0.4 };
        var baja = Fx.Barrido(t, p => { double u = p % 8; return u < 5.6 ? 700 + 1500 * u / 5.6 : 16000; }, 1.2); const string rueda = "Am7:4 Fmaj7:4 C:4 G:4 Am7:4 Fmaj7:4 Dm7:4 G:4";
        t.Bat(t.G("bombo", -18), Bombo(50, 190, 0.024, 0.22, 0.4), "x.....x...x.....x.....x...x.x.x.", bombo: true); t.Bat(t.G("caja", -20.5, 0.15), Caja(190, 0.13, 0.85), "....x.......x..."); t.Bat(t.G("charles", -28), Charles(0.025), "xoxxxoxo", pan: 0.2);
        t.Aco(t.G("bajo", -18, 0, 0, 0.3), rueda, "x..x..x.x..x.xx.", 0.25, 36, (n, d, v, k) => { var x = BajoSinte(360, 1300, 0.12)(Dsp.Frec(n[0]), d, v); return (x, x); }, largo: 0.8, espera: 32);
        t.Arp(t.G("datos", -20, 0.12, 0.15, 0.2).Con(baja), rueda, "0213245313243125", 0.25, 62, Pellizco(700, 3800), espera: 32, donde: p => 0.6 * Sin(p * 1.3)); t.Aco(t.G("colchón", -23.5, 0.3, 0, 0.35).Con(baja), rueda, "x...............", 0.25, 58, Colchon(2400, 0.1, 0.3), largo: 1, espera: 32);
        var bi = t.G("bips", -20, 0.2, 0.2); var co = t.G("conectado", -17, 0.25, 0.2);
        for (int v = 0; v < 4; v++) { double b = v * 8; foreach (var x in new[] { 0, 1.5, 2.5, 3.5, 4.25, 4.75, 5.1, 5.35 }) t.Pon(bi, Chip(0.5, 0.05, 0.1, 0)(x < 3 ? 988 : x < 5 ? 1175 : 1319, 0.06, 0.7), b + x, 1, -0.5 + x * 0.18); }
        t.Mel(co, "-:5.5 E5:.25 A5 C6:.5 E6:1.5 | -:5.5 E5:.25 G5 C6:.5 D6:1.5 | -:5.5 E5:.25 A5 C6:.5 G6:1.5 | -:5.5 F5:.25 A5 D6:.5 B5:1.5", Chip(0.25, 0.3, 0.5), espera: 32);
        return t;
    }

    // ------------------------------------------------------------------ 32. Dar cera: 4 s x 4, 120 ppm. Música de ascensor con el trapo chirriando en el cristal
    public static Tema Cristales()
    {
        var t = new Tema("Baile_Cristales", 120, 4, 8, 32) { RevCola = 0.5, EcoPulsos = 1, EcoVuelta = 0.15 };
        const string rueda = "Fmaj7:8 Gm7:4 C7:4 Am7:4 Dm7:4 Gm7:4 C7:4";
        t.Bat(t.G("bombo", -22), Bombo(56, 110, 0.022, 0.17, 0.15), "x..xx..x", 0.5, bombo: true); t.Bat(t.G("aro", -24, 0.15), Madera(1700, 0.018), "x..x..x...x..x..", 0.25, pan: 0.25); t.Bat(t.G("maraca", -28), Maraca(), "xoxo", 0.25, pan: -0.3);
        t.Mel(t.G("bajo", -18.5, 0.04), "F2:1.5 C3:.5 C3:1.5 F2:.5 | F2:1.5 C3:.5 A2:1.5 F2:.5 | G2:1.5 D3:.5 D3:1.5 G2:.5 | C2:1.5 G2:.5 G2:1.5 C2:.5 | A2:1.5 E3:.5 E3:1.5 A2:.5 | D2:1.5 A2:.5 A2:1.5 D2:.5 | G2:1.5 D3:.5 D3:1.5 G2:.5 | C2:1.5 G2:.5 E2:1.5 C2:.5", Contrabajo(1), largo: 0.85, espera: 32);
        t.Aco(t.G("guitarra", -20.5, 0.15), rueda, "x..x..x...x..x..", 0.25, 57, Rasgueo(Cuerda(0.4, 0.8, 0.25, 0.7), 5, 0.3), largo: 0.8, espera: 32);
        t.Mel(t.G("vibráfono", -17, 0.25, 0.12), "A5:1.5 G5:.5 E5:1 C5 | D5:.5 E5 A4:2 -:1 | Bb5:1.5 A5:.5 F5:1 D5 | E5:.5 G5 Bb4:2 -:1 | C6:1.5 B5:.5 G5:1 E5 | F5:.5 A5 D5:2 -:1 | Bb5:1 A5:.5 G5 F5:1 D5 | E5:.5 D5 C5 Bb4 G4:1 -:1", Cristal, espera: 32);
        var tr = t.G("trapo", -26, 0.12); for (int i = 0; i < 16; i++) t.Pon(tr, Rasca(Surcos(0.5), (t.Seg(0.8), 0.05, 0.42), (t.Seg(0.8), 0.42, 0.05)), i * 2, i % 2 == 0 ? 1 : 0.75, i % 2 == 0 ? -0.4 : 0.4);
        return t;
    }

    // ------------------------------------------------------------------ 33. Rey de la pista: 4 s x 4, 120 ppm. Disco de bola de espejos con cuerdas
    public static Tema Foco()
    {
        var t = new Tema("Baile_Foco", 120, 4, 8, 33) { RevCola = 0.55, RevTalla = 1.1, EcoPulsos = 0.75, EcoVuelta = 0.25 };
        const string rueda = "Gm7:4 Cm7:4 F7:4 Bbmaj7:4 Ebmaj7:4 Cm7:4 D7:4 Gm7:4";
        t.Bat(t.G("bombo", -17.5), Bombo(52, 180, 0.022, 0.2, 0.4), "x...", bombo: true); t.Bat(t.G("caja", -20.5, 0.18), Caja(190, 0.16, 0.85), "....x..."); t.Bat(t.G("charles abierto", -25), Charles(0.14, 6400), "..x.", pan: 0.2); t.Bat(t.G("charles", -30), Charles(0.025), "xoxx", pan: -0.2); t.Bat(t.G("pandereta", -29, 0.12), Pandereta(0.05), "..x...xx", pan: 0.45);
        t.Aco(t.G("bajo", -17.5, 0, 0, 0.25), rueda, "x.x.x.x.", 0.25, 34, (n, d, v, k) => { var x = BajoDedo(0.65, 0.9)(Dsp.Frec(n[0] + (k % 2 == 1 ? 12 : 0)), d, v); return (x, x); }, largo: 0.8, espera: 32);
        t.Aco(t.G("guitarra", -23.5, 0.08).Con(Fx.Hp(400), Fx.Pico(1800, 1.5, 5)), rueda, "x.xxx.xx.xxxx.xx", 0.25, 62, Rasgueo(Cuerda(0.8, 0.12, 0.12, 0.2, 0.03), 4, 0.2), largo: 0.32, espera: 32);
        t.Mel(t.G("cuerdas", -17, 0.35), "D5:.5 F5 G5 Bb5 D6:2 | C6:.5 Bb5 G5 Eb5 C5:2 | A5:.5 C6 Eb6 C6 A5:2 | F5:.5 A5 Bb5 D6 F6:2 | G6:1 F6:.5 Eb6 D6:1 Bb5 | Eb6:1 D6:.5 C6 Bb5:1 G5 | F#5:.5 A5 C6 Eb6 D6:2 | Bb5:.5 A5 G5 F5 G5:1 -:1", (f, d, v) => Colchon(4200, 0.04, 0.16)(new List<double> { Dsp.Midi("A4") + 12 * Log2(f / 440) }, d, v, 0).Item1, largo: 0.95, espera: 32);
        t.Aco(t.G("metales", -21, 0.2), rueda, "......x...x.....", 0.25, 62, Bloque(Metal(7, 0.014), 0.6), largo: 0.5, espera: 32);
        t.Aco(t.G("piano", -23, 0.15), rueda, "x.....x...x..x..", 0.25, 57, Bloque(PianoElectrico, 0.5), largo: 0.8, espera: 32);
        var su = t.G("subida", -24, 0.2); t.Pon(su, Subida(t.Seg(3.5), 0.7), 28.4); t.Pon(su, Plato(1.4)(0.8), 0, 1, -0.2);
        return t;
    }
}
