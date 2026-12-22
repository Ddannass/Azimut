Shader "Azimut/Fern" {
 Properties { _Grass("Grass",Float)=0  _Wind("Wind",Float)=0 _Season("Season",Float)=0 _MainTex("Leaf",2D)="white"{} _Mask("Mask",2D)="white"{} }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Tags { "LightMode"="UniversalForward" }
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 sampler2D _MainTex,_Mask;
 float _Wind,_Season,_Grass;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;half3 n:TEXCOORD2;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0,float3 n:NORMAL){
     V o;
     float3 w=TransformObjectToWorld(p.xyz);
     w.y-=smoothstep(12,21,length(w.xz-_WorldSpaceCameraPos.xz))*1.18;
     w.x+=sin(w.x*.61+w.z*.82+_Wind*2.35)*.012;
     o.w=w;o.pos=TransformWorldToHClip(w);o.uv=uv;
     o.n=TransformObjectToWorldNormal(n);return o;
 }
 sampler2D _CanopyMap;
 float _WoodScale;
 half4 frag(V i):SV_Target{
     clip(tex2D(_Mask,i.uv).r-lerp(.39,.14,_Grass));
     half3 c=tex2D(_MainTex,i.uv).rgb;
     c=lerp(c,saturate(c*1.35+half3(.19,.235,.055)),_Grass);
     if(_Season==1)c*=half3(1.48,.78,.51);
     if(_Season==2)c=lerp(c,half3(.66,.75,.88),.75);
     Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
     half3 shade=SampleSH(half3(0,1,0))+sun.color*(.28+.57*abs(dot(normalize(i.n),sun.direction)))*sun.shadowAttenuation;
     half cover=tex2D(_CanopyMap,i.w.xz*_WoodScale).r;
     return half4(c*shade*.78*(1-cover*half3(.48,.4,.25)),1);
 }
 ENDHLSL
 }
 }
}
