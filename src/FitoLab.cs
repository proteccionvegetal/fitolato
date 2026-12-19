using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.VisualBasic.FileIO;

namespace FitoLab {
 class Dot {public string Id;public double X,Y,Value;}
 public static class Engine {
  static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
  public static double Num(string s) {
   double n;
   if(!double.TryParse(s.Replace(',','.'),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,Inv,out n)||Double.IsNaN(n)||Double.IsInfinity(n)) throw new FormatException("Número inválido: "+s);
   return n;
  }
  public static double Pct(string s) {double n=Num(s); if(n<0||n>100)throw new FormatException("Esperaba un porcentaje de 0 a 100.");return n;}
  public static double Incidence(string s,string total) {double a=Num(s),b=Num(total);if(a<0||b<=0||a>b||a!=Math.Truncate(a)||b!=Math.Truncate(b))throw new FormatException("Los conteos deben ser enteros, con 0 ≤ afectadas ≤ evaluadas y evaluadas > 0.");return a/b*100;}
  public static List<Dictionary<string,string>> Read(string csv,params string[] need) {
   csv=csv.TrimStart('\uFEFF'); string head=csv.Split('\n')[0];string sep=head.Contains(";")?";":",";
   var result=new List<Dictionary<string,string>>();
   using(var r=new TextFieldParser(new StringReader(csv))){
    r.TextFieldType=FieldType.Delimited;r.SetDelimiters(sep);r.HasFieldsEnclosedInQuotes=true;
    string[] names=r.ReadFields();if(names==null)throw new FormatException("El archivo está vacío.");
    names=names.Select(x=>x.Trim().ToLowerInvariant()).ToArray();
    if(names.Distinct().Count()!=names.Length||need.Any(k=>!names.Contains(k)))throw new FormatException("Revisá que estén las columnas: "+String.Join(", ",need)+".");
    while(!r.EndOfData){long line=r.LineNumber;string[] vals=r.ReadFields();if(vals==null)continue;
     if(vals.Length!=names.Length)throw new FormatException("Cantidad de campos incorrecta, línea "+line+".");
     var row=new Dictionary<string,string>();for(int i=0;i<names.Length;i++)row[names[i]]=vals[i].Trim();
     if(need.Any(k=>String.IsNullOrWhiteSpace(row[k])))throw new FormatException("Falta un valor en la línea "+line+". No uses cero si no hubo medición.");
     result.Add(row);if(result.Count>10000)throw new FormatException("El máximo de esta versión es 10.000 registros.");
    }
   }
   if(result.Count==0)throw new FormatException("No hay lecturas en el archivo."); return result;
  }
  public static string CsvCell(object o){string s=Convert.ToString(o,CultureInfo.GetCultureInfo("es-AR"))??"";if(s.Length>0&&"=+-@\t\r".Contains(s[0].ToString())&&o is string)s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
 }
 class BarDatum {internal string Group;internal double Value;internal int N;} class Plot : Panel {
  PointF cursorPos=new PointF(-1,-1);
  string hoverDetail;
  PointF hoverMark;
  float hoverDist;
  bool interactive;PointF hoverAt;
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);
   if(Width<1||Height<1)return;
   cursorPos=new PointF((float)e.X/Width,(float)e.Y/Height);Invalidate();
  }
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);cursorPos=new PointF(-1,-1);Invalidate();}
  void Hint(Graphics g,float width,float height){
   if(hoverDetail==null)return;
   var mark=new RectangleF(hoverMark.X-5,hoverMark.Y-5,10,10);
   using(var halo=new Pen(Color.FromArgb(112,Theme.Accent),3))g.DrawEllipse(halo,mark);
   using(var rim=new Pen(Theme.Text,1.2f))g.DrawEllipse(rim,mark);
   var w=Math.Min(width-10,Math.Max(90,g.MeasureString(hoverDetail,plotLabel).Width+19));
   float x=Math.Max(4,Math.Min(width-w-4,hoverMark.X+10)),y=Math.Max(4,Math.Min(height-30,hoverMark.Y-30));
   var card=new RectangleF(x,y,w,26);
   using(var fill=new SolidBrush(Theme.Rail))g.FillRectangle(fill,card);
   using(var edge=new Pen(Theme.Accent))g.DrawRectangle(edge,card.X,card.Y,card.Width,card.Height);
   using(var desc=new SolidBrush(Theme.Text))
   using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
    g.DrawString(hoverDetail,plotLabel,desc,new RectangleF(x+8,y+4,w-16,20),format);
  }

  readonly Timer motion=new Timer{Interval=25};
  readonly Stopwatch clock=new Stopwatch();
  float amount=1; Bitmap sample;
  internal void Replay(){
   motion.Stop();clock.Reset();amount=1;
   if(IsHandleCreated&&Visible&&Series.Count>0&&Motion.Enabled){
    amount=0;clock.Start();motion.Start();
   }
   Invalidate();
  }
  protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(!Visible&&motion!=null){motion.Stop();amount=1;}}
  protected override void Dispose(bool disposing){if(disposing){motion.Dispose();if(sample!=null)sample.Dispose();if(ContextMenuStrip!=null)ContextMenuStrip.Dispose();}base.Dispose(disposing);}
  void Frame(object sender,EventArgs e){
   amount=Math.Min(1,clock.ElapsedMilliseconds/1100f);
   if(amount>=1||!Visible||!Motion.Enabled){amount=1;motion.Stop();clock.Stop();}
   Invalidate();
  }
  internal void Save8K(string path){
   using(var output=new Bitmap(7680,4320,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
    output.SetResolution(576,576);
    using(var g=Graphics.FromImage(output)){
     RenderChart(g,output.Width,output.Height,1f);
    }
    output.Save(path,System.Drawing.Imaging.ImageFormat.Png);
   }
  }
 public bool BarsOnly;public List<BarDatum> Bars=new List<BarDatum>();
  internal List<Dot[]> Series=new List<Dot[]>();internal bool Lines=true,Percent=true,Heat=false;internal string XLabel="Días",YLabel="Enfermedad (%)";
  static Color[] colors={Theme.Accent,Color.FromArgb(77,173,255),Color.FromArgb(110,235,199),Color.FromArgb(104,166,184),Color.FromArgb(177,177,244),Color.FromArgb(255,203,137)};
  public Plot(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);DoubleBuffered=true;BackColor=Theme.Panel;Dock=DockStyle.Fill;MinimumSize=new Size(200,180);AccessibleName="Gráfico de observaciones";motion.Tick+=Frame;
   var options=new ContextMenuStrip();
   var save=options.Items.Add("Guardar gráfico como PNG 8K…");
   options.Opening+=(s,e)=>save.Enabled=Series.Count>0;
   save.Click+=(s,e)=>{using(var dlg=new SaveFileDialog{Filter="Imagen PNG|*.png",FileName="Fitolato-grafico-8K.png"})if(dlg.ShowDialog(FindForm())==DialogResult.OK){try{Save8K(dlg.FileName);}catch(Exception ex){MessageBox.Show(FindForm(),ex.Message,"Exportar gráfico",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}};
   ContextMenuStrip=options;
  }
  static readonly Font plotLabel=new Font("Segoe UI",14f,FontStyle.Regular,GraphicsUnit.Pixel);
  static readonly Font plotTitle=new Font("Segoe UI",14f,FontStyle.Bold,GraphicsUnit.Pixel);
  internal void RenderTest(Bitmap output,float phase=1f){using(var g=Graphics.FromImage(output))RenderChart(g,output.Width,output.Height,phase);}
  void DrawBars(Graphics g,RectangleF b,float phase){
   if(Bars==null||Bars.Count==0){
    using(var empty=new SolidBrush(Theme.Muted))g.DrawString("Barras disponibles cuando las parcelas tienen la misma ventana.",plotLabel,empty,b);
    return;
   }
   using(var title=new SolidBrush(Theme.Accent))
   using(var text=new SolidBrush(Theme.Muted))
   using(var panel=new SolidBrush(Color.FromArgb(16,25,35))){
    g.FillRectangle(panel,b);
    g.DrawString("ABCPE MEDIO POR TRATAMIENTO",plotTitle,title,b.X+14,b.Y+12);
    float pitch=Math.Min(40,Math.Max(24,(b.Height-58)/Math.Min(Bars.Count,6)));
    double max=Bars.Max(v=>v.Value);if(max<=0)max=1;
    float nameW=Math.Min(137,Math.Max(86,b.Width*.36f)),x=b.X+nameW,y=b.Y+45;
    float span=Math.Max(20,b.Right-x-65);
    using(var label=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap}){
     int index=0;
     foreach(var item in Bars.Take(6)){
      var name=new RectangleF(b.X+13,y-4,nameW-18,22);
      g.DrawString(item.Group,plotLabel,text,name,label);
      if(interactive&&cursorPos.X>=0){

       if(hoverAt.X>=b.Left&&hoverAt.X<=b.Right&&hoverAt.Y>=y-7&&hoverAt.Y<y+pitch-8){
        using(var rowGlow=new SolidBrush(Color.FromArgb(26,Theme.Accent)))g.FillRectangle(rowGlow,b.X+6,y-7,b.Width-12,pitch-1);
        hoverDetail=item.Group+"  ·  "+item.Value.ToString("0.##")+" %·día  ·  "+item.N+" parcelas";
        hoverMark=new PointF(x,y+8);
       }
      }
      var bg=new RectangleF(x,y+2,span,10);
      using(var faint=new SolidBrush(Color.FromArgb(46,62,78)))g.FillRectangle(faint,bg);
      float delay=Math.Min(.28f,index++*.06f);
      float growth=Motion.Ease((phase-delay)/(1-delay));
      float w=(float)(Math.Max(0,item.Value)/max)*span*growth;
      if(w>.5f){
       var rr=new RectangleF(x,y+2,w,10);
       using(var glow=new SolidBrush(Color.FromArgb(20,Theme.Accent)))g.FillRectangle(glow,new RectangleF(x-1,y-1,w+2,14));
       using(var paint=new LinearGradientBrush(rr,Color.FromArgb(24,96,128),Theme.Accent,0f))g.FillRectangle(paint,rr);
       using(var light=new Pen(Color.FromArgb(112,Theme.Accent),.7f))g.DrawLine(light,rr.Left,rr.Top+.45f,rr.Right,rr.Top+.45f);
      }
      if(phase>=.93f)g.DrawString(item.Value.ToString("0.##"),plotLabel,text,b.Right-62,y-4);
      y+=pitch;
     }
    }
    if(Bars.Count>6)g.DrawString("Primeros 6 tratamientos",plotLabel,text,b.X+14,b.Bottom-23);
   }
  }
  protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Invalidate();} protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);if(ClientSize.Width<2||ClientSize.Height<2)return;interactive=cursorPos.X>=0;
   if((long)Width*Height<=1350000L){
    if(sample==null||sample.Width!=Width*2||sample.Height!=Height*2){
     if(sample!=null)sample.Dispose();
     sample=new Bitmap(Width*2,Height*2,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
    }
    float dpi=e.Graphics.DpiX*2;
    if(Math.Abs(sample.HorizontalResolution-dpi)>.01f)sample.SetResolution(dpi,dpi);
    using(var g=Graphics.FromImage(sample))RenderChart(g,sample.Width,sample.Height,amount);
    var old=e.Graphics.Save();e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
    e.Graphics.PixelOffsetMode=PixelOffsetMode.HighQuality;
    e.Graphics.DrawImage(sample,ClientRectangle,0,0,sample.Width,sample.Height,GraphicsUnit.Pixel);
    e.Graphics.Restore(old);
   }else RenderChart(e.Graphics,Width,Height,amount);
   interactive=false;
  }
  void RenderChart(Graphics g,int pixelWidth,int pixelHeight,float phase){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   float scale=g.DpiX/96f;
   float width=pixelWidth/scale,height=pixelHeight/scale;
   hoverAt=new PointF(cursorPos.X*width,cursorPos.Y*height);hoverDetail=null;hoverDist=135;
   g.ScaleTransform(scale,scale);
   if(pixelWidth<2||pixelHeight<2)return;
   using(var field=new LinearGradientBrush(new RectangleF(0,0,width,height),Color.FromArgb(29,36,47),Color.FromArgb(38,48,62),35f))g.FillRectangle(field,0,0,width,height);
   using(var subtle=new SolidBrush(Theme.Muted)){

   if(Series.Count==0){g.DrawString("Cargá un CSV o probá los datos ficticios.",plotLabel,subtle,18,20);return;}
   if(BarsOnly){DrawBars(g,new RectangleF(10,10,Math.Max(1,width-20),Math.Max(1,height-20)),phase);if(interactive)Hint(g,width,height);return;}
   var data=Series.SelectMany(x=>x).ToArray();
   float barWidth=width>=830&&Bars.Count>0?Math.Min(360,width*.34f):0;
   if(barWidth>0)DrawBars(g,new RectangleF(width-barWidth,8,barWidth-9,height-16),phase);
   var box=new RectangleF(65,27,Math.Max(1,width-barWidth-97),Math.Max(1,height-74));
   double ax=data.Min(o=>o.X),bx=data.Max(o=>o.X),ay=Percent?0:data.Min(o=>o.Y),by=Percent?100:data.Max(o=>o.Y);
   if(ax==bx){ax-=0.5;bx+=0.5;}if(ay==by){ay-=0.5;by+=0.5;}
   Func<Dot,PointF> pos=o=>new PointF(box.Left+(float)((o.X-ax)/(bx-ax))*box.Width,box.Bottom-(float)((o.Y-ay)/(by-ay))*box.Height);
   using(var pen=new Pen(Theme.Line))for(int i=0;i<5;i++){
    float y=box.Bottom-box.Height*i/4,x=box.Left+box.Width*i/4;g.DrawLine(pen,box.Left,y,box.Right,y);
    if(i>0&&i<4)using(var fine=new Pen(Color.FromArgb(106,Theme.Line))){fine.DashStyle=DashStyle.Dot;g.DrawLine(fine,x,box.Top,x,box.Bottom);}
    g.DrawString((ay+(by-ay)*i/4).ToString("0.#"),plotLabel,subtle,12,y-7);
    g.DrawString((ax+(bx-ax)*i/4).ToString("0.#"),plotLabel,subtle,Math.Min(x-8,width-barWidth-42),box.Bottom+4);
   }
   using(var axisLabel=new SolidBrush(Theme.Accent)){g.DrawString(XLabel,plotTitle,axisLabel,box.Left,box.Bottom+24);g.DrawString(YLabel,plotTitle,axisLabel,box.Left,5);}
   var clip=g.Save();
   if(Lines&&phase<1)g.IntersectClip(new RectangleF(box.Left-8,box.Top-8,8+box.Width*Motion.Ease(phase),box.Height+16));
   for(int i=0;i<Series.Count;i++){
    var series=Series[i];if(series.Length==0)continue; Color c=colors[i%colors.Length];
    if(Lines&&series.Length>1)using(var glow=new Pen(Color.FromArgb(15,c),4))using(var pen=new Pen(Color.FromArgb(240,c),1.7f)){g.DrawLines(glow,series.Select(pos).ToArray());g.DrawLines(pen,series.Select(pos).ToArray());}
    foreach(var o in series){var z=pos(o);var point=Heat?Color.FromArgb((int)(60+1.9*o.Value),(int)(224-1.5*o.Value),108):c;
     if(interactive&&hoverAt.X<=box.Right&&hoverAt.X>=box.Left&&hoverAt.Y>=box.Top&&hoverAt.Y<=box.Bottom&&(!Lines||phase>=1||z.X<=box.Left+box.Width*Motion.Ease(phase))){
      float dx=hoverAt.X-z.X,dy=hoverAt.Y-z.Y,dist=dx*dx+dy*dy;
      if(dist<hoverDist){hoverDist=dist;hoverMark=z;hoverDetail=(o.Id??"Lectura")+"  ·  "+XLabel+" "+o.X.ToString("0.##")+"  ·  "+YLabel+" "+o.Y.ToString("0.##")+(Heat?"  ·  "+o.Value.ToString("0.##")+" %":"");}
     }
     using(var glow=new SolidBrush(Color.FromArgb(36,point)))g.FillEllipse(glow,z.X-6,z.Y-6,12,12);
     using(var b=new SolidBrush(point))g.FillEllipse(b,z.X-3,z.Y-3,6,6);
     if(Heat&&data.Length<=30)g.DrawString(o.Id,plotLabel,Brushes.White,z.X+5,z.Y-6);
    }
   }
   g.Restore(clip);
   if(interactive)Hint(g,width,height);
   }
  }
 }
 class WorkPage {
  public readonly Panel Tab;public readonly Label Info;
  public readonly DataGridView Table;public readonly Plot Chart;
  public readonly FlowLayoutPanel Bar;
  internal readonly GridSkin StyledTable;
  bool barMeasuring;
  public WorkPage(string title,string hint,bool chart){
   Tab=new Panel{Text=title,BackColor=Theme.Canvas,ForeColor=Theme.Text,Padding=new Padding(18,8,18,16),Dock=DockStyle.Fill};
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,BackColor=Theme.Canvas};
   layout.RowStyles.Add(new RowStyle(SizeType.Absolute,74));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));
   layout.RowStyles.Add(new RowStyle(SizeType.Percent,chart?52:0));layout.RowStyles.Add(new RowStyle(SizeType.Percent,chart?48:100));
   Bar=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=true,AutoScroll=false};
   Bar.Layout+=(s,e)=>ArrangeBar(layout);
   Info=new Label{Text=hint,Dock=DockStyle.Fill,ForeColor=Theme.Muted,Padding=new Padding(1,5,1,5),AutoEllipsis=true};
   Chart=new Plot();Table=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Panel,GridColor=Theme.Line,BorderStyle=BorderStyle.None,SelectionMode=DataGridViewSelectionMode.FullRowSelect,ClipboardCopyMode=DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText};
   Table.DefaultCellStyle.BackColor=Theme.Panel;Table.DefaultCellStyle.ForeColor=Theme.Text;Table.DefaultCellStyle.SelectionBackColor=Color.FromArgb(28,85,97);Table.DefaultCellStyle.SelectionForeColor=Color.White;Table.DefaultCellStyle.Padding=new Padding(7,3,7,3);Table.AlternatingRowsDefaultCellStyle.BackColor=Theme.Alternate;Table.RowTemplate.Height=30;Table.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;Table.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.None;
   Table.ColumnHeadersDefaultCellStyle.BackColor=Theme.Rail;Table.ColumnHeadersDefaultCellStyle.ForeColor=Theme.Accent;Table.ColumnHeadersDefaultCellStyle.Font=new Font("Segoe UI",9,FontStyle.Bold);Table.ColumnHeadersDefaultCellStyle.Padding=new Padding(7,2,7,2);Table.ColumnHeadersHeight=35;Table.EnableHeadersVisualStyles=false;
   layout.Controls.Add(Bar,0,0);layout.Controls.Add(Info,0,1);if(chart)layout.Controls.Add(Chart,0,2);StyledTable=new GridSkin(Table);layout.Controls.Add(StyledTable,0,3);Tab.Controls.Add(layout);
  }
  void ArrangeBar(TableLayoutPanel layout){
   if(barMeasuring||Bar.ClientSize.Width<1)return;
   barMeasuring=true;
   try{
    int room=Bar.ClientSize.Width-Bar.Padding.Horizontal,row=0,total=0,used=0;
    foreach(Control child in Bar.Controls){
     if(!child.Visible&&Bar.Visible)continue;
     var sz=child.AutoSize?child.GetPreferredSize(Size.Empty):child.Size;
     int w=sz.Width+child.Margin.Horizontal,h=sz.Height+child.Margin.Vertical;
     if(used>0&&used+w>room){total+=row;row=0;used=0;}
     used+=w;row=Math.Max(row,h);
    }
    int target=Math.Max((int)Math.Ceiling(Bar.Font.GetHeight()*4.6f),total+row+Bar.Padding.Vertical+3);
    if(Math.Abs(layout.RowStyles[0].Height-target)>1)layout.RowStyles[0].Height=target;
   }finally{barMeasuring=false;}
  }
  public void Button(string text,Action action) {
   var b=new GlowButton{Text=text,AutoSize=true,Height=37,BackColor=text.Contains("Analizar")?Theme.Accent:Theme.Panel,ForeColor=text.Contains("Analizar")?Theme.Rail:Theme.Text,Margin=new Padding(4),Padding=new Padding(7,0,7,0)};
   b.FlatAppearance.BorderColor=Theme.Line;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(44,87,103); b.Click+=(s,e)=>{try{action();}catch(Exception ex){MessageBox.Show(Tab.FindForm(),ex.Message,"Fitolato",MessageBoxButtons.OK,MessageBoxIcon.Warning);}};Bar.Controls.Add(b);
  }
  public void Rows(string[] captions,IEnumerable<object[]> rows){Table.Rows.Clear();Table.Columns.Clear();foreach(string s in captions){int idx=Table.Columns.Add(s,s);Table.Columns[idx].MinimumWidth=74;}foreach(var items in rows)Table.Rows.Add(items);StyledTable.Reveal();}
 }
 class MainWindow : Form {
  static readonly string[] curveFields={"parcela","tratamiento","dia","valor"};
  static readonly string[] countFields={"parcela","tratamiento","dia","afectadas","evaluadas"};
  const string Demo="parcela;tratamiento;dia;valor\nP1;Testigo;0;2\nP1;Testigo;7;14\nP1;Testigo;16;35\nP2;Tratamiento A;0;2\nP2;Tratamiento A;7;8\nP2;Tratamiento A;16;19";
  static object F(double? x){return x.HasValue?(object)Math.Round(x.Value,4):"—";}
  static void Unique(IEnumerable<string> k){var a=k.ToArray();if(a.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=a.Length)throw new FormatException("Hay identificadores repetidos. Revisá la unidad experimental.");}
  public MainWindow(bool demoMode=false){
   AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
   Text=demoMode?"Fitolato DEMO · Datos ficticios | R local":"Fitolato · Epidemiología vegetal | Versión 0.15 · R local";MinimumSize=new Size(820,560);Size=new Size(1130,760);StartPosition=FormStartPosition.CenterScreen;
   BackColor=Theme.Canvas;ForeColor=Theme.Text;Font=new Font("Segoe UI",10f);
   FormBorderStyle=FormBorderStyle.None;Padding=new Padding(5);var ico=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Fitolato-Molecular.ico");Icon=File.Exists(ico)?new Icon(ico,32,32):System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);if(File.Exists(ico))smallMark=new Icon(ico,16,16);
   var tabs=new DashShell(demoMode);
   var curves=new WorkPage("Curvas", "Importá porcentajes de severidad o incidencia, o los conteos originales de incidencia. Una fila por parcela y día.",true);
   curves.Button("Abrir % CSV",()=>Open(text=>AnalyzeCurves(curves,text,false,false)));
   curves.Button("Abrir conteos CSV",()=>Open(text=>AnalyzeCurves(curves,text,true,false)));
   curves.Button("Ejemplo ficticio",()=>AnalyzeCurves(curves,Example("curvas"),false,true));
   curves.Button("Líneas / barras",()=>{curves.Chart.BarsOnly=!curves.Chart.BarsOnly;curves.Chart.Replay();}); curves.Button("Plantilla %",()=>SaveText("plantilla-curvas.csv",String.Join(";",curveFields)+"\r\n"));
   curves.Button("Plantilla conteos",()=>SaveText("plantilla-incidencia.csv",String.Join(";",countFields)+"\r\n"));
   var quality=new WorkPage("Concordancia","Compará porcentajes estimados contra una referencia emparejada por unidad. El sesgo es estimado menos referencia.",false);
   quality.Button("Abrir CSV",()=>Open(text=>AnalyzeQuality(quality,text,false)));
   quality.Button("Ejemplo ficticio",()=>AnalyzeQuality(quality,Example("concordancia"),true));
   quality.Button("Plantilla",()=>SaveText("plantilla-concordancia.csv","unidad;evaluador;referencia;estimado\r\n"));
   var map=new WorkPage("Mapa observado","Usá coordenadas X/Y en metros y una sola ronda por archivo. Se dibujan observaciones; no se interpola ni se pronostica.",true);
   map.Button("Abrir CSV",()=>Open(text=>AnalyzeMap(map,text,false)));
   map.Button("Ejemplo ficticio",()=>AnalyzeMap(map,Example("mapa"),true));
   map.Button("Plantilla",()=>SaveText("plantilla-mapa.csv","parcela;x;y;valor\r\n"));
   var yield=new WorkPage("Enfermedad y rendimiento","Explorá la relación con rendimiento en kg/ha. Una fila por parcela y el mismo indicador de enfermedad en todas.",true);
   yield.Button("Abrir CSV",()=>Open(text=>AnalyzeYield(yield,text,false)));
   yield.Button("Ejemplo ficticio",()=>AnalyzeYield(yield,Example("rendimiento"),true));
   yield.Button("Plantilla",()=>SaveText("plantilla-rendimiento.csv","parcela;enfermedad;rinde\r\n"));
   foreach(var view in new[]{curves,quality,map,yield}){var v=view;v.Button("Exportar tabla",()=>Export(v));}
   var editor=new TableEditor(this,(mode,csv,demo)=>{
    switch(mode){
     case "curvas": AnalyzeCurves(curves,csv,false,demo);tabs.ShowPage(curves.Tab);break;
     case "incidencia": AnalyzeCurves(curves,csv,true,demo);tabs.ShowPage(curves.Tab);break;
     case "concordancia": AnalyzeQuality(quality,csv,demo);tabs.ShowPage(quality.Tab);break;
     case "mapa": AnalyzeMap(map,csv,demo);tabs.ShowPage(map.Tab);break;
     case "rendimiento": AnalyzeYield(yield,csv,demo);tabs.ShowPage(yield.Tab);break;
    }
   });
   var overview=new OverviewPanel(()=>tabs.ShowPage(editor.Page.Tab),()=>tabs.ShowPage(curves.Tab),
      ()=>{AnalyzeCurves(curves,Example("curvas"),false,true);});

   curves.Info.TextChanged+=(s,e)=>{if(curves.Chart.Series.Count>0)overview.UpdateFrom(curves.Chart,curves.Info.Text.StartsWith("Datos ficticios")?"Curvas · datos ficticios · R local":"Curvas · datos de la sesión · R local");};
   var pages=new List<Panel>{editor.Page.Tab,curves.Tab,quality.Tab,map.Tab,yield.Tab};
   FormClosing+=(sender,e)=>{if(!editor.CanDiscard())e.Cancel=true;};
   if(demoMode){
    var incidence=new WorkPage("Curvas · incidencia","Datos simulados · Incidencia a partir de unidades afectadas sobre evaluadas.",true);
    incidence.Info.Text="Datos simulados · Porcentaje de unidades afectadas sobre evaluadas.";
    incidence.Button("Restaurar ejemplo",()=>AnalyzeCurves(incidence,Example("incidencia"),true,true));
    incidence.Button("Líneas / barras",()=>{incidence.Chart.BarsOnly=!incidence.Chart.BarsOnly;incidence.Chart.Replay();}); incidence.Button("Exportar tabla",()=>Export(incidence));
    pages.Insert(2,incidence.Tab);
    AnalyzeCurves(curves,Example("curvas"),false,true);
    AnalyzeCurves(incidence,Example("incidencia"),true,true);
    AnalyzeQuality(quality,Example("concordancia"),true);
    AnalyzeMap(map,Example("mapa"),true);
    AnalyzeYield(yield,Example("rendimiento"),true);
   }
   pages.Insert(0,overview);
   tabs.Configure(pages);
   tabs.ShowPage(overview);
   Controls.Add(tabs);Controls.Add(new WindowStrip(this));
  }
  internal void PrepareMaximized(){
   var area=Screen.FromPoint(Cursor.Position).WorkingArea;
   StartPosition=FormStartPosition.Manual;
   Bounds=new Rectangle(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2),Width,Height);
   MaximizedBounds=area;
   WindowState=FormWindowState.Maximized;
  }
  internal void ToggleMaximized(){if(WindowState==FormWindowState.Maximized){WindowState=FormWindowState.Normal;return;} MaximizedBounds=Screen.FromControl(this).WorkingArea;WindowState=FormWindowState.Maximized;}
  Icon smallMark;
  [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr flag,IntPtr icon);
  protected override void OnHandleCreated(EventArgs e){
   base.OnHandleCreated(e);
   if(smallMark!=null)SendMessage(Handle,0x80,IntPtr.Zero,smallMark.Handle);
   if(Icon!=null)SendMessage(Handle,0x80,new IntPtr(1),Icon.Handle);
  }
  protected override void OnFormClosed(FormClosedEventArgs e){base.OnFormClosed(e);if(smallMark!=null){smallMark.Dispose();smallMark=null;}}
  protected override void WndProc(ref Message m){
   if(m.Msg==0x84&&WindowState==FormWindowState.Normal){
    var a=m.LParam.ToInt64();var p=PointToClient(new Point((short)(a&65535),(short)((a>>16)&65535)));
    const int edge=6;bool left=p.X>=0&&p.X<edge,right=p.X>=ClientSize.Width-edge&&p.X<ClientSize.Width,top=p.Y>=0&&p.Y<edge,bottom=p.Y>=ClientSize.Height-edge&&p.Y<ClientSize.Height;
    int code=top?(left?13:right?14:12):bottom?(left?16:right?17:15):left?10:right?11:0;
    if(code!=0){m.Result=new IntPtr(code);return;}
   }
   base.WndProc(ref m);
  }
  static bool DemoInputs;
  internal static string Example(string mode){return File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,DemoInputs?"DemoDatos":"Ejemplos",mode+".csv"),Encoding.UTF8);}
  void Open(Action<string> load){using(var d=new OpenFileDialog{Filter="Archivo CSV (*.csv)|*.csv|Todos (*.*)|*.*",CheckFileExists=true})if(d.ShowDialog(this)==DialogResult.OK){if(new FileInfo(d.FileName).Length>2000000)throw new FormatException("El CSV no debe superar 2 MB.");load(File.ReadAllText(d.FileName));}}
  void SaveText(string name,string text){using(var d=new SaveFileDialog{FileName=name,Filter="Archivo CSV (*.csv)|*.csv",OverwritePrompt=true})if(d.ShowDialog(this)==DialogResult.OK)File.WriteAllText(d.FileName,text,new UTF8Encoding(true));}
  void Export(WorkPage p){if(p.Table.Rows.Count==0)throw new FormatException("No hay resultados para exportar.");var b=new StringBuilder();b.AppendLine(String.Join(";",p.Table.Columns.Cast<DataGridViewColumn>().Select(c=>Engine.CsvCell(c.HeaderText))));foreach(DataGridViewRow r in p.Table.Rows)b.AppendLine(String.Join(";",r.Cells.Cast<DataGridViewCell>().Select(c=>Engine.CsvCell(c.Value))));SaveText("FitoLab-"+p.Tab.Text.Replace(' ','-')+".csv",b.ToString());}
  static object V(Dictionary<string,string> x,string k){return String.IsNullOrWhiteSpace(x[k])?(object)"—":Engine.Num(x[k]);}
  static string Origin(bool demo){return (demo?"Datos ficticios · ":"")+"Calculado con R local · ";}
  static void AnalyzeCurves(WorkPage w,string data,bool counts,bool demo){
   var v=RNative.Run(counts?"incidencia":"curvas",data);
   var result=v.Rows; w.Chart.Bars=v.Bars.Select(b=>new BarDatum{Group=b["tratamiento"],Value=Engine.Num(b["media"]),N=(int)Engine.Num(b["parcelas"])}).ToList();w.Chart.BarsOnly=false;
   w.Rows(new[]{"Parcela","Tratamiento","Lecturas","Día inicial","Día final","ABCPE (%·día)","ABCPE relativo (%)","AUDPS (%·día)"},result.Select(c=>new object[]{c["parcela"],c["tratamiento"],V(c,"lecturas"),V(c,"inicio"),V(c,"fin"),V(c,"abcpe"),V(c,"abcpe_rel"),V(c,"audps")}));
   w.Chart.Series=v.Points.GroupBy(x=>x["parcela"]).Select(c=>c.OrderBy(r=>Engine.Num(r["dia"])).Select(r=>new Dot{Id=r["parcela"],X=Engine.Num(r["dia"]),Y=Engine.Num(r["valor"])}).ToArray()).ToList();
   w.Chart.YLabel=counts?"Incidencia (%)":"Variable (%)";w.Chart.Replay();
   var windows=result.Where(x=>x["abcpe"]!="").Select(x=>x["inicio"]+"|"+x["fin"]).Distinct().Count();
   w.Info.Text=Origin(demo)+result.Count+" parcelas. "+(windows>1?"Las ventanas difieren: no compares las áreas directamente.":"Una sola lectura no produce área. No se extrapola.");
  }
  static void AnalyzeQuality(WorkPage w,string text,bool demo){
   var r=RNative.Run("concordancia",text).Rows;
   w.Rows(new[]{"Evaluador","Pares","Sesgo (puntos %)","Error absoluto medio (puntos %)","Concordancia de Lin"},r.Select(x=>new object[]{x["evaluador"],V(x,"n"),V(x,"sesgo"),V(x,"mae"),V(x,"ccc")}));
   w.Info.Text=Origin(demo)+"El sesgo es estimado menos referencia. Un coeficiente de concordancia cercano a 1 indica mayor acuerdo.";
  }
  static void AnalyzeMap(WorkPage w,string text,bool demo){
   var rows=RNative.Run("mapa",text).Rows.Select(r=>new Dot{Id=r["parcela"],X=Engine.Num(r["x"]),Y=Engine.Num(r["y"]),Value=Engine.Num(r["valor"])}).ToArray();
   w.Rows(new[]{"Parcela","X (m)","Y (m)","Valor (%)"},rows.Select(r=>new object[]{r.Id,r.X,r.Y,r.Value}));
   w.Chart.Series=new List<Dot[]>{rows};w.Chart.Percent=false;w.Chart.Lines=false;w.Chart.Heat=true;w.Chart.XLabel="X (m)";w.Chart.YLabel="Y (m)";w.Chart.Replay();
   w.Info.Text=Origin(demo)+rows.Length+" puntos observados. Verde = menor porcentaje; rojo = mayor. Sin interpolación.";
  }
  static void AnalyzeYield(WorkPage w,string text,bool demo){
   var r=RNative.Run("rendimiento",text);var x=r.Rows.Single();
   w.Rows(new[]{"Parcelas","Pendiente (kg/ha por punto %)","Intercepto (kg/ha)","R²"},new[]{new object[]{V(x,"n"),V(x,"pendiente"),V(x,"intercepto"),V(x,"r2")}});
   w.Chart.Series=new List<Dot[]>{r.Points.Select(o=>new Dot{Id=o["parcela"],X=Engine.Num(o["x"]),Y=Engine.Num(o["y"])}).ToArray()};
   w.Chart.Percent=false;w.Chart.Lines=false;w.Chart.XLabel="Enfermedad (%)";w.Chart.YLabel="Rendimiento (kg/ha)";w.Chart.Replay();
   w.Info.Text=Origin(demo)+"Regresión descriptiva. No estima pérdida causal ni controla bloques, sitios o campañas.";
  }
  [STAThread] static int Main(string[] args){
   Motion.UseNativeDpi();
   if(args.Length==2&&args[0]=="--prueba-particulas"){SplashMark.TestParticles(args[1]);Console.WriteLine("Nodos en movimiento, partículas de entrada/salida y sin órbitas.");return 0;}
   if(args.Length==2&&args[0]=="--prueba-logo"){BrandArt.Board(args[1]);return 0;}
   if(args.Length==2&&args[0]=="--pruebas-intro"){SplashMark.TestFrames(args[1]);Console.WriteLine("Intro: cinco cuadros verificados; bordes transparentes.");return 0;} if(args.Length==2&&args[0]=="--crear-icono"){BrandArt.IconFile(args[1]);return 0;}
   if(args.Length==1&&args[0]=="--pruebas"){Test();return 0;}
   if(args.Length==1&&args[0]=="--pruebas-perfiles"){LocalProfiles.Test();return 0;}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length==2&&args[0]=="--prueba-instancia")return OneWindow.Test(args[1]);
   if(args.Length==3&&args[0]=="--prueba-grafico"){TestChart(args[1],Int32.Parse(args[2]));return 0;}
   DemoInputs=Path.GetFileNameWithoutExtension(Application.ExecutablePath).EndsWith("-Demo",StringComparison.OrdinalIgnoreCase)||args.Contains("--pruebas-demo")||args.Contains("--prueba-dibujo");
   bool testMode=args.Contains("--pruebas-demo")||args.Contains("--prueba-dibujo");
   using(var single=testMode?null:new OneWindow(false)){
   if(single!=null&&!single.IsPrimary)return 0;
   MainWindow window;
   if(args.Contains("--pruebas-demo")||args.Contains("--prueba-dibujo"))window=new MainWindow(true);
   else using(FitoSplash intro=FitoSplash.Start())window=new MainWindow(DemoInputs);
   using(var form=window){
    if(args.Length==2&&args[0]=="--prueba-dibujo"){
     form.Width=1160;form.Height=770;form.ShowInTaskbar=false;form.Opacity=0;form.Show();Application.DoEvents();form.PerformLayout();
     using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}
     return 0;
    }
    if(args.Length==1&&args[0]=="--pruebas-demo"){
     var tabs=form.Controls.OfType<DashShell>().Single();
     if(tabs.Pages.Count!=7)throw new Exception("Faltan pestañas.");
     foreach(Panel tab in tabs.Pages.Where(tab=>!(tab is OverviewPanel))){
      var g=tab.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<GridSkin>().Single().Table;
      if(g.Rows.Cast<DataGridViewRow>().Count(x=>!x.IsNewRow)<1)throw new Exception("No se precargó "+tab.Text);
      Console.WriteLine(tab.Text+": "+g.Rows.Cast<DataGridViewRow>().Count(x=>!x.IsNewRow)+" filas");
     }
     return 0;
    }
    if(single!=null)single.Listen(form);
    form.PrepareMaximized();
    Application.Run(form);return 0;
   }
   }
  }
  static void TestChart(string file,int dpi){
   float scale=dpi/96f;
   using(var chart=new Plot{Size=new Size((int)(950*scale),(int)(310*scale))})
   using(var bitmap=new Bitmap(chart.Width,chart.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
    bitmap.SetResolution(dpi,dpi);
    chart.Series.Add(new[]{new Dot{X=0,Y=2},new Dot{X=7,Y=17},new Dot{X=14,Y=33}});
    chart.Bars.Add(new BarDatum{Group="Testigo",Value=138,N=3});
    chart.Bars.Add(new BarDatum{Group="Tratamiento A",Value=76,N=3});
    chart.RenderTest(bitmap);

    bitmap.Save(file,System.Drawing.Imaging.ImageFormat.Png);
    chart.RenderTest(bitmap,.35f);bitmap.Save(Path.ChangeExtension(file,"mitad.png"),System.Drawing.Imaging.ImageFormat.Png);
    if(dpi==96)chart.Save8K(Path.ChangeExtension(file,"8K.png"));
   }
  }

  static void Test(){
   var y=new[]{0.1,1,9,25,80,98,99,99.9};
   var raw="parcela;tratamiento;dia;valor" + String.Concat(y.Select((n,i)=>"\nP1;A;"+(i*7)+";"+n.ToString(CultureInfo.InvariantCulture)));
   Action<bool,string> check=(ok,n)=>{if(!ok)throw new Exception("Falló: "+n);};
   var z=RNative.Run("curvas",raw);
   check(z.Rows[0]["abcpe"]=="2534","ABCPE local R");
   check(z.Rows[0]["audps"]=="2884","AUDPS local R"); check(z.Bars.Count==1&&z.Bars[0]["media"]=="2534","barras calculadas por R");
   foreach(var mode in new[]{"curvas","incidencia","concordancia","mapa","rendimiento"})
    check(RNative.Run(mode,Example(mode)).Rows.Count>0,mode);
   bool duplicate=false;try{RNative.Run("curvas","parcela;tratamiento;dia;valor\nP1;A;0;3\nP1;A;0;4");}catch(FormatException){duplicate=true;}
   check(duplicate,"duplicados"); Console.WriteLine("R local: 5 ejemplos, ejemplo de referencia ABCPE 2534 y AUDPS 2884, duplicados: OK");
  }
 }
}














