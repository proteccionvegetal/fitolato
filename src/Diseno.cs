using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace FitoLab {
 internal static class Theme {
  public static readonly Color Canvas=Color.FromArgb(33,39,49),Panel=Color.FromArgb(38,45,56),Alternate=Color.FromArgb(43,51,64),Rail=Color.FromArgb(24,30,39),Line=Color.FromArgb(63,77,92),Text=Color.FromArgb(228,236,244),Muted=Color.FromArgb(176,193,209),Accent=Color.FromArgb(53,226,228);
 }
 internal class DashShell : UserControl {
  public readonly List<Panel> Pages=new List<Panel>();
  readonly FlowLayoutPanel nav; readonly ContentScroll viewport; Panel activePage; readonly ToolTip navHints=new ToolTip(); bool sizing;
  readonly Label activeTitle,activeDesc;
  readonly TableLayoutPanel frame;
  readonly bool demo;
  readonly LocalProfiles profiles; readonly UserMark avatarBadge; readonly Button profileControl;
  readonly Dictionary<Panel,Button> navButtons=new Dictionary<Panel,Button>();
  internal DashShell(bool simulated){
   demo=simulated;profiles=new LocalProfiles(demo?null:LocalProfiles.DefaultPath);Dock=DockStyle.Fill;BackColor=Theme.Canvas;ForeColor=Theme.Text;
   frame=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(0),BackColor=Theme.Canvas};
   frame.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,207));frame.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   var rail=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0),Padding=new Padding(12,12,12,12),BackColor=Theme.Rail};

   nav=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(0,5,0,0),AutoScroll=false,AccessibleName="Menú fijo de Fitolato"};
   rail.Controls.Add(nav);frame.Controls.Add(rail,0,0);
   var center=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0),BackColor=Theme.Canvas};
   var bar=new Panel{Dock=DockStyle.Top,Height=83,Padding=new Padding(18,12,20,7),BackColor=Theme.Panel};
   activeTitle=new Label{Dock=DockStyle.Top,Height=36,ForeColor=Theme.Accent,Font=new Font("Segoe UI Light",23,FontStyle.Regular),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleCenter};
   activeDesc=new Label{Dock=DockStyle.Top,Height=23,ForeColor=Theme.Muted,Font=new Font("Segoe UI",9),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleCenter};
   var heading=new Panel{Dock=DockStyle.Fill};
   heading.Controls.Add(activeDesc);heading.Controls.Add(activeTitle);
   var profile=new Panel{Dock=DockStyle.Right,Width=235,AccessibleName="Perfil de usuario local"};
   avatarBadge=new UserMark{Bounds=new Rectangle(2,10,32,32),AccessibleName="Inicial del perfil"};
   profile.Controls.Add(avatarBadge);
   profile.Controls.Add(new LemarOrbit{Bounds=new Rectangle(175,1,55,55)});
   profileControl=new GlowButton{Bounds=new Rectangle(40,5,133,29),FlatStyle=FlatStyle.Flat,ForeColor=Theme.Text,BackColor=Theme.Panel,Font=new Font("Segoe UI",9,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
   profileControl.FlatAppearance.BorderColor=Theme.Line;
   profileControl.Click+=(s,e)=>{
    try{using(var dialog=new ProfileDialog(profiles,demo)){if(dialog.ShowDialog(FindForm())==DialogResult.OK){profiles.Apply(dialog.Result,dialog.SelectedId);profiles.SavePhotos(dialog.Photos);UpdateBadge();}}}
    catch(Exception ex){MessageBox.Show(FindForm(),ex.Message,"Perfiles locales",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
   };
   profile.Controls.Add(profileControl);
   var view=new GlowButton{Bounds=new Rectangle(40,36,80,24),Text="Vista",BackColor=Theme.Rail,AccessibleName="Opciones de vista"};
   var menu=new ContextMenuStrip{BackColor=Theme.Rail,ForeColor=Theme.Text,Renderer=new NeonMenuRenderer()};
   var motionChoice=new ToolStripMenuItem("Animaciones"){CheckOnClick=true,Checked=true,ForeColor=Theme.Text};
   var replay=new ToolStripMenuItem("Repetir entrada de gráficos"){ForeColor=Theme.Text};
   motionChoice.CheckedChanged+=(s,e)=>{Motion.SessionEnabled=motionChoice.Checked;if(!Motion.SessionEnabled)RefreshActive();};
   replay.Click+=(s,e)=>RefreshActive();
   menu.Items.Add(motionChoice);menu.Items.Add(replay);view.ContextMenuStrip=menu;
   view.Click+=(s,e)=>menu.Show(view,new Point(0,view.Height));
   profile.Controls.Add(view);
   profile.Controls.Add(new Label{Bounds=new Rectangle(123,36,51,20),Text=demo?"Demo":"Local",ForeColor=Theme.Muted,Font=new Font("Segoe UI",8)});
   UpdateBadge();
   bar.Controls.Add(heading);bar.Controls.Add(profile);
   var balance=new Panel{Dock=DockStyle.Left,Width=1,BackColor=Theme.Panel};
   bar.Controls.Add(balance);
   bar.Resize+=(s,e)=>{balance.Width=Math.Min(profile.Width,Math.Max(0,bar.ClientSize.Width-profile.Width-335));};
   viewport=new ContentScroll{Dock=DockStyle.Fill,BackColor=Theme.Canvas,AccessibleName="Contenido de Fitolato"};viewport.Resize+=(s,e)=>ResizePage();
   center.Controls.Add(viewport);center.Controls.Add(bar);frame.Controls.Add(center,1,0);
   Controls.Add(frame);Controls.Add(new DataTicker{Dock=DockStyle.Bottom,Height=32});
   Resize+=(s,e)=>{if(!IsHandleCreated)return;using(var g=CreateGraphics()){float d=g.DpiX/96f;bool wide=Width>=960*d;frame.ColumnStyles[0].Width=(wide?207:182)*d;ResizeNav((int)((wide?180:155)*d));}};
  }
  void UpdateBadge(){var u=profiles.Active;profileControl.Text=u.Name;profileControl.AccessibleName="Cambiar perfil: "+u.Name;avatarBadge.Glyph=u.Name.Substring(0,1).ToUpperInvariant();avatarBadge.SetPhoto(profiles.GetPhoto(u.Id));avatarBadge.Invalidate();}
  static Panel Card(string key,string val,out Label value){
   var p=new Panel{Dock=DockStyle.Top,Height=72,Padding=new Padding(8,9,2,5),BackColor=Theme.Rail};
   value=new Label{Dock=DockStyle.Top,Height=28,Text=val,ForeColor=Theme.Accent,Font=new Font("Segoe UI",13,FontStyle.Bold),AutoEllipsis=true};
   var label=new Label{Dock=DockStyle.Top,Height=20,Text=key,ForeColor=Theme.Muted,Font=new Font("Segoe UI",8,FontStyle.Bold)};
   p.Controls.Add(value);p.Controls.Add(label);return p;
  }
  void ResizeNav(int w){foreach(var button in navButtons.Values)button.Width=w;}
  internal void Configure(IEnumerable<Panel> views){
   Pages.AddRange(views);
   foreach(var page in Pages){
    var chosen=page;
    var b=new GlowButton{Text=page.Text,AccessibleName=page.Text,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(9,0,3,0),Height=46,Width=180,FlatStyle=FlatStyle.Flat,BackColor=Theme.Rail,ForeColor=Theme.Muted,Font=new Font("Segoe UI",9,FontStyle.Regular),Margin=new Padding(0,2,0,3)};
    b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Theme.Alternate;b.Click+=(s,e)=>ShowPage(chosen);
    nav.Controls.Add(b);navButtons.Add(page,b);navHints.SetToolTip(b,page.Text);
   }
  }
  void ResizePage(){
   if(sizing||activePage==null||viewport.ClientSize.Height<1)return;
   sizing=true;
   try{
    float d=1f;
    if(IsHandleCreated)using(var g=CreateGraphics())d=g.DpiY/96f;
    int minimum=(int)Math.Ceiling(462*d);
    viewport.SetMinimum(minimum);


   }finally{sizing=false;}
  }
  protected override void Dispose(bool disposing){if(disposing)navHints.Dispose();base.Dispose(disposing);}
  internal void ShowPage(Panel page){
   if(!Pages.Contains(page)||activePage==page)return;activePage=page;
   viewport.SuspendLayout();
   viewport.SetPage(page);ResizePage();viewport.ResumeLayout();
   activeTitle.Text=page.Text;
   activeDesc.Text=demo?"DEMO  /  Todos los datos son ficticios":"FITOPATOLOGÍA  /  Datos de la sesión local";
   foreach(var pair in navButtons){((GlowButton)pair.Value).Chosen=pair.Key==page;}
   RefreshActive();
  }
  void RefreshActive(){
   var page=activePage;if(page==null)return;
   var overview=page as OverviewPanel;
   if(overview!=null){overview.Replay();return;}
   foreach(var area in page.Controls.OfType<TableLayoutPanel>()){
    foreach(var chart in area.Controls.OfType<Plot>())chart.Replay();
    foreach(var grid in area.Controls.OfType<GridSkin>())grid.Reveal();
   }
  }
 }
 sealed class FitoMark:Control {
  protected override void OnPaint(PaintEventArgs e){BrandArt.Draw(e.Graphics,ClientRectangle,0.4f,false);}
 }
 sealed class UserMark:Control {
  public string Glyph="L";
  Bitmap photo;
  internal void SetPhoto(byte[] data){
   if(photo!=null){photo.Dispose();photo=null;}
   if(data!=null)try{using(var ms=new System.IO.MemoryStream(data))using(var original=Image.FromStream(ms))photo=new Bitmap(original);}catch(ArgumentException){}
   Invalidate();
  }
  protected override void Dispose(bool disposing){if(disposing&&photo!=null){photo.Dispose();photo=null;}base.Dispose(disposing);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;var r=new Rectangle(2,2,Width-4,Height-4);
   if(photo!=null){
    var state=g.Save();using(var clip=new GraphicsPath()){clip.AddEllipse(r);g.SetClip(clip);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(photo,r);}
    g.Restore(state);
   }else{
    using(var b=new SolidBrush(Color.FromArgb(37,66,81)))g.FillEllipse(b,r);
    using(var f=new Font("Segoe UI",10,FontStyle.Bold))TextRenderer.DrawText(g,Glyph,f,ClientRectangle,Theme.Accent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   }
   using(var line=new Pen(Color.FromArgb(89,201,210),1.4f))g.DrawEllipse(line,1,1,Width-3,Height-3);
  }
 }
}







