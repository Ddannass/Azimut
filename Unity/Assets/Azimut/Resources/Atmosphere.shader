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
 float4 _Haze, _SunDir;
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
     float mu=saturate(dot(d,_SunDir.xyz));
     float halo=pow(mu,14);
     float2 p=d.xz*1.65/(h+.12)+float2(.006,.002)*_Clock;
     float cloud=0,w=.52;
     [unroll] for(int k=0;k<5;k++){
         cloud+=w*field(p);p=mul(float2x2(1.7,-1.14,1.14,1.7),p)+7.3;w*=.51;
     }
     float mass=cloud+_Cover*.44;
     float opacity=smoothstep(.49,.69,mass);
     float rim=smoothstep(.47,.59,mass)*(1-smoothstep(.59,.73,mass));
     float3 sky=lerp(float3(.72,.83,.92),float3(.16,.39,.66),sqrt(h));
     float3 lit=float3(.99,.97,.93),shade=float3(.44,.52,.62);
     float3 glow=float3(.96,.85,.66);
     if(_TimeOfDay==1){
         float3 west=lerp(float3(1,.58,.29),float3(.31,.32,.54),sqrt(h));
         sky=lerp(float3(.38,.39,.58),west,.35+.65*mu);
         lit=lerp(float3(.82,.59,.56),float3(1,.77,.48),mu);
         shade=float3(.32,.29,.42);
         glow=float3(1,.53,.19);
     }else if(_TimeOfDay==2){
         float stars=step(.998,hash(floor(d.xz/(h+.12)*190)))*(1-_Cover);
         sky=float3(.013,.031,.078)+stars*.49;
         lit=float3(.12,.16,.24);shade=float3(.052,.073,.12);
         glow=float3(.19,.28,.48);
     }
     float3 clouds=lerp(lit,shade,smoothstep(.54,.98,mass));
     clouds+=glow*rim*halo*.33;
     sky=lerp(sky,clouds,opacity);
     float transmission=(1-opacity*.96)*(1-_Cover);
     sky+=glow*transmission*(.22*halo+.43*pow(mu,170));
     sky=lerp(sky,lerp(_Haze.rgb,shade,.5),_Cover*.46);
     sky=lerp(_Haze.rgb,sky,smoothstep(.0,.32,h));
     float disc=smoothstep(.99989,.99996,mu);
     return half4(lerp(sky,_TimeOfDay==2?float3(.8,.87,1):float3(1,.99,.86),disc*transmission),1);
 }
 ENDHLSL
 }
 }
}
