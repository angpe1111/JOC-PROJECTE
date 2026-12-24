// Color de cada jugador.
// Es el material normal del personaje (textura + color) con dos añadidos:
//  1) Cambia la ropa por el color elegido. O se tiñe todo el material (_Todo = 1, p. ej. la sudadera de Poxe)
//     o solo los píxeles de un tono concreto (_TonoClave, p. ej. la camiseta verde oliva de Albert).
//     Se conserva la luz y la sombra de la tela: solo cambian el tono y la saturación.
//     Lo que en la textura tiene el alfa a 0 (los estampados) se queda como está.
//  2) Un borde de luz del color del jugador (efecto "fresnel"), para reconocerlo de lejos y desde arriba.
Shader "Taller/ColorJugador"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Textura", 2D) = "white" {}
        _Glossiness ("Suavidad", Range(0,1)) = 0.3
        _Metallic ("Metálico", Range(0,1)) = 0
        _ColorJugador ("Color del jugador", Color) = (1,0.5,0,1)
        _Todo ("Teñir todo el material", Range(0,1)) = 0
        _TonoClave ("Tono que se cambia (0-1)", Range(0,1)) = 0.19
        _Rango ("Margen de tono", Range(0.01,0.5)) = 0.07
        _Fuerza ("Fuerza del tinte", Range(0,1)) = 1
        _Borde ("Brillo del borde", Range(0,2)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _ColorJugador;
        half _Glossiness, _Metallic, _Todo, _TonoClave, _Rango, _Fuerza, _Borde;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
        };

        // RGB <-> HSV (tono, saturación, brillo), todo entre 0 y 1
        float3 RgbAHsv(float3 c)
        {
            float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
            float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
            float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
            float d = q.x - min(q.w, q.y);
            float e = 1.0e-10;
            return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
        }

        float3 HsvARgb(float3 c)
        {
            float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
            float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
            return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float3 hsv = RgbAHsv(c.rgb);

            // ¿este píxel es de la ropa? (tono cerca del tono clave y con algo de color, no gris)
            float d = abs(hsv.x - _TonoClave);
            d = min(d, 1.0 - d);   // el tono da la vuelta (0 y 1 son el mismo rojo)
            float esRopa = (1.0 - smoothstep(_Rango * 0.6, _Rango, d)) * smoothstep(0.12, 0.25, hsv.y);
            float mascara = max(_Todo, esRopa) * _Fuerza * c.a;   // el estampado de la camiseta (transparente en la textura) no se tiñe

            // el color del jugador, con la luz y la sombra de la tela original
            float3 j = RgbAHsv(_ColorJugador.rgb);
            float3 tenido = HsvARgb(float3(j.x, j.y, saturate(hsv.z * (0.55 + j.z * 0.6))));
            c.rgb = lerp(c.rgb, tenido, mascara);

            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;

            // borde de luz: más fuerte donde la superficie se ve de lado
            float borde = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3.0);
            o.Emission = _ColorJugador.rgb * borde * _Borde;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
