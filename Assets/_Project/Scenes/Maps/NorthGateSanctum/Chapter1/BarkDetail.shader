Shader "Chapter1/Weathered bark"
{
    // The Tripo scan keeps its projected colour and normal, but a 43 m tall tree
    // stretches one 4k projection over the whole trunk, so the surface reads as
    // smooth clay. A tiled bark grain is multiplied over it to restore scale.
    Properties
    {
        _MainTex ("Projected colour", 2D) = "white" {}
        _BumpMap ("Projected normal", 2D) = "bump" {}
        _Detail ("Bark grain", 2D) = "white" {}
        _DetailN ("Bark grain normal", 2D) = "bump" {}
        _DetailScale ("Grain repeats", Float) = 3.2
        _GrainStrength ("Grain contrast", Range(0,1)) = 0.75
        _Color ("Tint", Color) = (1,1,1,1)
        _Wet ("Wetness", Range(0,1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _Detail, _DetailN;
        float _DetailScale, _GrainStrength, _Wet;
        fixed4 _Color;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 base = tex2D(_MainTex, IN.uv_MainTex).rgb;
            float2 detailUV = IN.uv_MainTex * _DetailScale;
            float3 grain = tex2D(_Detail, detailUV).rgb;
            float grainLum = dot(grain, float3(0.299, 0.587, 0.114));

            // Keep the scan's large tonal drift, add the fine bark relief.
            float relief = lerp(1.0, grainLum * 1.55 + 0.18, _GrainStrength);
            float3 albedo = base * relief * _Color.rgb;

            // Bark is never neutral: push damp crevices cool, lit ridges pale.
            albedo = lerp(albedo * float3(0.78, 0.86, 0.90), albedo * float3(1.04, 1.0, 0.94), saturate(grainLum));

            float3 detailNormal = UnpackNormal(tex2D(_DetailN, detailUV));
            o.Albedo = albedo;
            o.Normal = normalize(UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap)) + detailNormal * 0.85);
            // Crevices hold water; ridges dry out.
            o.Smoothness = saturate(lerp(0.18, 0.62, _Wet) + (1.0 - grainLum) * _Wet * 0.35);
            o.Metallic = 0.0;
            o.Occlusion = lerp(0.62, 1.0, grainLum);
        }
        ENDCG
    }
    Fallback "Standard"
}
