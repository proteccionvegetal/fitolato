using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace FitoLab {
 internal static class BrandArt {
  static readonly Color Cyan=Color.FromArgb(53,226,228);
  static readonly PointF[] Nodes={new PointF(-17,20),new PointF(-11,13),new PointF(-18,9),new PointF(-12,3),new PointF(-18,-5),new PointF(-12,-11),new PointF(-17,-18),new PointF(-6,-20),new PointF(-4,-3),new PointF(1,-12)};
  static readonly int[,] Bonds={{0,1},{1,2},{1,3},{2,3},{3,4},{4,5},{5,6},{5,7},{6,7},{3,8},{5,9},{7,9}};
  static readonly float[] Radius={3,2.7f,1.85f,3.2f,2.3f,2.8f,2.5f,3.1f,2.2f,1.5f};
  internal static void Glyph(Graphics g,Color main,Color accent,float phase,bool compact=false,bool animate=false,double seconds=0){
   if(phase<=0)return;
   if(compact){
    using(var p=new SolidBrush(main))
    using(var q=new SolidBrush(accent)){
     g.FillPolygon(p,new[]{new PointF(-18,21),new PointF(-18,-20),new PointF(19,-20),new PointF(24,-15),new PointF(19,-10),new PointF(-7,-10),new PointF(-7,-4),new PointF(13,-4),new PointF(17,0),new PointF(13,5),new PointF(-7,5),new PointF(-7,21)});
     g.FillEllipse(q,-21,16,15,15);g.FillEllipse(q,18,-19,9,9);
    }
    return;
   }
   var nodes=Nodes;
   if(animate){
    nodes=new PointF[Nodes.Length];
    for(int i=0;i<Nodes.Length;i++){
     var p=Nodes[i];bool attached=i>=7;float amp=attached?.82f:2.15f;
     float x=p.X+(float)Math.Sin(seconds*2.25+i*.76)*amp;
     float y=p.Y+(float)Math.Sin(seconds*1.72+i*.57)*amp*.54f;
     nodes[i]=new PointF(x,y);
    }
   }
   using(var pen=new Pen(Color.FromArgb((int)(main.A*.66f),main),2.1f)){
    pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
    for(int i=0;i<Bonds.GetLength(0);i++){var a=nodes[Bonds[i,0]];var b=nodes[Bonds[i,1]];g.DrawLine(pen,a,b);}
   }
   using(var fill=new LinearGradientBrush(new Point(-8,22),new Point(24,-23),main,accent)){
    g.FillPolygon(fill,new[]{new PointF(1,-21),new PointF(19,-21),new PointF(24,-17),new PointF(20,-12),new PointF(1,-12),new PointF(-1,-15)});
    g.FillPolygon(fill,new[]{new PointF(2,-6),new PointF(14,-6),new PointF(19,-2),new PointF(15,3),new PointF(2,3),new PointF(-1,0)});
   }
   for(int i=0;i<Nodes.Length;i++){
    var n=nodes[i];float r=Radius[i]*(animate?1f+.11f*(float)Math.Sin(seconds*3.1+i*.83):1f);
    Color color=n.Y<-7?accent:main;
    using(var dot=new SolidBrush(color))g.FillEllipse(dot,n.X-r,n.Y-r,2*r,2*r);
   }
   using(var dot=new SolidBrush(accent))g.FillEllipse(dot,18,-20.5f,4,4);
  }
  // Hand-built geometric display lettering based on the reference's proportions.
  static readonly PointF[][][] Word={
   new[]{new[]{new PointF(0,12),new PointF(0,0),new PointF(13,0)},new[]{new PointF(0,6),new PointF(10,6)}},
   new[]{new[]{new PointF(5,0),new PointF(5,12)}},
   new[]{new[]{new PointF(0,0),new PointF(14,0)},new[]{new PointF(7,0),new PointF(7,12)}},
   new[]{new[]{new PointF(2,0),new PointF(11,0),new PointF(13,2),new PointF(13,10),new PointF(11,12),new PointF(2,12),new PointF(0,10),new PointF(0,2),new PointF(2,0)}},
   new[]{new[]{new PointF(0,0),new PointF(0,12),new PointF(13,12)}},
   new[]{new[]{new PointF(0,12),new PointF(5.5f,0),new PointF(8.5f,0),new PointF(14,12)},new[]{new PointF(2.7f,8),new PointF(11.4f,8)}},
   new[]{new[]{new PointF(0,0),new PointF(14,0)},new[]{new PointF(7,0),new PointF(7,12)}},
   new[]{new[]{new PointF(2,0),new PointF(11,0),new PointF(13,2),new PointF(13,10),new PointF(11,12),new PointF(2,12),new PointF(0,10),new PointF(0,2),new PointF(2,0)}}
  };
  internal static void Wordmark(Graphics g,RectangleF box,Color color){
   if(color.A==0||box.Width<4||box.Height<4)return;
   var prev=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
   float sc=Math.Min(box.Width/133f,box.Height/17f);
   g.TranslateTransform(box.Left+(box.Width-125*sc)/2,box.Top+(box.Height-12*sc)/2);
   g.ScaleTransform(sc,sc);
   using(var pen=new Pen(color,1.95f)){
    pen.LineJoin=LineJoin.Round;pen.StartCap=LineCap.Square;pen.EndCap=LineCap.Square;
    for(int i=0;i<Word.Length;i++){
     foreach(var path in Word[i])g.DrawLines(pen,path);
     g.TranslateTransform(i==1?10:17,0);
    }
   }
   g.Restore(prev);
  }
  static PointF[] MakeLettersDust(){
   var points=new System.Collections.Generic.List<PointF>();
   float x=0;
   for(int i=0;i<Word.Length;i++){
    foreach(var path in Word[i]){
     for(int j=1;j<path.Length;j++){
      var a=path[j-1];var b=path[j];float dx=b.X-a.X,dy=b.Y-a.Y;
      int n=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(dx*dx+dy*dy)/1.16));
      for(int k=0;k<n;k++)points.Add(new PointF(a.X+x+dx*k/n,a.Y+dy*k/n));
     }
    }
    x+=i==1?10:17;
   }
   return points.ToArray();
  }
  static readonly PointF[] LetterDust=MakeLettersDust();
  static float Smooth(float v){v=Math.Max(0,Math.Min(1,v));return v*v*(3-2*v);}
  static float Sample(int i,int salt){unchecked{uint h=(uint)(i+1)*2654435761u+(uint)salt*2246822519u;h=(h^(h>>13))*1274126177u;return (h&65535u)/65535f;}}
  static readonly Color SmokeInk=Color.FromArgb(223,253,253);
  internal static Color WordInk {get{return SmokeInk;}}
  internal static void ParticleWord(Graphics g,RectangleF box,double seconds,float leave){
   float settle=Smooth(((float)seconds-.38f)/1.22f);
   bool exiting=leave>0;
   float age=exiting?leave:1-settle;
   float solid=Smooth((settle-.40f)/.60f)*(1-Smooth((leave-.06f)/.71f));
   float veil=exiting?Smooth(leave/.24f)*(1-Smooth((leave-.45f)/.55f)):Smooth(((float)seconds-.25f)/.28f)*(1-Smooth((settle-.67f)/.33f));
   float sc=Math.Min(box.Width/133f,box.Height/17f),motionScale=sc/1.8f;
   float left=box.Left+(box.Width-125*sc)/2,top=box.Top+(box.Height-12*sc)/2;
   if(veil>.01f){
    float drag=(float)(1-Math.Exp(-2.7*age));
    float diff=(float)Math.Sqrt(age);
    using(var brush=new SolidBrush(SmokeInk)){
     for(int i=0;i<LetterDust.Length;i++){
      var p=LetterDust[i];
      float strand=(float)Math.Sin(p.X*.11+age*4.2+p.Y*.12);
      float curl=(float)Math.Sin(p.X*.17+p.Y*.31-age*5.0);
      float lateral=(Sample(i,7)-.5f)*22f*drag+strand*(4f+age*6f)*diff;
      float lift=(6f+Sample(i,3)*21f)*drag+15f*age*age+curl*3.2f*diff;
      float x=left+p.X*sc+lateral*motionScale,y=top+p.Y*sc-lift*motionScale;
      float density=veil*(.41f+.59f*Sample(i,4))*(1-.35f*age);
      float core=Math.Max(.37f,(.65f+Sample(i,1)*.65f+age*.32f)*motionScale);
      float outer=core*(1.8f+age*.55f);
      brush.Color=Color.FromArgb((int)(density*(20+15*(1-age))),SmokeInk);
      g.FillEllipse(brush,x-outer,y-outer,2*outer,2*outer);
      brush.Color=Color.FromArgb((int)(density*(88-40*age)),SmokeInk);
      g.FillEllipse(brush,x-core,y-core,2*core,2*core);
     }
    }
   }
   Wordmark(g,box,Color.FromArgb((int)(255*solid),SmokeInk));
  }
  internal static void HeaderWord(Graphics g,RectangleF box,double elapsed,bool enabled){
   double t=elapsed%12.0;
   if(!enabled||t<9.4){Wordmark(g,box,SmokeInk);return;}
   if(t<10.3){ParticleWord(g,box,3.0,(float)((t-9.4)/.90));return;}
   ParticleWord(g,box,.27+(t-10.3)*.85,0);
  }

  internal static void Board(string dest){
   using(var bitmap=new Bitmap(640,322,PixelFormat.Format32bppArgb))
   using(var g=Graphics.FromImage(bitmap)){
    g.Clear(Theme.Rail);
    Draw(g,new RectangleF(227,13,186,186),1,false);
    Wordmark(g,new RectangleF(119,218,402,50),Theme.Text);
    for(int i=0;i<3;i++){int n=i==0?16:i==1?32:48;Draw(g,new RectangleF(16+i*62,278-n/2,n,n),1,true);}
    bitmap.Save(dest,ImageFormat.Png);
   }
  }

  internal static void Draw(Graphics g,RectangleF box,float phase,bool badge,double? living=null){
   var original=g.Save();float size=Math.Min(box.Width,box.Height);
   g.TranslateTransform(box.X+box.Width/2,box.Y+box.Height/2);
   g.ScaleTransform(size/64f,size/64f);g.SmoothingMode=SmoothingMode.AntiAlias;
   if(badge){
    using(var path=new GraphicsPath()){
     const float x=-29,y=-29,w=58,h=58,z=16;
     path.AddArc(x,y,z,z,180,90);path.AddArc(x+w-z,y,z,z,270,90);path.AddArc(x+w-z,y+h-z,z,z,0,90);path.AddArc(x,y+h-z,z,z,90,90);path.CloseFigure();
     using(var bg=new LinearGradientBrush(new Point(-29,-29),new Point(29,29),Color.FromArgb(28,60,72),Theme.Rail))g.FillPath(bg,path);
     using(var border=new Pen(Color.FromArgb(172,43,215,222),1.8f))g.DrawPath(border,path);
    }
   }
   Glyph(g,Cyan,Color.FromArgb(153,255,246),1f,size<31&&!living.HasValue,living.HasValue,living.GetValueOrDefault());
   g.Restore(original);
  }
  internal static void IconFile(string path){
   int[] sizes={16,24,32,48,64,96,128,256};
   byte[][] images=sizes.Select(n=>{
    using(var image=new Bitmap(n,n,PixelFormat.Format32bppArgb))
    using(var g=Graphics.FromImage(image))
    using(var ms=new MemoryStream()){
     g.Clear(Color.Transparent);
     Draw(g,new RectangleF(0,0,n,n),0,true);
     image.Save(ms,ImageFormat.Png);return ms.ToArray();
    }
   }).ToArray();
   using(var file=new BinaryWriter(File.Create(path))){
    file.Write((ushort)0);file.Write((ushort)1);file.Write((ushort)sizes.Length);
    int offset=6+16*sizes.Length;
    for(int i=0;i<sizes.Length;i++){
     byte n=(byte)(sizes[i]==256?0:sizes[i]);file.Write(n);file.Write(n);file.Write((byte)0);file.Write((byte)0);
     file.Write((ushort)1);file.Write((ushort)32);file.Write(images[i].Length);file.Write(offset);offset+=images[i].Length;
    }
    foreach(var b in images)file.Write(b);
   }
  }
 }
 internal sealed class WindowStrip:Panel {
  readonly MainWindow host;
  readonly TitleAction min,max,close;
  readonly System.Windows.Forms.Timer brandTimer=new System.Windows.Forms.Timer{Interval=42};
  readonly Stopwatch brandClock=Stopwatch.StartNew();
  bool wasInSmoke;
  [DllImport("user32.dll")] static extern bool ReleaseCapture();
  [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr handle,int msg,IntPtr w,IntPtr l);
  internal WindowStrip(MainWindow window){
   host=window;Dock=DockStyle.Top;Height=44;BackColor=Theme.Rail;
   var mark=new TinyMark{Bounds=new Rectangle(12,4,36,36),TabStop=false,Animated=true};Controls.Add(mark);
   var title=new Label{Text="/   EPIDEMIOLOGÍA VEGETAL",ForeColor=Theme.Muted,Font=new Font("Segoe UI",9,FontStyle.Bold),AutoSize=true,Location=new Point(193,14),BackColor=Color.Transparent};Controls.Add(title);
   var name=new FitoWordmark{Bounds=new Rectangle(50,1,136,42),AccessibleName="Fitolato",TabStop=false,Animated=true};Controls.Add(name);
   min=new TitleAction("Minimizar",0);min.Click+=(s,e)=>host.WindowState=FormWindowState.Minimized;
   max=new TitleAction("Maximizar o restaurar",1);max.Click+=(s,e)=>Toggle();
   close=new TitleAction("Cerrar",2);close.Click+=(s,e)=>host.Close();
   foreach(var button in new[]{min,max,close})Controls.Add(button);
   Resize+=(s,e)=>Arrange();host.Resize+=(s,e)=>{max.Restored=host.WindowState==FormWindowState.Maximized;max.Invalidate();};
   foreach(Control c in new Control[]{this,title,mark,name}){
    c.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left&&e.Clicks==1){ReleaseCapture();SendMessage(host.Handle,0xA1,new IntPtr(2),IntPtr.Zero);}};
    c.DoubleClick+=(s,e)=>Toggle();
   }
   Arrange();
   brandTimer.Tick+=(s,e)=>{
    if(!Visible||host.WindowState==FormWindowState.Minimized||!Motion.Enabled)return;
    double t=brandClock.Elapsed.TotalSeconds;
    mark.AnimationTime=t;mark.Invalidate();
    bool smoke=t%12>=9.4;
    if(smoke||wasInSmoke){name.AnimationTime=t;name.Invalidate();}
    wasInSmoke=smoke;
   };
  }
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);brandTimer.Start();}
  protected override void OnHandleDestroyed(EventArgs e){brandTimer.Stop();base.OnHandleDestroyed(e);}
  protected override void Dispose(bool disposing){base.Dispose(disposing);if(disposing)brandTimer.Dispose();}
  void Arrange(){close.SetBounds(Width-48,0,48,Height);max.SetBounds(Width-96,0,48,Height);min.SetBounds(Width-144,0,48,Height);}
  void Toggle(){
   if(host.WindowState==FormWindowState.Maximized){host.WindowState=FormWindowState.Normal;return;}
   host.ToggleMaximized();
  }
 }
 internal sealed class FitoWordmark:Control {
  internal bool Animated; internal double AnimationTime;
  internal FitoWordmark(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
  protected override void OnPaint(PaintEventArgs e){
   if(!Animated){BrandArt.Wordmark(e.Graphics,ClientRectangle,Theme.Text);return;}
   var box=new RectangleF(7,(Height-24)/2f,Width-14,24);
   BrandArt.HeaderWord(e.Graphics,box,AnimationTime,Motion.Enabled);
  }
 }
 internal sealed class TinyMark:Control {
  internal bool Animated; internal double AnimationTime;
  internal TinyMark(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
  protected override void OnPaint(PaintEventArgs e){BrandArt.Draw(e.Graphics,ClientRectangle,1,false,Animated&&Motion.Enabled?(double?)AnimationTime:null);}
 }
 internal sealed class TitleAction:Button {
  readonly int kind;internal bool Restored;
  internal TitleAction(string name,int k){kind=k;AccessibleName=name;Text="";FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;FlatAppearance.MouseOverBackColor=k==2?Color.FromArgb(174,39,59):Color.FromArgb(52,70,84);BackColor=Theme.Rail;TabStop=true;}
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float x=Width/2f,y=Height/2f;
   using(var p=new Pen(Theme.Text,1.25f)){
    if(kind==0)g.DrawLine(p,x-5,y+3,x+5,y+3);
    else if(kind==1){if(Restored){g.DrawRectangle(p,x-3,y-5,8,8);using(var fill=new SolidBrush(BackColor))g.FillRectangle(fill,x-6,y-2,8,8);g.DrawRectangle(p,x-6,y-2,8,8);}else g.DrawRectangle(p,x-5,y-5,10,10);}
    else{g.DrawLine(p,x-5,y-5,x+5,y+5);g.DrawLine(p,x-5,y+5,x+5,y-5);}
   }
  }
 }
 sealed class SplashMark:Form {
  internal const int HoldMs=5120,FadeMs=880;
  readonly System.Windows.Forms.Timer timer;
  readonly Stopwatch watch=Stopwatch.StartNew();
  long fadeStart=-1;
  [StructLayout(LayoutKind.Sequential)] struct XY {public int x,y;public XY(int x,int y){this.x=x;this.y=y;}}
  [StructLayout(LayoutKind.Sequential,Pack=1)] struct Blend {public byte op,flags,alpha,format;}
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
  [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h,IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr o);
  [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
  [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref XY point,ref XY size,IntPtr src,ref XY origin,int key,ref Blend blend,uint flags);
  internal SplashMark(){
   FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
   Size=new Size(344,237);
   var area=Screen.FromPoint(Cursor.Position).WorkingArea;Location=new Point(area.X+(area.Width-Width)/2,area.Y+(area.Height-Height)/2);
   AccessibleName="Cargando FitoLab";
   timer=new System.Windows.Forms.Timer{Interval=25};timer.Tick+=(s,e)=>Present();
  }
  protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle=(p.ExStyle&~0x40000)|0x80000|0x80|0x08000000;return p;}}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Present();}
  protected override void OnShown(EventArgs e){base.OnShown(e);Present();timer.Start();}
  protected override void OnPaintBackground(PaintEventArgs e){}
  protected override void OnPaint(PaintEventArgs e){}
  internal void Fade(){fadeStart=watch.ElapsedMilliseconds;}
  protected override void Dispose(bool disposing){if(disposing&&timer!=null)timer.Dispose();base.Dispose(disposing);}
  static float Ease(float n){n=Math.Max(0,Math.Min(1,n));return n*n*(3-2*n);}
  static Color Ink(Color c,float a){return Color.FromArgb((int)(255*Math.Max(0,Math.Min(1,a))),c);}
  static Bitmap Frame(double secs,float leave=0) {
   var bmp=new Bitmap(344,237,PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(bmp)){
    g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    var q=g.Save();g.TranslateTransform(172,99);
    float zoom=2.02f+.16f*Ease((float)secs/.85f);g.ScaleTransform(zoom,zoom);
    Color cyan=Color.FromArgb(33,232,239);Color mint=Color.FromArgb(153,255,246);
    float reveal=Ease(((float)secs-.10f)/.75f);
    float exit=1-Ease((leave-.18f)/.71f);
    BrandArt.Glyph(g,Ink(cyan,reveal*exit),Ink(mint,reveal*exit),reveal,false,true,secs);
    g.Restore(q);
    BrandArt.ParticleWord(g,new RectangleF(52,178,240,32),secs,leave);
    using(var sub=new Font("Segoe UI",9,FontStyle.Bold))
    using(var ink=new SolidBrush(Ink(cyan,Ease(((float)secs-1.38f)/.63f)*(1-Ease(leave/.43f)))))
    using(var f=new StringFormat{Alignment=StringAlignment.Center})
     g.DrawString("EPIDEMIOLOGÍA VEGETAL",sub,ink,new RectangleF(0,219,344,15),f);
   }
   return bmp;
  }

  internal static void TestFrames(string folder){
   foreach(double t in new[]{0.02,.7,1.8,2.6,HoldMs/1000.0}){
    using(var b=Frame(t)){
     if(b.GetPixel(0,0).A!=0||b.GetPixel(343,236).A!=0)throw new Exception("El fondo de la intro no es transparente.");
     if(t>1.5){bool seen=false;for(int x=126;x<217&&!seen;x+=2)for(int y=68;y<126;y+=2)if(b.GetPixel(x,y).A>80)seen=true;if(!seen)throw new Exception("No se dibujó la marca.");}
     b.Save(Path.Combine(folder,"FitoLab-intro-"+(int)(t*1000)+".png"),ImageFormat.Png);
    }
   }
  }
  internal static void TestParticles(string folder){
   using(var arriving=Frame(.8))
   using(var ready=Frame(2.4))
   using(var moving=Frame(2.75))
   using(var leaving=Frame((HoldMs+FadeMs*.42)/1000.0,.42f))
   using(var gone=Frame((HoldMs+FadeMs)/1000.0,1f)){
    int shift=0,outside=0,external=0,ink=0;
    for(int y=0;y<237;y++)for(int x=0;x<344;x++){
     if(y>=44&&y<155&&x>=110&&x<234&&ready.GetPixel(x,y).ToArgb()!=moving.GetPixel(x,y).ToArgb())shift++;
     if(y>=143&&y<178&&leaving.GetPixel(x,y).A>24)outside++;
     if(y<147&&(x<105||x>=238)&&ready.GetPixel(x,y).A>15)external++;
     if(gone.GetPixel(x,y).A!=0)ink++;
    }
    if(shift<40||outside<7||external!=0||ink!=0)throw new Exception("Índices de animación inválidos: "+shift+","+outside+","+external+","+ink);
    arriving.Save(Path.Combine(folder,"Particulas-entrada.png"),ImageFormat.Png);
    ready.Save(Path.Combine(folder,"Particulas-logo.png"),ImageFormat.Png);
    leaving.Save(Path.Combine(folder,"Particulas-salida.png"),ImageFormat.Png);
   }
  }
  void Present(){
   if(!IsHandleCreated)return;
   var pos=new XY(Left,Top);var dim=new XY(Width,Height);var zero=new XY(0,0);
   float leave=fadeStart<0?0f:Math.Min(1f,(float)(watch.ElapsedMilliseconds-fadeStart)/FadeMs);
   byte alpha=(byte)(255*(1-Ease((leave-.55f)/.45f)));
   var blend=new Blend{op=0,flags=0,alpha=alpha,format=1};
   IntPtr screen=GetDC(IntPtr.Zero),memory=CreateCompatibleDC(screen);
   try{using(var frame=Frame(watch.Elapsed.TotalSeconds,leave)){
    IntPtr dib=frame.GetHbitmap(Color.FromArgb(0));IntPtr prev=SelectObject(memory,dib);
    try{UpdateLayeredWindow(Handle,screen,ref pos,ref dim,memory,ref zero,0,ref blend,2);}
    finally{SelectObject(memory,prev);DeleteObject(dib);}
   }}finally{DeleteDC(memory);ReleaseDC(IntPtr.Zero,screen);}
  }
 } internal sealed class FitoSplash:IDisposable {
  readonly ManualResetEventSlim ready=new ManualResetEventSlim();
  readonly Thread worker; SplashMark view; readonly Stopwatch watch=Stopwatch.StartNew();
  FitoSplash(){
   worker=new Thread(()=>{
    try{using(var f=new SplashMark()){view=f;f.Shown+=(s,e)=>ready.Set();Application.Run(f);}}catch{ready.Set();}
   });
   worker.IsBackground=true;worker.SetApartmentState(ApartmentState.STA);worker.Start();ready.Wait(1500);
  }
  [DllImport("user32.dll")]static extern bool SystemParametersInfo(uint action,uint para,out int value,uint flags);
  internal static FitoSplash Start(){int enabled;return SystemParametersInfo(0x1042,0,out enabled,0)&&enabled==0?null:new FitoSplash();}
  public void Dispose(){
   int rest=SplashMark.HoldMs-(int)watch.ElapsedMilliseconds;if(rest>0)Thread.Sleep(rest);
   if(view!=null&&view.IsHandleCreated)try{view.BeginInvoke((MethodInvoker)(()=>view.Fade()));Thread.Sleep(SplashMark.FadeMs+20);view.BeginInvoke((MethodInvoker)(()=>view.Close()));}catch(InvalidOperationException){}
   worker.Join(700);
  }
 }
}





