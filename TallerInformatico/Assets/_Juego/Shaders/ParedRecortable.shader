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
        [Header(Diseno de las paredes)]
        _Diseno ("Aplicar el diseño (1) o dejar el color del modelo (0)", Float) = 0
        _Estuco ("Estuco (en coordenadas del mundo)", 2D) = "white" {}
        _MetrosEstuco ("Metros por repetición del estuco", Float) = 2.5
        _ColorAlto ("Pared, parte de arriba", Color) = (0.93,0.91,0.87,1)
        _AltoFriso ("Alto del friso de color", Float) = 1.1
        _Peligro ("Franjas de peligro (muelle)", 2D) = "black" {}
        // salas: xy = esquina mínima (x, z), zw = esquina máxima. Fuera de todas, _ColorFriso
        _ColorFriso ("Friso fuera de las salas", Color) = (0.36,0.42,0.52,1)
        _Sala0 ("Taller", Vector) = (-15.5,-0.2,-4.2,10.5)
        _Friso0 ("Friso taller", Color) = (0.76,0.40,0.26,1)
        _Sala1 ("Almacén", Vector) = (-15.5,-10.5,-4.2,-0.2)
        _Friso1 ("Friso almacén", Color) = (0.86,0.64,0.20,1)
        _Sala2 ("Servidores", Vector) = (4.2,-10.5,15.5,10.5)
        _Friso2 ("Friso servidores", Color) = (0.13,0.33,0.45,1)
        _Sala3 ("Laboratorio", Vector) = (-4.2,3.0,4.2,10.5)
        _Friso3 ("Friso laboratorio", Color) = (0.38,0.58,0.46,1)
        _Sala4 ("Muelle (con franjas)", Vector) = (-4.2,-10.5,4.2,-2.3)
        _Friso4 ("Friso muelle", Color) = (0.42,0.43,0.46,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard approxview halfasview
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color, _ColorTapa, _ColorZocalo;
        float _AltoZocalo, _MetrosEstuco, _AltoFriso, _Diseno;
        sampler2D _Estuco, _Peligro;
        fixed4 _ColorAlto, _ColorFriso, _Friso0, _Friso1, _Friso2, _Friso3, _Friso4;
        float4 _Sala0, _Sala1, _Sala2, _Sala3, _Sala4;

        float Dentro(float2 p, float4 r) { return step(r.x, p.x) * step(p.x, r.z) * step(r.y, p.y) * step(p.y, r.w); }

        // la sala a la que da esta cara (se mira un poco por delante de la pared, hacia donde apunta)
        fixed3 ColorSala(float2 p, out float muelle)
        {
            fixed3 c = _ColorFriso.rgb;
            c = lerp(c, _Friso0.rgb, Dentro(p, _Sala0));
            c = lerp(c, _Friso1.rgb, Dentro(p, _Sala1));
            c = lerp(c, _Friso2.rgb, Dentro(p, _Sala2));
            c = lerp(c, _Friso3.rgb, Dentro(p, _Sala3));
            muelle = Dentro(p, _Sala4);
            c = lerp(c, _Friso4.rgb, muelle);
            return c;
        }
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
            // --- diseño: estuco en coordenadas del mundo (no depende de los UV del modelo) ---
            float3 n = normalize(IN.worldNormal);
            float3 w = IN.worldPos / _MetrosEstuco;
            float3 pesos = pow(abs(n), 4); pesos /= dot(pesos, 1);
            half estuco = tex2D(_Estuco, w.zy).r * pesos.x + tex2D(_Estuco, w.xy).r * pesos.z + tex2D(_Estuco, w.xz).r * pesos.y;
            float muelle;
            fixed3 sala = ColorSala(IN.worldPos.xz + n.xz * 0.35, muelle);
            float y = IN.worldPos.y;
            float friso = step(y, _AltoFriso);
            fixed3 pared = lerp(_ColorAlto.rgb, sala, friso);
            // remate del friso: un listón más oscuro de 5 cm y una línea clara encima
            pared = lerp(pared, sala * 0.55, step(_AltoFriso - 0.05, y) * friso);
            pared = lerp(pared, _ColorAlto.rgb * 1.04, step(_AltoFriso, y) * step(y, _AltoFriso + 0.015));
            // muelle: franjas de peligro amarillas y negras en la parte baja
            float2 uvP = float2((IN.worldPos.x + IN.worldPos.z) * 0.9, y * 0.9);
            fixed3 franja = tex2D(_Peligro, uvP).rgb;
            pared = lerp(pared, franja, muelle * step(_AltoZocalo, y) * step(y, 0.55));
            // un poco más oscuro junto al suelo y bajo el remate: la pared deja de ser un plano de un solo color
            pared *= (0.80 + 0.20 * smoothstep(0, 0.7, y)) * (1 - 0.14 * smoothstep(2.2, 2.9, y));
            c.rgb *= lerp((fixed3)1, pared * (0.88 + 0.12 * estuco / 0.92), _Diseno);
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
