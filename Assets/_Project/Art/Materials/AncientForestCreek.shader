Shader "Ancient Forest/Creek"
{
    Properties
    {
        _Tint ("Water tint", Color) = (0.24, 0.32, 0.26, 1)
        _Clarity ("Water opacity from above", Range(0,1)) = 0.33
        _Ripple ("Ripple strength", Range(0,1)) = 0.24
        _Flow ("Flow speed", Range(0,2)) = 0.45
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0

        struct Input
        {
            float3 worldPos;
            float3 viewDir;
        };

        fixed4 _Tint;
        half _Clarity, _Ripple, _Flow;

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float2 position = input.worldPos.xz;
            float time = _Time.y * _Flow;
            float phaseA = dot(position, float2(14.0, 4.0)) - time * 8.0
                + sin(position.y * 3.1 + time) * 0.65;
            float phaseB = dot(position, float2(7.0, -11.0)) - time * 5.7;
            float phaseC = dot(position, float2(3.2, 2.7)) - time * 2.5;
            float2 slope = float2(cos(phaseA), sin(phaseA)) * 0.48
                + float2(cos(phaseB), sin(phaseB)) * 0.33
                + float2(sin(phaseC), cos(phaseC)) * 0.19;
            output.Normal = normalize(float3(slope * _Ripple, 1.0));

            half facing = saturate(dot(normalize(input.viewDir), output.Normal));
            half grazing = pow(1.0h - facing, 4.0h);
            output.Albedo = lerp(_Tint.rgb, half3(0.45h, 0.55h, 0.57h), grazing * 0.55h);
            output.Metallic = 0.0h;
            output.Smoothness = 0.88h;
            output.Alpha = lerp(_Clarity, 0.82h, grazing);
        }
        ENDCG
    }
    FallBack Off
}
