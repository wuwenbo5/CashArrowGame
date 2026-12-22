using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 public class LaunchGradient:MaskableGraphic {
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();var r=rectTransform.rect;
   var top=new Color(.73043275f,.64524740f,.94339621f,1);
   var bottom=new Color(.43921313f,.22895159f,.99056602f,1);
   vh.AddVert(new Vector2(r.xMin,r.yMin),bottom,Vector2.zero);
   vh.AddVert(new Vector2(r.xMin,r.yMax),top,Vector2.zero);
   vh.AddVert(new Vector2(r.xMax,r.yMax),top,Vector2.zero);
   vh.AddVert(new Vector2(r.xMax,r.yMin),bottom,Vector2.zero);
   vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
  }
 }
}
