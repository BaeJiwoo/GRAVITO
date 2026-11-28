// Procedural planet / moon / asteroid surface: noisy bands, light from the nearest star,
// atmosphere rim. Unlit pipeline-agnostic pass (works in Built-in and URP).
Shader "GRAVITO/Planet"
{
    Properties
    {
        _ColorA ("Color A", Color) = (0.15, 0.35, 0.8, 1)
        _ColorB ("Color B", Color) = (0.3, 0.75, 0.6, 1)
        [HDR] _AtmoColor ("Atmosphere", Color) = (0.4, 0.8, 1.6, 1)
        _LightDir ("Light Direction (world, toward light)", Vector) = (-0.4, 0.5, -0.75, 0)
        _BandScale ("Band Scale", Float) = 6
        _NoiseScale ("Noise Scale", Float) = 3
        _Seed ("Seed", Float) = 0
        _Ambient ("Ambient", Range(0, 1)) = 0.18
        _RimPower ("Rim Power", Float) = 3
        _Emission ("Self Glow", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            ZWrite On
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _ColorA;
            float4 _ColorB;
            float4 _AtmoColor;
            float4 _LightDir;
            float _BandScale;
            float _NoiseScale;
            float _Seed;
            float _Ambient;
            float _RimPower;
            float _Emission;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 v : TEXCOORD1;
                float3 obj : TEXCOORD2;
            };

            float hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise3(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash3(i + float3(0, 0, 0)), hash3(i + float3(1, 0, 0)), f.x),
                                 lerp(hash3(i + float3(0, 1, 0)), hash3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash3(i + float3(0, 0, 1)), hash3(i + float3(1, 0, 1)), f.x),
                                 lerp(hash3(i + float3(0, 1, 1)), hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            v2f vert(appdata i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz;
                o.obj = i.vertex.xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 v = normalize(i.v);
                float3 l = normalize(_LightDir.xyz);

                float3 p = i.obj * 2.0 + _Seed;
                float nz = noise3(p * _NoiseScale) * 0.6 + noise3(p * _NoiseScale * 2.3) * 0.4;
                float bands = 0.5 + 0.5 * sin(i.obj.y * _BandScale * 6.2831 + nz * 4.0);
                float3 albedo = lerp(_ColorA.rgb, _ColorB.rgb, saturate(bands * 0.7 + nz * 0.5 - 0.1));

                float diff = saturate(dot(n, l));
                float wrap = saturate((dot(n, l) + 0.25) / 1.25);
                float rim = pow(1.0 - saturate(dot(n, v)), _RimPower);

                float3 col = albedo * (_Ambient + wrap * 0.9 + diff * 0.25);
                col += _AtmoColor.rgb * rim * (0.35 + 0.65 * wrap);
                col += albedo * _Emission;
                return float4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
