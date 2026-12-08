using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
[assembly: AssemblyTitle("Стройучёт Desktop")]
namespace Stroyuchet {
public class UpdatePlan {public string source,target,database,hash;public int process;}
public static class Updates {
 public static string Hash(string path){using(var stream=File.OpenRead(path))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");}
 public static Version CheckCandidate(string file,string target){
  var candidate=AssemblyName.GetAssemblyName(file);var current=AssemblyName.GetAssemblyName(target);
  Data.Require(candidate.Name=="Stroyuchet"&&current.Name=="Stroyuchet","Выберите Stroyuchet.exe из репозитория программы.");
  Data.Require(candidate.Version>current.Version,"Выбранная версия не новее установленной. Понижение версии запрещено.");return candidate.Version;
 }
 public static void Begin(Form owner,string database){
  using(var picker=new OpenFileDialog{Title="Выберите скачанный Stroyuchet.exe новой версии",Filter="Программа Стройучёт|Stroyuchet.exe"}){
   if(picker.ShowDialog(owner)!=DialogResult.OK)return;string target=Application.ExecutablePath;Version version=CheckCandidate(picker.FileName,target);
   if(MessageBox.Show(owner,"Установить версию "+version+" из файла:\n"+picker.FileName+"\n\nПеред заменой будет создана резервная копия базы. Программа закроется и запустится снова. Используйте файл из своего репозитория GitHub.","Обновление программы",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
   string folder=Path.Combine(Path.GetDirectoryName(database),"updates",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
   string source=Path.Combine(folder,"Stroyuchet.exe"),helper=Path.Combine(folder,"UpdateHelper.exe");File.Copy(picker.FileName,source);CheckCandidate(source,target);File.Copy(target,helper);
   var plan=new UpdatePlan{source=source,target=target,database=Path.GetFullPath(database),process=Process.GetCurrentProcess().Id,hash=Hash(source)};
   string manifest=Path.Combine(folder,"plan.json");File.WriteAllText(manifest,Data.Serializer().Serialize(plan));
   // A failed backup leaves the original program running and prevents launching the installer.
   Data.Parse(File.ReadAllText(database));Storage.Snapshot(database,"before-update");
   Process.Start(new ProcessStartInfo(helper,"--apply-update \""+manifest+"\""){UseShellExecute=false,CreateNoWindow=true});owner.Close();
  }
 }
 public static void Replace(string source,string target,string expectedHash){
  CheckCandidate(source,target);Data.Require(Hash(source)==expectedHash,"Контрольная сумма обновления не совпала. Установка отменена.");
  string temporary=target+".incoming-"+Guid.NewGuid().ToString("N");File.Copy(source,temporary);
  Data.Require(Hash(temporary)==expectedHash,"Копия обновления повреждена.");
  File.Replace(temporary,target,target+".previous");
 }
 public static void Apply(string manifest){
  try{
   var plan=Data.Serializer().Deserialize<UpdatePlan>(File.ReadAllText(manifest));
   Data.Require(plan!=null&&Path.GetFileName(plan.target).Equals("Stroyuchet.exe",StringComparison.OrdinalIgnoreCase),"Неверная цель обновления.");
   try{var process=Process.GetProcessById(plan.process);Data.Require(String.Equals(Path.GetFullPath(process.MainModule.FileName),Path.GetFullPath(plan.target),StringComparison.OrdinalIgnoreCase),"Процесс программы изменился. Повторите обновление.");Data.Require(process.WaitForExit(30000),"Программа ещё открыта. Закройте её и повторите обновление.");}catch(ArgumentException){}
   using(var gate=new Mutex(false,"Local\\StroyuchetDesktop")){
    bool acquired=false;try{try{acquired=gate.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}Data.Require(acquired,"Стройучёт запущен. Обновление отменено.");
     Data.Parse(File.ReadAllText(plan.database));Storage.Snapshot(plan.database,"before-install");Replace(plan.source,plan.target,plan.hash);
    }finally{if(acquired)gate.ReleaseMutex();}
   }
   try{Process.Start(new ProcessStartInfo(plan.target,"--data \""+plan.database+"\""){UseShellExecute=false});}
   catch{File.Copy(plan.target+".previous",plan.target,true);throw new IOException("Новая программа не запустилась. Старый исполняемый файл восстановлен; база сохранена.");}
  }catch(Exception ex){MessageBox.Show(ex.Message+"\n\nОбновление не завершено. База и резервные копии остаются в профиле Windows.","Обновление Стройучёта",MessageBoxButtons.OK,MessageBoxIcon.Error);}
 }
}
}
