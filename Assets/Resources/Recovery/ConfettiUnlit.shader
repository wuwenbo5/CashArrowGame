// Unlit vertex-colour shader used by the rebuilt uigamesettlement confetti particle renderers.
// The original UIParticle bakes the standard particle meshes; this renders the same vertex colours
// through a camera into a transparent RenderTexture, displayed by a non-raycast RawImage.
Shader "ArrowReplica/ConfettiUnlit" {
 Properties { }
 SubShader {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
  Cull Off Lighting Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; };
   struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };
   v2f vert(appdata v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.color=v.color; return o; }
   fixed4 frag(v2f i):SV_Target { return i.color; }
   ENDCG
  }
 }
}
