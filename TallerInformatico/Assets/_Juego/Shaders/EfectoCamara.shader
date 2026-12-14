// Efecto de cámara del Taller: brillo (bloom), gradación de color, curva de tono y viñeta.
// Lo usa Scripts/Ambiente/EfectoCamara.cs (Built-in, OnRenderImage).
Shader "Hidden/Taller/EfectoCamara"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex; float4 _MainTex_TexelSize;
    sampler2D _Brillo;
    float _Umbral, _Rodilla, _Intensidad;
    float _Exposicion, _Contraste, _Saturacion, _Vineta, _Pulso;
    float4 _Sombras, _Luces, _ColorVineta;

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

    half3 Caja4(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float2(-d, d).xxyy;
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }

    // 0: lo brillante (con rodilla suave) y reducido a la mitad
    half4 fragFiltro(v2f i) : SV_Target
    {
        half3 c = Caja4(i.uv, 1);
        half br = max(c.r, max(c.g, c.b));
        half rq = clamp(br - _Umbral + _Rodilla, 0, 2 * _Rodilla);
        rq = rq * rq / (4 * _Rodilla + 1e-4);
        half k = max(rq, br - _Umbral) / max(br, 1e-4);
        return half4(c * k, 1);
    }
    // 1: reducir y desenfocar
    half4 fragAbajo(v2f i) : SV_Target { return half4(Caja4(i.uv, 1), 1); }
    // 2: ampliar (se suma encima)
    half4 fragArriba(v2f i) : SV_Target { return half4(Caja4(i.uv, 0.5), 1); }

    // curva de tono suave (aproximación ACES)
    half3 Tono(half3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }

    // 3: componer
    half4 fragFinal(v2f i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb;
        c += tex2D(_Brillo, i.uv).rgb * _Intensidad;
        c *= _Exposicion;
        c = Tono(c);
        // contraste alrededor del gris medio
        c = saturate((c - 0.5) * _Contraste + 0.5);
        // sombras frías y luces cálidas
        half l = dot(c, half3(0.2126, 0.7152, 0.0722));
        c += _Sombras.rgb * (1 - l) * (1 - l) * 0.25 + _Luces.rgb * l * l * 0.25;
        // saturación
        l = dot(c, half3(0.2126, 0.7152, 0.0722));
        c = lerp(l.xxx, c, _Saturacion);
        // viñeta (con pulso rojo cuando la sala está en apuros)
        float2 d = (i.uv - 0.5) * float2(1.15, 1);
        half v = smoothstep(0.35, 0.95, length(d) * 1.4);
        c = lerp(c, c * _ColorVineta.rgb, v * _Vineta);
        c = lerp(c, half3(0.75, 0.05, 0.03), v * _Pulso);
        return half4(saturate(c), 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFiltro
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragAbajo
            ENDCG }
        Pass { Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragArriba
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFinal
            ENDCG }
    }
    Fallback Off
}
