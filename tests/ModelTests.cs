using System;
using System.IO;
using Stroyuchet;

class ModelTests {
 static int count;
 static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);count++;Console.WriteLine("PASS: "+name);}
 static void Reject(Database db,string name){try{Data.Validate(db);}catch(InvalidDataException){Check(true,name);return;}throw new Exception("Accepted invalid data: "+name);}
 static Database Demo(){return Data.Parse(File.ReadAllText("src/demo.json"));}
 static void Main(){
  var db=Demo();var p=db.projects[0];
  Check(Data.Plan(p)==55000,"Original web backup imports with estimate 55000");
  Check(Data.Accepted(p)==30000&&Data.Received(p)==20000&&Data.Spent(p)==7200,"Acceptance and cash remain separate");
  Check(Data.Extra(p)==0,"Pending extras excluded from contract total");
  p.extras[0].state="approved";p.extras[0].approved="2026-12-05";Data.Validate(db);Check(Data.Extra(p)==3600,"Approved extras counted");
  db=Demo();db.projects[0].materials[1].qty=19;Reject(db,"Negative stock rejected");
  db=Demo();db.projects[0].materials[1].date="2026-11-26";Reject(db,"Consumption before receipt rejected");
  db=Demo();db.projects[0].materials[1].owner="client";Reject(db,"Owner stock isolated");
  db=Demo();db.projects[0].stages.RemoveAt(0);Reject(db,"Deleting linked stage rejected");
  db=Demo();db.projects[0].stages[0].accepted="2026-11-30";Reject(db,"Acceptance before completion rejected");
  db=Demo();db.projects[0].extras[0].state="approved";Reject(db,"Approval date required");
  db=Demo();db.projects[0].money[0].amount=-1;Reject(db,"Negative payment rejected");
  db=Demo();db.projects[0].money[0].date="2026-02-30";Reject(db,"Invalid calendar date rejected");
  db=Demo();db.projects[0].money[0].id=db.projects[0].id;Reject(db,"Duplicate IDs rejected");
  db=Demo();db.projects[0].estimate[0].qty=0.0001m;Reject(db,"Quantity precision enforced");
  db=Demo();db.projects[0].materials[1].name="  КРАСКА  ";Data.Validate(db);Check(true,"Stock name whitespace and case normalized");
  string path=Path.GetFullPath("tests/output/model-"+Guid.NewGuid()+".json");db=Demo();Data.Save(path,db);db.projects[0].name="Сохранённый объект";Data.Save(path,db);
  Check(Data.Parse(File.ReadAllText(path)).projects[0].name=="Сохранённый объект","Disk roundtrip preserves changes");
  Check(Data.Parse(File.ReadAllText(path+".bak")).projects[0].name!=db.projects[0].name,"Previous save kept in backup");
  db.projects[0].money[0].amount=-5;try{Data.Save(path,db);}catch(InvalidDataException){}
  Check(Data.Parse(File.ReadAllText(path)).projects[0].money[0].amount==20000,"Invalid save does not alter disk");
  db=Demo();p=db.projects[0];p.materials[0].price=400;p.materials[0].costKnown=true;p.money[1].paymentKind="purchase";p.money[1].purchaseId=p.materials[0].id;p.budgetConfirmed=true;p.remainingCost=10000;
  p.expenses.Add(new Entry{name="�������",amount=15000,date="2026-12-05",category="work"});Data.Validate(db);
  var result=Finance.Calculate(p);
  Check(result.Purchases==7200&&result.Consumed==4800&&result.Stock==2400,"FIFO consumption and stock costs");
  Check(result.Forecast==22800&&result.Cash==12800,"Forecast excludes double counted payments");
  Check(result.Payable==15000,"Unpaid expenses included in debt and profit");
  p.money[1].paymentKind="unclassified";p.money[1].purchaseId="";Check(!Finance.Calculate(p).Forecast.HasValue,"Unclassified legacy payments block misleading profit");
  p.money[1].paymentKind="purchase";p.money[1].purchaseId=p.materials[0].id;p.materials.RemoveAt(0);Reject(db,"Linked purchase cannot be removed");
  string migration=Path.GetFullPath("tests/output/migration-"+Guid.NewGuid()+".json");string legacy=File.ReadAllText("src/demo.json");File.WriteAllText(migration,legacy);var migrated=Storage.Load(migration);
  Check(migrated.schemaVersion==2&&migrated.projects[0].estimate.Count==2,"Legacy database migrates without losing records");
  Check(Array.Exists(Directory.GetFiles(Storage.Backups(migration)),f=>File.ReadAllText(f)==legacy),"Migration preserves exact original backup");
  var future=Data.Json(migrated).Replace("\"schemaVersion\":2","\"schemaVersion\":99");File.WriteAllText(migration,future);try{Storage.Load(migration);}catch(InvalidDataException){}Check(File.ReadAllText(migration)==future,"Future schema is not overwritten");
  File.WriteAllText(migration,"broken");Storage.Restore(migration,migrated);Check(Data.Parse(File.ReadAllText(migration)).projects.Count==1,"Recovery from corrupt database");
  Console.WriteLine(count+" tests passed.");
 }
}
