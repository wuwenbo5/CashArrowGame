using System;
using System.Collections.Generic;
using System.Linq;
namespace ArrowReplica {
 [Serializable] public class Level { public int GridXSize,GridYSize; public ArrowConfig[] Arrows; }
 [Serializable] public class ArrowConfig {public int[] Indices;public int ColorIndex;}
 public enum MoveKind{Moved,Escaped,Collision}
 public class Piece {public int Id,Dx,Dy;public List<int> Cells;public bool Escaped;}
 public class Move {public int Id;public List<int> Before;public MoveKind Kind;public bool CostHp;}
 public class Board {
  public readonly int Cols,Rows,Stage;public int Hp=3,MaxHp=3,EscapedCount; public List<Piece> Pieces=new List<Piece>();public List<Move> History=new List<Move>();public HashSet<int> CollisionCost=new HashSet<int>();
  public bool Won=>EscapedCount>=Pieces.Count;public bool Lost=>Hp<=0;
  public Board(Level level,int stage){Cols=level.GridXSize;Rows=level.GridYSize;Stage=stage;
   for(int i=0;i<level.Arrows.Length;i++){var cs=Expand(level.Arrows[i].Indices,Cols);int dx=0,dy=1;if(cs.Count>1){dx=Math.Sign(cs[0]%Cols-cs[1]%Cols);dy=Math.Sign(cs[0]/Cols-cs[1]/Cols);if(dy!=0)dx=0;}Pieces.Add(new Piece{Id=i,Dx=dx,Dy=dy,Cells=cs});}
  }
  public static int ResourceId(int stage,int count=100,int start=5){if(stage<=count)return Math.Max(1,stage);start=Math.Max(1,Math.Min(start,count));return start+(stage-count-1)%(count-start+1);}
  public static List<int> Expand(int[] waypoints,int cols){var result=new List<int>();if(waypoints.Length==0)return result;result.Add(waypoints[0]);for(int i=1;i<waypoints.Length;i++){int x=waypoints[i-1]%cols,y=waypoints[i-1]/cols,xx=waypoints[i]%cols,yy=waypoints[i]/cols;while(y!=yy){y+=Math.Sign(yy-y);result.Add(x+y*cols);}while(x!=xx){x+=Math.Sign(xx-x);result.Add(x+y*cols);}}return result;}
  public int Occupant(int cell,int except){foreach(var p in Pieces)if(p.Id!=except&&!p.Escaped&&p.Cells.Contains(cell))return p.Id;return -1;}
  public MoveKind Step(Piece p,List<int> current,out List<int> next){
   next=new List<int>(current);if(current.Count==0||current.All(c=>c==-1))return MoveKind.Escaped;
   int lead=current.FindIndex(c=>c!=-1),cell=current[lead],x=cell%Cols+lead*p.Dx+p.Dx,y=cell/Cols+lead*p.Dy+p.Dy;
   int n=x<0||x>=Cols||y<0||y>=Rows?-1:x+y*Cols;
   if(n!=-1){for(int i=0;i<current.Count-1;i++)if(current[i]==n)return MoveKind.Collision;
    if(!(current.Count>1&&n==current[current.Count-1])&&Occupant(n,p.Id)>=0)return MoveKind.Collision;}
   next.Insert(0,n);next.RemoveAt(next.Count-1);return next.All(c=>c==-1)?MoveKind.Escaped:MoveKind.Moved;
  }
  public bool CanEscape(int id){var p=Pieces[id];if(p.Escaped)return false;var cs=new List<int>(p.Cells);for(int i=0;i<Cols+Rows+cs.Count+4;i++){var k=Step(p,cs,out var ns);if(k==MoveKind.Collision)return false;if(k==MoveKind.Escaped)return true;cs=ns;}return false;}
  public int Hint(){foreach(var p in Pieces)if(CanEscape(p.Id))return p.Id;return -1;}
  public Move Click(int id){if(Won||Lost||id<0||id>=Pieces.Count||Pieces[id].Escaped)return null;var p=Pieces[id];var m=new Move{Id=id,Before=new List<int>(p.Cells)};var cs=new List<int>(p.Cells);
   for(int i=0;i<Cols+Rows+cs.Count+4;i++){var k=Step(p,cs,out var ns);if(k==MoveKind.Collision){m.Kind=k;m.CostHp=Stage!=1&&CollisionCost.Add(id);if(m.CostHp)Hp=Math.Max(0,Hp-1);p.Cells=new List<int>(m.Before);History.Add(m);return m;}cs=ns;if(k==MoveKind.Escaped){p.Escaped=true;p.Cells.Clear();EscapedCount++;m.Kind=k;History.Add(m);return m;}}
   throw new InvalidOperationException("Full escape exceeded native-derived bound");
  }
  public bool Undo(){if(History.Count==0)return false;var m=History[History.Count-1];History.RemoveAt(History.Count-1);var p=Pieces[m.Id];if(m.Kind==MoveKind.Escaped){p.Escaped=false;EscapedCount--;p.Cells=new List<int>(m.Before);}else if(m.Kind==MoveKind.Collision&&m.CostHp)Hp=Math.Min(MaxHp,Hp+1);else if(m.Kind==MoveKind.Moved)p.Cells=new List<int>(m.Before);return true;}
 }
}
