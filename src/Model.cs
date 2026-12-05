using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Stroyuchet {
public class Entry {
 public string id=Guid.NewGuid().ToString(), name="", note="", category="work", unit="шт.", stage="", actor="", deadline="", done="", accepted="", paydate="", date="", approved="", extend="", owner="firm", flow="in", state="pending";
 public decimal qty=1, price=0, amount=0, payplan=0;
}
public class Project {
 public string id=Guid.NewGuid().ToString(), name="", customer="", contractor="", address="", number="", date="";
 public bool locked=false;
 public List<Entry> estimate=new List<Entry>(), stages=new List<Entry>(), materials=new List<Entry>(), money=new List<Entry>(), extras=new List<Entry>();
 public List<Entry> Rows(string key) {return (List<Entry>)GetType().GetField(key).GetValue(this);}
 public override string ToString(){return name;}
}
public class Database {
 public string format="stroyuchet-manager-1";
 public List<Project> projects=new List<Project>();
}
public static class Data {
 public static readonly string[] Journals={"estimate","stages","materials","money","extras"};
 public static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=20000000,RecursionLimit=100};}
 public static string Json(Database db){return Serializer().Serialize(db);}
 public static Database Parse(string json){var db=Serializer().Deserialize<Database>(json);Validate(db);return db;}
 public static Database Clone(Database db){return Parse(Json(db));}
 public static decimal Total(Entry e){return Math.Round(e.qty*e.price,2,MidpointRounding.AwayFromZero);}
 public static decimal Plan(Project p){return p.estimate.Sum(x=>Total(x));}
 public static decimal Extra(Project p){return p.extras.Where(e=>e.state=="approved").Sum(x=>Total(x));}
 public static decimal Received(Project p){return p.money.Where(e=>e.flow=="in").Sum(e=>e.amount);}
 public static decimal Spent(Project p){return p.money.Where(e=>e.flow=="out").Sum(e=>e.amount);}
 public static decimal Accepted(Project p){return p.estimate.Where(e=>p.stages.Any(s=>s.id==e.stage&&!String.IsNullOrEmpty(s.accepted))).Sum(x=>Total(x));}
 public static void Require(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
 public static bool Date(string s){DateTime d;return String.IsNullOrEmpty(s)||DateTime.TryParseExact(s,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d);}
 static string Norm(string s){return String.Join(" ",(s??"").Split((char[])null,StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();}
 public static string StockKey(Entry e){return e.owner+"|"+Norm(e.name)+"|"+Norm(e.unit);}
 public static void Validate(Database db){
  Require(db!=null&&db.format=="stroyuchet-manager-1"&&db.projects!=null&&db.projects.Count<=500,"Неверный формат базы данных.");
  var ids=new HashSet<string>();
  foreach(var p in db.projects){
   Require(p!=null&&!String.IsNullOrWhiteSpace(p.id)&&ids.Add(p.id),"Повтор или отсутствие ID объекта.");
   Require(!String.IsNullOrWhiteSpace(p.name)&&Date(p.date),"Укажите название объекта и корректную дату договора.");
   foreach(string k in Journals)Require(p.Rows(k)!=null&&p.Rows(k).Count<=20000,"Повреждён журнал: "+k);
   foreach(string k in Journals)foreach(var e in p.Rows(k)){
    Require(e!=null&&!String.IsNullOrWhiteSpace(e.id)&&ids.Add(e.id),"Повтор или отсутствие ID записи.");
    Require(!String.IsNullOrWhiteSpace(e.name)&&e.name.Length<=300,"Укажите наименование (до 300 символов).");
    foreach(string f in new[]{"date","deadline","done","accepted","paydate","approved","extend"})Require(Date((string)typeof(Entry).GetField(f).GetValue(e)),"Некорректная дата в записи: "+e.name);
    if(k=="estimate"||k=="extras"){
     Require(new[]{"work","material","service","rental","other"}.Contains(e.category),"Некорректный вид позиции.");
     Require(e.qty>0&&e.qty<=10000000&&Decimal.Round(e.qty,3)==e.qty&&e.price>=0&&e.price<=1000000000&&Decimal.Round(e.price,2)==e.price&&!String.IsNullOrWhiteSpace(e.unit),"Проверьте количество, цену и единицу измерения.");
    }
    if(k=="estimate"||k=="money")Require(String.IsNullOrEmpty(e.stage)||p.stages.Any(s=>s.id==e.stage),"На этап ссылаются записи. Сначала уберите или измените связь с этапом.");
    if(k=="stages"){
     Require(String.IsNullOrEmpty(e.accepted)||(!String.IsNullOrEmpty(e.done)&&String.CompareOrdinal(e.accepted,e.done)>=0),"Дата приёмки должна быть не раньше даты выполнения.");
     Require(e.payplan>=0&&e.payplan<=1000000000&&Decimal.Round(e.payplan,2)==e.payplan,"Проверьте сумму по графику.");
    }
    if(k=="materials")Require(new[]{"firm","client"}.Contains(e.owner)&&new[]{"in","use"}.Contains(e.flow)&&!String.IsNullOrEmpty(e.date)&&!String.IsNullOrWhiteSpace(e.unit)&&e.qty>0&&e.qty<=10000000&&Decimal.Round(e.qty,3)==e.qty,"Проверьте данные движения материала.");
    if(k=="money")Require(new[]{"in","out"}.Contains(e.flow)&&!String.IsNullOrEmpty(e.date)&&e.amount>0&&e.amount<=1000000000&&Decimal.Round(e.amount,2)==e.amount,"Проверьте сумму, дату и вид платежа.");
    if(k=="extras")Require(new[]{"pending","approved","rejected"}.Contains(e.state)&&!String.IsNullOrEmpty(e.date)&&(e.state!="approved"||(!String.IsNullOrEmpty(e.approved)&&String.CompareOrdinal(e.approved,e.date)>=0)),"Для согласованных допработ укажите дату согласования не раньше предложения.");
   }
   var stock=new Dictionary<string,decimal>();
   foreach(var e in p.materials.OrderBy(e=>e.date)){
    string key=StockKey(e);if(!stock.ContainsKey(key))stock[key]=0;
    stock[key]+=e.flow=="in"?e.qty:-e.qty;
    Require(stock[key]>=0,"Недостаточно материала на "+e.date+": "+e.name+". Проверьте приход и владельца.");
   }
  }
 }
 public static void Save(string path,Database db){
  Validate(db);string dir=Path.GetDirectoryName(Path.GetFullPath(path));Directory.CreateDirectory(dir);
  string tmp=path+".tmp";byte[] bytes=Encoding.UTF8.GetBytes(Json(db));
  using(var f=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
  if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
 }
}
}
