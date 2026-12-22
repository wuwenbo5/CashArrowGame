using System.Collections.Generic;

namespace ArrowReplica {
 public struct LeaveCell {
  public readonly int Cell,Step;
  public LeaveCell(int cell,int step){Cell=cell;Step=step;}
 }

 // Grid-coordinate equivalent of the original fromPositions/toValidPositions difference.
 public static class CellDotTrail {
  public static List<LeaveCell> Build(Board board,int pieceId,IList<int> before){
   var trail=new List<LeaveCell>();
   var current=new List<int>(before);
   var piece=board.Pieces[pieceId];
   int limit=board.Cols+board.Rows+current.Count+4;
   for(int step=0;step<limit;step++){
    var kind=board.Step(piece,current,out var next);
    // A path that will bump/retract must not leave any permanent marks.
    if(kind==MoveKind.Collision)return new List<LeaveCell>();
    foreach(int cell in current)if(cell>=0&&!next.Contains(cell))trail.Add(new LeaveCell(cell,step));
    if(kind==MoveKind.Escaped)return trail;
    current=next;
   }
   throw new System.InvalidOperationException("Dot trail exceeded board escape bound");
  }
 }
}
