Shader "Hidden/ItemIcon/AlphaComposite"
{
    Properties
    {
        _MainTex ("Black Background", 2D) = "black" {}
        _WhiteTex ("White Background", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _WhiteTex;

            fixed4 frag (v2f_img i) : SV_Target
            {
                float3 black = tex2D(_MainTex, i.uv).rgb;
                float3 white = tex2D(_WhiteTex, i.uv).rgb;

                float alpha = saturate(1.0 - dot(white - black, float3(1.0 / 3.0, 1.0 / 3.0, 1.0 / 3.0)));
                float3 rgb = black / max(alpha, 0.0001);

                return float4(rgb, alpha);
            }
            ENDCG
        }
    }

    Fallback Off
}
