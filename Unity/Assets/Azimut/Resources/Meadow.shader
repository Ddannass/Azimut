Shader "Azimut/Meadow" {
 Properties { _Wind("Wind",Float)=0 }
 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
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
 sampler2D _CanopyMap;
 float _Wind,_Season,_WoodScale;
 struct V {float4 pos:SV_POSITION; half3 tint:COLOR; float3 world:TEXCOORD0;};
 V vert(float4 p:POSITION,half4 color:COLOR){
     V o;
     float3 w=TransformObjectToWorld(p.xyz);
     float distanceXZ=length(w.xz-_WorldSpaceCameraPos.xz);
     float fade=smoothstep(12,21,distanceXZ);
     w.y-=fade*1.1;
     w.x+=sin(w.x*.61+w.z*.82+_Wind*2.35)*.028*color.a;
     o.world=w;o.pos=TransformWorldToHClip(w);
     o.tint=color.rgb*color.rgb;
     if(_Season==1)o.tint*=half3(1.45,.74,.5);
     if(_Season==2)o.tint=lerp(o.tint,half3(.66,.75,.88),.86);
     return o;
 }
 half4 frag(V i):SV_Target{
     Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
     half3 shade=SampleSH(half3(0,1,0))+sun.color*(.68*sun.shadowAttenuation+.06);
     half cover=tex2D(_CanopyMap,i.world.xz*_WoodScale).r;
     return half4(i.tint*shade*(1-cover*half3(.48,.4,.25)),1);
 }
 ENDHLSL
 }
 }
}
