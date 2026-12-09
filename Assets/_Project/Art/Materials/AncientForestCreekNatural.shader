Shader "Ancient Forest/Creek Natural"
{
    Properties
    {
        _Tint ("Water tint", Color) = (0.24, 0.32, 0.26, 1)
        _Clarity ("Water opacity from above", Range(0,1)) = 0.46
        _Ripple ("Ripple strength", Range(0,1)) = 0.13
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
            float2 drift = position * float2(0.44, 0.78) - float2(time * 0.67, time * 0.08);
            float2 bend = float2(
                sin(dot(drift, float2(1.68, 1.11))) + 0.55 * sin(dot(drift, float2(3.07, -1.86))),
                cos(dot(drift, float2(-0.84, 2.13))) + 0.42 * cos(dot(drift, float2(2.21, 3.16))));
            float phaseA = dot(position, float2(4.9, 2.3)) - time * 4.1 + bend.x * 2.9;
            float phaseB = dot(position, float2(7.3, -3.6)) - time * 5.7 + bend.y * 2.4;
            float phaseC = dot(position, float2(2.2, 0.83)) - time * 2.2 + bend.x - bend.y;
            float strength = lerp(0.22, 1.0, saturate(0.5 + 0.26 * bend.y));
            float2 slope = strength * (float2(0.8, 0.3) * sin(phaseA) * 0.42
                + float2(0.7, -0.4) * sin(phaseB) * 0.24
                + float2(0.6, 0.2) * sin(phaseC) * 0.34);
            output.Normal = normalize(float3(slope * _Ripple, 1.0));

            half facing = saturate(dot(normalize(input.viewDir), output.Normal));
            half grazing = pow(1.0h - facing, 4.0h);
            output.Albedo = lerp(_Tint.rgb, half3(0.45h, 0.55h, 0.57h), grazing * 0.55h);
            output.Metallic = 0.0h;
            output.Smoothness = 0.61h;
            output.Alpha = lerp(_Clarity, 0.68h, grazing);
        }
        ENDCG
    }
    FallBack Off
}
