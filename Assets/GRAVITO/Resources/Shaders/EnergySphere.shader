// Emissive energy orb: bright core facing the camera, strong fresnel rim. HDR output for bloom.
Shader "GRAVITO/EnergySphere"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color", Color) = (1, 1, 1, 1)
        [HDR] _RimColor ("Rim Color", Color) = (0.2, 1, 1, 1)
        _CoreIntensity ("Core Intensity", Float) = 1.4
        _RimIntensity ("Rim Intensity", Float) = 2.6
        _RimPower ("Rim Power", Float) = 2.2
        _Pulse ("Pulse Amount", Float) = 0
        _PulseSpeed ("Pulse Speed", Float) = 3
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" }
        Pass
        {
            ZWrite On
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _CoreColor;
            float4 _RimColor;
            float _CoreIntensity;
            float _RimIntensity;
            float _RimPower;
            float _Pulse;
            float _PulseSpeed;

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
            };

            v2f vert(appdata i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                float3 wp = mul(unity_ObjectToWorld, i.vertex).xyz;
                o.v = _WorldSpaceCameraPos - wp;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float ndv = saturate(dot(normalize(i.n), normalize(i.v)));
                float rim = pow(1.0 - ndv, _RimPower);
                float pulse = 1.0 + _Pulse * sin(_Time.y * _PulseSpeed) * 0.2;
                float3 col = _CoreColor.rgb * _CoreIntensity * (ndv * ndv) + _RimColor.rgb * _RimIntensity * rim;
                return float4(col * pulse, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
