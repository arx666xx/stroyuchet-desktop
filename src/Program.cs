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
  bool created;using(var mutex=new Mutex(true,"Local\\StroyuchetDesktop",out created)){
   if(!created){MessageBox.Show("Стройучёт уже запущен. Переключитесь в открытое окно.");return;}
   string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StroyuchetDesktop","database.json");
   if(args.Length==2&&args[0]=="--data")path=Path.GetFullPath(args[1]);
   try{Database db;if(File.Exists(path)){
     try{db=Data.Parse(File.ReadAllText(path));}catch(Exception ex){MessageBox.Show("Не удалось прочитать базу. Файл не изменён.\n"+path+"\n\n"+ex.Message+"\nПри наличии исправной копии восстановите database.json из database.json.bak при закрытой программе.","Ошибка базы",MessageBoxButtons.OK,MessageBoxIcon.Error);return;}
    }else{using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("demo.json")))db=Data.Parse(reader.ReadToEnd());Data.Save(path,db);}
    Application.Run(new MainWindow(db,path));
   }catch(Exception ex){MessageBox.Show(ex.Message,"Не удалось запустить Стройучёт",MessageBoxButtons.OK,MessageBoxIcon.Error);}
  }
 }
}
}
