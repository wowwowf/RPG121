Shader "NorthGate/Inscribed daylight register"
{
 Properties {
  _MainTex ("Weathered granite", 2D)="white"{}
  _BumpMap ("Stone surface", 2D)="bump"{}
 }
 SubShader {Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap;
 struct Input {float2 uv_MainTex;float3 worldPos;};
 void surf(Input i, inout SurfaceOutputStandard o) {
  float2 uv=i.uv_MainTex;
  float3 p=mul(unity_WorldToObject,float4(i.worldPos,1)).xyz;
  float3 weights=abs(normalize(cross(ddx(p),ddy(p))));weights*=weights;weights/=max(.001,weights.x+weights.y+weights.z);
  float3 col=tex2D(_MainTex,p.zy*.61).rgb*weights.x +tex2D(_MainTex,p.xz*.61).rgb*weights.y +tex2D(_MainTex,p.xy*.61).rgb*weights.z;
  float3 n=UnpackNormal(tex2D(_BumpMap,uv*1.38));
  float scratchNoise=tex2D(_MainTex,p.xz*5.73).g;
  float rz=p.z+.0018*sin(p.x*23.0)+.0015*(scratchNoise-.4);
  float row=floor((rz+.44)*13);
  float mark=abs(frac((rz+.44)*13)-.5)/13;
  float len=.17+.082*row+.04*sin(2.5*row);
  float aa=max(fwidth(p.z),.0008);
  float inc=(1-smoothstep(.002,.002+aa,mark))*step(0,row)*step(row,8)*step(-.61,p.x)*step(p.x,-.61+len)*step(.10,p.y);
  o.Albedo=lerp(col*float3(.72,.79,.77),col*.36,inc*(.72+.28*saturate(scratchNoise*3)));
  o.Normal=n;o.Smoothness=.32+.15*col.g;o.Occlusion=1-.42*inc;
 }
 ENDCG
 } Fallback "Standard"
}
