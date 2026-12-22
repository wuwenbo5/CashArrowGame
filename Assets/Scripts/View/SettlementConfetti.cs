using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 // The original uigamesettlement carries 5 UnityEngine.ParticleSystem components below m_goWinParticle,
 // rendered by Coffee.UIExtensions.UIParticle (3 UIParticle components with m_Scale3D 100 / 100 / 80).
 // The replica has no UIParticle package: this class rebuilds the same emitters from the serialized
 // values (base-analysis-20261130/evidence/unity) and renders them through a transparent RenderTexture
 // so that Unity's own particle renderer (including the cannon Trail module) is used unchanged.
 public class SettlementConfetti:MonoBehaviour {
  public const int EmitterCount=5;
  public const float LeftScale=100f;
  public const float RightScale=100f;
  public const float RainScale=80f;
  public const int CannonBurst=16;
  public const int ConfettiBurst=45;
  public const float RainRate=32f;
  public const float RainDuration=10f;
  public const float BodyLifetimeMin=2f,BodyLifetimeMax=10f;

  Camera cam;
  RenderTexture target;
  RawImage view;
  Canvas canvas;
  Material material;
  ParticleSystem[] systems;
  int lastWidth,lastHeight;
  int totalParticles,peakParticles;
  int framesWithParticles;
  int[] emitterPeaks;
  public int TotalParticles=>totalParticles;
  public int PeakParticles=>peakParticles;
  public int FramesWithParticles=>framesWithParticles;
  public int ConfiguredEmitters=>systems==null?0:systems.Length;
  public int PeakFor(int index)=>(emitterPeaks!=null&&index>=0&&index<emitterPeaks.Length)?emitterPeaks[index]:0;
  public RenderTexture Target=>target;
  public Camera ViewCamera=>cam;
  public RawImage View=>view;

  public void Initialize(GameObject panel){
   canvas=panel.GetComponentInParent<Canvas>();
   var win=OriginalUi.Find(panel.transform,"m_goWinParticle");
   if(!win||!canvas)throw new InvalidOperationException("m_goWinParticle or Canvas missing");
   var winRect=(RectTransform)win;

   var left=OriginalUi.Find(win,"ParticleConffeti");
   var right=OriginalUi.Find(win,"ParticleConffeti (1)");
   var blast=OriginalUi.Find(win,"ConfettiBlastRainbow");
   if(!left||!right||!blast)throw new InvalidOperationException("UIParticle roots missing from uigamesettlement");

   // UIParticle (AutoScalingMode.Transform) overwrote the serialized zero localScale at runtime and
   // applied m_Scale3D when baking the mesh. Applying the same scale to the transform gives Unity's
   // hierarchy-aware ParticleSystem the identical final size.
   left.localScale=new Vector3(LeftScale,LeftScale,LeftScale);
   right.localScale=new Vector3(RightScale,RightScale,RightScale);
   blast.localScale=new Vector3(RainScale,RainScale,RainScale);

   var shader=Resources.Load<Shader>("Recovery/ConfettiUnlit");
   if(!shader)throw new InvalidOperationException("Recovery/ConfettiUnlit shader missing");
   material=new Material(shader){name="SettlementConfettiRuntime"};

   // Original hierarchy below each UIParticle root (local positions are all zero):
   //   ParticleConffeti      > NAConfettiCannonRainbow (1) [scale 3, rotX -90] > Confetti
   //   ParticleConffeti (1)  > NAConfettiCannonRainbow (1) [scale 3, rotX -90] > Confetti
   //   ConfettiBlastRainbow  > NAConfettiRainRainbow       [scale 2]         (box shaped rain)
   var lc=Child(left,"NAConfettiCannonRainbow (1)",Quaternion.Euler(-90f,0f,0f),Vector3.one*3f);
   var lf=Child(lc,"Confetti",Quaternion.identity,Vector3.one);
   var rc=Child(right,"NAConfettiCannonRainbow (1)",Quaternion.Euler(-90f,0f,0f),Vector3.one*3f);
   var rf=Child(rc,"Confetti",Quaternion.identity,Vector3.one);
   var rain=Child(blast,"NAConfettiRainRainbow",Quaternion.identity,Vector3.one*2f);

   systems=new ParticleSystem[EmitterCount];emitterPeaks=new int[EmitterCount];
   systems[0]=BuildCannon(lc.gameObject,true);
   systems[1]=BuildConfetti(lf.gameObject);
   systems[2]=BuildCannon(rc.gameObject,true);
   systems[3]=BuildConfetti(rf.gameObject);
   systems[4]=BuildRain(rain.gameObject);
   foreach(var ps in systems)ps.Play();

   BuildView(panel);
  }

  static Transform Child(Transform parent,string name,Quaternion rotation,Vector3 scale){
   var go=new GameObject(name);var t=go.transform;t.SetParent(parent,false);t.localPosition=Vector3.zero;t.localRotation=rotation;t.localScale=scale;return t;
  }

  void BuildView(GameObject panel){
   var blocker=panel.transform.parent;
   var vgo=new GameObject("SettlementConfettiView",typeof(RectTransform),typeof(RawImage));
   var vrt=(RectTransform)vgo.transform;vrt.SetParent(panel.transform,false);vrt.anchorMin=Vector2.zero;vrt.anchorMax=Vector2.one;vrt.offsetMin=vrt.offsetMax=Vector2.zero;
   view=vgo.GetComponent<RawImage>();view.raycastTarget=false;view.color=Color.white;
   // The original UIParticle mesh is drawn above UIGameSettlement.Mask (order 1 vs order 0) and below
   // the title/claim. The old blocker-level RawImage sat under the full-screen 0.882 black Mask, which
   // dimmed all confetti to 12%. Put the view right after Mask inside the panel instead.
   var mask=OriginalUi.Find(panel.transform,"Mask");
   vgo.transform.SetSiblingIndex(mask?mask.GetSiblingIndex()+1:1);

   var cgo=new GameObject("SettlementConfettiCamera",typeof(Camera));
   cgo.transform.SetParent(blocker,false);
   cam=cgo.GetComponent<Camera>();
   cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(0,0,0,0);
   cam.cullingMask=~0;cam.nearClipPlane=.01f;cam.farClipPlane=100f;cam.depth=-100;cam.allowHDR=false;cam.allowMSAA=false;cam.useOcclusionCulling=false;
   cam.enabled=true;
   RebuildTarget();
   FitCamera();
  }

  void RebuildTarget(){
   int w=Mathf.Max(1,Screen.width),h=Mathf.Max(1,Screen.height);
   if(target&&lastWidth==w&&lastHeight==h)return;
   if(target){cam.targetTexture=null;target.Release();Destroy(target);}
   target=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32){name="SettlementConfettiRT",filterMode=FilterMode.Bilinear,useMipMap=false};
   target.Create();
   lastWidth=w;lastHeight=h;
   if(cam)cam.targetTexture=target;
   if(view)view.texture=target;
  }

  void FitCamera(){
   if(!canvas||!cam)return;
   var cr=(RectTransform)canvas.transform;var r=cr.rect;
   var scale=cr.lossyScale;
   // This RawImage lives inside UIGameSettlement and is scaled by the root pop (s). The emitters are
   // inside the same root too, so the camera also sees them at scale s. Divide the camera view by s
   // (ortho size x s) so the captured image is unscaled; the RawImage's root scale then applies the
   // pop exactly once, as the original UIParticle canvas mesh did.
   float s=Mathf.Abs(transform.localScale.x);if(s<.0001f)s=.0001f;
   cam.orthographicSize=Mathf.Max(.001f,r.height*scale.y*.5f*s);
   cam.aspect=Mathf.Max(.001f,r.width*scale.x/Mathf.Max(.001f,r.height*scale.y));
   var center=cr.TransformPoint(new Vector3(r.center.x,r.center.y,0f));
   cam.transform.SetPositionAndRotation(new Vector3(center.x,center.y,center.z-10f),cr.rotation);
  }

  void Update(){
   if(!cam)return;
   if(Screen.width!=lastWidth||Screen.height!=lastHeight)RebuildTarget();
   FitCamera();
   int count=0;
   for(int i=0;i<systems.Length;i++){var ps=systems[i];if(ps){int n=ps.particleCount;count+=n;if(n>emitterPeaks[i])emitterPeaks[i]=n;}}
   totalParticles=count;if(count>peakParticles)peakParticles=count;if(count>0)framesWithParticles++;
  }

  // --- original emitter values (base-analysis evidence/unity/objects 3ec5ecb...__62..71) ---
  static ParticleSystem.MinMaxCurve Range(float min,float max){return new ParticleSystem.MinMaxCurve(min,max);}
  // Unity converts world gravity into local simulation space by the hierarchy world scale. The original
  // UIParticle simulated at scale 1 and scaled the baked mesh instead, so compensate to keep the same
  // falling motion after applying m_Scale3D to the transform hierarchy.
  static ParticleSystem.MinMaxCurve Gravity(float hierarchyScale,float min,float max){return new ParticleSystem.MinMaxCurve(min*hierarchyScale,max*hierarchyScale);}
  static AnimationCurve Curve(float[] t,float[] v,float[] slope=null){
   var keys=new Keyframe[t.Length];
   for(int i=0;i<t.Length;i++)keys[i]=new Keyframe(t[i],v[i],slope!=null?slope[i]:0f,slope!=null?slope[i]:0f);
   return new AnimationCurve(keys);
  }
  public static Gradient Rainbow(){
   var g=new Gradient();
   g.SetKeys(new[]{
    new GradientColorKey(new Color(1f,1f,1f),0f),
    new GradientColorKey(new Color(1f,0f,.93103456f),.26509874f),
    new GradientColorKey(new Color(.07586217f,1f,0f),.512489f),
    new GradientColorKey(new Color(0f,1f,1f),.7246f),
    new GradientColorKey(new Color(1f,1f,0f),1f)
   },new[]{new GradientAlphaKey(1f,0f),new GradientAlphaKey(1f,1f)});
   return g;
  }

  static void Common(ParticleSystem ps,ParticleSystemRenderer pr){
   pr.enabled=true;pr.minParticleSize=0f;pr.maxParticleSize=.5f;pr.pivot=Vector3.zero;pr.sortMode=ParticleSystemSortMode.None;
   var main=ps.main;
   main.playOnAwake=false;main.loop=false;main.prewarm=false;main.duration=2.5f;
   main.maxParticles=1000;main.simulationSpace=ParticleSystemSimulationSpace.Local;
   main.scalingMode=ParticleSystemScalingMode.Hierarchy;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
   main.useUnscaledTime=false;main.simulationSpeed=1f;
  }

  ParticleSystem BuildCannon(GameObject go,bool trail){
   var ps=go.AddComponent<ParticleSystem>();var pr=go.GetComponent<ParticleSystemRenderer>();
   pr.enabled=false;Common(ps,pr);
   var main=ps.main;
   main.startLifetime=Range(.15f,.3f);                 // InitialModule state3 0.15..0.30
   main.startSpeed=Range(3f,16f);                      // 3..16
   main.startSize=new ParticleSystem.MinMaxCurve(.04f); // startSize 0.04
   main.startRotation=new ParticleSystem.MinMaxCurve(0f);
   main.startColor=new ParticleSystem.MinMaxGradient(Color.white);
   main.gravityModifier=Gravity(LeftScale*3f*canvas.scaleFactor,.3f,.3f); // scalar .3 constant, scale-compensated
   var em=ps.emission;em.enabled=true;em.rateOverTime=new ParticleSystem.MinMaxCurve(0f);em.rateOverDistance=new ParticleSystem.MinMaxCurve(0f);
   em.SetBursts(new[]{new ParticleSystem.Burst(0f,(short)CannonBurst){repeatInterval=.01f}}); // burst 16 @0
   var sh=ps.shape;sh.enabled=true;sh.shapeType=ParticleSystemShapeType.Cone;sh.angle=15f;sh.radius=.01f;sh.radiusThickness=1f;sh.arc=360f;
   sh.length=5f;sh.scale=Vector3.one;sh.rotation=Vector3.zero;sh.position=Vector3.zero;
   var sol=ps.sizeOverLifetime;sol.enabled=true;sol.separateAxes=false;sol.size=new ParticleSystem.MinMaxCurve(1f,Curve(new[]{0f,1f},new[]{1f,0f},new[]{0f,-2f})); // 1 -> 0
   var rol=ps.rotationOverLifetime;rol.enabled=true;rol.separateAxes=true;rol.x=new ParticleSystem.MinMaxCurve(0f);rol.y=new ParticleSystem.MinMaxCurve(0f);rol.z=Range(-.5236f,.5236f); // ±0.5236
   var lv=ps.limitVelocityOverLifetime;lv.enabled=true;lv.limit=new ParticleSystem.MinMaxCurve(0f);lv.dampen=.15f;lv.drag=new ParticleSystem.MinMaxCurve(0f);
   lv.multiplyDragByParticleSize=true;lv.multiplyDragByParticleVelocity=true;lv.separateAxes=false;
   if(trail){
    var tr=ps.trails;tr.enabled=true;tr.lifetime=.2f;tr.minVertexDistance=.05f;tr.ratio=.5f;tr.textureMode=ParticleSystemTrailTextureMode.Stretch;
    tr.mode=ParticleSystemTrailMode.PerParticle;tr.inheritParticleColor=true;tr.sizeAffectsWidth=true;tr.worldSpace=false;tr.dieWithParticles=true;
    tr.widthOverTrail=new ParticleSystem.MinMaxCurve(1f,Curve(new[]{0f,1f},new[]{1f,0f},new[]{-1f,-1f}));
   }
   pr.renderMode=ParticleSystemRenderMode.Stretch;pr.alignment=ParticleSystemRenderSpace.View;pr.sortingOrder=500;
   pr.sharedMaterials=trail?new[]{material,material}:new[]{material}; // second slot is the Trail Material
   return ps;
  }

  ParticleSystem BuildConfetti(GameObject go){
   var ps=go.AddComponent<ParticleSystem>();var pr=go.GetComponent<ParticleSystemRenderer>();
   pr.enabled=false;Common(ps,pr);
   var main=ps.main;
   main.startLifetime=Range(.8f,1.6f);
   main.startSpeed=Range(1f,19f);
   main.startSize3D=true;main.startSizeX=new ParticleSystem.MinMaxCurve(.1f);main.startSizeY=Range(.1f,.2f);main.startSizeZ=Range(.1f,.2f);
   main.startRotation3D=true;
   main.startRotationX=Range(0f,6.283185f);main.startRotationY=Range(0f,6.283185f);main.startRotationZ=Range(0f,6.283185f);
   // Original MinMaxGradient.minMaxState=4 => RandomColor (the Gradient values are sampled randomly per particle).
   var rainbow=new ParticleSystem.MinMaxGradient(Rainbow());rainbow.mode=ParticleSystemGradientMode.RandomColor;main.startColor=rainbow;
   main.gravityModifier=Gravity(LeftScale*3f*canvas.scaleFactor,.1f,.3f);
   var em=ps.emission;em.enabled=true;em.rateOverTime=new ParticleSystem.MinMaxCurve(0f);em.SetBursts(new[]{new ParticleSystem.Burst(0f,(short)ConfettiBurst){repeatInterval=.01f}});
   var sh=ps.shape;sh.enabled=true;sh.shapeType=ParticleSystemShapeType.Cone;sh.angle=10f;sh.radius=.04f;sh.radiusThickness=1f;sh.arc=360f;
   sh.length=5f;sh.scale=Vector3.one;sh.rotation=Vector3.zero;sh.position=Vector3.zero;
   var sol=ps.sizeOverLifetime;sol.enabled=true;sol.separateAxes=false;
   sol.size=new ParticleSystem.MinMaxCurve(1f,Curve(new[]{0f,.49136528f,.77710778f,1f},new[]{.49536866f,1f,.95407265f,.011976242f},new[]{1.512198f,.04399418f,-.65813744f,-5.8425283f}));
   // Rotation over lifetime: original Z = multiplier PI × [curve 1→.52596 max / -0.92547→-0.56386 min].
   var rol=ps.rotationOverLifetime;rol.enabled=true;rol.separateAxes=true;rol.x=new ParticleSystem.MinMaxCurve(0f);rol.y=new ParticleSystem.MinMaxCurve(0f);
   rol.z=new ParticleSystem.MinMaxCurve(3.14159f,Curve(new[]{0f,1f},new[]{-.92547f,-.56386f}),Curve(new[]{0f,1f},new[]{1f,.5259579f}));
   var vel=ps.velocityOverLifetime;vel.enabled=true;vel.x=new ParticleSystem.MinMaxCurve(0f);vel.y=new ParticleSystem.MinMaxCurve(0f);vel.z=new ParticleSystem.MinMaxCurve(.5f);
   var lv=ps.limitVelocityOverLifetime;lv.enabled=true;lv.limit=new ParticleSystem.MinMaxCurve(.5f);lv.dampen=.15f;lv.drag=new ParticleSystem.MinMaxCurve(0f);
   lv.multiplyDragByParticleSize=true;lv.multiplyDragByParticleVelocity=true;lv.separateAxes=false;
   pr.renderMode=ParticleSystemRenderMode.Billboard;pr.alignment=ParticleSystemRenderSpace.World;pr.sortingOrder=500;
   pr.sharedMaterials=new[]{material};
   return ps;
  }

  ParticleSystem BuildRain(GameObject go){
   var ps=go.AddComponent<ParticleSystem>();var pr=go.GetComponent<ParticleSystemRenderer>();
   pr.enabled=false;Common(ps,pr);
   var main=ps.main;
   main.loop=true;main.duration=RainDuration;
   main.startLifetime=Range(BodyLifetimeMin,BodyLifetimeMax);
   main.startSpeed=new ParticleSystem.MinMaxCurve(1f);
   main.startSize3D=true;main.startSizeX=new ParticleSystem.MinMaxCurve(.1f);main.startSizeY=Range(.1f,.2f);main.startSizeZ=Range(.1f,.2f);
   main.startRotation3D=true;
   main.startRotationX=Range(0f,6.283185f);main.startRotationY=Range(0f,6.283185f);main.startRotationZ=Range(0f,6.283185f);
   var rainbow=new ParticleSystem.MinMaxGradient(Rainbow());rainbow.mode=ParticleSystemGradientMode.RandomColor;main.startColor=rainbow;
   main.gravityModifier=Gravity(RainScale*2f*canvas.scaleFactor,.1f,.4f);
   var em=ps.emission;em.enabled=true;em.rateOverTime=new ParticleSystem.MinMaxCurve(RainRate);em.SetBursts(new ParticleSystem.Burst[0]);
   var sh=ps.shape;sh.enabled=true;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(12f,.2f,1f); // original Box shape.scale
   sh.angle=10f;sh.radius=.91f;sh.radiusThickness=0f;sh.randomDirectionAmount=1f;sh.rotation=Vector3.zero;sh.position=Vector3.zero;
   var sol=ps.sizeOverLifetime;sol.enabled=true;sol.separateAxes=false;
   sol.size=new ParticleSystem.MinMaxCurve(1f,Curve(new[]{0f,.49136528f,.77710778f,1f},new[]{.17365269f,1f,.95407265f,.011976242f},new[]{4.8109493f,.04399418f,-.65813744f,-5.8425283f}));
   var rol=ps.rotationOverLifetime;rol.enabled=true;rol.separateAxes=true;rol.x=new ParticleSystem.MinMaxCurve(0f);rol.y=new ParticleSystem.MinMaxCurve(0f);
   rol.z=new ParticleSystem.MinMaxCurve(3.14159f,Curve(new[]{0f,1f},new[]{-.92547f,-.56386f}),Curve(new[]{0f,1f},new[]{1f,.5259579f}));
   var lv=ps.limitVelocityOverLifetime;lv.enabled=true;lv.limit=new ParticleSystem.MinMaxCurve(2f);lv.dampen=.15f;lv.drag=new ParticleSystem.MinMaxCurve(0f);
   lv.multiplyDragByParticleSize=true;lv.multiplyDragByParticleVelocity=true;lv.separateAxes=false;
   pr.renderMode=ParticleSystemRenderMode.Billboard;pr.alignment=ParticleSystemRenderSpace.World;pr.sortingOrder=0;
   pr.sharedMaterials=new[]{material};
   return ps;
  }

  void OnDestroy(){
   // The camera GameObject and the RawImage view are children of the modal blocker and are destroyed
   // with it. Do not Destroy the camera again from inside this parent's destruction callback.
   if(cam){cam.targetTexture=null;cam.enabled=false;cam=null;}
   if(target){target.Release();Destroy(target);target=null;}
   if(material){Destroy(material);material=null;}
  }


  public string ColorStats(){
   var sb=new System.Text.StringBuilder("COLOR_STATS");
   for(int i=0;i<systems.Length;i++){var ps=systems[i];if(!ps)continue;int n=ps.particleCount;if(n==0){sb.Append(" ps"+i+"=0");continue;}
    var arr=new ParticleSystem.Particle[n];n=ps.GetParticles(arr);int colored=0;var seen=new HashSet<int>();
    for(int k=0;k<n;k++){var c=arr[k].GetCurrentColor(ps);if(Mathf.Max(c.r,Mathf.Max(c.g,c.b))-Mathf.Min(c.r,Mathf.Min(c.g,c.b))>18)colored++;if(seen.Count<6)seen.Add((c.r<<16)|(c.g<<8)|c.b);}
    sb.Append(" ps"+i+" n="+n+" colored="+colored+" samples=");foreach(int v in seen)sb.Append("("+(v>>16)+","+((v>>8)&255)+","+(v&255)+")");
    if(i==1){var gm=ps.main.startColor;sb.Append(" startMode="+gm.mode+" gradient@0="+gm.gradient.Evaluate(0f)+" @.3="+gm.gradient.Evaluate(.3f)+" @.5="+gm.gradient.Evaluate(.5f)+" @.8="+gm.gradient.Evaluate(.8f)+" @1="+gm.gradient.Evaluate(1f));}}
   return sb.ToString();
  }
  public int ColoredParticles(){
   int colored=0;
   for(int i=0;i<systems.Length;i++){var ps=systems[i];if(!ps||ps.particleCount==0)continue;var arr=new ParticleSystem.Particle[ps.particleCount];int n=ps.GetParticles(arr);for(int k=0;k<n;k++){var c=arr[k].GetCurrentColor(ps);if(Mathf.Max(c.r,Mathf.Max(c.g,c.b))-Mathf.Min(c.r,Mathf.Min(c.g,c.b))>18)colored++;}}
   return colored;
  }
  public string Describe(){
   if(!cam||!target||!canvas)return "confetti-not-initialized";
   var cr=(RectTransform)canvas.transform;var r=cr.rect;
   var d="canvasRect="+r.width.ToString("F1")+"x"+r.height.ToString("F1")+" center="+r.center.ToString("F1")+" canvasPos="+cr.position.ToString("F2")+" lossy="+cr.lossyScale.ToString("F3")
    +" camPos="+cam.transform.position.ToString("F1")+" ortho="+cam.orthographicSize.ToString("F1")+" aspect="+cam.aspect.ToString("F3")+" camEn="+cam.enabled+" camRot="+cam.transform.rotation.eulerAngles.ToString("F1")
    +" rt="+target.width+"x"+target.height+" rtBound="+(cam.targetTexture==target)+" mask="+cam.cullingMask+" clear="+cam.clearFlags+"/"+cam.backgroundColor.ToString("F2");
   for(int i=0;i<systems.Length;i++){var ps=systems[i];if(!ps)continue;var pr=ps.GetComponent<ParticleSystemRenderer>();var arr=new ParticleSystem.Particle[ps.particleCount];int n=ps.particleCount>0?ps.GetParticles(arr):0;string wp="";if(n>0)wp=" world0="+ps.transform.TransformPoint(arr[0].position).ToString("F0")+" size0="+arr[0].GetCurrentSize(ps).ToString("F2")+" colorA0="+arr[0].GetCurrentColor(ps).a.ToString("F2");
    var b=pr.bounds;
    d+=" | ps"+i+"("+ps.gameObject.name+") n="+n+" play="+ps.isPlaying+" prEn="+pr.enabled+" isVisible="+pr.isVisible+" scale="+ps.transform.lossyScale.ToString("F2")+" mat="+(pr.sharedMaterial?pr.sharedMaterial.name:"null")+wp+" bounds="+b.center.ToString("F0")+"/"+b.size.ToString("F0");if(n>0&&i==4){Vector3 vv=Vector3.zero;for(int k=0;k<n;k++)vv+=arr[k].velocity;d+=" avgVel="+(vv/n).ToString("F1")+" grav="+ps.main.gravityModifier.constantMin+"/"+ps.main.gravityModifier.constantMax+" sm="+ps.main.scalingMode;}}
   return d;
  }

  // Verification helper: count pixels written by the particle camera and their bounding box.
  public int SampleVisiblePixels(out int minX,out int minY,out int maxX,out int maxY){
   minX=minY=int.MaxValue;maxX=maxY=-1;
   if(!target)return 0;
   var previous=RenderTexture.active;var rt=target;RenderTexture.active=rt;
   var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
   tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
   var pixels=tex.GetPixels32();int count=0;
   for(int y=0;y<rt.height;y++)for(int x=0;x<rt.width;x++){if(pixels[y*rt.width+x].a>2){count++;if(x<minX)minX=x;if(x>maxX)maxX=x;if(y<minY)minY=y;if(y>maxY)maxY=y;}}
   RenderTexture.active=previous;Destroy(tex);
   return count;
  }
 }
}
