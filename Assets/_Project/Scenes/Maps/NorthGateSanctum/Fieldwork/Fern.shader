Shader "NorthGate/Scanned fronds"{
Properties{_MainTex("Leaf scan",2D)="white"{} _Mask("Leaf silhouette",2D)="white"{} _BumpMap("Venation",2D)="bump"{} _PetalTint("Blue petals",Range(0,1))=0 _Tint("Leaf colour",Color)=(.85,.9,.82,1)}
SubShader{Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"} Cull Off AlphaToMask On
CGPROGRAM
#pragma surface surf Standard addshadow fullforwardshadows
#pragma target 3.0
sampler2D _MainTex,_Mask,_BumpMap;float4 _Tint;float _PetalTint;
struct Input{float2 uv_MainTex;float facing:VFACE;};
void surf(Input i,inout SurfaceOutputStandard o){
 float mask=tex2D(_Mask,i.uv_MainTex).r;clip(mask-.38);
 float3 leaf=tex2D(_MainTex,i.uv_MainTex).rgb*_Tint.rgb;
 float value=max(leaf.r,max(leaf.g,leaf.b));
 float chroma=value-min(leaf.r,min(leaf.g,leaf.b));
 float petal=_PetalTint*(1-smoothstep(.09,.24,chroma/max(.001,value)))*smoothstep(.17,.43,value);
 leaf=lerp(leaf,leaf*float3(.27,.49,.98),petal);
 o.Albedo=leaf; o.Normal=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));o.Normal.z*=i.facing>0?1:-1;
 o.Emission=leaf*(float3(.035,.052,.036)+petal*float3(.11,.18,.24));o.Smoothness=.32;o.Alpha=mask;
}
ENDCG
}Fallback "Transparent/Cutout/VertexLit"
}
