// La música del final del turno: el paseo hasta Recursos Rumanos y el tema de la victoria.
using System;
using System.Linq;
using static System.Math;
using static Musica.Ins;

namespace Musica;

public static partial class Temas
{
    // ------------------------------------------------------------------ El paseo: 8 s, un pulso por paso (0,775 s)
    // Guitarra grave de película de atracos y trompeta con sordina. En el pulso 4 se corta al despacho y sigue sonando al otro lado de la pared;
    // en el 8 (6,2 s) se calla de golpe: es cuando cogen carrerilla contra la puerta.
    public static Tema Paseo()
    {
        var t = new Tema("Paseo", 240, 1, 8 / 0.775, 41) { RevCola = 0.6, RevTalla = 1.2, EcoPulsos = 0.66, EcoVuelta = 0.25 };
        t.Bat(t.G("bombo", -18.5), Bombo(48, 150, 0.03, 0.3, 0.3), "x", 1, 0, 8, bombo: true);
        t.Bat(t.G("palmas", -22, 0.25), Palmada(1150, 0.12), ".x", 1, 0, 8);
        t.Bat(t.G("escobillas", -28, 0.08), Charles(0.05, 6200), "x-o", 1 / 3.0, 0, 8, pan: 0.3);
        t.Mel(t.G("contrabajo", -17.5), "A1:2/3 A1:1/3 E2:1 A1:2/3 C2:1/3 D2:2/3 D#2:1/3 | E2:2/3 E2:1/3 B1:1 E2:2/3 G2:1/3 F2:2/3 E2:1/3", Contrabajo(), espera: 8);
        t.Mel(t.G("guitarra", -18.5, 0.25, 0.12).Con(Fx.Satura(1.6, 0.5), Fx.Tremolo(6, 0.3)), "A2!:2/3 C3:1/3 E3!:1 -:2/3 D3:1/3 C3:2/3 A2:1/3 | B2!:2/3 D3:1/3 F3!:1 -:2/3 E3:1/3 D3:2/3 G#2:1/3", Cuerda(0.6, 1.4, 0.15, 0.25, 0.08), pan: -0.25, espera: 8);
        t.Mel(t.G("sordina", -20, 0.3, 0.15), "-:1 | -:2/3 E5:1/3 A5!:4/3 G5:1/3 E5:1/3 | -:1 | -:2/3 E5:1/3 B5!:4/3 A5:1/3 G#5:1/3", Sordina, pan: 0.25, espera: 8);
        var go = t.G("golpe", -19, 0.4); t.Pon(go, Timbal(55)(1), 0); t.Pon(go, Timbal(55)(1.1), 4); t.Pon(go, Plato(1.4, 2800)(0.7), 4, 1, 0.2);
        for (int i = 0; i < 6; i++) t.Pon(go, Tom(82 + 9 * i, 0.16, 0.25)(0.5 + 0.1 * i), 7 + i / 6.0, 1, -0.3 + 0.12 * i);
        return t;
    }

    // ------------------------------------------------------------------ La victoria: 32 s en bucle, 120 ppm
    // Funk con metales. El último pulso y medio es el redoble de entrada: al hacerse la foto se empieza por ahí (0,75 s antes del final).
    public static Tema Victoria()
    {
        var t = new Tema("Victoria", 960, 1, 64, 42) { RevCola = 0.5, RevTalla = 1.1, EcoPulsos = 0.75, EcoVuelta = 0.25 };
        const string a = "Fmaj7:4 G:4 Em7:4 Am7:4 Fmaj7:4 G:4 C:4 C7:4 ", b = "Dm7:4 G7:4 Cmaj7:4 Am7:4 Dm7:4 G7:4 C:4 G7:4", rueda = a + b;
        t.Bat(t.G("bombo", -17.5), Bombo(50, 180, 0.024, 0.24, 0.4, 1.7), "x...x...x...x.x.", 0.25, 0, 62.5, bombo: true);
        t.Bat(t.G("caja", -19.5, 0.16), Caja(192, 0.15, 0.8), "....x.......x..-....x..-....x.-.", 0.25, 0, 62.5); t.Bat(t.G("palmas", -23, 0.2), Palmada(), "....x.......x...", 0.25, 0, 62.5, pan: -0.15);
        t.Bat(t.G("charles", -27.5), Charles(0.032), "x-o-x-oox-o-x-xo", 0.25, 0, 62.5, pan: 0.3, swing: 0.1); t.Bat(t.G("pandereta", -29, 0.1), Pandereta(0.06), "..x...x.", 0.25, 32, 62.5, pan: -0.4);
        string F(string r, string q, string o, string s) => $"{r}!:.75 {r}:.25 -:.5 {o}:.5 {r}:.5 {q}:.5 {o}:.5 {s}:.5 ";
        t.Mel(t.G("bajo", -17.5, 0, 0, 0.3), F("F2", "C3", "F3", "F#2") + F("G2", "D3", "G3", "F2") + F("E2", "B2", "E3", "G2") + F("A2", "E3", "A3", "G2") + F("F2", "C3", "F3", "F#2") + F("G2", "D3", "G3", "B2") + F("C3", "G2", "C4", "G2") + F("C3", "G2", "A#2", "E2")
            + F("D2", "A2", "D3", "F2") + F("G2", "D3", "G3", "B2") + F("C3", "G2", "C4", "B2") + F("A2", "E3", "A3", "E2") + F("D2", "A2", "D3", "F2") + F("G2", "D3", "G3", "B2") + F("C3", "G2", "C4", "A2") + "G2!:.5 G2:.5 -:1.5 G2:.25 A2 B2 C3 D3 F3", BajoDedo(0.65, 1.1), largo: 0.8, swing: 0, espera: 64);
        t.Aco(t.G("guitarra", -22.5, 0.1).Con(Fx.Hp(300)), rueda, "..x..x.o..x..xo.", 0.25, 60, Rasgueo(Cuerda(0.75, 0.22, 0.15, 0.2, 0.03), 5, 0.3), largo: 0.45, espera: 64);
        t.Aco(t.G("órgano", -26, 0.18), rueda, "x...............", 0.25, 57, Bloque(Organo("88640000"), 0.5), largo: 0.95, espera: 64);
        // la melodía: ocho compases de metales; luego contesta el saxo y los metales puntúan
        string m1 = "A5!:.75 G5:.25 F5:.5 C5:.5 A4:.5 C5:.5 F5:.5 A5:.5 | B5!:.75 A5:.25 G5:.5 D5:1 -:.5 D5:.5 G5:.5 | G5!:.75 A5:.25 B5:.5 G5:.5 E5:1 -:.5 G5:.5 | C6!:1.5 B5:.5 A5:1 -:.5 G5:.5 | "
            + "A5!:.75 G5:.25 F5:.5 C5:.5 A4:.5 C5:.5 F5:.5 A5:.5 | B5!:.75 C6:.25 D6:.5 B5:1 -:.5 G5:.5 B5:.5 | C6!:.5 C6:.5 -:.5 G5:.5 C6!:.5 D6:.5 E6:1 | E6!:1 D6:.5 C6:.5 -:2";
        t.Mel(t.G("trompetas", -16, 0.24, 0.06), m1, Metal(8, 0.02, 0.006, 6800), pan: -0.15, largo: 0.86, espera: 32);
        t.Mel(t.G("trombones", -21, 0.2), m1, Metal(5, 0.028, 0.004, 3800), pan: 0.3, sube: -12, largo: 0.84, espera: 32);
        t.Mel(t.G("saxo", -17, 0.25, 0.14), "D5:.5 F5 A5 C6!:1 A5:.5 F5 A5 | B5!:1 G5:.5 F5 D5:1 -:1 | E5:.5 G5 B5 D6!:1 B5:.5 G5 B5 | C6!:1 A5:.5 G5 E5:1 -:1 | F5:.5 A5 C6 E6!:1 C6:.5 A5 C6 | D6!:1 B5:.5 G5 F5 G5 B5 D6 | E6!:.5 C6 -:.5 C6 E6! D6 C6:1 | B5!:.5 D6:.5 -:3", Saxo, 32, sube: -12, largo: 0.9, espera: 32);
        t.Aco(t.G("golpes de metal", -20.5, 0.25), b, "..........x..x..", 0.25, 60, Bloque(Metal(9, 0.012, 0.003, 6500), 0.7), 32, largo: 0.6, espera: 32);
        // el redoble que vuelve a empezar, y los platos
        var red = t.G("redoble", -19, 0.2); for (int i = 0; i < 6; i++) { t.Pon(red, Caja(190 + 8 * i, 0.1, 0.8)(0.55 + 0.1 * i), 62.5 + i * 0.25); t.Pon(red, Tom(200 - 18 * i, 0.16, 0.25)(0.5 + 0.08 * i), 62.5 + i * 0.25, 1, -0.4 + i * 0.16); }
        t.Mel(t.G("subida", -20, 0.25), "G4:.25 B4 D5 F5 G5 B5!", Metal(8, 0.012, 0.003, 6500), 62.5, largo: 0.8, espera: 1.5);
        var pl = t.G("platos", -23, 0.2); foreach (var x in new[] { 0.0, 16, 32, 48 }) t.Pon(pl, Plato(1.4)(x == 0 ? 1.1 : 0.8), x, 1, x % 32 == 0 ? -0.3 : 0.3);
        var gr = t.G("equipo", -23.5, 0.3); foreach (var x in new[] { 30.0, 31, 38.5, 46.5, 54.5 }) t.Pon(gr, Grito("hey", 9), x);
        return t;
    }
}
