Shader "NorthGate/Forest floor after rain" {
 Properties {
 _Soil("Forest litter",2D)="white"{} _SoilN("Soil normal",2D)="bump"{}
 _Stone("Schist",2D)="white"{} _StoneN("Schist normal",2D)="bump"{}
 _Moss("Moss",2D)="white"{} _Contact("Bank sky visibility",2D)="white"{}
 }
 SubShader{ Tags{"RenderType"="Opaque"} Offset -2,-2
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 sampler2D _Soil,_SoilN,_Stone,_StoneN,_Moss,_Contact;
 struct Input{float3 worldPos;float4 color:COLOR;};
 float h(float2 p){return frac(sin(dot(p,float2(17.13,91.7)))*43758.1);}
 float noise2(float2 p){float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);return lerp(lerp(h(a),h(a+float2(1,0)),b.x),lerp(h(a+float2(0,1)),h(a+1),b.x),b.y);}
 void surf(Input i,inout SurfaceOutputStandard o){
 float2 p=i.worldPos.xz;
 float broad=noise2(p*.26),grain=noise2(p*3.7);
 clip(i.color.a-.04-.55*noise2(p*1.6));
 float2 uv=p*.46;float2 alt=float2(-uv.y,uv.x)*.68;
 float3 soil=lerp(tex2D(_Soil,uv).rgb,tex2D(_Soil,alt).rgb,broad*.42);
 float3 stone=tex2D(_Stone,p*float2(.41,.55)).rgb;
 float3 moss=tex2D(_Moss,p*.49).rgb;
 float centre=abs(p.x-128-sin(p.y*.18)*.95);
 float m=smoothstep(.23,.72,broad+grain*.17)*smoothstep(.9,3.8,centre);
 float s=smoothstep(.44,.72,noise2(p*.73)+grain*.15)*(1-m*.80);
 float water=smoothstep(.58,.66,noise2(float2(p.x*1.45,p.y*.54))*.59+broad*.37+grain*.07)*i.color.r*(1-m);
 // Wet leaf litter is a dark, cool mid tone: never a pale sand bar.
 float3 colour=lerp(soil*float3(.30,.35,.32),stone*float3(.33,.39,.41),s);
 colour=lerp(colour,moss*float3(.28,.42,.31),m*.86);
 // Carry the outer rim into moss so the mesh edge never shows as a line.
 float rim=smoothstep(.02,.34,i.color.a);
 colour=lerp(moss*float3(.20,.29,.21),colour,rim);
 float bank=smoothstep(1.7,4.7,centre);
 float seams=noise2(p*.84+float2(broad*2.1,0));
 colour=lerp(colour,lerp(soil*.26,stone*float3(.24,.29,.31),smoothstep(.39,.64,seams)),bank*(.30+.50*broad));
 float openness=tex2D(_Contact,(p-float2(110,151))/float2(36,72)).r;
 o.Occlusion=lerp(.32,1,openness);
 o.Albedo=lerp(colour,colour*.34,water)*lerp(float3(.72,.77,.81),1,openness);
 o.Normal=normalize(lerp(lerp(UnpackNormal(tex2D(_SoilN,uv)),UnpackNormal(tex2D(_StoneN,p*.44)),s),float3(0,0,1),water*.89));
 o.Smoothness=lerp(.25+.22*s,.95,water);o.Metallic=water*.16;
 }
 ENDCG
 } Fallback "Standard"
}
