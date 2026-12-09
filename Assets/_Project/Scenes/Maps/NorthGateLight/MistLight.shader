Shader "NorthGate/Light in mist"
{
    Properties{_Tint("Scattered light",Color)=(.63,.77,.83,1) _Density("Density",Float)=.09}
    SubShader{Tags{"Queue"="Transparent-10" "RenderType"="Transparent" "DisableBatching"="True"}
    Pass{Blend One One ZWrite Off Cull Front ZTest Always
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #include "UnityCG.cginc"
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        float4 _Tint;float _Density;
        struct v2f {float4 pos:SV_POSITION;float4 screen:TEXCOORD0;float3 world:TEXCOORD1;};
        v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.pos);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
        float4 frag(v2f i):SV_Target{
            float3 ray=normalize(i.world-_WorldSpaceCameraPos);
            float end=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)))/max(.05,-mul((float3x3)UNITY_MATRIX_V,ray).z);
            float3 ro=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz,rd=mul((float3x3)unity_WorldToObject,ray);
            float3 inv=1/(rd+1e-8),a=(-.5-ro)*inv,b=(.5-ro)*inv;
            float3 lo=min(a,b),hi=max(a,b);
            float start=max(0,max(lo.x,max(lo.y,lo.z)));end=min(end,min(hi.x,min(hi.y,hi.z)));
            float stepLen=max(0,end-start)/12;float sum=0;
            [unroll] for(int n=0;n<12;n++){
                float3 p=ro+rd*(start+(n+.5)*stepLen);
                float radius=lerp(.46,.25,saturate(p.y+.5));
                float v=saturate(1-dot(p.xz,p.xz)/(radius*radius));
                sum+=v*v*smoothstep(0,.27,.5-abs(p.y));
            }
            return float4(_Tint.rgb*(1-exp(-sum*stepLen*_Density)),0);
        }
        ENDCG
    }}
}
