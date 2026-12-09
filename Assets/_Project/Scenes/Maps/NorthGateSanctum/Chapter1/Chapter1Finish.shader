Shader "Hidden/Chapter1/Night forest finish"
{
    // Value structure for the night forest: near ground stays almost black,
    // the mist takes over with distance, and only the far light core is bright.
    Properties
    {
        _MainTex ("Scene", 2D) = "white" {}
        _MistColour ("Mist colour", Color) = (0.13, 0.30, 0.42, 1)
        _MistDensity ("Mist density per metre", Float) = 0.0165
        _MistReach ("Fog wall distance", Float) = 74
        _Vignette ("Vignette", Range(0,1)) = 0.62
        _Contrast ("Contrast", Float) = 1.10
        _Lift ("Shadow lift", Float) = 0.008
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _CameraDepthNormalsTexture;
            float4 _MainTex_TexelSize;
            float4 _MistColour;
            float _MistDensity, _MistReach, _Vignette, _Contrast, _Lift;

            float4 frag (v2f_img i) : SV_Target
            {
                float3 rgb = tex2D(_MainTex, i.uv).rgb;
                float2 uv = i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
                #endif

                float depth; float3 normal;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uv), depth, normal);
                float dist = depth * _ProjectionParams.z;

                // Two layers: a thin haze that only touches the far half of the
                // frame, and the wall of mist that closes the view at the ruin.
                float haze = 1 - exp(-max(0.0, dist - 6.0) * _MistDensity);
                float wall = 1 - exp(-max(0.0, dist - _MistReach) * 0.055);
                float mist = saturate(haze * 0.72 + wall);

                // Mist brightens toward the far light core, never toward the camera.
                float core = saturate((dist - 12.0) / _MistReach);
                float3 mistColour = _MistColour.rgb * (0.72 + 0.55 * core);
                rgb = lerp(rgb, mistColour, mist * 0.86);

                // Grade: cool the shade, keep the lit stone close to neutral.
                float lum = dot(rgb, float3(0.299, 0.587, 0.114));
                rgb = lerp(rgb * float3(0.74, 0.94, 1.10), rgb * float3(1.02, 1.00, 0.97), saturate(lum * 1.9));

                rgb = (rgb - 0.16) * _Contrast + 0.16;
                rgb = max(rgb, 0.0) + _Lift;

                // Vignette: the frame edges fall away like a wide lens at night.
                float2 v = i.uv - 0.5;
                float r = saturate(length(v * float2(1.0, 0.86)) * 1.62);
                float vig = 1.0 - _Vignette * smoothstep(0.42, 1.0, r);
                rgb *= vig;

                return float4(rgb, 1);
            }
            ENDCG
        }
    }
}
