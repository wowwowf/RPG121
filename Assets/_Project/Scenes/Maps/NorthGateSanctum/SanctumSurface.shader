Shader "NorthGate/Sanctum surface" {
Properties {
 _MainTex("Scanned colour",2D)="white"{}
 _BumpMap("Scanned normal",2D)="bump"{}
 _Color("Mineral colour",Color)=(.6,.6,.6,1)
 _Detail("Photo colour contribution",Range(0,1))=.34
 _Scale("Texture repeats per metre",Float)=1
 _Wet("Wetness",Range(0,1))=.4
 _Metallic("Metal",Range(0,1))=0
 _Glow("Patina glow",Color)=(0,0,0,1)
}
SubShader { Tags{"RenderType"="Opaque"} CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
sampler2D _MainTex,_BumpMap;
float4 _Color,_Glow;float _Wet,_Scale,_Detail,_Metallic;
struct Input {float3 worldPos;float3 worldNormal; INTERNAL_DATA};
void surf(Input i,inout SurfaceOutputStandard o){
 float3 n=normalize(WorldNormalVector(i,float3(0,0,1)));
 float3 w=pow(abs(n),4);w/=max(.001,w.x+w.y+w.z);
 float3 p=i.worldPos*_Scale;
 float3 photo=tex2D(_MainTex,p.zy).rgb*w.x+tex2D(_MainTex,p.xz).rgb*w.y+tex2D(_MainTex,p.xy).rgb*w.z;
 float value=dot(photo,float3(.24,.66,.10));
 float3 nx=UnpackNormal(tex2D(_BumpMap,p.zy)), ny=UnpackNormal(tex2D(_BumpMap,p.xz)), nz=UnpackNormal(tex2D(_BumpMap,p.xy));
 float3 d=float3(nx.z*sign(n.x),nx.y,nx.x)*w.x+float3(ny.x,ny.z*sign(n.y),ny.y)*w.y+float3(nz.x,nz.y,nz.z*sign(n.z))*w.z;
 d=normalize(lerp(n,d,.42));
 o.Normal=normalize(float3(dot(d,WorldNormalVector(i,float3(1,0,0))),dot(d,WorldNormalVector(i,float3(0,1,0))),dot(d,WorldNormalVector(i,float3(0,0,1)))));
 o.Albedo=_Color.rgb*lerp(1,saturate(.1+value*1.6),_Detail); o.Metallic=_Metallic;
 o.Smoothness=clamp(.23+_Wet*.66+(value-.45)*.19,.12,.93);o.Emission=_Glow.rgb;
}
ENDCG
} Fallback "Standard"
}
