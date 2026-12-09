Shader "NorthGate/Scanned cliff" {
Properties {
_MainTex("Rock colour",2D)="white"{}
_NormalMap("Rock normal",2D)="bump"{}
_ARM("Rock occlusion roughness",2D)="white"{}
_Moss("Moss colour",2D)="white"{}
_Color("Rock tint",Color)=(.7,.74,.72,1)
_Scale("Metres per repeat",Float)=3
}
SubShader{
Tags{"RenderType"="Opaque"} LOD 300
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
sampler2D _MainTex,_NormalMap,_ARM,_Moss;
float4 _Color;float _Scale;
struct Input{float3 worldPos;float3 worldNormal;INTERNAL_DATA};
void surf(Input IN,inout SurfaceOutputStandard o){
float3 n=normalize(WorldNormalVector(IN,float3(0,0,1)));float3 w=pow(abs(n),5);w/=max(.001,w.x+w.y+w.z);
float3 p=IN.worldPos/_Scale;
float3 rock=tex2D(_MainTex,p.zy).rgb*w.x+tex2D(_MainTex,p.xz).rgb*w.y+tex2D(_MainTex,p.xy).rgb*w.z;
float3 arm=tex2D(_ARM,p.zy).rgb*w.x+tex2D(_ARM,p.xz).rgb*w.y+tex2D(_ARM,p.xy).rgb*w.z;
float3 nx=UnpackNormal(tex2D(_NormalMap,p.zy));
float3 ny=UnpackNormal(tex2D(_NormalMap,p.xz));
float3 nz=UnpackNormal(tex2D(_NormalMap,p.xy));
float3 detail=normalize(float3(nx.z*sign(n.x),nx.y,nx.x)*w.x+float3(ny.x,ny.z*sign(n.y),ny.y)*w.y+float3(nz.x,nz.y,nz.z*sign(n.z))*w.z);
float moss=saturate((n.y-.25)*1.5)*(0.55+0.35*sin(p.x*1.31+sin(p.z*2)));
float3 grass=tex2D(_Moss,p.xz*.75).rgb*float3(.65,.75,.55);
o.Albedo=lerp(rock*_Color.rgb,grass,moss*.65);
float3 t=WorldNormalVector(IN,float3(1,0,0)),b=WorldNormalVector(IN,float3(0,1,0)),nn=WorldNormalVector(IN,float3(0,0,1));
o.Normal=normalize(float3(dot(detail,t),dot(detail,b),dot(detail,nn)));
o.Occlusion=lerp(.62,1,arm.r);o.Metallic=0;o.Smoothness=saturate((1-arm.g)*.38+.055);
}
ENDCG
}Fallback "Standard"
}
