using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

namespace FitoLab {
 internal class FlatTable {
  public string[] Columns;public List<string[]> Rows;
  internal static FlatTable Read(string csv){
   csv=csv.TrimStart('\uFEFF');var first=csv.Split('\n')[0];var sep=first.Contains(";")?";":",";
   using(var r=new TextFieldParser(new StringReader(csv))){
    r.TextFieldType=FieldType.Delimited;r.SetDelimiters(sep);r.HasFieldsEnclosedInQuotes=true;
    var c=r.ReadFields();if(c==null||c.Length>80||c.Any(String.IsNullOrWhiteSpace)||c.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=c.Length)
     throw new FormatException("Usá entre 1 y 80 encabezados distintos y no vacíos.");
    var list=new List<string[]>();
    while(!r.EndOfData){var line=r.ReadFields();if(line==null)continue;if(line.Length!=c.Length)throw new FormatException("Hay una fila con distinto número de columnas.");list.Add(line);if(list.Count>10000)throw new FormatException("Máximo: 10.000 filas.");}
    return new FlatTable{Columns=c,Rows=list};
   }
  }
  internal static string Enclose(string s){return "\""+(s??"").Replace("\"","\"\"")+"\"";}
  internal string Text(bool protect){
   var rows=new[]{Columns}.Concat(Rows);
   return String.Join("\r\n",rows.Select(r=>String.Join(";",r.Select(s=>protect?Engine.CsvCell(s):Enclose(s)))))+"\r\n";
  }
  internal List<Dictionary<string,string>> Dictionaries(){
   return Rows.Select(r=>Columns.Select((c,i)=>new{c,i}).ToDictionary(x=>x.c,x=>r[x.i])).ToList();
  }
 }
 internal class RNative {
  public List<Dictionary<string,string>> Rows,Points,Bars;
  static string Q(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
  internal static RNative Run(string mode,string text){
   if(!new[]{"curvas","incidencia","concordancia","mapa","rendimiento"}.Contains(mode))throw new ArgumentException("Modo inválido.");
   var root=AppDomain.CurrentDomain.BaseDirectory;
   var rscript=Path.Combine(root,@"R\bin\x64\Rscript.exe");
   var script=Path.Combine(root,"fitolab-neon.R");
   if(!File.Exists(rscript)||!File.Exists(script))throw new IOException("No se encontró el motor R incluido. Abrí Fitolato desde la carpeta instalada, no copies el .exe solo.");
   var temp=Path.Combine(Path.GetTempPath(),"FitoLab-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
   try {
    var input=Path.Combine(temp,"entrada.csv");var output=Path.Combine(temp,"salida.csv");
    File.WriteAllText(input,text,new UTF8Encoding(false));
    var p=new ProcessStartInfo(rscript,"--vanilla "+Q(script)+" "+mode+" "+Q(input)+" "+Q(output));
    p.WorkingDirectory=temp;p.UseShellExecute=false;p.CreateNoWindow=true;p.RedirectStandardError=true;p.RedirectStandardOutput=true;
    p.StandardErrorEncoding=Encoding.UTF8;p.StandardOutputEncoding=Encoding.UTF8;
    p.EnvironmentVariables.Remove("R_HOME");p.EnvironmentVariables.Remove("R_DEFAULT_PACKAGES");p.EnvironmentVariables.Remove("R_LIBS");p.EnvironmentVariables.Remove("R_LIBS_SITE");
    p.EnvironmentVariables["R_LIBS_USER"]=Path.Combine(temp,"sin-paquetes-personales");
    using(var proc=Process.Start(p)){
     var stderr=proc.StandardError.ReadToEndAsync();var stdout=proc.StandardOutput.ReadToEndAsync();
     if(!proc.WaitForExit(30000)){proc.Kill();throw new IOException("R tardó demasiado. Probá con menos filas.");}
     var error=stderr.GetAwaiter().GetResult();stdout.GetAwaiter().GetResult();
     if(proc.ExitCode!=0||!File.Exists(output))throw new FormatException(error.Trim().Length>0?error.Trim():"R no devolvió resultados.");
    }
    var rows=FlatTable.Read(File.ReadAllText(output,Encoding.UTF8)).Dictionaries();
    var points=File.Exists(output+".puntos")?FlatTable.Read(File.ReadAllText(output+".puntos",Encoding.UTF8)).Dictionaries():new List<Dictionary<string,string>>();
    var bars=File.Exists(output+".barras")?FlatTable.Read(File.ReadAllText(output+".barras",Encoding.UTF8)).Dictionaries():new List<Dictionary<string,string>>();
    return new RNative{Rows=rows,Points=points,Bars=bars};
   } finally{
    // These are the only files this process created in its own temp directory.
    foreach(var name in new[]{"entrada.csv","salida.csv","salida.csv.puntos","salida.csv.barras"})try{File.Delete(Path.Combine(temp,name));}catch(IOException){}
    try{Directory.Delete(temp);}catch(IOException){}
   }
  }
 }
 internal class TableEditor {
  internal readonly WorkPage Page;
  readonly Form owner; readonly Action<string,string,bool> analyze;
  readonly ComboBox choice=new ComboBox();
  readonly TextBox name=new TextBox{Width=145,AccessibleName="Nombre de la columna"};
  readonly string[] modes={"curvas","incidencia","concordancia","mapa","rendimiento"};
  bool demo,dirty,loading;
  internal TableEditor(Form owner,Action<string,string,bool> analyze){
   this.owner=owner;this.analyze=analyze;
   Page=new WorkPage("Tablas","Editá celdas, filas y columnas; analizá la tabla actual con R o guardá una copia. No se modifica el CSV original.",false);
   var panel=(TableLayoutPanel)Page.Tab.Controls[0];panel.RowStyles[0].Height=123;
   Page.Table.ReadOnly=false;Page.Table.AllowUserToAddRows=true;Page.Table.AllowUserToDeleteRows=true;
   Page.Table.SelectionMode=DataGridViewSelectionMode.CellSelect;Page.Table.MultiSelect=true;Page.Table.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
   Page.Table.CellValueChanged+=(s,e)=>{if(!loading)dirty=true;};Page.Table.UserDeletedRow+=(s,e)=>{if(!loading)dirty=true;};
   choice.BackColor=Theme.Panel;choice.ForeColor=Theme.Text;choice.FlatStyle=FlatStyle.Flat;choice.DropDownStyle=ComboBoxStyle.DropDownList;choice.Width=215;choice.Margin=new Padding(4,10,4,0);choice.AccessibleName="Módulo de destino";
   choice.Items.AddRange(new object[]{"Curvas · porcentajes","Curvas · conteos de incidencia","Concordancia","Mapa observado","Enfermedad y rendimiento"});choice.SelectedIndex=0;
   Page.Bar.Controls.Add(choice);
   Page.Button("Cargar ejemplo",()=>{if(CanDiscard())LoadCsv(MainWindow.Example(Mode()),true);});
   Page.Button("Abrir CSV",Open);
   Page.Button("Analizar en R",()=>{var t=Current();if(t.Rows.Count==0)throw new FormatException("La tabla no tiene lecturas.");analyze(Mode(),t.Text(false),demo);});
   Page.Button("Guardar copia CSV",Save);
   Page.Button("Añadir fila",()=>{if(Page.Table.Columns.Count==0)throw new FormatException("Agregá al menos una columna.");int i=Page.Table.Rows.Add();Page.Table.CurrentCell=Page.Table.Rows[i].Cells[0];Page.Table.BeginEdit(true);dirty=true;});
   Page.Button("Quitar filas",RemoveRows);
   name.BackColor=Theme.Panel;name.ForeColor=Theme.Text;name.Margin=new Padding(4,10,4,0);Page.Bar.Controls.Add(name);
   Page.Button("Añadir columna",AddColumn);
   Page.Button("Quitar columna",RemoveColumn);
   LoadCsv(MainWindow.Example("curvas"),true);
  }
  string Mode(){return modes[choice.SelectedIndex];}
  internal bool CanDiscard(){Page.Table.EndEdit();return !dirty||MessageBox.Show(owner,"Hay cambios en la tabla que no guardaste como CSV. ¿Querés descartarlos?","Fitolato",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
  void LoadCsv(string s,bool fictional){
   var t=FlatTable.Read(s);loading=true;
   try{Page.Table.Rows.Clear();Page.Table.Columns.Clear();foreach(string c in t.Columns)Page.Table.Columns.Add(c,c);foreach(var row in t.Rows)Page.Table.Rows.Add(row.Cast<object>().ToArray());demo=fictional;dirty=false;}
   finally{loading=false;}
   Page.Info.Text=(demo?"Ejemplo ficticio · ":"CSV abierto · ")+"Doble clic para editar. Seleccioná una celda para quitar su columna o sus filas.";
  }
  void Open(){
   using(var d=new OpenFileDialog{Filter="CSV (*.csv)|*.csv|Todos (*.*)|*.*",CheckFileExists=true})if(d.ShowDialog(owner)==DialogResult.OK){
    if(new FileInfo(d.FileName).Length>2000000)throw new FormatException("El CSV no debe superar 2 MB.");
    var content=File.ReadAllText(d.FileName,Encoding.UTF8);FlatTable.Read(content);if(CanDiscard())LoadCsv(content,false);
   }
  }
  void Save(){
   var t=Current();using(var d=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName=demo?"FitoLab-ejemplo-editado.csv":"FitoLab-tabla.csv",OverwritePrompt=true})
    if(d.ShowDialog(owner)==DialogResult.OK){File.WriteAllText(d.FileName,t.Text(true),new UTF8Encoding(true));dirty=false;}
  }
  FlatTable Current(){
   if(!Page.Table.EndEdit())throw new FormatException("Terminá de editar la celda seleccionada.");
   if(Page.Table.Columns.Count==0)throw new FormatException("No hay columnas en la tabla.");
   var cols=Page.Table.Columns.Cast<DataGridViewColumn>().OrderBy(c=>c.DisplayIndex).ToArray();
   var rows=Page.Table.Rows.Cast<DataGridViewRow>().Where(r=>!r.IsNewRow).Select(r=>cols.Select(c=>Convert.ToString(r.Cells[c.Index].Value)??"").ToArray()).Where(r=>r.Any(v=>!String.IsNullOrWhiteSpace(v))).ToList();
   if(rows.Count>10000)throw new FormatException("El máximo de esta versión es 10.000 filas.");
   return new FlatTable{Columns=cols.Select(c=>c.HeaderText).ToArray(),Rows=rows};
  }
  bool Confirm(string text){return MessageBox.Show(owner,text,"Editar tabla",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
  void RemoveRows(){
   Page.Table.EndEdit();
   var rows=Page.Table.SelectedCells.Cast<DataGridViewCell>().Select(c=>c.RowIndex).Where(i=>i>=0&&!Page.Table.Rows[i].IsNewRow).Distinct().OrderByDescending(i=>i).ToArray();
   if(rows.Length==0)throw new FormatException("Seleccioná una celda de cada fila que querés quitar.");
   if(Confirm("¿Quitar "+rows.Length+" fila(s) de la tabla de trabajo?")){foreach(int i in rows)Page.Table.Rows.RemoveAt(i);dirty=true;}
  }
  void AddColumn(){
   string n=name.Text.Trim();if(n.Length==0||n.Length>80||n.Contains("\r")||n.Contains("\n"))throw new FormatException("Escribí un nombre breve para la columna.");
   if(Page.Table.Columns.Count>=80||Page.Table.Columns.Cast<DataGridViewColumn>().Any(x=>String.Equals(n,x.HeaderText,StringComparison.OrdinalIgnoreCase)))throw new FormatException("Máximo 80 columnas; no se permiten nombres repetidos.");
   Page.Table.Columns.Add(n,n);name.Clear();dirty=true;
  }
  void RemoveColumn(){
   var cell=Page.Table.CurrentCell;if(cell==null)throw new FormatException("Seleccioná una celda de la columna que querés quitar.");
   int i=cell.ColumnIndex;var c=Page.Table.Columns[i];
   if(Confirm("¿Quitar la columna «"+c.HeaderText+"» de esta tabla de trabajo?")){Page.Table.Columns.RemoveAt(i);dirty=true;}
  }
 }
}
