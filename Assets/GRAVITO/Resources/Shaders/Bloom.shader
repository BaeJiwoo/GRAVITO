// Dual-filter bloom for the Built-in pipeline (driven by BloomEffect.OnRenderImage).
// Pass 0 prefilter (threshold + soft knee), 1 downsample, 2 upsample (additive), 3 combine.
Shader "Hidden/GRAVITO/Bloom"
{
    Properties
    {
        _MainTex ("Source", 2D) = "black" {}
        _BloomTex ("Bloom", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float4 _Filter;      // x threshold, y threshold - knee, z 2 * knee, w 0.25 / (knee + 1e-5)
    float _Intensity;

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
        float2 uvBloom : TEXCOORD1;
    };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        o.uvBloom = v.texcoord;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0)
        {
            o.uvBloom.y = 1.0 - o.uvBloom.y;
        }
        #endif
        return o;
    }

    half3 Box(float2 uv, float delta)
    {
        float4 o = _MainTex_TexelSize.xyxy * float2(-delta, delta).xxyy;
        half3 s = tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb +
                  tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb;
        return s * 0.25;
    }

    half3 Prefilter(half3 c)
    {
        half brightness = max(c.r, max(c.g, c.b));
        half soft = brightness - _Filter.y;
        soft = clamp(soft, 0, _Filter.z);
        soft = soft * soft * _Filter.w;
        half contribution = max(soft, brightness - _Filter.x) / max(brightness, 1e-5);
        return c * contribution;
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZTest Always
        ZWrite Off

        Pass // 0 prefilter
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target
            {
                half3 c = Prefilter(Box(i.uv, 1.0));
                // Clamp fireflies so a single hot pixel cannot flood the screen.
                c = min(c, 8.0);
                return half4(c, 1);
            }
            ENDCG
        }

        Pass // 1 downsample
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target
            {
                return half4(Box(i.uv, 1.0), 1);
            }
            ENDCG
        }

        Pass // 2 upsample (additive)
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target
            {
                return half4(Box(i.uv, 0.5), 1);
            }
            ENDCG
        }

        Pass // 3 combine
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                c.rgb += tex2D(_BloomTex, i.uvBloom).rgb * _Intensity;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
