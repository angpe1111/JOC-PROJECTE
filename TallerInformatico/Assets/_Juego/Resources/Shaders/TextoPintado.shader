// Letra 3D pintada sobre una superficie: a diferencia de la de Unity, no se ve a través de lo que tenga delante.
Shader "Taller/TextoPintado"
{
    Properties { _MainTex ("Letra", 2D) = "white" {} _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Lighting Off Cull Back ZWrite Off ZTest LEqual Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.col = v.color * _Color; return o; }
            fixed4 frag (v2f i) : SV_Target { fixed4 c = i.col; c.a *= tex2D(_MainTex, i.uv).a; return c; }
            ENDCG
        }
    }
}
