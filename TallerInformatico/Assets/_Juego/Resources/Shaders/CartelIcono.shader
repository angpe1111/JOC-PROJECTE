// Cartel redondo sin letras: disco oscuro, aro que se llena o se vacía (entero o en trozos) y, en el centro,
// la foto de una pieza o un dibujo blanco teñido. Se ve a través de las cosas, como hacían los textos de estado.
Shader "Taller/CartelIcono"
{
    Properties
    {
        _MainTex ("Foto o dibujo", 2D) = "black" {}
        _Fondo ("Fondo", Color) = (0.055, 0.125, 0.16, 1)
        _Aro ("Aro", Color) = (0.95, 0.69, 0.2, 1)
        _Tinte ("Color del dibujo (o luz de la foto)", Color) = (1, 1, 1, 1)
        _Datos ("Relleno, trozos, es foto, tamaño del dibujo", Vector) = (1, 0, 0, 0.55)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Se ve a través", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent+60" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Lighting Off Cull Off ZWrite Off ZTest [_ZTest]
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Fondo, _Aro, _Tinte; float4 _Datos;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.p = v.texcoord.xy * 2 - 1; return o; }

            #define FUERA 0.93
            #define DENTRO 0.785
            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.p;
                float d = length(p), aa = max(length(ddx(p)), length(ddy(p))) + 1e-4;
                float cuerpo = saturate((FUERA - d) / aa + 0.5), cara = saturate((DENTRO - d) / aa + 0.5);

                // aro: empieza arriba y va hacia la derecha
                float ang = frac(atan2(p.x, p.y) / 6.2831853 + 1), paso = aa / (6.2831853 * max(d, 0.1)), lleno;
                if (_Datos.y > 0.5)
                {
                    float s = ang * _Datos.y, f = frac(s), junta = min(f, 1 - f) / _Datos.y;
                    lleno = (floor(s) + 0.5) / _Datos.y < _Datos.x ? 1 : 0;
                    lleno *= saturate((junta - 0.009) / paso + 0.5);
                }
                else lleno = _Datos.x > 0.999 ? 1 : saturate((_Datos.x - ang) / paso + 0.5) * saturate(ang / paso + 0.5);
                fixed3 c = lerp(lerp(_Fondo.rgb, _Aro.rgb, 0.2), _Aro.rgb, lleno);

                // cara: un poco más clara arriba, con un filo oscuro junto al aro
                fixed3 fondo = _Fondo.rgb * (1.12 + 0.32 * p.y) * lerp(0.55, 1, saturate((DENTRO - d) / 0.07));
                float2 uv = p / _Datos.w * 0.5 + 0.5;
                fixed4 t = tex2D(_MainTex, uv);
                t *= step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                fixed3 foto = fondo * (1 - t.a) + t.rgb * _Tinte.rgb;   // el borde de la foto ya viene mezclado con negro
                fixed3 dibujo = lerp(fondo, _Tinte.rgb, t.a);
                c = lerp(c, _Datos.z > 0.5 ? foto : dibujo, cara);

                float sombra = 0.5 * saturate((1 - d) / (1 - FUERA));
                fixed4 r; r.rgb = c * cuerpo; r.a = lerp(sombra, 1, cuerpo);
                r.rgb = lerp(fixed3(0, 0, 0), c, cuerpo);
                return r;
            }
            ENDCG
        }
    }
}
