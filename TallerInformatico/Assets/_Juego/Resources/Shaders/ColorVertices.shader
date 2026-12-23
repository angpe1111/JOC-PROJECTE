// Material normal que toma el color de los vértices del modelo: con uno solo se pintan todos los equipos de la sala.
Shader "Taller/ColorVertices"
{
    Properties { _Glossiness ("Suavidad", Range(0,1)) = 0.4  _Metallic ("Metálico", Range(0,1)) = 0.08 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        half _Glossiness, _Metallic;
        struct Input { fixed4 color : COLOR; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo = IN.color.rgb; o.Metallic = _Metallic; o.Smoothness = _Glossiness; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
