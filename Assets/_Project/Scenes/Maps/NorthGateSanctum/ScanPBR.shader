Shader "NorthGate/Scanned ruin assets"{
 Properties{_MainTex("Captured colour",2D)="white"{} _BumpMap("Detail",2D)="bump"{} _Mask("AO roughness metal",2D)="white"{} _Tint("Colour",Color)=(1,1,1,1) _RoughOnly("Roughness only",Float)=0 _Wet("Dampness",Float)=.2}
 SubShader{ Tags{"RenderType"="Opaque"} Cull Off
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap,_Mask;float4 _Tint;float _Wet,_RoughOnly;
 struct Input{float2 uv_MainTex;float facing:VFACE;};
 void surf(Input i,inout SurfaceOutputStandard o){
 float3 colour=tex2D(_MainTex,i.uv_MainTex).rgb;
 float3 packed=tex2D(_Mask,i.uv_MainTex).rgb;
 float rough=lerp(packed.g,packed.r,_RoughOnly);
 o.Albedo=colour*_Tint.rgb;o.Normal=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
 o.Normal.z*=i.facing>=0?1:-1;o.Occlusion=lerp(max(.24,packed.r),1,_RoughOnly);
 o.Smoothness=saturate((1-rough)*.7+_Wet);o.Metallic=0;
 }
 ENDCG
 }Fallback "Standard"
}
