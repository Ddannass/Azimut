Shader "Azimut/Atmosphere" {
 Properties { _Cover("Cloud",Float)=0 _Clock("Seconds",Float)=0 _Haze("Haze",Color)=(.7,.8,.9,1) }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 pos:SV_POSITION; float3 ray:TEXCOORD0;};
 float _Cover,_Clock,_TimeOfDay;
 float4 _Haze;
 V vert(float4 p:POSITION){
     V o;o.pos=TransformObjectToHClip(p.xyz);o.ray=p.xyz;return o;
 }
 float hash(float2 p){
     float3 a=frac(p.xyx*float3(.1031,.11369,.13787));
     a+=dot(a,a.yzx+19.19);
     return frac((a.x+a.y)*a.z);
 }
 float field(float2 p){
     float2 a=floor(p),f=frac(p); f=f*f*(3-2*f);
     return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                 lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
 }
 half4 frag(V i):SV_Target{
     float3 d=normalize(i.ray);
     float h=saturate(d.y);
     float2 p=d.xz*2.7/(h+.16)+float2(.008,.003)*_Clock;
     float cloud=0,w=.52;
     [unroll] for(int k=0;k<5;k++){
         cloud+=w*field(p);p=mul(float2x2(1.7,-1.14,1.14,1.7),p)+7.3;w*=.51;
     }
     float3 sky=lerp(float3(.29,.62,.96),float3(.038,.19,.52),sqrt(h));
     float3 tint=lerp(float3(1,.98,.93),float3(.23,.32,.42),saturate((cloud-.51)*1.8+_Cover*.69));
     sky=lerp(sky,tint,smoothstep(.48,.64,cloud+_Cover*.47));
     if(_TimeOfDay==1){
         float3 dusk=lerp(float3(1,.32,.075),float3(.14,.08,.23),sqrt(h));
         sky=lerp(dusk,float3(.62,.27,.19),smoothstep(.48,.66,cloud+_Cover*.48));
     }else if(_TimeOfDay==2){
         float stars=step(.998,hash(floor(d.xz/(h+.12)*190)))*(1-_Cover);
         sky=float3(.003,.008,.024)+cloud*.017+stars*.52;
     }
     return half4(lerp(_Haze.rgb,sky,smoothstep(0,.29,h)),1);
 }
 ENDHLSL
 }
 }
}
