Shader "Chapter1/Close range bark"
{
    Properties
    {
        _MainTex ("Scanned tree colour", 2D) = "white" {}
        _BumpMap ("Scanned large relief", 2D) = "bump" {}
        _Detail ("Bark albedo", 2D) = "white" {}
        _DetailN ("Bark normal", 2D) = "bump" {}
        _Color ("Bark tint", Color) = (1,1,1,1)
        _WorldScale ("Bark repeats per metre", Float) = 1.4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _Detail, _DetailN;
        fixed4 _Color;
        float _WorldScale;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; INTERNAL_DATA };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(WorldNormalVector(i,float3(0,0,1)));
            float3 weights = pow(abs(n),4);
            weights /= max(.0001,weights.x+weights.y+weights.z);
            float3 p=i.worldPos*_WorldScale;
            float2 x=p.zy*float2(1,.52);
            float2 y=p.xz;
            float2 z=p.xy*float2(1,.52);
            float3 bark=tex2D(_Detail,x).rgb*weights.x+tex2D(_Detail,y).rgb*weights.y+tex2D(_Detail,z).rgb*weights.z;
            float3 broad=tex2D(_Detail,x*.28).rgb*weights.x+tex2D(_Detail,y*.28).rgb*weights.y+tex2D(_Detail,z*.28).rgb*weights.z;
            bark=lerp(bark,broad,.30);
            float3 scan=tex2D(_MainTex,i.uv_MainTex).rgb;
            float leaf=smoothstep(.035,.14,scan.g-max(scan.r,scan.b));
            float shade=saturate(dot(scan,float3(.299,.587,.114))*1.7+.38);
            o.Albedo=lerp(bark*shade*_Color.rgb*(.85+.3*dot(broad,float3(.299,.587,.114))),scan,leaf);
            float3 nx=UnpackNormal(tex2D(_DetailN,x));
            float3 ny=UnpackNormal(tex2D(_DetailN,y));
            float3 nz=UnpackNormal(tex2D(_DetailN,z));
            float3 delta=float3(0,nx.y,nx.x)*weights.x+float3(ny.x,0,ny.y)*weights.y+float3(nz.x,nz.y,0)*weights.z;
            delta-=n*dot(n,delta);
            float3 wn=normalize(n+delta*.7*(1-leaf));
            float3 tx=WorldNormalVector(i,float3(1,0,0));
            float3 ty=WorldNormalVector(i,float3(0,1,0));
            float3 fine=float3(dot(wn,tx),dot(wn,ty),dot(wn,n));
            float3 macro=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
            o.Normal=normalize(float3(fine.xy+macro.xy*.30,fine.z));
            o.Smoothness=lerp(.18,.28,leaf);
            o.Metallic=0;
            o.Occlusion=.92;
        }
        ENDCG
    }
    Fallback "Standard"
}

