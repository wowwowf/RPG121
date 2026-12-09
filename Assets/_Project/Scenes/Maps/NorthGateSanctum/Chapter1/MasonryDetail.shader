Shader "Chapter1/Masonry detail"
{
    // Coursed stone for the ruin: adds mortar joints and block joints on top of the
    // scanned albedo, so the walls read as laid blocks instead of rounded cobbles.
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Course ("Course height (m)", Float) = 0.34
        _Block ("Block length (m)", Float) = 0.72
        _Joint ("Joint width", Range(0.005,0.12)) = 0.035
        _JointDark ("Joint darkening", Range(0,1)) = 0.55
        _Wet ("Damp sheen", Range(0,1)) = 0.25
        _Rough ("Roughness floor", Range(0,1)) = 0.82
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        float _Course, _Block, _Joint, _JointDark, _Wet, _Rough;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        float hash11(float n) { return frac(sin(n * 127.1) * 43758.5453); }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            float3 wn = WorldNormalVector(IN, float3(0,0,1));

            // pick the horizontal axis facing the camera so joints run on both wall faces
            float along = abs(wn.x) > abs(wn.z) ? IN.worldPos.z : IN.worldPos.x;

            float course = IN.worldPos.y / max(0.02, _Course);
            float bed = frac(course);
            float bedJoint = smoothstep(0.0, _Joint, bed) * smoothstep(0.0, _Joint, 1.0 - bed);

            // stagger every course by a fraction of a block, deterministic per course
            float row = floor(course);
            float shift = hash11(row + 3.7) * _Block;
            float u = (along + shift) / max(0.05, _Block);
            float head = frac(u);
            float headJoint = smoothstep(0.0, _Joint, head) * smoothstep(0.0, _Joint, 1.0 - head);

            float joint = 1.0 - min(bedJoint, headJoint);
            // random per block so the facing is not perfectly even
            float blockTone = 0.88 + 0.24 * hash11(row * 31.0 + floor(u) * 7.0);

            o.Albedo = tex.rgb * blockTone;
            o.Albedo = lerp(o.Albedo, o.Albedo * (1.0 - _JointDark), joint);
            o.Normal = normalize(n + float3(0,0,0));
            o.Normal = normalize(n * (1.0 - joint * 0.35) + float3(joint * 0.10 * sign(wn.z + 0.01), joint * 0.14, joint * 0.10 * sign(wn.x + 0.01)));
            o.Smoothness = lerp(1.0 - _Rough, 1.0 - _Rough + 0.06, joint) * (1.0 - _Wet * 0.25) + _Wet * 0.12 * (1.0 - joint);
            o.Metallic = 0.0;
            o.Occlusion = lerp(1.0, 0.62, joint);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
