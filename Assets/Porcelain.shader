Shader "Garden/Porcelain"
{
 Properties {
  _Color("Tint",Color) = (1,1,1,1)
  _MainTex("Paint",2D) = "white" {}
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_instancing
   #pragma shader_feature_local _PAINTED
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   struct inputData {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float2 uv:TEXCOORD0;
    fixed4 color:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct outputData {
    float4 pos:SV_POSITION;
    float3 n:TEXCOORD0;
    float3 w:TEXCOORD1;
    float2 uv:TEXCOORD2;
    fixed3 tint:COLOR0;
    SHADOW_COORDS(3)
   };
   sampler2D _MainTex;
   fixed4 _Color;
   outputData vert(inputData v){
    UNITY_SETUP_INSTANCE_ID(v);
    outputData o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.uv=v.uv;
    #if defined(_PAINTED)
      o.tint=v.color.rgb;
    #else
      o.tint=1;
    #endif
    TRANSFER_SHADOW(o)
    return o;
   }
   fixed4 frag(outputData i):SV_Target{
    half3 n=normalize(i.n), l=normalize(_WorldSpaceLightPos0.xyz);
    half3 v=normalize(_WorldSpaceCameraPos-i.w);
    half shadow=SHADOW_ATTENUATION(i);
    half3 color=tex2D(_MainTex,i.uv).rgb*_Color.rgb*i.tint;
    half3 a=half3(.78,.665,.785)+.083*n.y;
    half3 diff=half3(.27,.326,.226)*saturate(dot(n,l))*shadow;
    half rim=pow(1-saturate(dot(n,v)),3)*.14;
    half spec=.16*pow(saturate(dot(n,normalize(l+v))),28)*shadow;
    return fixed4(color*(diff+a)+half3(1,.72,.67)*(rim+spec),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}
