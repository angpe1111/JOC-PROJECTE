// Intro del estudio: textura por color, siempre por encima de todo.
Shader "Taller/Intro"
{
    Properties { _MainTex ("Textura", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Lighting Off Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct entra { float4 v : POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; };
            struct sale { float4 p : SV_POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; };
            sale vert (entra i) { sale o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; o.c = i.c; return o; }
            fixed4 frag (sale i) : SV_Target { return tex2D(_MainTex, i.uv) * i.c; }
            ENDCG
        }
    }
}
