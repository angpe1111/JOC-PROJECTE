// Pared del aula: se ve normal, pero se abre un hueco redondo (con borde tramado) entre la cámara
// y cada jugador, para que las paredes a su altura real no tapen a nadie desde la vista de arriba.
// Los jugadores los pasa RecortePared.cs (_Recorte0.._Recorte3: xyz = posición, w = 1 si cuenta).
Shader "Taller/ParedRecortable"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Textura", 2D) = "white" {}
        _Glossiness ("Brillo", Range(0,1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard approxview halfasview
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        float4 _Recorte0, _Recorte1, _Recorte2, _Recorte3;
        float _RadioRecorte;

        struct Input { float2 uv_MainTex; float3 worldPos; float4 screenPos; };

        // ¿Cuánto tapa este punto al jugador? 1 = justo en la línea cámara-jugador
        float Tapa(float3 p, float4 j)
        {
            if (j.w < 0.5) return 0;
            float3 c = _WorldSpaceCameraPos;
            float3 objetivo = j.xyz + float3(0, 0.9, 0);
            float3 d = objetivo - c;
            float t = saturate(dot(p - c, d) / dot(d, d));
            if (t > 0.97) return 0;                         // lo que está detrás del jugador no se recorta
            float dist = length(p - (c + d * t));
            return 1 - smoothstep(_RadioRecorte * 0.75, _RadioRecorte, dist);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float k = max(max(Tapa(IN.worldPos, _Recorte0), Tapa(IN.worldPos, _Recorte1)), max(Tapa(IN.worldPos, _Recorte2), Tapa(IN.worldPos, _Recorte3)));
            k *= saturate((IN.worldPos.y - 0.25) * 2);       // el zócalo se queda: se ve por dónde va la pared
            // borde tramado en vez de un corte seco
            float2 px = IN.screenPos.xy / max(IN.screenPos.w, 1e-4) * _ScreenParams.xy;
            float trama = frac(dot(floor(px), float2(0.5, 0.25)) + frac(floor(px.y) * 0.5) * 0.5);
            clip(trama - k + 0.001);
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
