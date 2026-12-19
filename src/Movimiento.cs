using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
namespace FitoLab {
 internal static class Motion {
  internal static bool SessionEnabled=true;
  [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr context);
  [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
  internal static void UseNativeDpi(){
   try{SetProcessDpiAwarenessContext(new IntPtr(-4));}
   catch(EntryPointNotFoundException){SetProcessDPIAware();}
  }
  [DllImport("user32.dll")]static extern bool SystemParametersInfo(uint action,uint param,out int value,uint flags);
  internal static bool Enabled {get{int val;return SessionEnabled&&!SystemInformation.HighContrast&&(!SystemParametersInfo(0x1042,0,out val,0)||val!=0);}}
  internal static float Ease(float f){f=Math.Max(0,Math.Min(1,f));return f*f*(3-2*f);}
 }
 internal sealed class NeonMenuRenderer:ToolStripProfessionalRenderer {
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
   using(var c=new SolidBrush(e.Item.Selected?Color.FromArgb(39,68,82):Theme.Rail))
    e.Graphics.FillRectangle(c,new Rectangle(Point.Empty,e.Item.Size));
  }
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){using(var c=new Pen(Theme.Line))e.Graphics.DrawRectangle(c,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);}
 }
 internal class GlowButton:Button {
  bool over,down,on; int step=100; int warmth; readonly Timer pulse;
  internal bool Chosen {get{return on;}set{if(on==value)return;on=value;step=Motion.Enabled?0:100;if(step<100)pulse.Start();Invalidate();}}
  internal GlowButton(){
   pulse=new Timer{Interval=18};pulse.Tick+=(s,e)=>{step=Math.Min(100,step+12);warmth=Math.Max(0,Math.Min(100,warmth+(over?15:-15)));if(step>=100&&warmth==(over?100:0))pulse.Stop();Invalidate();};
   FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;
  }
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;if(Motion.Enabled)pulse.Start();else warmth=100;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;down=false;if(Motion.Enabled)pulse.Start();else warmth=0;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){down=true;Invalidate();}}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   if(SystemInformation.HighContrast){base.OnPaint(e);return;}
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   float d=g.DpiX/96f;
   var full=new RectangleF(d,d,Width-2*d,Height-2*d);if(full.Width<3||full.Height<3)return;
   using(var backdrop=new SolidBrush(Parent==null?Theme.Panel:Parent.BackColor))g.FillRectangle(backdrop,ClientRectangle);
   bool primary=BackColor==Theme.Accent;
   var bg=primary?(down?Color.FromArgb(33,177,181):over?Color.FromArgb(102,239,236):Theme.Accent):
          down?Color.FromArgb(43,79,92):on?Color.FromArgb(31,63,75):Blend(BackColor,Color.FromArgb(45,63,76),Motion.Ease(warmth/100f));
   Color line=on?Color.FromArgb(112+(int)(120*Motion.Ease(step/100f)),Theme.Accent):over||Focused?Color.FromArgb(168,Theme.Accent):Theme.Line;
   g.SmoothingMode=SmoothingMode.None;
   using(var fill=new SolidBrush(bg))g.FillRectangle(fill,full);
   using(var pen=new Pen(line,d))g.DrawRectangle(pen,full.X,full.Y,full.Width,full.Height);
   var text=new Rectangle((int)(10*d),0,Math.Max(1,Width-(int)(20*d)),Height);
   var flags=TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix;
   if(TextAlign==ContentAlignment.MiddleCenter)flags|=TextFormatFlags.HorizontalCenter;
   TextRenderer.DrawText(g,Text,Font,text,Enabled?(primary?Theme.Rail:(on?Theme.Accent:Theme.Text)):Theme.Muted,flags);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-(int)(4*d),-(int)(4*d)));
  }
  static Color Blend(Color a,Color b,float p){return Color.FromArgb((int)(a.R+(b.R-a.R)*p),(int)(a.G+(b.G-a.G)*p),(int)(a.B+(b.B-a.B)*p));}
  protected override void Dispose(bool disposing){if(disposing)pulse.Dispose();base.Dispose(disposing);}
 }
 internal sealed class LemarOrbit:Control {
  readonly Stopwatch clock=Stopwatch.StartNew();
  readonly Timer time=new Timer{Interval=33};
  internal LemarOrbit(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
   AccessibleName="LemarScience";time.Tick+=(s,e)=>Invalidate();
  }
  protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(Visible&&Motion.Enabled)time.Start();else time.Stop();}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);if(Visible&&Motion.Enabled)time.Start();}
  // Original molecular mark from the MambrinCidex header SVG, translated to GDI+.
  static GraphicsPath Lobe(){
   var p=new GraphicsPath();
   p.AddBeziers(new[]{
    new PointF(268.9f,104.5f),new PointF(265f,104.5f),new PointF(262.5f,101.6f),new PointF(263f,98.2f),
    new PointF(263.4f,95.2f),new PointF(266.1f,92.1f),new PointF(266f,88.6f),
    new PointF(265.9f,84f),new PointF(262.4f,82.2f),new PointF(262.5f,77.9f),
    new PointF(262.7f,74.2f),new PointF(265.3f,71.6f),new PointF(269.2f,71.6f),
    new PointF(273f,71.6f),new PointF(275.8f,74.1f),new PointF(276.3f,77.8f),
    new PointF(277f,82.7f),new PointF(279.5f,86.1f),new PointF(283.7f,88.3f),
    new PointF(286.1f,89.6f),new PointF(289.6f,89.4f),new PointF(291.6f,92f),
    new PointF(294.1f,95.1f),new PointF(292.7f,99.2f),new PointF(289.6f,100.7f),
    new PointF(286.1f,102.4f),new PointF(283.5f,100.2f),new PointF(281.8f,97.4f),
    new PointF(279.5f,93.7f),new PointF(277.1f,90.2f),new PointF(273.8f,88.1f),
    new PointF(271.1f,86.4f),new PointF(269.9f,89.3f),new PointF(271f,92f),
    new PointF(272.2f,95.3f),new PointF(274.6f,96.7f),new PointF(274f,99.9f),
    new PointF(273.6f,102.7f),new PointF(271.3f,104.5f),new PointF(268.9f,104.5f)
   });
   p.CloseFigure();return p;
  }
  static GraphicsPath Leaf(){
   var p=new GraphicsPath();
   p.AddBezier(285.25f,99.65f,284.95f,95.55f,288.15f,92.3f,293.5f,92.55f);
   p.AddBezier(293.5f,92.55f,293.5f,97.35f,290.25f,100.7f,285.25f,99.65f);
   p.CloseFigure();return p;
  }
  static void Orbit(Graphics g,float spin,float rx,float ry,double phase,bool front,bool moving){
   var saved=g.Save();g.RotateTransform(spin);
   using(var trace=new Pen(Color.FromArgb(front?167:96,Theme.Accent),front?1f:.76f))
    g.DrawArc(trace,-rx,-ry,rx*2,ry*2,front?0:180,180);
   if(moving)for(int i=0;i<2;i++){
    double a=phase+Math.PI*i;
    float x=(float)Math.Cos(a)*rx,y=(float)Math.Sin(a)*ry;
    if(front!=(y>=0))continue;
    float r=i==0?1.72f:.92f;
    using(var glow=new SolidBrush(Color.FromArgb(54,Theme.Accent)))g.FillEllipse(glow,x-r-1.4f,y-r-1.4f,(r+1.4f)*2,(r+1.4f)*2);
    using(var dot=new SolidBrush(Color.FromArgb(198,255,249)))g.FillEllipse(dot,x-r,y-r,r*2,r*2);
   }
   g.Restore(saved);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float scale=Math.Min(Width/67f,Height/56f);
   g.TranslateTransform(Width/2f,Height/2f);g.ScaleTransform(scale,scale);
   bool moving=Motion.Enabled;double t=moving?clock.Elapsed.TotalSeconds:0;
   float a=28+(float)(t%23*360/23),b=-22-(float)(t%31*360/31);
   Orbit(g,a,27,12,t*1.3,false,moving);Orbit(g,b,22,10,Math.PI-t*1.05,false,moving);
   var mark=g.Save();g.ScaleTransform(.8794116f,.8794116f);g.TranslateTransform(-289.35f,-88.4f);
   using(var wing=Lobe())
   using(var leaf=Leaf())
   using(var right=wing.Clone() as GraphicsPath)
   using(var mirror=new Matrix(-1,0,0,1,578.7f,0))
   using(var light=new SolidBrush(Color.FromArgb(176,255,242)))
   using(var shade=new SolidBrush(Theme.Accent)){
    right.Transform(mirror);
    g.SetClip(leaf,CombineMode.Exclude);
    g.FillPath(light,wing);g.FillPath(shade,right);
    g.FillEllipse(shade,282.95f,89.4f,12.8f,12.8f);
    g.FillEllipse(light,286.9f,75.65f,4.9f,4.9f);
   }
   g.Restore(mark);
   Orbit(g,a,27,12,t*1.3,true,moving);Orbit(g,b,22,10,Math.PI-t*1.05,true,moving);
  }

  protected override void Dispose(bool disposing){if(disposing)time.Dispose();base.Dispose(disposing);}
 }
 internal sealed class DataTicker:Control {
  const string Caption="Fitolato   ·   LemarLab   ·   Protección Vegetal   ·   Fitopatología   ·   Epidemiología vegetal   ·   Curvas de progreso   ·   Estadística en R   ·   Registro de datos   ·   Ing. Agr. (Mgter.) Alfonso Lovato Echeverría";
  readonly Timer time=new Timer{Interval=33};
  readonly Stopwatch clock=Stopwatch.StartNew();
  internal DataTicker(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
   AccessibleName=Caption;BackColor=Theme.Rail;ForeColor=Theme.Muted;Font=new Font("Segoe UI",9,FontStyle.Regular);
   time.Tick+=(s,e)=>Invalidate();
  }
  protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(Visible&&Motion.Enabled)time.Start();else time.Stop();}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);if(Visible&&Motion.Enabled)time.Start();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float d=g.DpiX/96f;
   using(var line=new Pen(Theme.Line,d))g.DrawLine(line,0,0,Width,0);
   var flags=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix;
   int w=TextRenderer.MeasureText(g,Caption,Font,new Size(Int32.MaxValue,Height),flags).Width;
   if(w<1)return;
   int gap=(int)(42*d),period=w+gap;
   if(!Motion.Enabled){TextRenderer.DrawText(g,Caption,Font,new Rectangle((int)(12*d),0,Width,Height),ForeColor,flags|TextFormatFlags.EndEllipsis);return;}
   int offset=(int)(clock.Elapsed.TotalSeconds*44*d%period);
   for(int x=-offset;x<Width;x+=period)
    TextRenderer.DrawText(g,Caption,Font,new Rectangle(x,0,w,Height),ForeColor,flags|TextFormatFlags.NoClipping);
  }
  protected override void Dispose(bool disposing){if(disposing)time.Dispose();base.Dispose(disposing);}
 }
}





