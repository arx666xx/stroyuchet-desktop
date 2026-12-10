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
 public string documentComment="", documentId="", documentNumber="";
 public string supplier="", document="", paymentKind="unclassified", purchaseId="", expenseId="";
 public decimal delivery=0;
 public bool costKnown=false;
}
public class Project {
 public string id=Guid.NewGuid().ToString(), name="", customer="", contractor="", address="", number="", date="";
 public string comment="", code="";
 public bool locked=false;
 public decimal remainingCost=0;
 public bool budgetConfirmed=false;
 public List<Entry> estimate=new List<Entry>(), stages=new List<Entry>(), materials=new List<Entry>(), money=new List<Entry>(), extras=new List<Entry>(), expenses=new List<Entry>();
 public List<Entry> Rows(string key) {return (List<Entry>)GetType().GetField(key).GetValue(this);}
 public override string ToString(){return name;}
}
public class Database {
 public string format="stroyuchet-desktop-2", appVersion="1.2.2";
 public int schemaVersion=2;
 public List<Project> projects=new List<Project>();
}
public static class Data {
 public const string AppVersion="1.2.2";
 public static readonly string[] Journals={"estimate","stages","materials","money","extras","expenses"};
 public static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=20000000,RecursionLimit=100};}
 public static string Json(Database db){return Serializer().Serialize(db);}
 public static Database Parse(string json){
  var serializer=Serializer();var raw=serializer.DeserializeObject(json) as Dictionary<string,object>;
  Require(raw!=null&&raw.ContainsKey("format")&&raw.ContainsKey("projects"),"Неверный формат базы данных.");
  string format=Convert.ToString(raw["format"]);
  bool legacy=format=="stroyuchet-manager-1";
  Require(legacy||format=="stroyuchet-desktop-2","База создана другой или более новой программой. Установите подходящую версию. Файл не изменён.");
  Require(legacy||raw.ContainsKey("schemaVersion"),"В базе отсутствует версия структуры.");
  Require(!raw.ContainsKey("schemaVersion")||Convert.ToInt32(raw["schemaVersion"])<=(legacy?1:2),"База новее программы. Обновите программу; понижение версии запрещено.");
  // Strict shape checks prevent silently recreating missing journals and discarding unknown fields.
  CheckFields(raw,typeof(Database));
  var projects=raw["projects"] as System.Collections.IEnumerable;Require(projects!=null&&!(projects is string),"Повреждён список объектов.");
  foreach(object value in projects){var project=value as Dictionary<string,object>;Require(project!=null,"Повреждён объект.");CheckFields(project,typeof(Project));
   foreach(string key in Journals){if(legacy&&key=="expenses")continue;Require(project.ContainsKey(key),"Отсутствует журнал: "+key);var rows=project[key] as System.Collections.IEnumerable;Require(rows!=null&&!(rows is string),"Повреждён журнал: "+key);foreach(object row in rows){var fields=row as Dictionary<string,object>;Require(fields!=null,"Повреждена запись.");CheckFields(fields,typeof(Entry));}}
  }
  var db=serializer.Deserialize<Database>(json);if(legacy){db.format="stroyuchet-desktop-2";db.schemaVersion=2;db.appVersion="1.0";}
  Validate(db);return db;
 }
 static void CheckFields(Dictionary<string,object> fields,Type type){foreach(string key in fields.Keys)Require(type.GetField(key)!=null,"Неизвестное поле «"+key+"». Нужна совместимая версия программы; данные не изменены.");}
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
  Require(db!=null&&db.format=="stroyuchet-desktop-2"&&db.schemaVersion==2&&db.projects!=null&&db.projects.Count<=500,"Неверный формат или версия базы данных.");
  var ids=new HashSet<string>();
  foreach(var p in db.projects){
   Require(p!=null&&!String.IsNullOrWhiteSpace(p.id)&&ids.Add(p.id),"Повтор или отсутствие ID объекта.");
   Require(!String.IsNullOrWhiteSpace(p.name)&&Date(p.date),"Укажите название объекта и корректную дату договора.");
   Require(p.remainingCost>=0&&p.remainingCost<=1000000000000m&&Decimal.Round(p.remainingCost,2)==p.remainingCost,"Проверьте бюджет оставшихся затрат.");
   foreach(string k in Journals)Require(p.Rows(k)!=null&&p.Rows(k).Count<=20000,"Повреждён журнал: "+k);
   foreach(string k in Journals)foreach(var e in p.Rows(k)){
    Require(e!=null&&!String.IsNullOrWhiteSpace(e.id)&&ids.Add(e.id),"Повтор или отсутствие ID записи.");
    foreach(var field in typeof(Entry).GetFields().Where(f=>f.FieldType==typeof(string)))Require(field.GetValue(e)!=null&&((string)field.GetValue(e)).Length<=1500,"Пустое или слишком длинное поле записи: "+field.Name);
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
    if(k=="materials")Require(e.price>=0&&e.price<=1000000000&&Decimal.Round(e.price,2)==e.price&&e.delivery>=0&&e.delivery<=1000000000&&Decimal.Round(e.delivery,2)==e.delivery,"Проверьте закупочную цену и доставку.");
    if(k=="expenses")Require(!String.IsNullOrEmpty(e.date)&&e.amount>0&&e.amount<=1000000000&&Decimal.Round(e.amount,2)==e.amount&&new[]{"work","service","rental","other","tax"}.Contains(e.category),"Укажите дату, статью и положительную сумму расхода.");
    if(k=="money"&&e.flow=="out"){
     Require(new[]{"purchase","expense","transfer","unclassified"}.Contains(e.paymentKind),"Укажите назначение выплаты.");
     Require(e.paymentKind=="purchase"?(!String.IsNullOrEmpty(e.purchaseId)&&String.IsNullOrEmpty(e.expenseId)&&p.materials.Any(x=>x.id==e.purchaseId&&x.flow=="in"&&x.owner=="firm")):String.IsNullOrEmpty(e.purchaseId),"Выберите закупку для оплаты; связанную закупку нельзя удалить или превратить в списание.");
     Require(e.paymentKind=="expense"?(!String.IsNullOrEmpty(e.expenseId)&&String.IsNullOrEmpty(e.purchaseId)&&p.expenses.Any(x=>x.id==e.expenseId)):String.IsNullOrEmpty(e.expenseId),"Выберите расход для оплаты. Связанный расход нельзя удалить.");
    }
    if(k=="money"&&e.flow=="in")Require(String.IsNullOrEmpty(e.purchaseId)&&String.IsNullOrEmpty(e.expenseId),"Поступление от заказчика нельзя связать с закупкой или расходом.");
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
  if(File.Exists(path)){
   Parse(File.ReadAllText(path)); // Never overwrite an unreadable or newer database.
   Storage.DailySnapshot(path);
  }
  string tmp=path+".tmp";byte[] bytes=Encoding.UTF8.GetBytes(Json(db));
  using(var f=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
  if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
 }
}
}
