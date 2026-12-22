Shader "Azimut/ScannedGround" {
 Properties {
  [MainTexture] _BaseMap("Terrain",2D)="white"{}
  [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
  _Smoothness("Rain",Float)=0
  _Season("Season",Float)=0
  _Size("Width",Float)=1200
  _Stone("Stone",Float)=0
  _Town("Town",Float)=0
  _Duff("Forest",2D)="white"{}
  _Dust("Track",2D)="white"{}
  _Grass("Clearing",2D)="white"{}
  _DuffN("Forest normal",2D)="bump"{}
  _DustN("Track normal",2D)="bump"{}
  _GrassN("Clearing normal",2D)="bump"{}
 }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex LitPassVertex
 #pragma fragment LitPassFragment
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #pragma multi_compile_fog
 #define _NORMALMAP 1
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 sampler2D _Duff,_Dust,_Grass,_DuffN,_DustN,_GrassN;
 sampler2D _CanopyMap;
 float _Size,_Stone,_Season,_WoodScale,_Town;
 void ScanSurface(float2 uv,out SurfaceData s){
     s=(SurfaceData)0;
     s.alpha=1;s.occlusion=1;s.smoothness=.09+_Smoothness*.7;
     if(_Stone>.5){
         s.albedo=tex2D(_Duff,uv).rgb*_BaseColor.rgb;
         s.normalTS=normalize(tex2D(_DuffN,uv).xyz*2-1);
         return;
     }
     half4 terrain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv);
     float2 p=uv*_Size;
     if(_Town>.5){
         half3 paving=tex2D(_Dust,p/4).rgb;
         half3 grass=tex2D(_Grass,p/4.2).rgb;
         half3 wear=tex2D(_Duff,p/9).rgb;
         s.albedo=lerp(grass*half3(.66,.83,.54),paving*(.85+.22*wear),terrain.a)*terrain.rgb*1.35*_BaseColor.rgb;
         s.normalTS=normalize(lerp(tex2D(_GrassN,p/4.2).xyz*2-1,half3(0,0,1),terrain.a));
         return;
     }
     float2 a=p/3.6,b=mul(float2x2(.8,.6,-.6,.8),p)/3.1,c=p/4.2;
     half3 floorTex=tex2D(_Duff,a).rgb;
     half3 road=tex2D(_Dust,b).rgb;
     half3 grass=tex2D(_Grass,c).rgb;
     half boundary=terrain.a+(floorTex.g-.35)*.19;
     half path=smoothstep(.57,.84,boundary);
     half meadow=1-smoothstep(.13,.41,boundary);
     half3 weights=half3(1-path-meadow,path,meadow);
     half3 detail=floorTex*weights.x+road*weights.y+grass*weights.z;
     half3 rn=tex2D(_DustN,b).rgb*2-1;
     rn.xy=mul(float2x2(.8,-.6,.6,.8),rn.xy);
     half3 normal=(tex2D(_DuffN,a).rgb*2-1)*weights.x+rn*path+(tex2D(_GrassN,c).rgb*2-1)*meadow;
     half3 tint=lerp(terrain.rgb,.5,.38);
     half3 surface=detail*tint*lerp(1.48,2.0,path);
     // Break up repeated forest tiles with moss on irregular patches of soil.
     half3 flecks=tex2D(_Grass,b*2.7).rgb;
     half damp=tex2D(_Dust,c*.34).g+.36*floorTex.g+.16*flecks.g;
     float2 cell=p*.29;
     float2 r=frac(cell);r=r*r*(3-2*r);
     float2 h=floor(cell);
     float4 n=frac(sin(dot(h,float2(17.3,53.7))+float4(0,17.3,53.7,71))*4375.2);
     half patchiness=lerp(lerp(n.x,n.y,r.x),lerp(n.z,n.w,r.x),r.y);
     half moss=smoothstep(.31,.77,patchiness+(damp-.6)*.27)*weights.x;
     half3 mat=lerp(flecks,grass,.38)*half3(.60,.86,.46);
     surface=lerp(surface,mat,moss*(_Season==1?.22:.49));
     if(_Season!=1)surface*=lerp(half3(.81,1,.91),half3(1,1,1),path);
     if(_Season==2)surface=terrain.rgb*(.72+.24*detail)*lerp(1,.76,path);
     s.albedo=lerp(terrain.rgb,surface,.84)*_BaseColor.rgb;
     half cover=tex2D(_CanopyMap,p*_WoodScale).r;
     half shade=cover*(_Season==2?.38:.73)*(1-.66*path);
     s.occlusion=1-shade*.54;
     s.albedo*=1-shade*half3(.68,.56,.35);
     s.normalTS=normalize(normal);
 }
 #define InitializeStandardLitSurfaceData ScanSurface
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
