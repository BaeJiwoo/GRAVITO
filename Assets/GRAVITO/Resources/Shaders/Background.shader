// Full-screen background: deep navy gradient with a faint blue nebula toward the far (top) side
// and sparse stars. Drawn first (Queue Background) from a clip-space quad.
Shader "GRAVITO/Background"
{
    Properties
    {
        _BottomColor ("Bottom", Color) = (0.005, 0.008, 0.02, 1)
        _TopColor ("Top", Color) = (0.015, 0.035, 0.08, 1)
        _NebulaColor ("Nebula", Color) = (0.06, 0.16, 0.32, 1)
        _NebulaAmount ("Nebula Amount", Float) = 0.8
        _StarAmount ("Star Amount", Float) = 0.6
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _BottomColor;
            float4 _TopColor;
            float4 _NebulaColor;
            float _NebulaAmount;
            float _StarAmount;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                // Mesh vertices are already in clip space (-1..1).
                o.pos = float4(v.vertex.xy, 0.5, 1.0);
                o.pos.y *= _ProjectionParams.x; // flip when rendering into a flipped target
                o.uv = v.vertex.xy * 0.5 + 0.5;
                return o;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += a * noise(p);
                    p *= 2.03;
                    a *= 0.5;
                }
                return v;
            }

            float4 frag(v2f i) : SV_Target
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = float2(i.uv.x * aspect, i.uv.y);

                float3 col = lerp(_BottomColor.rgb, _TopColor.rgb, smoothstep(0.0, 1.0, i.uv.y));

                float n = fbm(p * 2.6 + float2(_Time.y * 0.004, 0.0));
                float n2 = fbm(p * 5.3 - float2(0.0, _Time.y * 0.003));
                float neb = saturate(n * 0.7 + n2 * 0.5 - 0.45) * smoothstep(0.3, 1.0, i.uv.y);
                col += _NebulaColor.rgb * neb * _NebulaAmount;

                // Sparse round stars: one candidate per cell, drawn as a soft dot at a random offset.
                float2 sp = p * 70.0;
                float2 cell = floor(sp);
                float2 f = frac(sp) - 0.5;
                float h = hash(cell);
                float2 offset = (float2(hash(cell + 3.1), hash(cell + 9.7)) - 0.5) * 0.6;
                float d = length(f - offset);
                float size = 0.04 + 0.05 * hash(cell + 5.3);
                float dotMask = saturate(1.0 - d / size);
                float star = step(0.985, h) * dotMask * dotMask * smoothstep(0.2, 0.9, i.uv.y);
                float tw = 0.65 + 0.35 * sin(_Time.y * 1.7 + hash(cell + 7.0) * 30.0);
                col += star * tw * 0.55 * _StarAmount * float3(0.8, 0.9, 1.0);

                return float4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
