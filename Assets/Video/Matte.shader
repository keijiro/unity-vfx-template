Shader "Hidden/Video/Matte"
{
    Properties
    {
        _MainTex("Video with Matte", 2D) = "black" {}
    }

HLSLINCLUDE

#include "UnityCG.cginc"

sampler2D _MainTex;

float4 Frag(v2f_img input) : SV_Target
{
    float4 frame = tex2D(_MainTex, input.uv);
    float luminance = dot(frame.rgb, float3(0.2126, 0.7152, 0.0722));
    float3 background = luminance * 0.2;
    return float4(lerp(background, frame.rgb, frame.a), 1);
}

ENDHLSL

    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
