using System;
using UnityEngine;
using UnityEngine.UI;
namespace ArrowReplica {
 [Serializable] public class TutorialHandFrame {public float time,angle;public float[] vertices;}
 [Serializable] public class TutorialHandMesh {public float[] vertices,uvs;public int[] triangles;}
 [Serializable] public class TutorialHandData {public string animation;public bool loop;public float duration,boneRotation,boneY,shearX;public TutorialHandMesh mesh;public TutorialHandFrame[] rotateFrames,deformFrames;}
 // Original guide3 is a single reflected Spine bone with an unweighted deforming mesh.
 public class TutorialHandGraphic:MaskableGraphic {
  public TutorialHandData Data{get;private set;}
  Texture2D texture;
  float elapsed;
  public override Texture mainTexture=>texture?texture:s_WhiteTexture;
  public void Initialize(){Data=JsonUtility.FromJson<TutorialHandData>(Resources.Load<TextAsset>("Recovery/Data/TutorialHand").text);texture=Resources.Load<Texture2D>("Recovery/Textures/TutorialHand");raycastTarget=false;color=Color.white;ResetAnimation();}
  public void ResetAnimation(){elapsed=0;SetVerticesDirty();}
  void Update(){if(Data==null)return;elapsed=Mathf.Repeat(elapsed+Time.deltaTime,Data.duration);SetVerticesDirty();}
  public Vector2 VertexAt(int index,float time){
   float t=Mathf.Repeat(time,Data.duration);int a=t<Data.rotateFrames[1].time?0:1,b=a+1;
   float p=Mathf.InverseLerp(Data.rotateFrames[a].time,Data.rotateFrames[b].time,t);
   float r=(Mathf.Repeat(Data.boneRotation,360)+Mathf.Lerp(Data.rotateFrames[a].angle,Data.rotateFrames[b].angle,p))*Mathf.Deg2Rad;
   float x=Data.mesh.vertices[index*2]+Mathf.Lerp(Data.deformFrames[a].vertices[index*2],Data.deformFrames[b].vertices[index*2],p);
   float y=Data.mesh.vertices[index*2+1]+Mathf.Lerp(Data.deformFrames[a].vertices[index*2+1],Data.deformFrames[b].vertices[index*2+1],p);
   float sx=r+Data.shearX*Mathf.Deg2Rad;
   return new Vector2(Mathf.Cos(sx)*x-Mathf.Sin(r)*y,Mathf.Sin(sx)*x+Mathf.Cos(r)*y+Data.boneY);
  }
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();if(Data==null||!texture)return;
   for(int i=0;i<Data.mesh.vertices.Length/2;i++)vh.AddVert(VertexAt(i,elapsed),color,new Vector2(Data.mesh.uvs[i*2],1-Data.mesh.uvs[i*2+1]));
   // The reflected bone reverses winding relative to Spine's source triangles.
   for(int i=0;i<Data.mesh.triangles.Length;i+=3)vh.AddTriangle(Data.mesh.triangles[i],Data.mesh.triangles[i+2],Data.mesh.triangles[i+1]);
  }
 }
}
