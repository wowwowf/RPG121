Shader "NorthGate/Weathered carving"{
Properties{_MainTex("Patina scan",2D)="white"{} _Mask("Occlusion roughness",2D)="white"{} _BumpMap("Chisel marks",2D)="bump"{}}
SubShader{Tags{"RenderType"="Opaque"}
CGPROGRAM
#pragma surface surf Standard fullforwardshadows addshadow
#pragma target 3.0
sampler2D _MainTex,_Mask,_BumpMap;
struct Input{float2 uv_MainTex;float3 worldPos;};
void surf(Input i,inout SurfaceOutputStandard o){
 float3 scan=tex2D(_MainTex,i.uv_MainTex).rgb;float3 mask=tex2D(_Mask,i.uv_MainTex).rgb;
 float value=dot(scan,float3(.24,.67,.09));float mineral=.095+pow(saturate(value),.72)*.59;
 o.Albedo=lerp(scan,float3(.91,.94,.90)*mineral,.69)*lerp(.72,1,mask.r);
 float foot=1-smoothstep(22.91,23.62,i.worldPos.y+value*.11);
 o.Albedo*=lerp(float3(1,1,1),float3(.35,.42,.39),foot);
 o.Normal=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
 o.Occlusion=lerp(.30,1,mask.r);o.Smoothness=.28+.41*(1-mask.g);o.Metallic=.045;
}
ENDCG
}Fallback "Standard"
}
