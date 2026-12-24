// Accesorios de la tienda (Resources/Cosmeticos/Accesorios.fbx): un solo material para todos.
// El color va en los vértices y lo demás en las UV: (metal, brillo), (luz propia, tinte: 0,5 = color del jugador, 1 = luces que van cambiando), (cuánto vuela, -).
Shader "Taller/Accesorio"
{
    Properties
    {
        _ColorJugador ("Color del jugador", Color) = (1,0.5,0,1)
        _Empuje ("Marcha (0 quieto, 1 corriendo)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.0
        fixed4 _ColorJugador;
        float _Empuje;

        struct Input { float4 color : COLOR; float4 datos; float3 sitio; };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.datos = float4(v.texcoord.xy, v.texcoord1.xy); o.sitio = v.vertex.xyz;
            float f = v.texcoord2.x;      // la capa: con los ejes de la malla, Y es hacia atrás y Z hacia arriba
            if (f > 0.001)
            {
                float t = _Time.y, z = v.vertex.z, x = v.vertex.x;
                v.vertex.y += f * (_Empuje * 0.42 + (0.012 + 0.035 * _Empuje) * sin(t * (2.1 + 6 * _Empuje) + z * 9 + x * 4) + 0.010 * sin(t * 3.3 + x * 17));
                v.vertex.z += f * _Empuje * 0.17;
                v.vertex.x += f * (0.010 + 0.012 * _Empuje) * sin(t * 1.7 + z * 6);
            }
        }

        float3 Tono(float h) { return saturate(abs(frac(h + float3(0, 2.0 / 3, 1.0 / 3)) * 6 - 3) - 1); }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 c = IN.color.rgb; float tinte = IN.datos.w;
            if (tinte > 0.75) c *= lerp(0.18, 1, Tono(_Time.y * 0.16 + IN.sitio.z * 0.9 + IN.sitio.x * 0.7));
            else if (tinte > 0.25) c *= _ColorJugador.rgb;
            o.Albedo = c; o.Metallic = IN.datos.x; o.Smoothness = IN.datos.y; o.Emission = c * IN.datos.z; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
