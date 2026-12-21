Shader "Azimut/Season" {
 Properties { _MainTex("Base",2D)="white"{} _Season("Season",Float)=0 _Kind("Kind",Float)=0 }
 SubShader {
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Season,_Kind;
 float4 frag(v2f_img i):SV_Target {
     float4 src=tex2D(_MainTex,i.uv);
     float l=dot(src.rgb,float3(.26,.65,.09));
     float leaf=smoothstep(.001,.025,src.g-src.r*.9);
     float3 c=src.rgb;
     if(_Season==1){
         float3 autumn=lerp(float3(1,.17,.025),float3(1,.65,.06),saturate(l*2+i.uv.x*.35));
         if(_Kind==2)autumn=float3(1,.72,.13);
         if(_Kind==4)c=lerp(c,l*float3(1.46,.78,.28),.74);
         else if(_Kind!=0)c=lerp(c,autumn*l*1.52,leaf);
     }else if(_Season==2){
         float snow=smoothstep(.03,.44,l);
         if(_Kind==4){
             float exposed=saturate((src.r-src.g)*10);
             c=lerp(float3(.45,.55,.69),float3(.97,.98,1),snow)*lerp(1,.48,exposed);
         }else{
             c=lerp(c*float3(.56,.65,.77),float3(.77,.85,.96),leaf*saturate(snow*1.6+.12));
         }
     }else if(_Season==3){
         c=lerp(c,c*float3(1.14,1.31,.91)+float3(.018,.021,.004),_Kind==4?.64:leaf);
     }
     return float4(c,src.a);
 }
 ENDCG
 }
 }
}
