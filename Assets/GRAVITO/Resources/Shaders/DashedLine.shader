// Dashed additive line for LineRenderer (textureMode = Stretch, uv.x = 0..1 along the line).
// _DashCount is set from script as length / dashLength so dashes keep a constant world size.
Shader "GRAVITO/DashedLine"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.6, 1, 1, 1)
        _Intensity ("Intensity", Float) = 1
        _DashCount ("Dash Count", Float) = 20
        _Duty ("Dash Duty (0..1)", Range(0.05, 0.95)) = 0.5
        _Scroll ("Scroll Speed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+8" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Color;
            float _Intensity;
            float _DashCount;
            float _Duty;
            float _Scroll;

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
                float t = i.uv.x * _DashCount - _Time.y * _Scroll;
                float f = frac(t);
                float w = max(fwidth(t), 1e-4);
                float dash = saturate((_Duty - f) / w) * saturate(f / w + 0.5);
                // Round-ish cross section.
                float across = 1.0 - abs(i.uv.y - 0.5) * 2.0;
                float a = dash * saturate(across * 2.0) * i.color.a * _Color.a;
                return float4(_Color.rgb * i.color.rgb * _Intensity, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
