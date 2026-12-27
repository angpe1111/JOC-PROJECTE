// Efecto de cámara del Taller: SSAO (oclusión ambiental), bloom suavizado (Kawase/Tent),
// nitidez CAS, gradación de color, curva de tono ACES y viñeta.
// Lo usa Scripts/Ambiente/EfectoCamara.cs (Built-in, OnRenderImage).
Shader "Hidden/Taller/EfectoCamara"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex; float4 _MainTex_TexelSize;
    sampler2D _Brillo;
    sampler2D _AO; float4 _AO_TexelSize;
    sampler2D_float _CameraDepthTexture;

    float _Umbral, _Rodilla, _Intensidad;
    float _Exposicion, _Contraste, _Saturacion, _Vineta, _Pulso;
    float _Suavizar, _DetalleAO, _FuerzaAO, _RadioAO, _Nitidez, _Aberracion;
    float4 _Sombras, _Luces, _ColorVineta;

    // solo en las cinemáticas (Lente): desenfoque, rayos de luz, golpe radial y grano
    sampler2D _Desenfoque;
    float _Apertura, _Enfoque, _Rayos, _Radial, _Grano, _Reloj;
    float4 _Sol, _Golpe, _SolColor;
    static const float COC = 0.014;   // radio máximo del desenfoque, en altos de pantalla

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    half3 Caja4(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float2(-d, d).xxyy;
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb +
                tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }

    // Filtro Tent 9 muestras para bloom sedoso sin bloques
    half3 Tent9(float2 uv, float d)
    {
        float2 t = _MainTex_TexelSize.xy * d;
        half3 s = tex2D(_MainTex, uv).rgb * 4.0;
        s += (tex2D(_MainTex, uv + float2(-t.x, 0)).rgb + tex2D(_MainTex, uv + float2(t.x, 0)).rgb +
              tex2D(_MainTex, uv + float2(0, -t.y)).rgb + tex2D(_MainTex, uv + float2(0, t.y)).rgb) * 2.0;
        s += tex2D(_MainTex, uv + float2(-t.x, -t.y)).rgb + tex2D(_MainTex, uv + float2(t.x, -t.y)).rgb +
             tex2D(_MainTex, uv + float2(-t.x,  t.y)).rgb + tex2D(_MainTex, uv + float2(t.x,  t.y)).rgb;
        return s * (1.0 / 16.0);
    }

    // 0: umbral HDR con rodilla suave (rápido 4 muestras)
    half4 fragFiltro(v2f i) : SV_Target
    {
        half3 c = Caja4(i.uv, 1.0);
        c = min(c, half3(8.0, 8.0, 8.0));
        half br = max(c.r, max(c.g, c.b));
        half rq = clamp(br - _Umbral + _Rodilla, 0.0, 2.0 * _Rodilla);
        rq = rq * rq / (4.0 * _Rodilla + 1e-4);
        half k = max(rq, br - _Umbral) / max(br, 1e-4);
        return half4(c * k, 1.0);
    }

    // 1: reducir y desenfocar
    half4 fragAbajo(v2f i) : SV_Target { return half4(Caja4(i.uv, 1.0), 1.0); }

    // 2: ampliar y sumar encima
    half4 fragArriba(v2f i) : SV_Target { return half4(Caja4(i.uv, 0.5), 1.0); }

    float2 DepthUV(float2 uv)
    {
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) uv.y = 1.0 - uv.y;
        #endif
        return uv;
    }

    // 3: SSAO rápido por profundidad (sombras de contacto en esquinas, mesas y racks)
    half4 fragAO(v2f i) : SV_Target
    {
        float2 duv = DepthUV(i.uv);
        float rawDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, duv);
        float z = LinearEyeDepth(rawDepth);
        if (z > 40.0 || z < 0.05) return half4(1, 1, 1, 1);

        // ruido de gradiente intercalado (sin banding)
        float2 px = duv * _ScreenParams.xy;
        float angle = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))) * 6.2831853;
        float ca = cos(angle), sa = sin(angle);
        float2x2 rot = float2x2(ca, -sa, sa, ca);

        // radio en pantalla proporcional a 1/z
        float rad = clamp(_RadioAO / max(z, 0.8), 0.003, 0.045);
        float2 aspect = float2(_ScreenParams.y / _ScreenParams.x, 1.0);

        static const float2 dirs[8] = {
            float2( 0.25,  0.10), float2(-0.20,  0.32), float2(-0.42, -0.15), float2( 0.15, -0.52),
            float2( 0.62,  0.22), float2(-0.35,  0.68), float2(-0.78, -0.35), float2( 0.45, -0.82)
        };

        float occ = 0.0;
        float bias = 0.04 + z * 0.008;
        float maxDiff = _RadioAO * 1.4;

        UNITY_UNROLL
        for (int k = 0; k < 8; k++)
        {
            float2 off = mul(rot, dirs[k]) * rad * aspect;
            float sz = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, duv + off));
            float diff = z - sz;
            // oclusión solo si el vecino está más cerca pero dentro del rango local
            float rangeCheck = smoothstep(maxDiff, maxDiff * 0.15, abs(diff));
            occ += step(bias, diff) * rangeCheck;
            // Ultra: segundo anillo rotado para contactos cortos y contornos finos.
            if (_DetalleAO > 0.5)
            {
                float2 corto = float2(-off.y, off.x) * 0.48;
                float d = z - LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, duv + corto));
                occ += step(bias * 0.55, d) * (1.0 - smoothstep(maxDiff * 0.1, maxDiff * 0.7, abs(d)));
            }
        }

        float ao = 1.0 - saturate((occ / (8.0 + 8.0 * _DetalleAO)) * _FuerzaAO);
        // desvanecer AO suavemente a lo lejos
        ao = lerp(ao, 1.0, smoothstep(22.0, 38.0, z));
        return half4(ao, ao, ao, 1.0);
    }

    // 4: desenfoque bilateral del AO (conserva bordes nítidos)
    half4 fragBlurAO(v2f i) : SV_Target
    {
        float2 duv = DepthUV(i.uv);
        float centerZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, duv));
        float2 t = _MainTex_TexelSize.xy * 1.5;
        float sum = tex2D(_MainTex, i.uv).r;
        float wsum = 1.0;

        static const float2 offs[4] = {
            float2(-1, -1), float2(1, -1), float2(-1, 1), float2(1, 1)
        };

        UNITY_UNROLL
        for (int k = 0; k < 4; k++)
        {
            float2 suv = i.uv + offs[k] * t;
            float2 sduv = DepthUV(suv);
            float sz = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sduv));
            float w = exp(-abs(centerZ - sz) * 3.5);
            sum += tex2D(_MainTex, suv).r * w;
            wsum += w;
        }
        float ao = sum / wsum;
        return half4(ao, ao, ao, 1.0);
    }

    // ---------------- desenfoque de cine: cuánto se sale de foco cada punto (delante, negativo; detrás, positivo)
    float4 Coc(float4 z) { return clamp((z - _Enfoque) / max(z, 0.05) * _Apertura, -COC, COC); }

    // 6: a media resolución, color y desenfoque de cada punto
    half4 fragEnfoque(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy * 0.5;
        float2 a = i.uv + float2(-d.x, -d.y), b = i.uv + float2(d.x, -d.y), c = i.uv + float2(-d.x, d.y), e = i.uv + d;
        half3 ca = min(tex2D(_MainTex, a).rgb, 12.0), cb = min(tex2D(_MainTex, b).rgb, 12.0), cc = min(tex2D(_MainTex, c).rgb, 12.0), ce = min(tex2D(_MainTex, e).rgb, 12.0);
        float4 z = float4(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, DepthUV(a)), SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, DepthUV(b)),
                          SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, DepthUV(c)), SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, DepthUV(e)));
        z = float4(LinearEyeDepth(z.x), LinearEyeDepth(z.y), LinearEyeDepth(z.z), LinearEyeDepth(z.w));
        float4 k = Coc(z);
        // lo nítido y lo muy brillante pesan menos: ni halos ni chispas
        float4 w = abs(k) / COC / (1.0 + float4(max(ca.r, max(ca.g, ca.b)), max(cb.r, max(cb.g, cb.b)), max(cc.r, max(cc.g, cc.b)), max(ce.r, max(ce.g, ce.b))));
        half3 col = (ca * w.x + cb * w.y + cc * w.z + ce * w.w) / max(dot(w, 1.0), 1e-4);
        float kmin = min(min(k.x, k.y), min(k.z, k.w)), kmax = max(max(k.x, k.y), max(k.z, k.w));
        float q = -kmin > kmax ? kmin : kmax;
        col *= smoothstep(0.0, abs(_MainTex_TexelSize.y) * 2.0, abs(q));
        return half4(col, q / COC);
    }

    // 7: disco de 22 muestras; lo de delante se extiende por encima de lo nítido
    half4 fragDisco(v2f i) : SV_Target
    {
        static const float2 disco[22] = {
            float2(0, 0),
            float2(0.5333, 0), float2(0.3325, 0.4170), float2(-0.1187, 0.5199), float2(-0.4805, 0.2314), float2(-0.4805, -0.2314), float2(-0.1187, -0.5199), float2(0.3325, -0.4170),
            float2(1, 0), float2(0.9010, 0.4339), float2(0.6235, 0.7818), float2(0.2225, 0.9749), float2(-0.2225, 0.9749), float2(-0.6235, 0.7818), float2(-0.9010, 0.4339),
            float2(-1, 0), float2(-0.9010, -0.4339), float2(-0.6235, -0.7818), float2(-0.2225, -0.9749), float2(0.2225, -0.9749), float2(0.6235, -0.7818), float2(0.9010, -0.4339) };
        float py = abs(_MainTex_TexelSize.y), margen = py * 2.0, ancho = abs(_MainTex_TexelSize.x) / py;
        half4 s0 = tex2D(_MainTex, i.uv);
        half4 fondo = 0, cerca = 0;
        UNITY_UNROLL
        for (int k = 0; k < 22; k++)
        {
            float2 p = disco[k] * COC;
            float lejos = length(p);
            half4 s = tex2D(_MainTex, i.uv + float2(p.x * ancho, p.y));
            float q = s.a * COC;
            float wf = saturate((max(min(s0.a * COC, q), 0.0) - lejos + margen) / margen);
            float wc = saturate((-q - lejos + margen) / margen) * step(py, -q);
            fondo += half4(s.rgb, 1.0) * wf;
            cerca += half4(s.rgb, 1.0) * wc;
        }
        fondo.rgb /= fondo.a + (fondo.a == 0.0);
        cerca.rgb /= cerca.a + (cerca.a == 0.0);
        half a = saturate(cerca.a * 3.14159 / 22.0);
        return half4(lerp(fondo.rgb, cerca.rgb, a), a);
    }

    // 8: se alisa para que no se noten las muestras
    half4 fragAlisar(v2f i) : SV_Target
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-0.5, -0.5, 0.5, 0.5);
        return (tex2D(_MainTex, i.uv + o.xy) + tex2D(_MainTex, i.uv + o.zy) + tex2D(_MainTex, i.uv + o.xw) + tex2D(_MainTex, i.uv + o.zw)) * 0.25;
    }

    // curva de tono fílmica ACES
    half3 Tono(half3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }

    // 5: composición final (CAS + SSAO + Bloom + ACES + Color Grading + Viñeta)
    half4 fragFinal(v2f i) : SV_Target
    {
        float2 d = (i.uv - 0.5) * float2(1.15, 1.0);
        float dist = length(d);

        // aberración cromática muy sutil en bordes (crece en peligro/apagón)
        half3 c;
        if (_Aberracion > 1e-4)
        {
            float2 shift = (i.uv - 0.5) * (_Aberracion * dist * 0.008);
            c.r = tex2D(_MainTex, i.uv + shift).r;
            c.g = tex2D(_MainTex, i.uv).g;
            c.b = tex2D(_MainTex, i.uv - shift).b;
        }
        else
        {
            c = tex2D(_MainTex, i.uv).rgb;
        }

        // golpe: la imagen se estira hacia el punto del impacto
        if (_Radial > 1e-4)
        {
            float2 paso = (i.uv - _Golpe.xy) * _Radial / 7.0, q = i.uv;
            half3 suma = c;
            UNITY_UNROLL
            for (int k = 0; k < 7; k++) { q -= paso; suma += tex2D(_MainTex, q).rgb; }
            c = suma / 8.0;
        }

        // nitidez adaptativa (CAS ligero) para detalles y texturas más nítidos
        else if (_Nitidez > 1e-3)
        {
            float2 t = _MainTex_TexelSize.xy;
            half3 n = tex2D(_MainTex, i.uv + float2(0,  t.y)).rgb;
            half3 s = tex2D(_MainTex, i.uv + float2(0, -t.y)).rgb;
            half3 e = tex2D(_MainTex, i.uv + float2( t.x, 0)).rgb;
            half3 w = tex2D(_MainTex, i.uv + float2(-t.x, 0)).rgb;
            half3 mn = min(c, min(min(n, s), min(e, w)));
            half3 mx = max(c, max(max(n, s), max(e, w)));
            half3 avg = (n + s + e + w) * 0.25;
            // limitar el realce para no crear halos en bordes HDR
            half3 sharp = c + (c - avg) * _Nitidez;
            half3 detalle = clamp(sharp, mn * 0.85, mx * 1.15);
            // Reducir dientes de sierra sin difuminar la interfaz ni las zonas planas.
            if (_Suavizar > 0.0)
            {
                half3 luma = half3(0.2126, 0.7152, 0.0722);
                half contrasteLocal = dot(mx - mn, luma);
                half2 grad = half2(dot(e - w, luma), dot(n - s, luma));
                float2 tangente = float2(-grad.y, grad.x) * rsqrt(dot(grad, grad) + 0.0001);
                float2 delta = tangente * t * 0.85;
                half3 linea = 0.5 * (tex2D(_MainTex, i.uv + delta).rgb + tex2D(_MainTex, i.uv - delta).rgb);
                half borde = smoothstep(0.045, 0.24, contrasteLocal);
                detalle = lerp(detalle, lerp(c, clamp(linea, mn, mx), 0.70), borde * _Suavizar);
            }
            c = detalle;
        }

        // lo que está fuera de foco
        half borroso = 0;
        if (_Apertura > 1e-5)
        {
            float k = Coc(LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, DepthUV(i.uv))).xxxx).x, py = abs(_MainTex_TexelSize.y);
            half4 b = tex2D(_Desenfoque, i.uv);
            half lejos = smoothstep(py * 1.5, py * 4.0, k);
            borroso = lejos + b.a - lejos * b.a;
            c = lerp(c, b.rgb, borroso);
        }

        // aplicar SSAO teñido ligeramente al azul ambiente (evita negros sucios)
        if (_FuerzaAO > 1e-3)
        {
            half ao = lerp(tex2D(_AO, i.uv).r, 1.0, borroso);
            half3 aoTint = lerp(half3(0.08, 0.11, 0.16), half3(1, 1, 1), ao);
            c *= aoTint;
        }

        // sumar bloom HDR
        c += tex2D(_Brillo, i.uv).rgb * _Intensidad;

        // rayos de luz: lo brillante se derrama desde _Sol, y las siluetas que hay delante lo cortan
        if (_Rayos > 1e-3)
        {
            float2 paso = (i.uv - _Sol.xy) * (0.9 / 16.0), q = i.uv - paso * frac(52.9829189 * frac(dot(i.uv * _ScreenParams.xy, float2(0.06711056, 0.00583715))));
            half3 suma = 0; half f = 1.0;
            UNITY_UNROLL
            for (int k = 0; k < 16; k++) { q -= paso; suma += min(tex2D(_Brillo, q).rgb, 4.0) * f; f *= 0.93; }
            c += suma * _SolColor.rgb * (_Rayos / 16.0);
        }

        // exposición y tone mapping ACES
        c *= _Exposicion;
        c = Tono(c);

        // contraste alrededor del gris medio
        c = saturate((c - 0.5) * _Contraste + 0.5);

        // sombras frías y luces cálidas
        half l = dot(c, half3(0.2126, 0.7152, 0.0722));
        c += _Sombras.rgb * (1.0 - l) * (1.0 - l) * 0.22 + _Luces.rgb * l * l * 0.22;

        // saturación
        l = dot(c, half3(0.2126, 0.7152, 0.0722));
        c = lerp(l.xxx, c, _Saturacion);

        // viñeta suave + pulso rojo cuando la sala está en apuros
        half v = smoothstep(0.38, 0.98, dist * 1.35);
        c = lerp(c, c * _ColorVineta.rgb, v * _Vineta);
        c = lerp(c, half3(0.75, 0.05, 0.03), v * _Pulso);

        // grano de película, más en lo oscuro
        if (_Grano > 1e-4)
        {
            float2 g = floor(i.uv * _ScreenParams.xy / max(1.0, _ScreenParams.y / 1080.0));
            half r = frac(sin(dot(g + _Reloj, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
            c += r * _Grano * (1.0 - 0.6 * dot(c, half3(0.2126, 0.7152, 0.0722)));
        }

        return half4(saturate(c), 1.0);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        // 0: filtro brillo
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFiltro
            ENDCG }
        // 1: bajar bloom
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAbajo
            ENDCG }
        // 2: subir bloom
        Pass { Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragArriba
            ENDCG }
        // 3: SSAO
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAO
            ENDCG }
        // 4: blur bilateral SSAO
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBlurAO
            ENDCG }
        // 5: composición final
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment fragFinal
            ENDCG }
        // 6 a 8: desenfoque de las cinemáticas
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment fragEnfoque
            ENDCG }
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment fragDisco
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAlisar
            ENDCG }
    }
    Fallback Off
}
