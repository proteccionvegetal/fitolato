using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace FitoLab {
 internal sealed class LocalProfile {
  internal Guid Id;internal string Name;
  public override string ToString(){return Name;}
 }
 internal sealed class LocalProfiles {
  internal static string DefaultPath {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LemarScience","Fitolato","perfiles-v1.txt");}}
  readonly string path;readonly bool corrupt;
  readonly Dictionary<Guid,byte[]> mockPhotos=new Dictionary<Guid,byte[]>();
  internal List<LocalProfile> People;internal Guid ActiveId;
  internal LocalProfile Active {get{return People.Single(p=>p.Id==ActiveId);}}
  internal LocalProfiles(string file){
   path=file;
   var initial=new LocalProfile{Id=new Guid("138f9f42-b8d9-434b-9130-78515bd75a7a"),Name=file==null?"Demo":"Leandro"};
   People=new List<LocalProfile>{initial};ActiveId=initial.Id;
   if(file==null||!File.Exists(file))return;
   try{
    var lines=File.ReadAllLines(file,Encoding.UTF8);if(lines.Length<3||lines[0]!="FitoLab/1")throw new FormatException();
    var id=Guid.Parse(lines[1]);
    var members=lines.Skip(2).Select(s=>{var q=s.Split('|');if(q.Length!=2)throw new FormatException();
      return new LocalProfile{Id=Guid.Parse(q[0]),Name=Encoding.UTF8.GetString(Convert.FromBase64String(q[1]))};}).ToList();
    Validate(members,id);People=members;ActiveId=id;
   }catch(Exception){corrupt=true;}
  }
  internal static void Validate(List<LocalProfile> people,Guid active){
   if(people.Count==0||people.Count>30||people.Any(p=>p.Name==null||p.Name.Length<1||p.Name.Length>40||p.Name.Any(Char.IsControl))||
    people.Select(p=>p.Id).Distinct().Count()!=people.Count||people.Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=people.Count||
    !people.Any(p=>p.Id==active))throw new FormatException("Usá nombres distintos de 1 a 40 caracteres. Máximo: 30 perfiles.");
  }
  internal void Apply(List<LocalProfile> people,Guid active){
   Validate(people,active);
   if(corrupt)throw new IOException("No se pudo leer el archivo de perfiles. No se lo sobrescribió.");
   if(path!=null){
    string dir=Path.GetDirectoryName(path);Directory.CreateDirectory(dir);
    string staging=Path.Combine(dir,"perfiles-"+Guid.NewGuid().ToString("N")+".tmp");
    File.WriteAllLines(staging,new[]{"FitoLab/1",active.ToString("D")}.Concat(people.Select(p=>p.Id.ToString("D")+"|"+Convert.ToBase64String(Encoding.UTF8.GetBytes(p.Name)))),new UTF8Encoding(false));
    if(File.Exists(path))File.Replace(staging,path,null);else File.Move(staging,path);
   }
   People=people;ActiveId=active;
  }
  string PhotoPath(Guid id){return Path.Combine(Path.GetDirectoryName(path),"foto-"+id.ToString("N")+".png");}
  internal byte[] GetPhoto(Guid id){
   if(path==null){byte[] data;return mockPhotos.TryGetValue(id,out data)?data:null;}
   var f=PhotoPath(id);
   return File.Exists(f)&&new FileInfo(f).Length<=300000?File.ReadAllBytes(f):null;
  }
  internal void SavePhotos(Dictionary<Guid,byte[]> changes){
   foreach(var pair in changes){
    if(!People.Any(p=>p.Id==pair.Key))continue;
    if(path==null){if(pair.Value==null)mockPhotos.Remove(pair.Key);else mockPhotos[pair.Key]=pair.Value;continue;}
    var target=PhotoPath(pair.Key);
    if(pair.Value==null){if(File.Exists(target))File.Delete(target);continue;}
    var pending=target+"."+Guid.NewGuid().ToString("N")+".tmp";
    File.WriteAllBytes(pending,pair.Value);
    if(File.Exists(target))File.Replace(pending,target,null);else File.Move(pending,target);
   }
  }
  internal static void Test(){
   string path=Path.Combine(Path.GetTempPath(),"FitoLab-Perfiles-Prueba-"+Guid.NewGuid().ToString("N")+".txt");
   try{
    var p=new LocalProfiles(path);var u=new LocalProfile{Id=Guid.NewGuid(),Name="Prueba Ñ"};p.People.Add(u);p.Apply(p.People,u.Id);
    var again=new LocalProfiles(path);if(again.Active.Name!="Prueba Ñ")throw new Exception("No persistió el perfil elegido.");
    again.Active.Name="Prueba editada";again.Apply(again.People,again.ActiveId);
    if(new LocalProfiles(path).Active.Name!="Prueba editada")throw new Exception("No se preservó el cambio de nombre.");
    bool dup=false;try{again.People.Add(new LocalProfile{Id=Guid.NewGuid(),Name="Prueba editada"});again.Apply(again.People,again.ActiveId);}catch(FormatException){dup=true;}
    if(!dup)throw new Exception("Se aceptó un nombre repetido.");Console.WriteLine("Perfiles: alta, selección persistente, cambio de nombre, duplicados: OK");
   }finally{if(File.Exists(path))File.Delete(path);}
  }
 }
 internal sealed class ProfileDialog:Form {
  readonly ComboBox roster=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=350,FlatStyle=FlatStyle.Flat};
  readonly TextBox name=new TextBox{Width=350,MaxLength=40};
  readonly Label status=new Label{AutoSize=true,MaximumSize=new Size(350,80),ForeColor=Theme.Accent};
  internal readonly List<LocalProfile> Result;
  internal readonly Dictionary<Guid,byte[]> Photos=new Dictionary<Guid,byte[]>();
  internal Guid SelectedId {get{return ((LocalProfile)roster.SelectedItem).Id;}}
  internal ProfileDialog(LocalProfiles source,bool demo){
   Result=source.People.Select(p=>new LocalProfile{Id=p.Id,Name=p.Name}).ToList();
   Text="Perfiles locales · FitoLab";Width=440;Height=355;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;
   BackColor=Theme.Canvas;ForeColor=Theme.Text;Font=new Font("Segoe UI",10);
   var stack=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(16,14,8,8)};
   roster.BackColor=Theme.Panel;roster.ForeColor=Theme.Text;roster.AccessibleName="Perfil a usar";
   name.BackColor=Theme.Panel;name.ForeColor=Theme.Text;name.AccessibleName="Nombre del perfil";
   stack.Controls.Add(new Label{Text=demo?"Perfiles de la demo · no se guardan":"Elegí tu perfil local",AutoSize=true,ForeColor=Theme.Accent,Font=new Font(Font,FontStyle.Bold)});
   stack.Controls.Add(roster);
   stack.Controls.Add(new Label{Text="Nombre nuevo o corregido",AutoSize=true,Margin=new Padding(3,15,0,0)});
   stack.Controls.Add(name);
   var actions=new FlowLayoutPanel{AutoSize=true,WrapContents=false};
   actions.Controls.Add(Button("Crear",()=>Edit(false)));actions.Controls.Add(Button("Renombrar",()=>Edit(true)));actions.Controls.Add(Button("Elegir foto",ChoosePhoto));actions.Controls.Add(Button("Quitar foto",()=>{Photos[SelectedId]=null;status.Text="La foto se quitará al usar el perfil.";}));
   stack.Controls.Add(actions);stack.Controls.Add(status);
   var bottom=new FlowLayoutPanel{AutoSize=true,WrapContents=false};
   bottom.Controls.Add(Button("Usar perfil",()=>{LocalProfiles.Validate(Result,SelectedId);DialogResult=DialogResult.OK;Close();}));
   bottom.Controls.Add(Button("Cancelar",()=>{DialogResult=DialogResult.Cancel;Close();}));stack.Controls.Add(bottom);
   Controls.Add(stack);
   RefreshList(source.ActiveId);
  }
  Button Button(string text,Action go){
   var b=new Button{Text=text,AutoSize=true,Height=35,FlatStyle=FlatStyle.Flat,ForeColor=Theme.Text,BackColor=Theme.Panel};
   b.FlatAppearance.BorderColor=Theme.Line;b.Click+=(s,e)=>{try{go();}catch(Exception ex){status.Text=ex.Message;}};return b;
  }
  void RefreshList(Guid id){roster.Items.Clear();roster.Items.AddRange(Result.Cast<object>().ToArray());roster.SelectedItem=Result.Single(p=>p.Id==id);}
  void ChoosePhoto(){
   using(var picker=new OpenFileDialog{Filter="Imágenes PNG o JPG|*.png;*.jpg;*.jpeg",CheckFileExists=true}){
    if(picker.ShowDialog(this)!=DialogResult.OK)return;
    if(new FileInfo(picker.FileName).Length>10000000)throw new FormatException("La foto no debe superar 10 MB.");
    using(var source=Image.FromFile(picker.FileName))using(var result=new Bitmap(128,128,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(result))using(var buffer=new MemoryStream()){
     if(source.Width>9000||source.Height>9000)throw new FormatException("La imagen es demasiado grande.");
     var n=Math.Min(source.Width,source.Height);
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(source,new Rectangle(0,0,128,128),new Rectangle((source.Width-n)/2,(source.Height-n)/2,n,n),GraphicsUnit.Pixel);
     result.Save(buffer,ImageFormat.Png);Photos[SelectedId]=buffer.ToArray();
    }
    status.Text="Foto lista. Tocá «Usar perfil» para guardarla en esta PC.";
   }
  }
  void Edit(bool rename){
   string n=name.Text.Trim();if(String.IsNullOrWhiteSpace(n))throw new FormatException("Escribí un nombre primero.");
   var id=rename?SelectedId:Guid.NewGuid();var temp=Result.Where(x=>x.Id!=id).ToList();var p=new LocalProfile{Id=id,Name=n};temp.Add(p);
   LocalProfiles.Validate(temp,id);
   if(rename)Result[Result.FindIndex(x=>x.Id==id)]=p;else Result.Add(p);
   RefreshList(id);name.Clear();status.Text="Listo para aplicar. Tocá «Usar perfil».";
  }
 }
}
