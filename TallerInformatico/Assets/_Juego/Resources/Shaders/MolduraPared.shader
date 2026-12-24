// Relieve de las paredes (Paredes_Relieve.fbx): color de los vértices y el mismo hueco junto al jugador que
// Taller/ParedRecortable, para que zócalos, paneles y pilares se abran a la vez que la pared.
Shader "Taller/MolduraPared"
{
    Properties { _Glossiness ("Suavidad", Range(0,1)) = 0.28  _Emite ("Luz propia", Range(0,2)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard approxview halfasview
        #pragma target 3.0
        half _Glossiness, _Emite;
        float4 _Recorte0, _Recorte1, _Recorte2, _Recorte3;
        float _RadioRecorte;
        float4 _PuntosVer[16];
        float _NumPuntosVer, _RadioPuntoVer;
        struct Input { fixed4 color : COLOR; float3 worldPos; float4 screenPos; };

        float TapaA(float3 p, float3 objetivo, float radio)
        {
            float3 c = _WorldSpaceCameraPos, d = objetivo - c;
            float t = saturate(dot(p - c, d) / dot(d, d));
            if (t > 0.97) return 0;
            return 1 - smoothstep(radio * 0.75, radio, length(p - (c + d * t)));
        }
        float Tapa(float3 p, float4 j) { return j.w < 0.5 ? 0 : TapaA(p, j.xyz + float3(0, 0.9, 0), _RadioRecorte); }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.worldPos;
            float k = max(max(Tapa(p, _Recorte0), Tapa(p, _Recorte1)), max(Tapa(p, _Recorte2), Tapa(p, _Recorte3)));
            if (abs(p.x) < 14.6 && p.z < 9.6)
                for (int i = 0; i < 16; i++)
                    if (i < _NumPuntosVer) k = max(k, TapaA(p, _PuntosVer[i].xyz, _RadioPuntoVer));
            k *= saturate((p.y - 0.25) * 2);
            float2 px = IN.screenPos.xy / max(IN.screenPos.w, 1e-4) * _ScreenParams.xy;
            clip(frac(dot(floor(px), float2(0.5, 0.25)) + frac(floor(px.y) * 0.5) * 0.5) - k + 0.001);
            float sombra = 0.80 + 0.20 * smoothstep(0, 0.7, p.y);   // más oscuro cerca del suelo
            o.Albedo = IN.color.rgb * sombra;
            o.Emission = IN.color.rgb * _Emite;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
