using System;
using System.IO;
using System.Linq;

namespace Stroyuchet {
public static class Storage {
 public static string Backups(string path){return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),"backups",Path.GetFileName(path));}
 public static string Snapshot(string path,string reason){
  string folder=Backups(path);Directory.CreateDirectory(folder);
  string target=Path.Combine(folder,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+reason+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".json");
  using(var source=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))using(var dest=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None)){source.CopyTo(dest);dest.Flush(true);}
  return target;
 }
 public static void DailySnapshot(string path){string folder=Backups(path);Directory.CreateDirectory(folder);string prefix=DateTime.Now.ToString("yyyyMMdd")+"-daily-";if(!Directory.GetFiles(folder,prefix+"*.json").Any()){
   string copy=Snapshot(path,"daily"); // Keep a stable marker filename only after a fully flushed copy exists.
   File.Move(copy,Path.Combine(folder,prefix+Guid.NewGuid().ToString("N")+".json"));
  }}
 public static Database Load(string path){
  string json=File.ReadAllText(path);var db=Data.Parse(json);
  if(db.appVersion!=Data.AppVersion){Snapshot(path,"before-upgrade");db.appVersion=Data.AppVersion;Data.Save(path,db);}
  return db;
 }
 public static void Restore(string path,Database db){
  Data.Validate(db);if(File.Exists(path))Snapshot(path,"before-restore");
  // Explicit recovery is permitted for corrupted current data; the preserved snapshot is never replaced.
  string staging=path+".restore-"+Guid.NewGuid().ToString("N");db.appVersion=Data.AppVersion;Data.Save(staging,db);
  Data.Parse(File.ReadAllText(staging));if(File.Exists(path))File.Replace(staging,path,path+".bak");else File.Move(staging,path);
 }
}
}
