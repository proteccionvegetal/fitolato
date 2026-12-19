using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
namespace FitoLab {
 internal sealed class OverviewPanel:Panel {
  readonly Plot graph=new Plot{AccessibleName="Curvas recientes del panel"};
  readonly Label source=new Label(), note=new Label();
  readonly Panel cards=new Panel{Dock=DockStyle.Top,Height=132,BackColor=Theme.Canvas};
  readonly OverviewCard metrics=new OverviewCard();
  readonly Action openData,openCurves,loadSample;
  internal OverviewPanel(Action data,Action curves,Action example){
   Text="Resumen";BackColor=Theme.Canvas;Padding=new Padding(17,8,17,14);
   openData=data;openCurves=curves;loadSample=example;
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Margin=new Padding(0),BackColor=Theme.Canvas};
   layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,132));
   layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,31));
   var tools=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,BackColor=Theme.Canvas,Padding=new Padding(0,2,0,0)};
   tools.Controls.Add(Button("Abrir tablas",openData));
   tools.Controls.Add(Button("Ir a Curvas",openCurves));
   tools.Controls.Add(Button("Ver ejemplo ficticio",loadSample));
   source.Dock=DockStyle.Top;source.Height=25;source.TextAlign=ContentAlignment.MiddleCenter;source.ForeColor=Theme.Muted;source.Text="Sin observaciones cargadas";
   note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.MiddleCenter;note.ForeColor=Theme.Muted;
   note.Text="Los indicadores describen las lecturas cargadas; no son una prueba de eficacia.";
   metrics.Dock=DockStyle.Fill;cards.Controls.Add(metrics);cards.Controls.Add(source);
   layout.Controls.Add(tools,0,0);layout.Controls.Add(cards,0,1);layout.Controls.Add(graph,0,2);layout.Controls.Add(note,0,3);
   Controls.Add(layout);
  }
  static GlowButton Button(string text,Action action){
   var b=new GlowButton{Text=text,AutoSize=true,Height=37,BackColor=Theme.Panel,Margin=new Padding(0,3,7,3),Padding=new Padding(9,0,9,0)};
   b.Click+=(s,e)=>{try{action();}catch(Exception ex){MessageBox.Show(b.FindForm(),ex.Message,"Resumen de Fitolato",MessageBoxButtons.OK,MessageBoxIcon.Warning);}};
   return b;
  }
  internal bool HasData{get{return graph.Series.Count>0;}}
  internal void UpdateFrom(Plot origin,string originText){
   graph.Series=origin.Series; graph.Bars=origin.Bars;graph.YLabel=origin.YLabel;
   int n=origin.Series.Count,lecturas=origin.Series.Sum(s=>s.Length),calculables=origin.Series.Count(s=>s.Length>1);
   metrics.SetData(n,lecturas,calculables);
   source.Text=originText;
   if(Visible)Replay();
  }
  internal void Replay(){metrics.Replay();graph.Replay();}
 }
 internal sealed class OverviewCard:Control {
  readonly Timer timer=new Timer{Interval=33};
  readonly Stopwatch clock=new Stopwatch();
  int plots,records,withArea,over=-1;float phase=1;
  internal OverviewCard(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
   BackColor=Theme.Canvas;AccessibleName="Indicadores de observación";
   timer.Tick+=(s,e)=>{phase=Math.Min(1,clock.ElapsedMilliseconds/900f);if(phase>=1||!Motion.Enabled||!Visible){phase=1;timer.Stop();}Invalidate();};
  }
  internal void SetData(int p,int n,int a){plots=p;records=n;withArea=a;AccessibleDescription=p+" parcelas, "+n+" lecturas, "+a+" parcelas con ABCPE calculable.";Invalidate();}
  internal void Replay(){phase=Motion.Enabled&&Visible&&plots>0?0:1;if(phase<1){clock.Restart();timer.Start();}Invalidate();}
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);int at=Math.Min(2,Math.Max(0,e.X*3/Math.Max(1,Width)));if(at==over)return;over=at;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=-1;Invalidate();}
  protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;var save=g.Save();float d=g.DpiX/96f;g.ScaleTransform(d,d);
   g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   float h=Height/d-8,w=(Width/d-18)/3;if(w<60||h<42){g.Restore(save);return;}
   using(var title=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var big=new Font("Segoe UI",29,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var sub=new Font("Segoe UI",11,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var line=new Pen(Theme.Line))
   using(var muted=new SolidBrush(Theme.Muted))
   using(var primary=new SolidBrush(Theme.Text))
   using(var cyan=new SolidBrush(Theme.Accent)){
    var titles=new[]{"Parcelas observadas","Lecturas registradas","ABCPE calculable"};
    var values=new[]{plots,records,withArea};
    var notes=new[]{"Series por parcela","Observaciones sin acumular","Parcelas con al menos dos fechas"};
    for(int i=0;i<3;i++){
     var r=new RectangleF(i*(w+9),1,w-1,h);
     using(var panel=new LinearGradientBrush(r,i==over?Color.FromArgb(46,68,83):Color.FromArgb(39,50,63),Theme.Rail,83f))g.FillRectangle(panel,r);
     if(i==over)using(var focus=new Pen(Theme.Accent))g.DrawRectangle(focus,r.X+.5f,r.Y+.5f,r.Width-1,r.Height-1);
     else g.DrawRectangle(line,r.X+.5f,r.Y+.5f,r.Width-1,r.Height-1);
     float ease=Motion.Ease(phase);
     using(var glow=new SolidBrush(Color.FromArgb(169,Theme.Accent)))g.FillRectangle(glow,r.X+1,r.Y+1,Math.Max(1,(r.Width-2)*ease),2);
     using(var fit=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap}){
      g.DrawString(titles[i],title,muted,new RectangleF(r.X+11,10,r.Width-20,25),fit);
      var value=plots==0?"—":(i==2?values[i]+"/"+plots:values[i].ToString("N0"));
      g.DrawString(value,big,primary,new RectangleF(r.X+9,28,r.Width-(i==2&&w>215?74:15),43),fit);
      g.DrawString(notes[i],sub,muted,new RectangleF(r.X+11,h-21,r.Width-21,20),fit);
     }
     if(i==2&&w>215&&h>70){
      var ring=new RectangleF(r.Right-65,r.Top+26,49,49);
      using(var track=new Pen(Color.FromArgb(62,81,96),4))g.DrawEllipse(track,ring);
      float sweep=plots==0?0:360f*withArea/plots*ease;
      if(sweep>0){
       using(var halo=new Pen(Color.FromArgb(35,Theme.Accent),9))g.DrawArc(halo,ring,-90,sweep);
       using(var active=new Pen(Theme.Accent,4)){active.StartCap=active.EndCap=LineCap.Round;g.DrawArc(active,ring,-90,sweep);}
      }
      g.DrawString(plots>0?(100.0*withArea/plots).ToString("0")+"%":"—",sub,cyan,new RectangleF(ring.X+6,ring.Y+17,42,18));
     }
    }
   }
   g.Restore(save);
  }
 }
}


