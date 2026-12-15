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
        _ColorTapa ("Color de la parte de arriba", Color) = (0.11,0.12,0.15,1)
        _ColorZocalo ("Color del zócalo", Color) = (0.30,0.31,0.34,1)
        _AltoZocalo ("Alto del zócalo", Float) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard approxview halfasview
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color, _ColorTapa, _ColorZocalo;
        float _AltoZocalo;
        half _Glossiness;
        float4 _Recorte0, _Recorte1, _Recorte2, _Recorte3;
        float _RadioRecorte;
        // estaciones que quedan detrás de una pared vista desde la cámara de arriba (las pasa RecortePared.cs)
        float4 _PuntosVer[16];
        float _NumPuntosVer, _RadioPuntoVer;

        struct Input { float2 uv_MainTex; float3 worldPos; float4 screenPos; float3 worldNormal; };

        // ¿Cuánto tapa el punto p a "objetivo"? 1 = justo en la línea cámara-objetivo
        float TapaA(float3 p, float3 objetivo, float radio)
        {
            float3 c = _WorldSpaceCameraPos;
            float3 d = objetivo - c;
            float t = saturate(dot(p - c, d) / dot(d, d));
            if (t > 0.97) return 0;                         // lo que está detrás del objetivo no se recorta
            float dist = length(p - (c + d * t));
            return 1 - smoothstep(radio * 0.75, radio, dist);
        }

        // ¿Cuánto tapa este punto al jugador?
        float Tapa(float3 p, float4 j)
        {
            if (j.w < 0.5) return 0;
            return TapaA(p, j.xyz + float3(0, 0.9, 0), _RadioRecorte);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float k = max(max(Tapa(IN.worldPos, _Recorte0), Tapa(IN.worldPos, _Recorte1)), max(Tapa(IN.worldPos, _Recorte2), Tapa(IN.worldPos, _Recorte3)));
            // (las paredes exteriores este, oeste y norte nunca quedan delante de nada: no se agujerean hacia el vacío)
            if (abs(IN.worldPos.x) < 14.6 && IN.worldPos.z < 9.6)
                for (int i = 0; i < 16; i++)
                    if (i < _NumPuntosVer) k = max(k, TapaA(IN.worldPos, _PuntosVer[i].xyz, _RadioPuntoVer));
            k *= saturate((IN.worldPos.y - 0.25) * 2);       // el zócalo se queda: se ve por dónde va la pared
            // borde tramado en vez de un corte seco
            float2 px = IN.screenPos.xy / max(IN.screenPos.w, 1e-4) * _ScreenParams.xy;
            float trama = frac(dot(floor(px), float2(0.5, 0.25)) + frac(floor(px.y) * 0.5) * 0.5);
            clip(trama - k + 0.001);
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            // desde arriba se ve el canto de las paredes: oscuro, así el plano de la planta se lee de un vistazo
            float arriba = smoothstep(0.6, 0.9, IN.worldNormal.y) * step(0.5, IN.worldPos.y);
            c.rgb = lerp(c.rgb, _ColorTapa.rgb, arriba);
            // zócalo: una franja más oscura abajo en las caras verticales (marca dónde acaba la pared y empieza el suelo)
            float vertical = 1 - abs(IN.worldNormal.y);
            c.rgb = lerp(c.rgb, _ColorZocalo.rgb, step(IN.worldPos.y, _AltoZocalo) * step(0.02, IN.worldPos.y) * vertical);
            o.Albedo = c.rgb;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
