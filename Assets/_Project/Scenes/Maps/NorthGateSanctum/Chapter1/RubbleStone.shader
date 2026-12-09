Shader "Chapter1/Rubble stone"
{
    // Drystone for the Chapter 1 hut. The mesh is packed from individual stones
    // that each carry their own patch of the scanned albedo in UV0; the cavity
    // occlusion and the per-stone tone arrive in UV1, packed by
    // work/tools/build_hut.py. UV was chosen over vertex colour because colour
    // attributes are gamma-converted on import and these two numbers have to
    // survive exactly as they were computed.
    //
    // The joints read as recesses because they *are* recesses - there are no
    // drawn mortar lines, which is what the previous "Masonry detail" shader
    // could not avoid.
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BumpScale ("Normal strength", Range(0,3)) = 1.1
        _Wet ("Damp sheen", Range(0,1)) = 0.2
        _Rough ("Roughness floor", Range(0,1)) = 0.84
        _AO ("Occlusion from UV1.x", Range(0,1)) = 0.9
        _Tone ("Per-stone tone from UV1.y", Range(0,2)) = 1.0
        _Moss ("Moss tint", Color) = (0.30, 0.36, 0.26, 1)
        _MossAmount ("Moss amount", Range(0,1)) = 0.14
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color, _Moss;
        float _BumpScale, _Wet, _Rough, _AO, _Tone, _MossAmount;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float2 uv2_MainTex;      // TEXCOORD1: x = occlusion, y = stone tone
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            float ao = lerp(1.0, saturate(IN.uv2_MainTex.x), _AO);
            float tone = lerp(1.0, IN.uv2_MainTex.y, _Tone);

            // damp and moss collect low down and on surfaces facing up; both are
            // driven by world space so every stone agrees with its neighbours
            float3 wn = WorldNormalVector(IN, float3(0, 0, 1));
            float up = saturate(wn.y);
            float low = saturate(1.0 - IN.worldPos.y * 0.55);
            float moss = _MossAmount * up * low * (1.0 - ao) * 2.2;

            float3 albedo = tex.rgb * _Color.rgb * ao * tone;
            albedo = lerp(albedo, _Moss.rgb * tex.rgb * ao * tone, saturate(moss));

            o.Albedo = albedo;
            float3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            n.xy *= _BumpScale;
            o.Normal = normalize(n);
            o.Metallic = 0.0;
            o.Smoothness = lerp(1.0 - _Rough, 0.33, _Wet * ao * (0.55 + 0.45 * low));
            o.Occlusion = lerp(1.0, ao, 0.7);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
