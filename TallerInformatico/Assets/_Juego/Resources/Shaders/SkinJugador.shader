// Skins de la tienda. Todo va dibujado por código, sin texturas: el dibujo se cose sobre la ropa usando la posición de cada punto
// con el personaje quieto (UV 3 y 4, las guarda ImportarPoxe). Por eso no se mueve al andar y las rayas bajan por las mangas y las perneras.
// _Skin: 1 camuflaje, 2 cuadros, 3 alta visibilidad, 4 placa base, 5 pantallazo azul, 6 código, 7 nebulosa, 8 lava, 9 neón,
//        10 glitch, 11 cromo, 12 holograma, 13 oro (del 10 al 13, el cuerpo entero),
//        14 bombero, 15 astronauta, 16 cocinero, 17 abeja, 18 esqueleto, 19 pirata, 20 ninja, 21 reparto, 22 navidad, 23 ochentero, 24 monte, 25 gala, 26 buzo, 27 robot, 28 dinosaurio. 0 = material normal (solo para _Corte).
// Cada skin es una variante (_S0 a _S28, las enciende Vestidor) y las pasadas van escritas a mano: como shader de superficie, Unity tardaba minutos en compilarlo.
// _Zona: 0 camiseta y mangas, 1 pantalón, 2 zapatos, 3 complementos, 4 pelo, 5 piel, 6 ojos.
Shader "Taller/SkinJugador"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Textura", 2D) = "white" {}
        _Glossiness ("Suavidad", Range(0,1)) = 0.3
        _ColorJugador ("Color del jugador", Color) = (1,0.5,0,1)
        _Borde ("Brillo del borde", Range(0,2)) = 0.5
        _Skin ("Skin", Float) = 0
        _Zona ("Zona del cuerpo", Float) = 0
        _Corte ("Altura a partir de la que no se dibuja", Float) = 99
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "UnityPBSLighting.cginc"
        #include "AutoLight.cginc"

        sampler2D _MainTex; float4 _MainTex_ST;
        fixed4 _Color, _ColorJugador;
        half _Glossiness, _Borde;
        float _Skin, _Zona, _Corte;

        // ---------------------------------------------------------------- ruido
        float azar(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
        float azar3(float3 p) { return azar(p.xy + p.z * float2(17.13, 9.71)); }
        float ruido(float3 p)
        {
            float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            float4 a = float4(azar3(i), azar3(i + float3(1,0,0)), azar3(i + float3(0,1,0)), azar3(i + float3(1,1,0)));
            float4 b = float4(azar3(i + float3(0,0,1)), azar3(i + float3(1,0,1)), azar3(i + float3(0,1,1)), azar3(i + float3(1,1,1)));
            a = lerp(a, b, f.z); a.xy = lerp(a.xy, a.zw, f.y); return lerp(a.x, a.y, f.x);
        }
        float nubes(float3 p) { return ruido(p) * 0.5 + ruido(p * 2.03 + 7.1) * 0.28 + ruido(p * 4.1 + 3.7) * 0.15 + ruido(p * 8.3 + 1.9) * 0.07; }
        /// 1 dentro de una franja [a, b], con el canto suave
        float franja(float x, float a, float b, float s) { return smoothstep(a - s, a, x) * (1 - smoothstep(b, b + s, x)); }

        // ---------------------------------------------------------------- patrón de costura
        // giro: vuelta alrededor de la prenda (-0,5 a 0,5; 0 = delante), largo: metros hacia arriba, vuelta: metros de contorno, parte: 0 tronco, 1 manga, 2 pernera, 3 zapato
        struct Tela { float giro, largo, vuelta, parte, t; };
        Tela Coser(float3 p)
        {
            Tela c; float3 a = float3(abs(p.x), p.y, p.z); c.t = 0;
            if (_Zona < 0.5)
            {
                float3 hombro = float3(0.235, 1.280, 0.085), d = normalize(float3(0.398, 0.855, 0.135) - hombro);
                if (dot(a - float3(0.202, 1.280, 0.085), normalize(float3(1, -0.24, 0))) > 0)
                {
                    float l = dot(a - hombro, d); float3 e = a - hombro - d * l, u = normalize(cross(d, float3(0, 0, 1))), w = cross(d, u);
                    c.parte = 1; c.t = l / 0.46; c.giro = atan2(dot(e, u), -dot(e, w)) / 6.28318; c.largo = -l; c.vuelta = 0.44; return c;
                }
                c.parte = 0; c.giro = atan2(p.x, p.z - 0.085) / 6.28318; c.largo = p.y; c.vuelta = 1.26; return c;
            }
            if (_Zona < 1.5)
            {
                if (p.y < 0.814) { c.parte = 2; c.giro = atan2(a.x - 0.110, p.z - 0.085) / 6.28318; c.vuelta = 0.54; }
                else { c.parte = 0; c.giro = atan2(p.x, p.z - 0.085) / 6.28318; c.vuelta = 1.26; }
                c.largo = p.y; return c;
            }
            c.parte = 3; c.giro = p.z / 0.4; c.largo = p.y; c.vuelta = 0.4; return c;
        }
        /// cuadrícula de lado m metros que cierra justo al dar la vuelta
        float2 Cuadro(Tela c, float m) { return float2(c.giro * round(c.vuelta / m), c.largo / m); }

        float octo(float2 f) { f = abs(f); return max(max(f.x, f.y), (f.x + f.y) * 0.7071); }

        // ---------------------------------------------------------------- reflejos de cromo y oro: una sala con techo claro y sus fluorescentes
        float3 Sala(float3 R)
        {
            float y = R.y;
            float3 techo = lerp(float3(0.95, 0.97, 1), float3(0.34, 0.47, 0.62), saturate(y * 1.3)), suelo = lerp(float3(0.10, 0.10, 0.13), float3(0.56, 0.54, 0.53), saturate(-y * 1.25));
            float3 c = lerp(suelo, techo, smoothstep(-0.05, 0.035, y));
            float2 q = R.xz / max(0.2, y);
            return c + smoothstep(0.3, 0.42, y) * franja(frac(q.x * 0.75 + 0.5), 0.42, 0.58, 0.05) * franja(frac(q.y * 0.42), 0.1, 0.9, 0.05) * 0.9;
        }

        // ---------------------------------------------------------------- lo que cada skin lee y lo que decide
        static float3 p, V, N, yo, alb, emi; static float2 v, pantalla; static float t, lum, filo, paso, metal, suave, borde, pliegue; static Tela c; static bool camisa, pantalon, zapato, delante;

        // ---- camuflaje digital
        void Camuflaje()
        {
            float3 k = floor(p / 0.027);
            alb = float3(0.37, 0.40, 0.26);
            alb = lerp(alb, float3(0.21, 0.25, 0.17), step(0.53, ruido(k * 0.23 + 3.1)));
            alb = lerp(alb, float3(0.60, 0.56, 0.41), step(0.64, ruido(k * 0.30 + 17.7)));
            alb = lerp(alb, float3(0.10, 0.12, 0.09), step(0.68, ruido(k * 0.41 + 40.3)));
            if (zapato) alb = lerp(float3(0.34, 0.27, 0.18), float3(0.13, 0.11, 0.09), step(p.y, 0.045));
            suave = 0.12;
        }

        // ---- camisa de cuadros de tu color y vaqueros
        void Cuadros()
        {
            float2 g = Cuadro(c, 0.115), f = abs(frac(g) - 0.5), hilo = abs(frac(g + 0.25) - 0.5);
            float2 b = smoothstep(0.24, 0.26, f); float sarga = step(0.5, frac((g.x + g.y) * 13));
            float3 claro = lerp(yo, dot(yo, 0.333), 0.18) * 0.92, oscuro = claro * 0.16;
            alb = lerp(claro, oscuro, saturate(b.x * b.y + (b.x + b.y - 2 * b.x * b.y) * lerp(0.30, 0.72, sarga)));
            alb = lerp(alb, float3(0.93, 0.89, 0.78), max(1 - smoothstep(0.012, 0.022, hilo.x), 1 - smoothstep(0.012, 0.022, hilo.y)) * 0.62);
            if (c.parte < 0.5 && delante)      // tapeta con botones
            {
                float x = abs(v.x); alb *= 1 - 0.55 * franja(x, 0.019, 0.022, 0.0015);
                float2 bo = float2(v.x, (frac(v.y / 0.085) - 0.5) * 0.085); float r = length(bo); alb = lerp(alb, float3(0.95, 0.92, 0.84), 1 - smoothstep(0.0095, 0.0115, r)); alb *= 1 - 0.7 * (1 - smoothstep(0.002, 0.0035, abs(abs(bo.x) - 0.003) + abs(bo.y)));
            }
            suave = 0.08;
            if (pantalon)
            {
                float w = azar(floor(float2(c.giro * 260, c.largo * 420))) * 0.10, gasta = c.parte > 1.5 && delante ? exp(-pow((p.y - 0.44) / 0.13, 2)) * 0.28 : 0;
                alb = float3(0.15, 0.23, 0.36) * (0.92 + w) + gasta * float3(0.55, 0.62, 0.70);
                float cost = abs(abs(c.giro) - 0.25) * c.vuelta; alb = lerp(alb, float3(0.80, 0.52, 0.20), (1 - smoothstep(0.0022, 0.0040, abs(cost - 0.007))) * step(0.35, frac(p.y * 85)) * 0.85);
                alb *= 1 - 0.45 * (1 - smoothstep(0.001, 0.003, cost));
            }
            if (zapato) { alb = lerp(float3(0.40, 0.24, 0.13), float3(0.16, 0.10, 0.07), step(p.y, 0.042)); suave = 0.45; }
        }

        // ---- chaleco de alta visibilidad
        void Obra()
        {
            float3 marino = float3(0.10, 0.14, 0.23); float cinta = 0, ribete = 0;
            if (camisa && c.parte < 0.5)
            {
                alb = float3(0.76, 0.92, 0.10); float x = abs(p.x);
                cinta = max(max(franja(p.y, 0.940, 0.977, 0.002), franja(p.y, 1.043, 1.080, 0.002)), franja(x, 0.096, 0.134, 0.002) * step(1.080, p.y));
                ribete = max(max(franja(p.y, 0.931, 0.986, 0.002), franja(p.y, 1.034, 1.089, 0.002)), franja(x, 0.086, 0.144, 0.002) * step(1.080, p.y));
                if (delante) alb *= 1 - 0.75 * (1 - smoothstep(0.003, 0.005, abs(p.x)));
                alb *= 0.90 + 0.10 * step(0.5, frac((c.giro * 150 + c.largo * 120)));   // malla
            }
            else { alb = marino; float a = c.parte > 1.5 ? franja(p.y, 0.325, 0.372, 0.002) : franja(c.t, 0.60, 0.70, 0.004); cinta = c.parte > 0.5 ? a : 0; ribete = c.parte > 0.5 ? (c.parte > 1.5 ? franja(p.y, 0.314, 0.383, 0.002) : franja(c.t, 0.575, 0.725, 0.004)) : 0; }
            alb = lerp(alb, float3(1, 0.42, 0.08), ribete);
            alb = lerp(alb, 0.80 - 0.10 * step(0.5, frac(c.giro * c.vuelta * 130)), cinta); emi = cinta * (0.10 + 0.50 * pow(saturate(dot(V, N)), 3));   // reflectante: brilla hacia quien mira
            suave = lerp(0.10, 0.55, cinta);
            if (zapato) { alb = lerp(float3(0.42, 0.29, 0.16), float3(0.09, 0.08, 0.08), step(p.y, 0.048)); emi = 0; suave = 0.3; }
        }

        // ---- placa base
        void Placa()
        {
            float2 g = Cuadro(c, 0.052), id = floor(g), f = frac(g); if (azar(id + 3.3) > 0.5) f.x = 1 - f.x;
            float d = octo(f), e = octo(1 - f); d = min(d, e) ; float pista = 0;
            for (int i = 0; i < 3; i++) pista = max(pista, 1 - smoothstep(0.030, 0.055, abs(d - (0.30 + 0.20 * i))));
            alb = lerp(float3(0.035, 0.22, 0.14), float3(0.10, 0.44, 0.27), pista); suave = 0.62;
            float via = step(0.45, azar(id + 8.1)) * (1 - smoothstep(0.13, 0.15, d)), agujero = 1 - smoothstep(0.05, 0.07, d); alb = lerp(alb, float3(0.93, 0.72, 0.30), via); alb = lerp(alb, 0.03, via * agujero); metal = via * 0.6;
            float2 G = Cuadro(c, 0.185), ID = floor(G), F = abs(frac(G) - 0.5); float hay = step(0.55, azar(ID + 21.7));
            float cuerpo = hay * step(F.x, 0.33) * step(F.y, 0.20), pata = hay * step(F.x, 0.31) * step(0.20, F.y) * step(F.y, 0.275) * step(0.45, frac(G.x * 15));
            alb = lerp(alb, float3(0.80, 0.82, 0.84), pata); metal = max(metal, pata * 0.7);
            if (cuerpo > 0.5) { alb = 0.055; metal = 0; suave = 0.4; float2 q = frac(G) - 0.5; alb += 0.55 * step(length(q - float2(-0.25, 0.12)), 0.03) + 0.35 * step(abs(q.y + 0.01), 0.022) * step(abs(q.x - 0.03), 0.16) * step(0.3, frac(q.x * 24)); }
            float2 L = Cuadro(c, 0.104), li = floor(L), lf = abs(frac(L) - 0.5); float led = step(0.80, azar(li + 5.9)) * step(max(lf.x * 1.6, lf.y), 0.085) * (1 - cuerpo) * (1 - pata), late = step(0.35, frac(t * (0.5 + azar(li) * 1.6) + azar(li + 2.2)));
            float3 lc = azar(li + 1.7) > 0.45 ? float3(0.35, 1, 0.55) : float3(1, 0.62, 0.15); alb = lerp(alb, lc * 0.4, led); emi = lc * led * late * 1.1;
            if (zapato) { alb = lerp(float3(0.05, 0.27, 0.17), float3(0.90, 0.70, 0.30), step(p.y, 0.04)); metal = step(p.y, 0.04) * 0.6; emi = 0; }
        }

        // ---- pantallazo azul
        void Pantallazo()
        {
            float3 azul = float3(0.035, 0.42, 0.80); float blanco = 0; alb = azul; suave = 0.25;
            if (camisa && c.parte < 0.5)
            {
                if (delante)
                {
                    float2 q = v - float2(0, 1.170); float r = length(q - float2(0.098, 0));
                    blanco = max(step(max(abs(q.x + 0.048), abs(abs(q.y) - 0.030)), 0.0125), franja(r, 0.070, 0.088, 0.0015) * step(q.x, 0.070));      // :(
                    float fila = floor(v.y / 0.021), en = frac(v.y / 0.021); float hasta = 0.105 - 0.10 * azar(float2(fila, 4.1));
                    if (v.y < 1.071 && v.y > 0.945) blanco = max(blanco, step(0.35, en) * step(en, 0.80) * step(-0.105, v.x) * step(v.x, hasta) * step(0.22, azar(float2(floor(v.x / 0.0105 + azar(fila.xx) * 9), fila))));
                }
                else
                {   // el código para mirar el error con el móvil
                    float2 q = (float2(p.x, p.y - 1.085) / 0.18 + 0.5) * 21, k = floor(q);
                    if (all(q > -1.2) && all(q < 22.2))
                    {
                        blanco = 1; if (all(q > 0) && all(q < 21))
                        {
                            float2 m = k; if (m.x > 10.5) m.x = 20 - m.x; bool ojo = m.x < 7.5 && (k.y > 12.5 || k.y < 7.5) && !(k.x > 10.5 && k.y < 7.5); float2 h = float2(m.x, k.y > 10.5 ? 20 - k.y : k.y);
                            float an = max(abs(h.x - 3), abs(h.y - 3)); float negro = ojo ? (an < 1.5 || (an > 2.5 && an < 3.5) ? 1 : 0) : step(0.5, azar(k + 7.7)); blanco = 1 - negro; if (negro > 0.5) alb = azul * 0.22;
                        }
                    }
                }
            }
            else if (!zapato)
            {   // volcado de memoria por las mangas y el pantalón
                float2 g = float2(c.giro * round(c.vuelta / 0.0115), c.largo / 0.024); float fila = floor(g.y), en = frac(g.y);
                blanco = 0.42 * step(0.35, en) * step(en, 0.78) * step(0.38, azar(floor(g) + 11.3)) * step(0.12, frac(g.x / 9)) * step(0.3, azar(float2(fila, 2.9)));
            }
            if (zapato) { alb = lerp(azul * 0.55, 0.93, step(p.y, 0.045)); }
            alb = lerp(alb, 0.97, blanco); emi = alb * 0.20;
        }

        // ---- código en cascada
        void Codigo()
        {
            float2 g = Cuadro(c, 0.021); g.y *= 0.78; float2 id = floor(g), f = frac(g); float s = p.x < 0 ? 31 : 0;
            float fase = frac(id.y * 0.047 + t * (0.16 + 0.30 * azar(float2(id.x + s, 3.1))) + azar(float2(id.x + s, 9.4))), cola = pow(1 - fase, 4.5), punta = step(0.955, 1 - fase);
            float2 b = floor(f * float2(6.5, 8.5)); float letra = step(b.x, 4.5) * step(b.y, 6.5) * step(0.48, azar(float2(b.x + b.y * 7.3, dot(id, float2(3.7, 1.9)) + floor(t * 2.2 + azar(id) * 9) + s)));
            alb = float3(0.012, 0.050, 0.028); float3 luz = lerp(float3(0.10, 0.95, 0.42), float3(0.85, 1, 0.92), punta);
            emi = luz * letra * (cola + 0.035) * 1.25 + float3(0, 0.05, 0.02) * cola; suave = 0.45;
            if (zapato) { alb = 0.02; emi = float3(0.10, 0.95, 0.42) * franja(p.y, 0.030, 0.040, 0.004); }
        }

        // ---- nebulosa
        void Nebulosa()
        {
            float3 q = p * 3.1 + float3(0, t * 0.030, t * 0.018); float n = nubes(q), m = nubes(q * 1.8 + n * 2.3 + 5.2);
            alb = lerp(float3(0.012, 0.022, 0.075), float3(0.03, 0.30, 0.42), smoothstep(0.38, 0.72, n));
            alb = lerp(alb, float3(0.86, 0.26, 0.36), smoothstep(0.50, 0.78, m) * 0.85); alb += float3(1, 0.70, 0.36) * pow(saturate(m * 1.12), 7) * 1.6;
            float estrellas = 0; [unroll] for (int i = 0; i < 2; i++) { float3 e = p / (i ? 0.052 : 0.027) + i * 7.7, k = floor(e), w = float3(azar3(k), azar3(k + 3.1), azar3(k + 8.7)); float d = length(frac(e) - 0.5 - (w - 0.5) * 0.5); estrellas += (1 - smoothstep(0.02, i ? 0.13 : 0.10, d)) * step(0.80, w.x) * (0.45 + 0.55 * sin(t * (1.5 + 3 * w.y) + w.z * 40)); }
            emi = alb * 0.62 + saturate(estrellas) * float3(0.95, 0.97, 1); alb *= 0.5; suave = 0.55;
        }

        // ---- lava: corteza que se cuartea
        void Lava()
        {
            float3 q = p * 11.5, k = floor(q), f = frac(q); float a = 9, b = 9;
            [loop] for (int x = -1; x <= 1; x++) [loop] for (int y = -1; y <= 1; y++) [loop] for (int z = -1; z <= 1; z++)
            { float3 g = float3(x, y, z), h = k + g; float3 r = g + float3(azar3(h), azar3(h + 5.3), azar3(h + 11.9)) - f; float d = length(r); if (d < a) { b = a; a = d; } else b = min(b, d); }
            float n = nubes(p * 7 + float3(0, -t * 0.12, 0)), g = b - a + (n - 0.5) * 0.10, raja = 1 - smoothstep(0.015, 0.105, g), calor = 1 - smoothstep(0.03, 0.40, g);
            alb = float3(0.085, 0.066, 0.060) * (0.55 + n) * (0.8 + 0.4 * saturate(a)); float late = 0.80 + 0.20 * sin(t * 1.7 + n * 9);
            emi = lerp(float3(0.95, 0.13, 0.015), float3(1, 0.80, 0.28), raja * raja * n * 1.6) * raja * late * 1.25 + float3(0.32, 0.035, 0) * calor * late; suave = 0.25;
        }

        // ---- neón
        void Neon()
        {
            float d = 9, x = abs(p.x);
            if (camisa && c.parte < 0.5)
            {
                d = min(d, abs(abs(c.giro) - 0.25) * c.vuelta); d = min(d, abs(p.y - 0.930));
                float w = p.y > 1.16 ? abs(x - (p.y - 1.16) * 0.95 - 0.045) * 0.72 : max(abs(x - 0.045), 0); d = min(d, p.y > 0.930 ? w : 9);
                if (delante) d = min(d, abs(length(v - float2(0, 1.125)) - 0.024));
            }
            else if (camisa) { d = min(d, abs(c.giro) * c.vuelta); d = min(d, abs(c.t - 0.34) * 0.46); d = min(d, abs(c.t - 0.62) * 0.46); }
            else if (pantalon) { d = min(d, abs(abs(c.giro) - 0.25) * c.vuelta + (c.giro < 0 && c.parte > 1.5 ? 9 : 0)); d = min(d, c.parte > 1.5 ? min(abs(p.y - 0.41), abs(p.y - 0.20)) : 9); }
            else d = abs(p.y - 0.036);
            float pulso = 0.62 + 0.75 * pow(1 - abs(frac(p.y * 0.85 - t * 0.42) * 2 - 1), 5), nucleo = 1 - smoothstep(0.0028, 0.0060, d), halo = exp(-d * 62) * 0.42;
            float3 l = yo / max(0.4, max(yo.r, max(yo.g, yo.b))); l = lerp(l, l * l, 0.35);
            float2 h = Cuadro(c, 0.030); float malla = max(step(0.93, frac(h.x)), step(0.93, frac(h.y)));
            alb = 0.020 + 0.022 * malla; emi = l * (nucleo * 1.15 + halo) * pulso + nucleo * 0.32 * pulso; suave = 0.62;
        }

        // ---- glitch
        void Glitch()
        {
            float t7 = floor(t * 7), fila = floor(p.y * 27 + azar(float2(floor(t * 5), 2.2)) * 9), r = azar(float2(fila, t7));
            if (r > 0.80) alb = alb.gbr * 1.1; if (r > 0.93) alb = 1 - alb;
            float3 k = floor(p * float3(13, 36, 13)); float b = azar3(k + floor(t * 5)), q = azar3(k + 4.4);
            if (b > 0.955) { alb = q < 0.36 ? float3(0, 0.95, 0.95) : q < 0.72 ? float3(1, 0.08, 0.55) : float3(1, 0.9, 0.15); emi = alb * 0.55; }
            float lado = dot(UNITY_MATRIX_V[0].xyz, N); emi += float3(0, 0.85, 0.90) * pow(saturate(-lado), 2.5) * 0.55 + float3(0.95, 0.05, 0.45) * pow(saturate(lado), 2.5) * 0.55;
            alb *= 0.86 + 0.14 * step(0.5, frac(p.y * 150)); borde = 0; pliegue = 1;
        }

        // ---- holograma
        void Holograma()
        {
            float3 l = lerp(float3(0.20, 0.80, 1), yo, 0.22); float y = p.y * 78 - t * 1.6, ancho = saturate(paso * 78 * 1.4);
            float raya = lerp(smoothstep(0.20, 0.36, abs(frac(y) - 0.5) * 2), 0.72, ancho), barrido = exp(-pow((frac(p.y * 0.42 + t * 0.21) - 0.5) * 16, 2));
            float parpadeo = 0.93 + 0.07 * step(0.12, azar(float2(floor(t * 14), 6.6)));
            float2 px = floor(pantalla); float trama = frac(dot(px, float2(0.7548777, 0.5698403)));
            clip(raya * (0.50 + 0.50 * smoothstep(0.10, 0.75, filo) + 0.4 * barrido + 0.25 * lum) - trama * 0.92);
            emi = l * (0.10 + 0.50 * lum + 1.05 * pow(filo, 2.2) + 0.75 * barrido) * parpadeo; alb = 0; suave = 0; borde = 0; pliegue = 1;
        }

        // ---- cromo y oro macizo
        void Metal()
        {
            float3 R = reflect(-V, N), s = Sala(R); float cara = _Zona > 3.5 ? lerp(0.50, 1.04, smoothstep(0.04, 0.42, lum)) : lerp(1, pliegue, 0.6);
            if (_Skin > 12)
            {
                float L = dot(s, 0.3333); s = lerp(float3(0.26, 0.13, 0.02), float3(0.93, 0.63, 0.13), smoothstep(0.10, 0.62, L)); s = lerp(s, float3(1, 0.95, 0.70), smoothstep(0.70, 1.15, L));
                float3 k = floor(p / 0.012); s += step(0.988, azar3(k)) * pow(saturate(sin(dot(V, float3(31, 47, 23)) + azar3(k + 2.2) * 40)), 24) * 1.2;      // destellos
            }
            alb = s * 0.30 * cara; emi = s * 0.66 * cara; suave = 0.80; metal = 0.1; borde = 0.5; pliegue = 1;
        }

        /// Lo que es la superficie en este punto (color, metal, brillo y luz propia).
        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 reposo : TEXCOORD1;
            float3 normal : TEXCOORD2;
            float3 mundo : TEXCOORD3;
            float4 enPantalla : TEXCOORD4;
            half3 sh : TEXCOORD5;
            UNITY_SHADOW_COORDS(6)
            UNITY_FOG_COORDS(7)
        };

        v2f vert(appdata_full v)
        {
            v2f o; UNITY_INITIALIZE_OUTPUT(v2f, o);
            o.reposo = v.texcoord2.xyz;
            if (_Skin > 9.5 && _Skin < 10.5)   // glitch: algunas tiras del cuerpo dan un salto de lado
            {
                float tt = floor(_Time.y * 9), fila = floor(v.texcoord2.y * 19 + azar(float2(tt, 1.3)) * 5);
                float salto = step(0.80, azar(float2(fila, tt))) * step(0.52, azar(float2(floor(tt / 3), 3.7)));
                v.vertex.xyz += mul((float3x3)unity_WorldToObject, UNITY_MATRIX_V[0].xyz) * salto * (azar(float2(fila, tt + 5)) - 0.5) * 0.16;
            }
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
            o.normal = UnityObjectToWorldNormal(v.normal);
            o.mundo = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.enPantalla = ComputeScreenPos(o.pos);
            #if UNITY_SHOULD_SAMPLE_SH && !UNITY_SAMPLE_FULL_SH_PER_PIXEL
                #ifdef VERTEXLIGHT_ON
                o.sh = Shade4PointLights(unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0, unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb, unity_4LightAtten0, o.mundo, o.normal);
                #endif
                o.sh = ShadeSHPerVertex(o.normal, o.sh);
            #endif
            UNITY_TRANSFER_SHADOW(o, v.texcoord1.xy);
            UNITY_TRANSFER_FOG(o, o.pos);
            return o;
        }

        // ================================================================ segunda tanda: quince trajes, cada uno con su mochila a juego
        float disco(float2 q, float2 o, float r) { return 1 - smoothstep(r - 0.0018, r + 0.0018, length(q - o)); }
        float raya(float2 q, float2 a, float2 b, float r) { float2 e = b - a, d = q - a; return 1 - smoothstep(r - 0.0018, r + 0.0018, length(d - e * saturate(dot(d, e) / dot(e, e)))); }
        void Cinturon(float3 k, float3 hebilla)
        {
            if (c.parte > 0.5) return;
            float b = franja(p.y, 0.862, 0.902, 0.002), h = delante ? b * step(abs(p.x), 0.034) : 0;
            alb = lerp(alb, k, b); suave = lerp(suave, 0.45, b); h *= 1 - step(abs(p.x), 0.022) * step(abs(p.y - 0.882), 0.010); alb = lerp(alb, hebilla, h); metal = max(metal, h * 0.8); suave = lerp(suave, 0.75, h);
        }

        // ---- 14 bombero
        void Bombero()
        {
            float3 am = float3(0.86, 0.93, 0.12); float a = 0, b = 0; alb = float3(0.10, 0.115, 0.16) * (0.9 + 0.1 * step(0.5, frac(c.giro * c.vuelta * 90 + c.largo * 90))); suave = 0.12;
            if (camisa && c.parte < 0.5) { a = max(franja(p.y, 0.935, 0.985, 0.002), franja(p.y, 1.110, 1.160, 0.002)); b = max(franja(p.y, 0.949, 0.971, 0.002), franja(p.y, 1.124, 1.146, 0.002)); if (delante) alb *= 1 - 0.7 * franja(abs(p.x), 0.026, 0.030, 0.002); }
            else if (camisa) { a = franja(c.t, 0.66, 0.78, 0.004); b = franja(c.t, 0.695, 0.745, 0.004); }
            else if (pantalon && c.parte > 1.5) { a = franja(p.y, 0.215, 0.270, 0.002); b = franja(p.y, 0.231, 0.254, 0.002); }
            alb = lerp(alb, am, a); alb = lerp(alb, 0.82, b); emi = b * (0.08 + 0.45 * pow(saturate(dot(V, N)), 3)) + am * a * 0.06;
            if (pantalon && c.parte < 0.5) Cinturon(float3(0.62, 0.10, 0.07), 0.8);
            if (zapato) { alb = lerp(float3(0.07, 0.07, 0.08), float3(0.80, 0.66, 0.10), franja(p.y, 0.040, 0.052, 0.002)); emi = 0; suave = 0.5; }
        }
        // ---- 15 astronauta
        void Astronauta()
        {
            float2 g = Cuadro(c, 0.085), f = abs(frac(g) - 0.5); alb = float3(0.86, 0.88, 0.90) * (1 - 0.13 * smoothstep(0.455, 0.49, max(f.x, f.y))); suave = 0.30;
            float junta = 0; if (c.parte > 1.5 && pantalon) junta = franja(p.y, 0.415, 0.470, 0.002); else if (camisa && c.parte > 0.5) junta = franja(c.t, 0.42, 0.54, 0.004);
            alb = lerp(alb, float3(0.42, 0.45, 0.50) * (0.75 + 0.25 * step(0.5, frac(c.largo * 90))), junta);
            float cinta = camisa && c.parte > 0.5 ? franja(c.t, 0.20, 0.25, 0.004) : pantalon && c.parte > 1.5 ? franja(p.y, 0.600, 0.624, 0.002) : 0; alb = lerp(alb, yo, cinta);
            if (camisa && c.parte < 0.5 && delante)
            {
                float2 q = abs(v - float2(0, 1.055)); float pl = step(q.x, 0.074) * step(q.y, 0.048); alb = lerp(alb, float3(0.22, 0.25, 0.30), pl); suave = lerp(suave, 0.6, pl);
                for (int i = 0; i < 3; i++) { float l = disco(v, float2(-0.045 + i * 0.045, 1.077), 0.011); float3 k = i == 0 ? float3(0.95, 0.22, 0.16) : i == 1 ? float3(0.98, 0.72, 0.12) : float3(0.25, 0.85, 0.50); alb = lerp(alb, k, l); emi += k * l * (0.35 + 0.35 * step(0.5, frac(t * 0.7 + i * 0.33))); }
                float pa = step(abs(v.x), 0.056) * step(abs(v.y - 1.040), 0.014); float on = 1 - smoothstep(0.0015, 0.003, abs(v.y - 1.040 - 0.008 * sin(v.x * 190 + t * 5) * exp(-abs(v.x) * 24))); alb = lerp(alb, 0.03, pa); emi += float3(0.25, 0.9, 1) * on * pa;
            }
            if (zapato) alb = lerp(float3(0.80, 0.82, 0.85), float3(0.33, 0.36, 0.41), step(p.y, 0.050));
        }
        // ---- 16 cocinero
        void Cocinero()
        {
            alb = float3(0.93, 0.93, 0.91); suave = 0.10;
            if (camisa)
            {
                if (c.parte > 0.5) alb = lerp(alb, float3(0.12, 0.13, 0.15), franja(c.t, 0.80, 0.83, 0.004));
                else
                {
                    if (delante) { float x = v.x - 0.055; alb *= 1 - 0.35 * (1 - smoothstep(0.0012, 0.0028, abs(x))); float y = (frac((p.y - 0.955) / 0.062) - 0.5) * 0.062; float bo = p.y > 0.955 && p.y < 1.205 ? max(disco(float2(v.x, y), float2(0.040, 0), 0.0105), disco(float2(v.x, y), float2(-0.040, 0), 0.0105)) : 0; alb = lerp(alb, float3(0.10, 0.11, 0.13), bo); suave = lerp(suave, 0.6, bo); }
                    float pa = smoothstep(1.275, 1.280, p.y); alb = lerp(alb, float3(0.78, 0.12, 0.10), pa);      // pañuelo
                }
            }
            else if (pantalon) { float2 k = step(0.5, frac(Cuadro(c, 0.036))); alb = lerp(float3(0.90, 0.90, 0.88), float3(0.13, 0.14, 0.17), (k.x + k.y) * 0.5); if (c.parte < 0.5 || p.y > 0.56 && delante) alb = float3(0.92, 0.92, 0.90) * (1 - 0.18 * (1 - smoothstep(0.002, 0.004, abs(p.y - 0.572)))); }
            else { alb = float3(0.10, 0.10, 0.11); suave = 0.45; }
        }
        // ---- 17 abeja
        void Abeja()
        {
            float y = camisa && c.parte > 0.5 ? c.t * 0.46 : p.y, k = smoothstep(0.47, 0.53, abs(frac(y / 0.105) - 0.5) * 2), pelo = azar(floor(float2(c.giro * 420, c.largo * 260)));
            alb = lerp(float3(0.97, 0.70, 0.07), float3(0.09, 0.07, 0.06), k) * (0.86 + 0.20 * pelo); suave = 0.06;
            if (pantalon && c.parte > 1.5) alb = float3(0.09, 0.07, 0.06) * (0.86 + 0.3 * pelo);
            if (camisa && p.y > 1.245) alb = float3(0.98, 0.86, 0.52) * (0.80 + 0.28 * pelo);
            if (zapato) { alb = float3(0.97, 0.70, 0.07); suave = 0.35; }
        }
        // ---- 18 esqueleto (brilla en la oscuridad)
        void Esqueleto()
        {
            alb = 0.030; suave = 0.12; float h = 0;
            if (camisa && c.parte < 0.5)
            {
                float x = abs(p.x); h = franja(x, -1, 0.016, 0.002) * step(0.18, frac(p.y / 0.036));
                if (delante) { float y = p.y + x * x * 1.6 - x * 0.10; h = max(h, franja(frac((y - 0.02) / 0.052), 0.12, 0.60, 0.05) * step(1.010, y) * step(y, 1.232) * step(x, 0.128 - 0.35 * max(0, 1.09 - y))); h = max(h, raya(float2(x, p.y), float2(0.02, 1.262), float2(0.165, 1.285), 0.013)); h = max(h, step(x, 0.024) * franja(p.y, 1.085, 1.232, 0.004)); }
                else { float2 q = float2(x, p.y); h = max(h, step(abs(x - 0.095 - (p.y - 1.14) * 0.25), 0.045 * saturate((p.y - 1.06) * 9)) * franja(p.y, 1.06, 1.225, 0.004)); }
            }
            else if (camisa) { float g = abs(c.giro) * c.vuelta; float codo = exp(-pow((c.t - 0.47) / 0.045, 2)), mu = exp(-pow((c.t - 0.93) / 0.06, 2)) + exp(-pow(c.t / 0.07, 2)); h = c.t < 0.45 ? 1 - smoothstep(0, 0.003, g - 0.013 - 0.014 * max(codo, mu)) : 1 - smoothstep(0, 0.003, abs(g - 0.014) - 0.007 - 0.010 * max(codo, mu)); }
            else if (pantalon && c.parte > 1.5) { float g = abs(c.giro) * c.vuelta, r = exp(-pow((p.y - 0.445) / 0.035, 2)), s = exp(-pow((p.y - 0.80) / 0.045, 2)) + exp(-pow((p.y - 0.10) / 0.040, 2)); h = p.y > 0.445 ? 1 - smoothstep(0, 0.003, g - 0.018 - 0.018 * max(r, s)) : 1 - smoothstep(0, 0.003, abs(g - 0.008) - 0.014 - 0.012 * max(r, s)); h *= 1 - franja(p.y, 0.436, 0.446, 0.002); }
            else if (pantalon) { float2 q = float2(abs(p.x) - 0.070, p.y - 0.865); h = delante ? (1 - smoothstep(0.050, 0.054, length(q * float2(0.8, 1.15)))) * smoothstep(0.018, 0.023, length(q - float2(-0.005, -0.012))) : franja(abs(p.x), -1, 0.024, 0.002); }
            else h = step(0.052, p.y) * step(0.32, frac(p.x * 46)) * step(0.10, p.z);
            alb = lerp(alb, float3(0.93, 0.92, 0.82), h); emi = h * float3(0.16, 0.30, 0.16);
        }
        // ---- 19 pirata
        void Pirata()
        {
            suave = 0.10;
            if (camisa)
            {
                float y = c.parte > 0.5 ? c.t * 0.46 : p.y, k = step(0.5, frac(y / 0.066)); alb = lerp(float3(0.92, 0.89, 0.80), float3(0.70, 0.10, 0.10), k); if (c.parte > 0.5) return;
                float ab = 0.070 + (p.y - 0.95) * 0.10; bool chal = !delante || abs(p.x) > ab;
                if (chal) { alb = float3(0.24, 0.13, 0.07) * (0.88 + 0.24 * ruido(p * 60)); suave = 0.35; float ri = 1 - smoothstep(0.004, 0.006, abs(abs(p.x) - ab - 0.008)); if (delante) alb = lerp(alb, float3(0.90, 0.68, 0.24), ri); }
                float2 bo = float2(abs(p.x) - ab - 0.026, (frac(p.y / 0.055) - 0.5) * 0.055); if (delante) { float d = disco(bo, 0, 0.0085); alb = lerp(alb, float3(0.95, 0.72, 0.26), d); metal = d * 0.8; suave = lerp(suave, 0.75, d); }
            }
            else if (pantalon)
            {
                alb = float3(0.13, 0.17, 0.27) * (0.9 + 0.2 * azar(floor(float2(c.giro * 200, c.largo * 380)))); if (c.parte < 0.5) { alb = float3(0.80, 0.58, 0.14) * (0.86 + 0.14 * step(0.4, frac(p.y * 60 + c.giro * 8))); Cinturon(float3(0.10, 0.06, 0.04), float3(0.95, 0.72, 0.26)); }
                else if (p.y < 0.30) { alb = float3(0.12, 0.07, 0.05); suave = 0.5; if (p.y > 0.262) alb *= 1.9; }
            }
            else { alb = lerp(float3(0.12, 0.07, 0.05), 0.03, step(p.y, 0.040)); suave = 0.5; }
        }
        // ---- 20 ninja
        void Ninja()
        {
            float2 g = Cuadro(c, 0.012); float tela = step(0.5, frac((g.x + g.y) * 0.5)); alb = float3(0.055, 0.060, 0.085) * (0.8 + 0.5 * tela); suave = 0.10; float3 ro = float3(0.66, 0.08, 0.10);
            float venda = 0;
            if (camisa && c.parte < 0.5)
            {
                if (delante) { float a = v.x + (p.y - 1.10) * 0.62, b = -v.x + (p.y - 1.10) * 0.62; float s = p.y > 0.93 ? 1 - smoothstep(0.010, 0.012, abs(a)) : 0, r = p.y > 1.10 ? 1 - smoothstep(0.010, 0.012, abs(b)) : 0; alb = lerp(alb, ro, max(r, s)); if (a > 0 && b > 0 && p.y > 1.10) alb = float3(0.20, 0.21, 0.24) * (0.55 + 0.6 * step(0.3, length(frac(v / 0.013) - 0.5))); }
                float fa = franja(p.y, 0.905, 0.975, 0.002); alb = lerp(alb, ro * (0.82 + 0.18 * step(0.5, frac(p.y * 70))), fa);
            }
            else if (camisa) venda = step(0.56, c.t); else if (pantalon && c.parte > 1.5) venda = step(p.y, 0.340);
            if (venda > 0) { float l = frac((c.largo * 1.0 + c.giro * 0.034) / 0.034); alb = float3(0.30, 0.31, 0.35) * (0.60 + 0.42 * smoothstep(0, 0.25, l)); }
            if (zapato) alb = 0.045;
        }
        // ---- 21 reparto
        void Reparto()
        {
            float3 ve = float3(0.05, 0.60, 0.52), na = float3(0.98, 0.52, 0.12); suave = 0.18; alb = ve; float re = 0;
            if (camisa && c.parte < 0.5)
            {
                if (p.y > 1.155) alb = float3(0.09, 0.11, 0.14); alb = lerp(alb, 0.92, franja(p.y, 1.146, 1.160, 0.002)); re = franja(p.y, 0.960, 0.985, 0.002);
                if (delante) { float2 q = v - float2(0, 1.060); alb = lerp(alb, 0.95, disco(q, 0, 0.047)); alb = lerp(alb, na, max(raya(q, float2(-0.024, 0.002), float2(-0.006, -0.018), 0.0065), raya(q, float2(-0.006, -0.018), float2(0.026, 0.020), 0.0065))); alb *= 1 - 0.6 * (1 - smoothstep(0.0015, 0.003, abs(p.x))) * step(1.112, p.y); }
            }
            else if (camisa) { alb = c.t < 0.50 ? ve : float3(0.09, 0.11, 0.14); re = franja(c.t, 0.47, 0.52, 0.004); }
            else if (pantalon) { alb = float3(0.09, 0.11, 0.14); float l = abs(abs(c.giro) - 0.25) * c.vuelta; if (c.parte > 1.5 && c.giro > 0) { alb = lerp(alb, ve, 1 - smoothstep(0.014, 0.016, l)); re = 1 - smoothstep(0.004, 0.006, l); } }
            else { alb = lerp(0.92, na, step(p.y, 0.034)); suave = 0.4; }
            alb = lerp(alb, 0.85, re); emi = re * (0.08 + 0.45 * pow(saturate(dot(V, N)), 3));
        }
        // ---- 22 navidad
        void Navidad()
        {
            float3 ro = float3(0.70, 0.07, 0.08); float pelo = 0.84 + 0.22 * ruido(p * 150); alb = ro * (0.90 + 0.14 * ruido(p * 90)); suave = 0.08; float b = 0;
            if (camisa && c.parte < 0.5) { b = delante ? 1 - smoothstep(0.027, 0.031, abs(p.x)) : 0; b = max(b, smoothstep(1.262, 1.268, p.y)); b = max(b, 1 - smoothstep(0.925, 0.930, p.y)); }
            else if (camisa) b = smoothstep(0.815, 0.830, c.t); else if (pantalon && c.parte > 1.5) b = franja(p.y, 0.215, 0.275, 0.003);
            alb = lerp(alb, float3(0.95, 0.94, 0.90) * pelo, b);
            if (pantalon && c.parte < 0.5) Cinturon(0.035, float3(0.96, 0.74, 0.26));
            if (camisa && c.parte < 0.5) { float k = franja(p.y, 0.965, 1.010, 0.002), h = delante ? k * step(abs(p.x), 0.040) * (1 - step(abs(p.x), 0.026) * step(abs(p.y - 0.9875), 0.012)) : 0; alb = lerp(alb, 0.035, k); alb = lerp(alb, float3(0.96, 0.74, 0.26), h); metal = h * 0.8; suave = lerp(lerp(suave, 0.45, k), 0.8, h); }
            if (zapato || pantalon && c.parte > 1.5 && p.y < 0.215) { alb = 0.040; suave = 0.55; }
        }
        // ---- 23 ochentero
        void Ochentero()
        {
            float3 ro = float3(1.0, 0.16, 0.55), ci = float3(0.10, 0.80, 0.95), mo = float3(0.16, 0.06, 0.30); suave = 0.35;
            if (camisa && c.parte < 0.5)
            {
                float y = saturate((p.y - 0.92) / 0.36); alb = lerp(float3(0.42, 0.08, 0.50), mo, y); float2 q = v - float2(0, 1.120); float r = length(q);
                if (delante) { float s = (1 - smoothstep(0.073, 0.075, r)) * (q.y > -0.004 ? 1 : step(0.36, frac(q.y / 0.0165))); float3 k = lerp(ro, float3(1, 0.80, 0.18), saturate(q.y / 0.13 + 0.5)); alb = lerp(alb, k, s); emi = k * s * 0.40; }
                float su = p.y < 1.040 ? 1 : 0; float yy = 1.045 - p.y; float li = max(1 - smoothstep(0.0014, 0.0030, abs(frac(log2(yy * 70 + 1) * 1.6 - t * 0.35) - 0.5) * 0.030), 1 - smoothstep(0.0012, 0.0028, abs(frac(c.giro * c.vuelta / (0.020 + yy * 0.40) + 0.5) - 0.5) * (0.020 + yy * 0.40))); alb = lerp(alb, 0.03, su * step(0, yy)); emi += ci * li * su * 0.75;
            }
            else if (camisa) { float k = frac(c.t * 2.6 + c.giro); alb = c.t < 0.5 ? mo : lerp(ro, ci, step(0.5, k)); }
            else if (pantalon) { alb = float3(0.42, 0.55, 0.72) * (0.86 + 0.26 * nubes(p * 26)); if (c.parte > 1.5 && p.y < 0.235) alb = lerp(ro, ci, step(0.5, frac(p.y / 0.045))) * 0.9; }
            else { alb = p.y < 0.034 ? 0.95 : lerp(0.92, ro, step(0.5, frac(p.z * 14 + p.y * 9))); suave = 0.5; }
        }
        // ---- 24 monte
        void Monte()
        {
            suave = 0.08;
            if (camisa)
            {
                float2 f = abs(frac(Cuadro(c, 0.082)) - 0.5); float2 b = smoothstep(0.26, 0.28, f); alb = lerp(float3(0.74, 0.20, 0.12), float3(0.12, 0.07, 0.06), (b.x + b.y) * 0.5);
                if (c.parte < 0.5 && (!delante || abs(p.x) > 0.058))
                {
                    alb = float3(0.40, 0.42, 0.24) * (0.88 + 0.24 * azar(floor(p.xy * 420))); float2 q = abs(float2(abs(p.x) - 0.108, p.y - 1.150)); float bo = max(q.x / 0.036, q.y / 0.038);
                    if (delante) { alb *= 1 - 0.45 * (1 - smoothstep(0.03, 0.07, abs(bo - 1))); alb *= 1 - 0.35 * step(bo, 1) * (1 - smoothstep(0.0012, 0.0025, abs(p.y - 1.168))); float2 k = abs(float2(abs(p.x) - 0.108, p.y - 1.000)); float bk = max(k.x / 0.040, k.y / 0.046); alb *= 1 - 0.45 * (1 - smoothstep(0.03, 0.07, abs(bk - 1))); }
                }
            }
            else if (pantalon) { alb = float3(0.56, 0.45, 0.30) * (0.90 + 0.18 * azar(floor(float2(c.giro * 260, c.largo * 400)))); if (c.parte < 0.5) Cinturon(float3(0.26, 0.14, 0.07), 0.75); else { float2 q = abs(float2(abs(c.giro) - 0.25, 0) * c.vuelta + float2(0, p.y - 0.560)); float bo = max(q.x / 0.050, q.y / 0.060); alb *= 1 - 0.45 * (1 - smoothstep(0.03, 0.07, abs(bo - 1))); if (p.y < 0.190) alb = float3(0.80, 0.77, 0.68) * (0.75 + 0.25 * step(0.4, frac(c.giro * 34))); } }
            else { alb = lerp(float3(0.42, 0.24, 0.11), float3(0.07, 0.06, 0.05), step(p.y, 0.042)); alb = lerp(alb, float3(0.85, 0.30, 0.15), franja(p.y, 0.074, 0.080, 0.001)); suave = 0.25; }
        }
        // ---- 25 gala
        void Gala()
        {
            float hilo = 0.86 + 0.14 * step(0.5, frac(c.giro * c.vuelta * 70)); alb = float3(0.040, 0.042, 0.055) * hilo; suave = 0.22;
            if (camisa && c.parte < 0.5 && delante)
            {
                float ab = max(0, (p.y - 1.020) * 0.42), x = abs(p.x); float cam = 1 - smoothstep(ab - 0.001, ab + 0.001, x), sol = franja(x, ab, ab + 0.036 * saturate((p.y - 1.02) * 7), 0.0012);
                alb = lerp(alb, float3(0.94, 0.94, 0.92) * (1 - 0.12 * step(0.72, frac(x / 0.014))), cam); alb = lerp(alb, float3(0.075, 0.075, 0.095), sol); suave = lerp(suave, 0.72, sol);
                float2 q = float2(x, p.y - 1.262); float la = step(x, 0.052) * step(abs(q.y), 0.007 + x * 0.42); alb = lerp(alb, yo * 0.85, la); alb *= 1 - 0.5 * la * (1 - smoothstep(0.0015, 0.004, abs(x - 0.011)));
                float bo = max(disco(v, float2(0, 1.180), 0.0055), max(disco(v, float2(0, 1.110), 0.0055), disco(v, float2(0, 0.990), 0.0085))); alb = lerp(alb, 0.02, bo); suave = lerp(suave, 0.8, bo);
                float2 pa = v - float2(0.112, 1.158); float pn = step(abs(pa.x), 0.024) * step(0, pa.y) * step(pa.y, 0.013 + 0.012 * abs(frac(pa.x * 42 + 0.5) - 0.5)); alb = lerp(alb, yo, pn);
            }
            else if (camisa && c.parte > 0.5) alb = lerp(alb, 0.93, smoothstep(0.900, 0.906, c.t));
            else if (pantalon && c.parte > 1.5 && c.giro > 0) { float l = 1 - smoothstep(0.008, 0.010, abs(c.giro - 0.25) * c.vuelta); alb = lerp(alb, 0.10, l); suave = lerp(suave, 0.75, l); }
            if (zapato) { alb = 0.020; suave = 0.92; }
        }
        // ---- 26 buzo
        void Buzo()
        {
            float3 ne = float3(0.045, 0.055, 0.070), az = float3(0.05, 0.42, 0.68); alb = ne; suave = 0.48; float s = 9;
            if (camisa && c.parte < 0.5) { float l = abs(c.giro) * c.vuelta - 0.205 - 0.050 * sin((p.y - 0.95) * 9); if (l > 0) alb = az; s = abs(l); if (delante) { s = min(s, abs(p.x)); if (abs(p.x) < 0.005) alb = 0.55 * step(0.5, frac(p.y * 160)) + 0.08; } alb = lerp(alb, float3(0.95, 0.78, 0.10), franja(p.y, 1.178, 1.190, 0.001)); }
            else if (camisa) { alb = c.t > 0.30 && c.t < 0.52 ? az : ne; s = min(abs(c.t - 0.30), abs(c.t - 0.52)) * 0.46; }
            else if (pantalon) { float l = abs(abs(c.giro) - 0.25) * c.vuelta; if (c.parte > 1.5 && c.giro > 0 && l < 0.036) alb = az; s = c.parte > 1.5 && c.giro > 0 ? abs(l - 0.036) : 9; float2 q = float2(c.giro * c.vuelta, p.y - 0.450); float ro = length(q * float2(1, 0.72)); if (c.parte > 1.5 && ro < 0.058) alb = ne * 2.6 * (0.7 + 0.5 * step(0.5, frac(p.y * 75))); }
            else alb = lerp(ne, float3(0.95, 0.78, 0.10), franja(p.y, 0.036, 0.044, 0.001));
            alb = lerp(alb, 0.20, 1 - smoothstep(0.0015, 0.0030, s)); suave = lerp(0.48, 0.80, nubes(p * 14 - float3(0, t * 0.10, 0)));      // mojado
        }
        // ---- 27 robot de lata
        void Robot()
        {
            float2 m = float2(round(c.vuelta / 0.150), 1 / 0.150), q = float2(c.giro * m.x, c.largo * m.y), f = abs(frac(q) - 0.5), k = (0.5 - f) * 0.150; float ju = 1 - smoothstep(0.0022, 0.0042, min(k.x, k.y)), re = 1 - smoothstep(0.0050, 0.0068, length(k - 0.017));
            alb = float3(0.60, 0.64, 0.68) * (0.86 + 0.18 * nubes(p * 9)); metal = 0.65; suave = 0.58; alb *= 1 - 0.75 * ju; alb = lerp(alb, float3(0.86, 0.88, 0.90), re); float ox = smoothstep(0.62, 0.72, nubes(p * 13 + 5)); alb = lerp(alb, float3(0.45, 0.22, 0.10), ox * 0.55); metal *= 1 - ox * 0.7;
            float ar = camisa && c.parte > 0.5 ? franja(c.t, 0.42, 0.56, 0.003) : pantalon && c.parte > 1.5 ? franja(p.y, 0.405, 0.480, 0.002) : 0; alb = lerp(alb, 0.10 + 0.16 * step(0.45, frac(c.largo * 62)), ar); metal *= 1 - ar;
            if (camisa && c.parte < 0.5 && delante)
            {
                float2 a = abs(v - float2(0, 1.100)); float pa = step(a.x, 0.088) * step(a.y, 0.066), ma = step(a.x, 0.096) * step(a.y, 0.074); alb = lerp(alb, float3(0.24, 0.26, 0.29), ma); alb = lerp(alb, 0.03, pa); metal *= 1 - pa; suave = lerp(suave, 0.85, pa);
                float2 l = v - float2(0, 1.100); float an = atan2(l.x, l.y + 0.040), r = length(l + float2(0, 0.040)); float es = franja(r, 0.076, 0.082, 0.001) * step(abs(an), 0.90), ag = 0.55 * sin(t * 1.7) + 0.20 * sin(t * 5.3); float gu = (1 - smoothstep(0.0020, 0.0036, abs(r * sin(an - ag)))) * step(r, 0.078) * step(0.012, r) * step(0, cos(an - ag));
                emi = pa * (es * lerp(float3(0.25, 0.95, 0.55), float3(1, 0.25, 0.15), step(0.45, an)) + gu * float3(1, 0.75, 0.25)); }
            if (zapato) { alb = lerp(alb, 0.12, step(p.y, 0.030)); }
        }
        // ---- 28 dinosaurio
        void Dinosaurio()
        {
            float2 g = Cuadro(c, 0.036); g.x += 0.5 * step(0.5, frac(floor(g.y) * 0.5)); float2 f = frac(g) - 0.5; float es = length(float2(f.x, f.y * 0.9 + 0.12)); float man = smoothstep(0.52, 0.60, nubes(p * 7 + 2));
            alb = lerp(float3(0.20, 0.56, 0.25), float3(0.10, 0.36, 0.20), man) * (0.72 + 0.40 * (1 - smoothstep(0.36, 0.50, es))); suave = 0.26;
            bool tripa = camisa && c.parte < 0.5 && delante && abs(p.x) < 0.098 - 0.9 * pow(max(0, p.y - 1.13), 1.5) * 4 || pantalon && c.parte < 0.5 && delante && abs(p.x) < 0.098;
            if (tripa) alb = float3(0.93, 0.86, 0.58) * (0.72 + 0.30 * smoothstep(0, 0.22, frac(p.y / 0.052)));
            if (zapato) { alb = float3(0.16, 0.46, 0.22); float u = step(0.150, p.z) * step(p.y, 0.050) * step(0.36, abs(frac(p.x * 22) - 0.5) * 2); alb = lerp(alb, float3(0.95, 0.90, 0.74), u); }
        }

        SurfaceOutputStandard Pintar(v2f i)
        {
            N = normalize(i.normal); V = normalize(UnityWorldSpaceViewDir(i.mundo));
            p = i.reposo; t = _Time.y; pantalla = i.enPantalla.xy / max(i.enPantalla.w, 1e-4) * _ScreenParams.xy;
            clip(_Corte - p.y);
            fixed4 tex = tex2D(_MainTex, i.uv) * _Color;
            lum = dot(tex.rgb, float3(0.3, 0.59, 0.11)); float media = dot(tex2Dbias(_MainTex, float4(i.uv, 0, 5)).rgb * _Color.rgb, float3(0.3, 0.59, 0.11));
            pliegue = lerp(1, clamp(lum / max(media, 0.035), 0.6, 1.3), saturate(tex.a));   // las arrugas de la tela original, sin su color
            
            filo = 1 - saturate(dot(V, N)); paso = fwidth(p.y);
            c = Coser(p); camisa = _Zona < 0.5; pantalon = _Zona > 0.5 && _Zona < 1.5; zapato = _Zona > 1.5 && _Zona < 2.5;
            v = float2(-p.x, p.y); delante = p.z > 0.085;   // el pecho visto de frente
            yo = _ColorJugador.rgb; alb = tex.rgb; emi = 0; metal = 0; suave = _Glossiness; borde = 1;

            #if defined(_S0)
            pliegue = 1;
            #elif defined(_S1)
            Camuflaje();
            #elif defined(_S2)
            Cuadros();
            #elif defined(_S3)
            Obra();
            #elif defined(_S4)
            Placa();
            #elif defined(_S5)
            Pantallazo();
            #elif defined(_S6)
            Codigo();
            #elif defined(_S7)
            Nebulosa();
            #elif defined(_S8)
            Lava();
            #elif defined(_S9)
            Neon();
            #elif defined(_S10)
            Glitch();
            #elif defined(_S11)
            Metal();
            #elif defined(_S12)
            Holograma();
            #elif defined(_S13)
            Metal();
            #elif defined(_S14)
            Bombero();
            #elif defined(_S15)
            Astronauta();
            #elif defined(_S16)
            Cocinero();
            #elif defined(_S17)
            Abeja();
            #elif defined(_S18)
            Esqueleto();
            #elif defined(_S19)
            Pirata();
            #elif defined(_S20)
            Ninja();
            #elif defined(_S21)
            Reparto();
            #elif defined(_S22)
            Navidad();
            #elif defined(_S23)
            Ochentero();
            #elif defined(_S24)
            Monte();
            #elif defined(_S25)
            Gala();
            #elif defined(_S26)
            Buzo();
            #elif defined(_S27)
            Robot();
            #elif defined(_S28)
            Dinosaurio();
            #endif

            SurfaceOutputStandard o; UNITY_INITIALIZE_OUTPUT(SurfaceOutputStandard, o);
            o.Albedo = alb * pliegue; o.Normal = N; o.Metallic = metal; o.Smoothness = suave; o.Occlusion = 1; o.Alpha = 1;
            o.Emission = emi + yo * pow(filo, 3) * _Borde * borde;   // el borde del color de cada jugador, para reconocerlo de lejos
            return o;
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap noshadowmask
            #pragma multi_compile_fog
            #pragma multi_compile_local _S0 _S1 _S2 _S3 _S4 _S5 _S6 _S7 _S8 _S9 _S10 _S11 _S12 _S13 _S14 _S15 _S16 _S17 _S18 _S19 _S20 _S21 _S22 _S23 _S24 _S25 _S26 _S27 _S28
            fixed4 frag(v2f i) : SV_Target
            {
                SurfaceOutputStandard o = Pintar(i);
                UNITY_LIGHT_ATTENUATION(atten, i, i.mundo)
                UnityGI gi; UNITY_INITIALIZE_OUTPUT(UnityGI, gi);
                gi.light.color = _LightColor0.rgb; gi.light.dir = normalize(UnityWorldSpaceLightDir(i.mundo));
                UnityGIInput d; UNITY_INITIALIZE_OUTPUT(UnityGIInput, d);
                d.light = gi.light; d.worldPos = i.mundo; d.worldViewDir = V; d.atten = atten; d.ambient = i.sh;
                d.probeHDR[0] = unity_SpecCube0_HDR; d.probeHDR[1] = unity_SpecCube1_HDR;
                #if defined(UNITY_SPECCUBE_BLENDING) || defined(UNITY_SPECCUBE_BOX_PROJECTION)
                d.boxMin[0] = unity_SpecCube0_BoxMin;
                #endif
                #ifdef UNITY_SPECCUBE_BOX_PROJECTION
                d.boxMax[0] = unity_SpecCube0_BoxMax; d.probePosition[0] = unity_SpecCube0_ProbePosition;
                d.boxMax[1] = unity_SpecCube1_BoxMax; d.boxMin[1] = unity_SpecCube1_BoxMin; d.probePosition[1] = unity_SpecCube1_ProbePosition;
                #endif
                LightingStandard_GI(o, d, gi);
                fixed4 c = LightingStandard(o, V, gi);
                c.rgb += o.Emission;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return fixed4(c.rgb, 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            ZWrite Off Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #pragma multi_compile_fwdadd_fullshadows
            #pragma skip_variants POINT_COOKIE DIRECTIONAL_COOKIE SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_local _S0 _S1 _S2 _S3 _S4 _S5 _S6 _S7 _S8 _S9 _S10 _S11 _S12 _S13 _S14 _S15 _S16 _S17 _S18 _S19 _S20 _S21 _S22 _S23 _S24 _S25 _S26 _S27 _S28
            fixed4 frag(v2f i) : SV_Target
            {
                SurfaceOutputStandard o = Pintar(i);
                UNITY_LIGHT_ATTENUATION(atten, i, i.mundo)
                UnityGI gi; UNITY_INITIALIZE_OUTPUT(UnityGI, gi);
                gi.light.color = _LightColor0.rgb * atten; gi.light.dir = normalize(UnityWorldSpaceLightDir(i.mundo));
                fixed4 c = LightingStandard(o, V, gi);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0, 0, 0, 0));
                return fixed4(c.rgb, 0);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertSombra
            #pragma fragment fragSombra
            #pragma multi_compile_shadowcaster
            struct sombra { V2F_SHADOW_CASTER; float alto : TEXCOORD1; };
            sombra vertSombra(appdata_full v) { sombra o; o.alto = v.texcoord2.y; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 fragSombra(sombra i) : SV_Target { clip(_Corte - i.alto); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
