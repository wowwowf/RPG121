Shader "NorthGate/Forest path"{
Properties{_MainTex("Ground colour",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Color("Tint",Color)=(.6,.66,.68,1)}
SubShader{
Tags{"Queue"="Transparent-20" "RenderType"="Transparent"} Offset -1,-1
CGPROGRAM
#pragma surface surf Standard alpha:fade
#pragma target 3.0
sampler2D _MainTex,_BumpMap;float4 _Color;
struct Input{float2 uv_MainTex;float4 color:COLOR;};
void surf(Input IN,inout SurfaceOutputStandard o){
o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));
o.Smoothness=.19;o.Metallic=0;o.Alpha=IN.color.a;
}
ENDCG
}Fallback "Transparent/Diffuse"
}