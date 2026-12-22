using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 // Kept below the arrow mesh; uses the original 32px Circle texture, including its alpha.
 public class BoardDotGraphic:MaskableGraphic {
  public BoardGraphic BoardView;
  struct Dot {public int Cell;public float Started;}
  readonly List<Dot> dots=new List<Dot>();
  List<LeaveCell> trail=new List<LeaveCell>();
  int nextLeave;
  float lastStarted=-1;
  Texture2D circle;
  public int PersistentCount=>dots.Count;
  public override Texture mainTexture=>circle?circle:(circle=Resources.Load<Texture2D>("Recovery/Textures/sharedassets1.assets_5"));

  public void Clear(){dots.Clear();trail.Clear();nextLeave=0;lastStarted=-1;SetVerticesDirty();}
  public void BeginEscape(Board board,int pieceId,IList<int> before){trail=CellDotTrail.Build(board,pieceId,before);nextLeave=0;AdvanceEscape(0);}
  public void AdvanceEscape(float traveledCells){
   while(nextLeave<trail.Count&&trail[nextLeave].Step<=traveledCells){
    lastStarted=Time.time;dots.Add(new Dot{Cell=trail[nextLeave++].Cell,Started=lastStarted});
   }
   SetVerticesDirty();
  }
  public void FinishEscape(){AdvanceEscape(float.PositiveInfinity);}
  void Update(){if(BoardView&&BoardView.Board!=null&&(lastStarted>=0&&Time.time-lastStarted<=.28f))SetVerticesDirty();}
  public static float Fade(float age){float t=Mathf.Clamp01(age/.14f);return .65f*(1-(1-t)*(1-t));}
  public static float Scale(float age){
   if(age<.18f){float t=Mathf.Clamp01(age/.18f)-1;float ease=1+2.70158f*t*t*t+1.70158f*t*t;return Mathf.LerpUnclamped(.25f,1.15f,ease);}
   float u=Mathf.Clamp01((age-.18f)/.08f);return Mathf.Lerp(1.15f,.7f,1-(1-u)*(1-u));
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();if(!BoardView||BoardView.Board==null)return;
   float diameter=BoardView.CellSize*(.32f/1.1f);
   // The original per-cell bottom sprite sits behind each occupied arrow cell.
   foreach(var piece in BoardView.Board.Pieces)if(!piece.Escaped)
    foreach(int cell in piece.Cells)if(cell>=0)Quad(vh,BoardView.Pos(cell),diameter,new Color(1,1,1,.45f));
   foreach(var dot in dots){float age=Mathf.Max(0,Time.time-dot.Started);Quad(vh,BoardView.Pos(dot.Cell),diameter*Scale(age),new Color(0,0,0,Fade(age)));}
  }
  static void Quad(VertexHelper vh,Vector2 center,float diameter,Color color){
   int i=vh.currentVertCount;float r=diameter*.5f;
   vh.AddVert(center+new Vector2(-r,-r),color,new Vector2(0,0));
   vh.AddVert(center+new Vector2(-r,r),color,new Vector2(0,1));
   vh.AddVert(center+new Vector2(r,r),color,new Vector2(1,1));
   vh.AddVert(center+new Vector2(r,-r),color,new Vector2(1,0));
   vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
  }
 }
}
