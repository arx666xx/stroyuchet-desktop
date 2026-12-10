using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Stroyuchet {
static class Program {
 [STAThread] static void Main(string[] args){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  Thread.CurrentThread.CurrentCulture=new System.Globalization.CultureInfo("ru-RU");
  if(args.Length==2&&args[0]=="--apply-update"){Updates.Apply(args[1]);return;}
  bool created;using(var mutex=new Mutex(true,"Local\\StroyuchetDesktop",out created)){
   if(!created){MessageBox.Show("Стройучёт уже запущен. Переключитесь в открытое окно.");return;}
   string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StroyuchetDesktop","database.json");
   if(args.Length==2&&args[0]=="--data")path=Path.GetFullPath(args[1]);
   try{Database db;if(File.Exists(path)){
     try{db=Storage.Load(path);}catch(Exception ex){if(MessageBox.Show("База не открылась. Исходный файл сохранён.\n"+ex.Message+"\n\nВыбрать резервную копию для восстановления?", "Восстановление базы",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;using(var file=new OpenFileDialog{Filter="Резервная копия|*.json;*.bak",InitialDirectory=Storage.Backups(path)}){if(file.ShowDialog()!=DialogResult.OK)return;db=Data.Parse(File.ReadAllText(file.FileName));if(MessageBox.Show("Восстановить "+db.projects.Count+" объектов? Текущая база останется отдельным снимком в backups.","Подтвердите восстановление",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;Storage.Restore(path,db);}}
    }else{using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("demo.json")))db=Data.Parse(reader.ReadToEnd());Data.Save(path,db);}
    Application.Run(new DesktopWindow(db,path));
   }catch(Exception ex){MessageBox.Show(ex.Message,"Не удалось запустить Стройучёт",MessageBoxButtons.OK,MessageBoxIcon.Error);}
  }
 }
}
}
