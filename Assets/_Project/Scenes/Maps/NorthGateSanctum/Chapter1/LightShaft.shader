Shader "Chapter1/Light Shaft"
{
    Properties
    {
        _Color ("Colour", Color) = (1.0, 0.92, 0.78, 1)
        _Intensity ("Intensity", Float) = 0.55
        _Softness ("Edge softness", Float) = 2.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            fixed4 _Color;
            float _Intensity;
            float _Softness;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float across = 1.0 - abs(i.uv.x * 2.0 - 1.0);
                float core = pow(saturate(across), _Softness);
                float along = lerp(0.25, 1.0, saturate(i.uv.y));
                return fixed4(_Color.rgb * core * along * _Intensity, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
