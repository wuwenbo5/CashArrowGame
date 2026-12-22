using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace ArrowReplica {
 public class BoardGraphic:MaskableGraphic,IPointerDownHandler,IPointerClickHandler,IScrollHandler,IDragHandler {
  public Board Board;public BoardDotGraphic Dots;public System.Action<int> Click;public int HintId=-1,CollisionId=-1,ComboId=-1,ComboIndex;public bool Routes,Busy;public float Zoom=1;public Vector2 Pan;public List<Vector2> Moving;public int MovingId=-1;
  public System.Action<int> ArrowPointerDown;
  static readonly Color[] ComboColors={new Color(.176f,.612f,1),new Color(.18f,.902f,.42f),new Color(1,.69f,.125f),new Color(.659f,.333f,.969f),new Color(.133f,.827f,.933f),new Color(1,.365f,.635f)};
  float Cell=>Mathf.Min(rectTransform.rect.width/(Board.Cols+1),rectTransform.rect.height/(Board.Rows+1))*Zoom;
  public float CellSize=>Cell;
  public override void SetVerticesDirty(){base.SetVerticesDirty();if(Dots)Dots.SetVerticesDirty();}
  public Vector2 Pos(int cell){return new Vector2((cell%Board.Cols-(Board.Cols-1)*.5f)*Cell,(cell/Board.Cols-(Board.Rows-1)*.5f)*Cell)+Pan;}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();if(Board==null)return;foreach(var p in Board.Pieces){if(p.Escaped&&p.Id!=MovingId)continue;var ps=p.Id==MovingId&&Moving!=null?Moving:p.Cells.ConvertAll(Pos);if(ps.Count<2)continue;Color col=p.Id==CollisionId?new Color(1,.28f,.32f):p.Id==HintId?new Color(.52f,.3f,1):p.Id==ComboId?ComboColors[Mathf.Clamp(ComboIndex,0,5)]:Color.black;float line=Cell*.27f;for(int i=1;i<ps.Count;i++){Line(vh,ps[i-1],ps[i],line,col);Circle(vh,ps[i],line*.5f,col);}Vector2 dir=new Vector2(p.Dx,p.Dy);Vector2 head=ps[0],side=new Vector2(-dir.y,dir.x);Triangle(vh,head+dir*Cell*.27f,head-dir*Cell*.15f+side*Cell*.24f,head-dir*Cell*.15f-side*Cell*.24f,col);if(Routes){var end=head+dir*Cell*(Board.Cols+Board.Rows);Line(vh,head,end,Cell*.025f,new Color(.5f,.4f,1,.4f));}}
  }
  static void Line(VertexHelper vh,Vector2 a,Vector2 b,float w,Color color){var d=(b-a).normalized;var s=new Vector2(-d.y,d.x)*w*.5f;int i=vh.currentVertCount;vh.AddVert(a+s,color,Vector2.zero);vh.AddVert(a-s,color,Vector2.zero);vh.AddVert(b-s,color,Vector2.zero);vh.AddVert(b+s,color,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
  static void Circle(VertexHelper vh,Vector2 c,float r,Color color){for(int i=0;i<12;i++)Triangle(vh,c,c+new Vector2(Mathf.Cos(i*Mathf.PI/6),Mathf.Sin(i*Mathf.PI/6))*r,c+new Vector2(Mathf.Cos((i+1)*Mathf.PI/6),Mathf.Sin((i+1)*Mathf.PI/6))*r,color);}
  static void Triangle(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Color color){int i=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);vh.AddVert(c,color,Vector2.zero);vh.AddTriangle(i,i+1,i+2);}
  public int PieceAt(Vector2 pt){if(Board==null)return -1;float best=Cell*.55f;int id=-1;foreach(var p in Board.Pieces)if(!p.Escaped)for(int i=1;i<p.Cells.Count;i++){var a=Pos(p.Cells[i-1]);var b=Pos(p.Cells[i]);float t=Mathf.Clamp01(Vector2.Dot(pt-a,b-a)/(b-a).sqrMagnitude);float dist=Vector2.Distance(pt,Vector2.Lerp(a,b,t));if(dist<best){best=dist;id=p.Id;}}return id;}
  public void OnPointerDown(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left)return;if(RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var pt)){int id=PieceAt(pt);if(id>=0)ArrowPointerDown?.Invoke(id);}}
  public void OnPointerClick(PointerEventData e){if(Board==null||e.dragging||e.button!=PointerEventData.InputButton.Left)return;if(RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var pt)){int id=PieceAt(pt);if(id>=0)Click?.Invoke(id);}}
  public void OnScroll(PointerEventData e){Zoom=Mathf.Clamp(Zoom+e.scrollDelta.y*.1f,.5f,3);SetVerticesDirty();}
  public void OnDrag(PointerEventData e){Pan+=e.delta/transform.lossyScale.x;SetVerticesDirty();}
 }
}
