// La ciudad del reparto: una sola pintura para todo. El color va en los vértices y lo demás (ventanas, escaparates, rayas de la calle,
// baldosas, agua...) se dibuja aquí, sin texturas: con un material se pinta la ciudad entera en muy pocas llamadas.
// uv = (a lo ancho, a lo alto, estilo, semilla). El alfa del vértice dice cuánto coge la pintura de cada coche (_Color).
Shader "Taller/Ciudad"
{
    Properties { _Color ("Pintura", Color) = (1,1,1,1) _Letras ("Iconos y carteles", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Ciudad vertex:vert noforwardadd nolightmap nodynlightmap nodirlightmap noshadowmask nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        #pragma multi_compile_instancing

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)

        float _CiudadNoche, _CiudadMojado, _CiudadSuelo;   // 0 día, 1 noche; asfalto mojado; altura del suelo
        float4 _CiudadCielo;                                // lo que se refleja en los cristales
        float _CiudadCaos;                                  // centro de datos: 0 en marcha, 1 patas arriba
        sampler2D _Letras;                                  // iconos (en el alfa) y carteles a color

        struct Input { fixed4 color : COLOR; float4 dato; float3 worldPos; float3 viewDir; };

        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.dato = v.texcoord; }

        float azar (float2 p) { p = frac(p * float2(0.1231, 0.4562)); p += dot(p, p.yx + 19.19); return frac((p.x + p.y) * p.x * 7.13); }
        float ruido (float2 p)
        {
            float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f);
            return lerp(lerp(azar(i), azar(i + float2(1, 0)), f.x), lerp(azar(i + float2(0, 1)), azar(i + float2(1, 1)), f.x), f.y);
        }
        // rectángulo y raya con el borde suavizado al tamaño del píxel
        float caja (float2 f, float2 lo, float2 hi, float2 w)
        {
            float2 a = smoothstep(lo - w * 0.5, lo + w * 0.5, f) * (1 - smoothstep(hi - w * 0.5, hi + w * 0.5, f));
            return a.x * a.y;
        }
        float raya (float x, float medio, float w) { return (1 - smoothstep(medio - w * 0.5, medio + w * 0.5, abs(x))) * saturate(2 * medio / w); }

        half4 LightingCiudad (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half k = saturate(dot(s.Normal, lightDir) * 0.86 + 0.14);
            half3 h = normalize(lightDir + viewDir);
            half b = pow(saturate(dot(s.Normal, h)), 48) * s.Gloss;
            half4 c; c.rgb = _LightColor0.rgb * atten * (s.Albedo * k + b); c.a = 1;
            return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 pintura = UNITY_ACCESS_INSTANCED_PROP(Props, _Color).rgb;
            float3 c = IN.color.rgb * lerp(float3(1, 1, 1), pintura, IN.color.a), luz = 0;
            float2 uv = IN.dato.xy, suelo = IN.worldPos.xz; float est = IN.dato.z, sem = IN.dato.w, noche = _CiudadNoche, brillo = 0;
            float2 w = max(fwidth(uv), 1e-4), ws = max(fwidth(suelo), 1e-4); float lejos = saturate(max(w.x, w.y) * 1.7 - 0.3), lejosS = saturate(max(ws.x, ws.y) * 1.2 - 0.2);
            float2 gx = ddx(uv), gy = ddy(uv), cel = floor(uv), f = uv - cel; float az = azar(cel + sem * 17.0 + 3.0);
            float3 cielo = _CiudadCielo.rgb, cristal = lerp(cielo * 0.34, cielo * 0.92, saturate(f.y * 0.8 + az * 0.3));

            if (est > 0.5 && est < 6.5)   // ---- paredes
            {
                float alto = IN.worldPos.y - _CiudadSuelo; float3 base = c;
                if (est < 1.5)        // casa: ventana con marco y contraventanas
                {
                    float3 per = sem < 0.25 ? float3(0.20, 0.42, 0.36) : sem < 0.5 ? float3(0.24, 0.40, 0.56) : sem < 0.75 ? float3(0.45, 0.27, 0.17) : float3(0.86, 0.85, 0.80);
                    float contra = caja(f, float2(0.10, 0.20), float2(0.27, 0.82), w) + caja(f, float2(0.73, 0.20), float2(0.90, 0.82), w);
                    c = lerp(c, per * (0.82 + 0.18 * smoothstep(0.2, 0.6, frac(f.y * 15))), contra);
                    c = lerp(c, float3(0.93, 0.92, 0.87), caja(f, float2(0.26, 0.17), float2(0.74, 0.84), w));
                    float v = caja(f, float2(0.30, 0.22), float2(0.70, 0.79), w) * (1 - raya(f.x - 0.5, 0.016, w.x)) * (1 - raya(f.y - 0.60, 0.014, w.y));
                    c = lerp(c, cristal, v); luz = v * step(0.52, az) * noche * float3(1.0, 0.74, 0.38) * (0.65 + 0.4 * frac(az * 7)); brillo = v * 0.6;
                    c = lerp(c, lerp(base * 0.86, cristal, 0.2), lejos); luz = lerp(luz, noche * float3(0.14, 0.10, 0.05), lejos);
                }
                else if (est < 2.5)   // oficinas: ventanas corridas
                {
                    float v = caja(f, float2(0.05, 0.26), float2(0.95, 0.84), w);
                    c = lerp(c, base * 0.72, caja(f, float2(0.0, 0.20), float2(1.0, 0.26), w)); c = lerp(c, cristal, v);
                    luz = v * step(0.62, az) * noche * float3(0.86, 0.90, 0.80) * 0.75; brillo = v;
                    c = lerp(c, lerp(base, cristal, 0.45), lejos); luz = lerp(luz, noche * float3(0.12, 0.12, 0.10), lejos);
                }
                else if (est < 3.5)   // escaparate
                {
                    float v = caja(f, float2(0.06, 0.10), float2(0.94, 0.86), w);
                    c = lerp(c, float3(0.13, 0.14, 0.16), caja(f, float2(0.02, 0.0), float2(0.98, 0.92), w));
                    float3 dentro = lerp(float3(0.34, 0.26, 0.19), float3(0.15, 0.14, 0.15), smoothstep(0.1, 0.8, f.y)); dentro *= 0.75 + 0.5 * step(0.5, azar(floor(float2(f.x * 7, f.y * 5)) + cel * 3 + sem));
                    c = lerp(c, lerp(dentro, cielo, 0.20 + 0.25 * f.y), v); luz = v * noche * float3(1.0, 0.80, 0.52) * (0.5 + 0.5 * dentro.r * 2); brillo = v;
                }
                else if (est < 4.5)   // muro de cristal
                {
                    float v = caja(f, float2(0.03, 0.03), float2(0.97, 0.97), w); float3 g = lerp(cielo * 0.30, cielo, saturate(0.25 + alto * 0.03 + az * 0.22));
                    c = lerp(c, g, v * 0.94); luz = v * step(0.68, az) * noche * float3(0.75, 0.88, 1.0) * 0.7; brillo = v;
                    c = lerp(c, g * 0.9, lejos); luz = lerp(luz, noche * float3(0.10, 0.12, 0.14), lejos);
                }
                else if (est < 5.5) { float l = smoothstep(0.0, 0.35, f.y) * (1 - 0.35 * smoothstep(0.75, 1.0, f.y)); c *= lerp(0.72 + 0.34 * l, 0.92, lejos); }   // lamas y persianas
                else                  // ladrillo
                {
                    float x = frac(uv.x + 0.5 * step(0.5, frac(uv.y * 0.5))); float m = max(raya(min(x, 1 - x), 0.03, w.x), raya(min(f.y, 1 - f.y), 0.05, w.y));
                    c = lerp(c * (0.92 + 0.16 * azar(floor(float2(uv.x + 0.5 * step(0.5, frac(uv.y * 0.5)), uv.y)))), c * 1.22 + 0.05, m * (1 - lejos));
                }
                c *= lerp(0.76, 1.0, smoothstep(0.0, 1.7, alto)); c *= 0.965 + 0.07 * ruido(float2(suelo.x + suelo.y, IN.worldPos.y) * 0.6);
            }
            if (est > 6.5 && est < 7.5)   // ---- agua
            {
                float t = _Time.y; float2 p = suelo;
                float n = sin(p.x * 0.35 + t * 0.9 + sin(p.y * 0.22 + t * 0.6) * 1.3) * sin(p.y * 0.5 - t * 0.7 + sin(p.x * 0.17) * 1.7);
                float m = sin(p.x * 0.9 - t * 1.2 + sin(p.y * 0.7) * 1.1) * sin(p.y * 1.3 + t * 0.8 + sin(p.x * 0.4));
                c = lerp(c, c * 1.18 + cielo * 0.10, smoothstep(0.0, 1.0, n * 0.6 + m * 0.3 + 0.3) * (1 - lejosS * 0.6));
                luz = smoothstep(0.90, 0.99, m * 0.55 + n * 0.45) * 0.35 * cielo; brillo = 0.5;
            }
            if (est > 7.5 && est < 8.5) { luz = c; c = 0; }                                // brilla siempre
            if (est > 8.5 && est < 9.5) { luz = c * noche * 1.15; c *= 1 - 0.7 * noche; }  // se enciende de noche
            if (est > 9.5 && est < 10.5)  // ---- suelo liso con manchas (asfalto, césped, arena)
            {
                float n = ruido(suelo * 0.35) * 0.6 + ruido(suelo * 2.7) * 0.4 * (1 - lejosS); c *= 0.90 + 0.20 * n; c *= 1 - 0.35 * _CiudadMojado; brillo = _CiudadMojado * 0.5;
            }
            if (est > 10.5 && est < 11.5) // ---- baldosas
            {
                float2 p = uv, g = abs(frac(p) - 0.5); float2 wp = w; float junta = max(raya(0.5 - g.x, 0.022, wp.x), raya(0.5 - g.y, 0.022, wp.y));
                c *= 0.95 + 0.09 * azar(floor(p) + 7); c *= 1 - 0.20 * junta * (1 - lejos); c *= 1 - 0.25 * _CiudadMojado; brillo = _CiudadMojado * 0.35;
            }
            if (est > 11.5 && est < 12.5) // ---- tejas
            {
                float l = frac(uv.x), r = frac(uv.y); c *= lerp((0.72 + 0.34 * sin(l * 3.1416)) * (0.84 + 0.20 * r) * (0.92 + 0.14 * azar(cel)), 0.9, lejos);
            }
            if (est > 12.5 && est < 13.5) // ---- calzada: uv.x a lo ancho desde el centro, uv.y a lo largo (metros)
            {
                float a = abs(uv.x), n = ruido(suelo * 0.35) * 0.6 + ruido(suelo * 2.7) * 0.4 * (1 - lejosS);
                c *= 0.90 + 0.20 * n; c *= 1 - 0.10 * (raya(a - 1.95, 0.32, 0.4) + raya(a - 3.45, 0.32, 0.4)); float blanco = 0;
                if (sem < 0.5) blanco = raya(uv.x, 0.075, w.x) * step(0.45, frac(uv.y * 0.2)) + raya(a - 4.02, 0.05, w.x) * 0.55;
                else if (sem > 1.5) blanco = step(0.5, frac(uv.x * 0.5 + 0.25)) * step(a, 5.5);   // paso de cebra
                c = lerp(c, float3(0.90, 0.89, 0.84), blanco * (0.80 + 0.14 * n)); c *= 1 - 0.35 * _CiudadMojado; brillo = _CiudadMojado * 0.6;
            }
            if (est > 13.5 && est < 14.5) { luz = c * 0.52; c *= 0.55; brillo = 0.6; }     // flecha, monedas: se leen de día y de noche
            if (est > 14.5 && est < 16.5) brillo = est - 15;                               // pintura de coche: 15 mate, 16 brillante
            if (est > 16.5 && est < 17.5) // ---- icono sobre color: 0 claro sobre el color, 1 del color sobre claro
            {
                float a = tex2Dgrad(_Letras, uv, gx, gy).a; float3 claro = float3(0.97, 0.94, 0.86); c = lerp(sem > 0.5 ? claro : c, sem > 0.5 ? c : claro, a); luz = c * noche * 0.75; brillo = 0.2;
            }
            if (est > 17.5 && est < 18.5) { c *= tex2Dgrad(_Letras, uv, gx, gy).rgb; luz = c * noche * 0.8; brillo = 0.15; }   // cartel a color
            if (est > 18.5 && est < 19.5) { luz = c * step(0.5, frac(_Time.y * 1.7 + sem)) * 1.4; c *= 0.35; }                 // parpadea (alarmas, intermitentes)
            if (est > 19.5 && est < 20.5) // ---- frontal de rack: una bandeja por unidad, con sus luces. Se ponen en rojo con el centro patas arriba
            {
                float b = caja(f, float2(0.03, 0.10), float2(0.97, 0.90), w); c = lerp(c * 0.35, c, b); float2 q = float2(uv.x * 9, uv.y * 2), ce = floor(q), g = q - ce; float z = azar(ce + sem * 31), y = azar(float2(cel.y, sem * 13 + 2));
                float led = (1 - smoothstep(0.16, 0.30, length((g - 0.5) * float2(1, 1.3)))) * step(0.42, z) * step(f.x, 0.62) * b; float roto = step(y, _CiudadCaos * 1.02 - 0.01), vivo = step(0.35, frac(_Time.y * (0.7 + z * 2.6) + z * 9));
                luz = led * (roto > 0.5 ? float3(1.0, 0.10, 0.05) * step(0.5, frac(_Time.y * 1.4 + y)) * step(0.62, z) : lerp(float3(0.10, 0.9, 0.45), float3(0.15, 0.6, 1.0), step(0.7, z)) * (0.35 + 0.65 * vivo)) * 1.5;
                luz = lerp(luz, (roto > 0.5 ? float3(0.10, 0.012, 0.008) : float3(0.02, 0.09, 0.10)), lejos); brillo = 0.4;
            }

            // el cielo en lo que brilla: más cuanto más de lado se mira
            float canto = 1 - saturate(dot(normalize(IN.viewDir), o.Normal)); luz += cielo * brillo * pow(canto, 4) * 0.45 * (1 - 0.6 * noche);
            o.Albedo = c; o.Emission = luz; o.Gloss = brillo; o.Specular = 0.5; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
