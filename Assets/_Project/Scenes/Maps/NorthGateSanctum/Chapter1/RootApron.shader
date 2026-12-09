Shader "Chapter1/Wet root apron"
{
    // Ground that carries the tree into the site: wet soil in the hollows,
    // exposed bedrock on the steeper flanks, moss where it flattens out.
    Properties
    {
        _Soil ("Wet soil", 2D) = "white" {}
        _SoilN ("Soil normal", 2D) = "bump" {}
        _Rock ("Exposed rock", 2D) = "white" {}
        _RockN ("Rock normal", 2D) = "bump" {}
        _Moss ("Moss", 2D) = "white" {}
        _MossN ("Moss normal", 2D) = "bump" {}
        _Scale ("Texture scale", Float) = 0.36
        _Wetness ("Water film", Range(0,1)) = 0.5
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _Soil, _SoilN, _Rock, _RockN, _Moss, _MossN;
        float _Scale, _Wetness;
        fixed4 _Tint;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
            float4 color : COLOR;
        };

        float hash21 (float2 p) { return frac(sin(dot(p, float2(41.7, 289.3))) * 43758.5); }
        float vnoise (float2 p)
        {
            float2 a = floor(p), b = frac(p);
            b = b * b * (3.0 - 2.0 * b);
            return lerp(lerp(hash21(a), hash21(a + float2(1,0)), b.x),
                        lerp(hash21(a + float2(0,1)), hash21(a + 1), b.x), b.y);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz * _Scale;
            float broad = vnoise(p * 0.6);
            float grain = vnoise(p * 4.3);

            float3 soil = tex2D(_Soil, p).rgb;
            float3 rock = tex2D(_Rock, p * 0.74).rgb;
            float3 moss = tex2D(_Moss, p * 1.31).rgb;

            // The apron only exists to carry the trunk into the site; it must
            // never read as a bright sand bar, so every layer is pulled down.
            soil *= float3(0.26, 0.30, 0.27);
            rock *= float3(0.36, 0.42, 0.44);
            moss *= float3(0.24, 0.34, 0.26);

            // Break the outer rim so no circular edge shows against the bank.
            clip(IN.color.a - 0.10 - 0.22 * vnoise(p * 2.6));
            float rim = smoothstep(0.0, 0.42, IN.color.a);

            float slope = 1.0 - saturate(WorldNormalVector(IN, float3(0, 0, 1)).y);
            float rockMask = saturate(smoothstep(0.18, 0.52, slope + broad * 0.22 + IN.color.g * 0.35 - 0.10));
            float mossMask = saturate(smoothstep(0.40, 0.74, broad + grain * 0.18 + IN.color.r * 0.45) * (1.0 - rockMask * 0.75));

            float3 colour = lerp(soil, rock, rockMask);
            colour = lerp(colour, moss, mossMask * 0.85);
            colour = lerp(moss * float3(0.55, 0.75, 0.58), colour, rim);

            // The hollow beside the trunk keeps standing water and stays dark.
            float film = saturate(IN.color.b * _Wetness * (1.0 - mossMask * 0.6));
            colour = lerp(colour, colour * 0.52, film);

            float3 n = normalize(lerp(lerp(UnpackNormal(tex2D(_SoilN, p)), UnpackNormal(tex2D(_RockN, p * 0.74)), rockMask),
                                      UnpackNormal(tex2D(_MossN, p * 1.31)), mossMask));
            o.Albedo = colour * _Tint.rgb;
            o.Normal = n;
            o.Smoothness = saturate(0.16 + film * 0.74 + mossMask * 0.05);
            o.Metallic = film * 0.12;
            o.Occlusion = lerp(0.55, 1.0, saturate(0.45 + 0.55 * (1.0 - rockMask * 0.5)));
        }
        ENDCG
    }
    Fallback "Standard"
}
