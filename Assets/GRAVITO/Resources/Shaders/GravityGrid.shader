// Glowing wireframe grid for the deformed gravity-field mesh.
// Vertex UV = undeformed world XY (grid lines stay evenly spaced in plane space).
// Vertex color: r = deformation intensity (0..1), g = hill (anti-gravity) share (0..1).
Shader "GRAVITO/GravityGrid"
{
    Properties
    {
        [HDR] _Color ("Line Color", Color) = (0.15, 0.95, 1.0, 1)
        [HDR] _HillColor ("Hill Line Color", Color) = (0.75, 0.45, 1.0, 1)
        _Spacing ("Grid Spacing (world)", Float) = 0.5
        _LineWidth ("Line Width (px)", Float) = 1.3
        _BaseIntensity ("Base Intensity", Float) = 0.55
        _DeformBoost ("Deform Brightness Boost", Float) = 2.4
        _FillAlpha ("Base Fill", Float) = 0.015
        _FillGlow ("Deform Fill Glow", Float) = 0.22
        _FadeStart ("Distance Fade Start", Float) = 14
        _FadeEnd ("Distance Fade End", Float) = 46
        _EdgeRect ("Mesh Edge Rect (xmin,ymin,xmax,ymax)", Vector) = (-20, -20, 20, 40)
        _EdgeSoft ("Edge Softness (world)", Float) = 4
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            float4 _HillColor;
            float _Spacing;
            float _LineWidth;
            float _BaseIntensity;
            float _DeformBoost;
            float _FillAlpha;
            float _FillGlow;
            float _FadeStart;
            float _FadeEnd;
            float4 _EdgeRect;
            float _EdgeSoft;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 plane : TEXCOORD0;
                float viewDist : TEXCOORD1;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDist = distance(wp, _WorldSpaceCameraPos);
                o.plane = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 coord = i.plane / _Spacing;
                float2 fw = max(fwidth(coord), 1e-4);
                float2 g = abs(frac(coord - 0.5) - 0.5) / fw;
                float l = min(g.x, g.y);
                float lineA = saturate(_LineWidth * 0.5 - l + 0.5);

                // Far away the cells shrink below a few pixels: fade lines to avoid moire.
                float density = max(fw.x, fw.y);
                lineA *= saturate(1.4 - density * 2.2);

                float deform = i.color.r;
                float hill = i.color.g;

                float3 col = lerp(_Color.rgb, _HillColor.rgb, saturate(hill * 1.6));
                float brightness = _BaseIntensity + deform * _DeformBoost;

                float fade = 1.0 - saturate((i.viewDist - _FadeStart) / max(_FadeEnd - _FadeStart, 0.01));
                fade *= fade;
                float2 e = min(i.plane - _EdgeRect.xy, _EdgeRect.zw - i.plane);
                float edge = saturate(min(e.x, e.y) / max(_EdgeSoft, 0.01));

                float coverage = lineA * brightness + _FillAlpha + deform * deform * _FillGlow;
                float a = saturate(coverage) * fade * edge;
                // HDR: deformed lines exceed 1.0 so bloom picks them up; flat grid stays below threshold.
                return float4(col * max(brightness, 1.0), a);
            }
            ENDCG
        }
    }
    Fallback Off
}
