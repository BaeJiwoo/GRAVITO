// Soft radial glow on a quad (UV 0..1). Used for ball shadows and source halos.
Shader "GRAVITO/AdditiveRadial"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.2, 1, 1, 1)
        _Intensity ("Intensity", Float) = 1
        _Falloff ("Falloff", Float) = 2
        _Ring ("Ring Amount (0 = disc)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color;
            float _Intensity;
            float _Falloff;
            float _Ring;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2.0;
                float disc = pow(saturate(1.0 - d), _Falloff);
                float ring = pow(saturate(1.0 - abs(d - 0.8) * 6.0), 2.0);
                float a = lerp(disc, ring + disc * 0.3, _Ring);
                return float4(_Color.rgb * _Intensity * a * i.color.rgb * i.color.a, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
