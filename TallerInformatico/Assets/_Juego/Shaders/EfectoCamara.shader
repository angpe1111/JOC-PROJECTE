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

        // nitidez adaptativa (CAS ligero) para detalles y texturas más nítidos
        if (_Nitidez > 1e-3)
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

        // aplicar SSAO teñido ligeramente al azul ambiente (evita negros sucios)
        if (_FuerzaAO > 1e-3)
        {
            half ao = tex2D(_AO, i.uv).r;
            half3 aoTint = lerp(half3(0.08, 0.11, 0.16), half3(1, 1, 1), ao);
            c *= aoTint;
        }

        // sumar bloom HDR
        c += tex2D(_Brillo, i.uv).rgb * _Intensidad;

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
            #pragma vertex vert
            #pragma fragment fragFinal
            ENDCG }
    }
    Fallback Off
}
