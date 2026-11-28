// Translucent futuristic prism for obstacles. uv.y: 0 = base, 1 = top edge.
// Vertex alpha scales the face (top cap is dimmer than the sides).
Shader "GRAVITO/Hologram"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.2, 0.85, 1, 1)
        _Intensity ("Intensity", Float) = 1.1
        _BaseAlpha ("Base Alpha", Range(0, 1)) = 0.14
        _TopGlow ("Top Edge Glow", Float) = 0.6
        _FresnelPower ("Fresnel Power", Float) = 2.5
        _ScanDensity ("Scanline Density", Float) = 10
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+2" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color;
            float _Intensity;
            float _BaseAlpha;
            float _TopGlow;
            float _FresnelPower;
            float _ScanDensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 v : TEXCOORD1;
                float2 uv : TEXCOORD2;
                fixed4 color : COLOR;
            };

            v2f vert(appdata i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz;
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float ndv = abs(dot(normalize(i.n), normalize(i.v)));
                float fres = pow(1.0 - ndv, _FresnelPower);
                float top = smoothstep(0.75, 1.0, i.uv.y) * _TopGlow;
                float scan = 0.85 + 0.15 * sin((i.uv.y * _ScanDensity - _Time.y * 0.6) * 6.2831);
                float a = saturate((_BaseAlpha + fres * 0.45 + top * 0.5) * scan) * i.color.a;
                float3 col = _Color.rgb * _Intensity * (0.7 + fres + top);
                return float4(col, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
