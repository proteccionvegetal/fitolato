using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace FitoLab {
 internal sealed class NeoScroll : Control {
  readonly bool vertical;
  int max,page=1,value,startPointer,startValue;
  bool dragging,hover;
  internal event EventHandler Moved;
  internal NeoScroll(bool verticalDirection){
   vertical=verticalDirection;Width=16;Height=16;TabStop=true;
   AccessibleName=vertical?"Desplazamiento vertical":"Desplazamiento horizontal";
   AccessibleRole=AccessibleRole.ScrollBar;
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
  }
  internal int Value {get{return value;}}
  internal void Range(int maximum,int visible,int position){
   int p=Math.Max(1,visible),n=Math.Max(0,maximum),s=Math.Min(n,Math.Max(0,position));
   if(p==page&&n==max&&s==value)return;
   page=p;max=n;value=s;Invalidate();
  }
  internal void Jump(int n){
   int next=Math.Max(0,Math.Min(max,n));
   if(next==value)return;
   value=next;Invalidate();var handler=Moved;if(handler!=null)handler(this,EventArgs.Empty);
  }
  int Length {get{return Math.Max(1,(vertical?Height:Width)-4);}}
  int Thumb {get{return Math.Min(Length,Math.Max(21,(int)((double)Length*page/(page+max))));}}
  int Position {get{return max==0?2:2+(int)Math.Round((Length-Thumb)*(double)value/max);}}
  int Axis(Point p){return vertical?p.Y:p.X;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Theme.Rail);g.SmoothingMode=SmoothingMode.AntiAlias;
   float d=g.DpiX/96f, cross=vertical?Width:Height;
   float middle=cross/2,r=Math.Max(2.3f,2.5f*d);
   using(var track=new Pen(Theme.Line,Math.Max(1,1.1f*d))){
    if(vertical)g.DrawLine(track,middle,3,middle,Height-3);else g.DrawLine(track,3,middle,Width-3,middle);
   }
   var rect=vertical?new RectangleF(middle-r,Position,2*r,Thumb):new RectangleF(Position,middle-r,Thumb,2*r);
   var col=SystemInformation.HighContrast?SystemColors.Highlight:dragging||hover||Focused?Theme.Accent:Color.FromArgb(82,151,165);
   using(var pen=new Pen(col,2*r)){pen.StartCap=pen.EndCap=LineCap.Round;
    if(vertical)g.DrawLine(pen,middle,rect.Top+r,middle,Math.Max(rect.Top+r,rect.Bottom-r));
    else g.DrawLine(pen,rect.Left+r,middle,Math.Max(rect.Left+r,rect.Right-r),middle);
   }
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-1,-1));
  }
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||max==0)return;Focus();
   int a=Axis(e.Location);if(a<Position||a>Position+Thumb){Jump(value+(a<Position?-page:page));return;}
   startPointer=a;startValue=value;dragging=true;Capture=true;Invalidate();
  }
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragging)Jump(startValue+(int)Math.Round((Axis(e.Location)-startPointer)*(double)max/Math.Max(1,Length-Thumb)));}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;Invalidate();}
  protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){dragging=false;Invalidate();}}
  protected override void OnMouseWheel(MouseEventArgs e){Jump(value-(int)(e.Delta/120.0*Math.Max(3,page/4)));}
  protected override bool IsInputKey(Keys key){switch(key&Keys.KeyCode){case Keys.Up:case Keys.Down:case Keys.Left:case Keys.Right:case Keys.PageUp:case Keys.PageDown:case Keys.Home:case Keys.End:return true;default:return base.IsInputKey(key);}}
  protected override void OnKeyDown(KeyEventArgs e){
   base.OnKeyDown(e);
   switch(e.KeyCode){
    case Keys.Up:case Keys.Left:Jump(value-Math.Max(1,page/10));break;
    case Keys.Down:case Keys.Right:Jump(value+Math.Max(1,page/10));break;
    case Keys.PageUp:Jump(value-page);break;case Keys.PageDown:Jump(value+page);break;
    case Keys.Home:Jump(0);break;case Keys.End:Jump(max);break;
    default:return;
   }
   e.Handled=true;
  }
 }
 internal sealed class ContentScroll:Panel {
  readonly Panel clip=new Panel{Dock=DockStyle.Fill,BackColor=Theme.Canvas};
  readonly NeoScroll bar=new NeoScroll(true){Dock=DockStyle.Right,Width=17,Visible=false};
  Control page;int minimum;
  internal bool HasScroll {get{return bar.Visible;}} internal int Offset {get{return bar.Value;}}
  internal ContentScroll(){
   TabStop=true;Controls.Add(clip);Controls.Add(bar);
   bar.Moved+=(s,e)=>Position();clip.SizeChanged+=(s,e)=>Reflow();
  }
  internal void SetPage(Control next){
   if(page==next)return;
   if(page!=null)clip.Controls.Remove(page);
   page=next;page.Dock=DockStyle.None;clip.Controls.Add(page);
   bar.Range(0,1,0);Reflow();
  }
  internal void SetMinimum(int pixels){minimum=pixels;Reflow();}
  internal void ScrollTo(int y){bar.Jump(y);}
  void Reflow(){
   if(page==null||clip.ClientSize.Height<1)return;
   bool wanted=minimum>clip.ClientSize.Height;
   if(bar.Visible!=wanted&&Visible)bar.Visible=wanted;
   int h=clip.ClientSize.Height;
   bar.Range(Math.Max(0,minimum-h),h,bar.Value);Position();
  }
  void Position(){if(page!=null)page.SetBounds(0,-bar.Value,Math.Max(1,clip.ClientSize.Width),Math.Max(minimum,clip.ClientSize.Height));}
  protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);if(bar.Visible)bar.Jump(bar.Value-e.Delta/2);}
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);}
  protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(Visible)Reflow();}
 }
 internal sealed class GridSkin:Panel {
  internal readonly DataGridView Table;
  readonly NeoScroll y=new NeoScroll(true){Dock=DockStyle.Right,Width=16,Visible=false};
  readonly NeoScroll x=new NeoScroll(false){Dock=DockStyle.Bottom,Height=16,Visible=false};
  bool pending,calibrating;
  int hoverRow=-1;
  readonly Timer reveal=new Timer{Interval=32};
  float enter=1;
  internal void Reveal(){
   if(!Table.IsHandleCreated||!Table.Visible||!Motion.Enabled){enter=1;return;}
   enter=0;reveal.Start();Table.Invalidate();
  }
  protected override void Dispose(bool disposing){if(disposing)reveal.Dispose();base.Dispose(disposing);}
  internal GridSkin(DataGridView table){
   Table=table;Dock=DockStyle.Fill;Margin=new Padding(0);BackColor=Theme.Panel;
   reveal.Tick+=(s,e)=>{enter=Math.Min(1,enter+.063f);if(enter>=1||!Motion.Enabled||!Table.Visible){enter=1;reveal.Stop();}Table.Invalidate();};
   table.CellMouseEnter+=(s,e)=>{var old=hoverRow;hoverRow=e.RowIndex;if(old>=0&&old<Table.Rows.Count)Table.InvalidateRow(old);if(hoverRow>=0)Table.InvalidateRow(hoverRow);};
   table.MouseLeave+=(s,e)=>{var old=hoverRow;hoverRow=-1;if(old>=0&&old<Table.Rows.Count)Table.InvalidateRow(old);};
   table.RowPostPaint+=(s,e)=>{
    int first=Math.Max(0,Table.FirstDisplayedScrollingRowIndex);
    int step=Math.Max(0,e.RowIndex-first);
    float lag=Math.Min(.37f,step*.04f);
    float p=Motion.Ease((enter-lag)/(1-lag));
    var isHover=e.RowIndex==hoverRow;
    int alpha=isHover?192:(int)(122*4*p*(1-p));
    if(alpha>0){
     using(var light=new SolidBrush(Color.FromArgb(alpha,Theme.Accent)))
      e.Graphics.FillRectangle(light,e.RowBounds.Left+1,e.RowBounds.Top+2,2,Math.Max(0,e.RowBounds.Height-4));
    }
   };
   table.ScrollBars=ScrollBars.None;
   Controls.Add(table);Controls.Add(x);Controls.Add(y);
   y.Moved+=(s,e)=>{try{if(Table.Rows.Count>0)Table.FirstDisplayedScrollingRowIndex=Math.Min(y.Value,Table.Rows.Count-1);}catch(InvalidOperationException){ }catch(ArgumentOutOfRangeException){ }Queue();};
   x.Moved+=(s,e)=>{try{Table.HorizontalScrollingOffset=x.Value;}catch(ArgumentOutOfRangeException){ }Queue();};
   table.RowsAdded+=(s,e)=>Queue();table.RowsRemoved+=(s,e)=>Queue();
   table.ColumnAdded+=(s,e)=>Queue();table.ColumnRemoved+=(s,e)=>Queue();table.ColumnWidthChanged+=(s,e)=>Queue();
   table.Scroll+=(s,e)=>Queue();table.SizeChanged+=(s,e)=>Queue();
   table.MouseWheel+=(s,e)=>{if(y.Visible)y.Jump(y.Value-3*e.Delta/120);};
  }
  protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);Queue();}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Queue();}
  void Queue(){
   if(pending||calibrating||!IsHandleCreated||!Visible||IsDisposed)return;
   pending=true;
   BeginInvoke((MethodInvoker)(()=>{pending=false;if(!IsDisposed)Balance();}));
  }
  void Balance(){
   if(calibrating||Table.ClientSize.Height<1||!Visible)return;
   calibrating=true;
   try{
    int cw=Table.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).Sum(c=>c.Width);
    int rows=Table.Rows.GetRowCount(DataGridViewElementStates.Visible);
    int taken=Table.ColumnHeadersVisible?Table.ColumnHeadersHeight:0;
    int rowHeight=Math.Max(1,Table.RowTemplate.Height);
    int hh=Math.Max(0,ClientSize.Height-taken);
    bool needsY=(long)rows*rowHeight>hh;
    bool needsX=cw>ClientSize.Width-(needsY?y.Width:0)-(Table.RowHeadersVisible?Table.RowHeadersWidth:0);
    if(needsX&&!needsY)needsY=(long)rows*rowHeight>hh-x.Height;
    if(y.Visible!=needsY)y.Visible=needsY;
    if(x.Visible!=needsX)x.Visible=needsX;
    int v=Math.Max(1,(Table.ClientSize.Height-taken)/rowHeight);
    y.Range(Math.Max(0,rows-v),v,Math.Max(0,Table.FirstDisplayedScrollingRowIndex));
    int w=Math.Max(1,Table.ClientSize.Width-(Table.RowHeadersVisible?Table.RowHeadersWidth:0));
    x.Range(Math.Max(0,cw-w),w,Table.HorizontalScrollingOffset);
   }finally{calibrating=false;}
  }
 }
}


