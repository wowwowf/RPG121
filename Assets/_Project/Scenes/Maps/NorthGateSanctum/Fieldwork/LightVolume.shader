Shader "Hidden/NorthGate/Light through forest canopy" {
Properties{_MainTex("Frame",2D)="white"{} _Scatter("Baked visibility",3D)=""{} _Haze("Scattering",2D)="black"{}}
SubShader{ Cull Off ZWrite Off ZTest Always
CGINCLUDE
#include "UnityCG.cginc"
sampler2D _MainTex,_Haze;UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
float4 _MainTex_TexelSize;
sampler3D _Scatter;float3 _Origin,_Corner,_Extent,_Ray00,_Ray01,_Ray10,_Ray11;
ENDCG
Pass{
CGPROGRAM
#pragma vertex vert_img
#pragma fragment march
#pragma target 3.0
half4 march(v2f_img i):SV_Target{
 float2 uv=i.uv;
 #if UNITY_UV_STARTS_AT_TOP
 if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
 #endif
 float3 ray=lerp(lerp(_Ray00,_Ray10,uv.x),lerp(_Ray01,_Ray11,uv.x),uv.y);
 float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
 float rayLen=length(ray);ray/=rayLen;
 float3 inv=1/(ray+1e-7);float3 a=(_Corner-_Origin)*inv,b=(_Corner+_Extent-_Origin)*inv;
 float3 low=min(a,b),high=max(a,b);
 float start=max(0,max(low.x,max(low.y,low.z))),end=min(z*rayLen,min(high.x,min(high.y,high.z)));
 if(end<=start)return half4(0,0,0,1);
 float stepLen=(end-start)/36;
 float phase=frac(dot(floor(i.pos.xy),float2(.754877,.56984)));
 float3 p=(_Origin+ray*(start+phase*stepLen)-_Corner)/_Extent;
 float3 stride=ray*stepLen/_Extent;float trans=1;float3 light=0;
 [loop]for(int j=0;j<36;j++){
  float4 f=tex3Dlod(_Scatter,float4(p,0));
  float ext=.0042+f.a*.020;
  float tr=exp(-stepLen*ext);
  float north=smoothstep(0.30,0.86,p.z);
  float3 air=lerp(float3(.006,.016,.024),float3(.008,.065,.16),north);
  light+=trans*(1-tr)*(air+f.rgb*float3(.59,.84,1.03));
  trans*=tr;p+=stride;
 }
 return half4(light,trans);
}
ENDCG
}
Pass{
CGPROGRAM
#pragma vertex vert_img
#pragma fragment combine
half4 combine(v2f_img i):SV_Target{
 float4 v=tex2D(_Haze,i.uv);
 return float4(tex2D(_MainTex,i.uv).rgb*v.a+v.rgb,1);
}
ENDCG
}}Fallback Off
}
