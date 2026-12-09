Shader "NorthGate/Runoff reflection" {
SubShader {
 Tags{"Queue"="Transparent+3" "RenderType"="Transparent"}
 GrabPass{"_NorthGateOpaque"}
 Pass{
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma target 3.0
  #include "UnityCG.cginc"
  sampler2D _NorthGateOpaque;UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
  struct v2f {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float edge:TEXCOORD1;};
  v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.edge=v.texcoord.x;return o;}
  float4 frag(v2f i):SV_Target{
   float2 p=i.world.xz,t=_Time.yy*float2(.22,.32);
   float3 n=normalize(float3(.008*sin(p.x*9+p.y*3+t.x)+.005*cos(p.y*17+t.y),1,.011*sin(p.y*12+p.x*4+t.x)));
   float3 v=normalize(_WorldSpaceCameraPos-i.world);float3 ray=reflect(-v,n);
   float3 reflection=DecodeHDR(UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,ray),unity_SpecCube0_HDR);
   float prev=0,previousLen=0;
   [loop]for(int j=0;j<28;j++){
    float len=.12+.08*j+.027*j*j;
    float3 probe=i.world+ray*len+n*.035;float4 clip=UnityWorldToClipPos(probe);
    float4 scr=ComputeScreenPos(clip);float2 uv=scr.xy/scr.w;
    if(clip.w<.1||any(uv<=.004)||any(uv>=.996))break;
    float gap=clip.w-LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
    if(j>1&&gap>=0&&prev<0&&gap<max(.5,len*.13)){
     float refined=lerp(previousLen,len,saturate(-prev/max(.0001,gap-prev)));
     float4 hitClip=UnityWorldToClipPos(i.world+ray*refined+n*.035);
     float4 grab=ComputeGrabScreenPos(hitClip);
     float border=min(min(uv.x,1-uv.x),min(uv.y,1-uv.y));
     reflection=lerp(reflection,tex2D(_NorthGateOpaque,grab.xy/grab.w).rgb,
                     smoothstep(.015,.11,border)*(1-smoothstep(12,22,refined)));
     break;
    }
    prev=gap;previousLen=len;
   }
   float fres=.055+.93*pow(1-saturate(dot(v,n)),3.15);
   float wet=1-smoothstep(.5,1,i.edge+.06*sin(p.x*8+p.y*3));
   float4 here=UnityWorldToClipPos(i.world);
   float4 screen=ComputeScreenPos(here),grab=ComputeGrabScreenPos(here);
   float depth=max(0,LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,screen.xy/screen.w))-here.w);
   float thickness=min(.30,depth*saturate(dot(v,n)));
   float3 bed=tex2D(_NorthGateOpaque,grab.xy/grab.w).rgb;
   float3 transmitted=bed*exp(-float3(4.8,2.45,1.65)*thickness);
   return float4(lerp(transmitted,reflection,fres),wet*smoothstep(.0,.014,depth));
  }
  ENDCG
 }
} }
