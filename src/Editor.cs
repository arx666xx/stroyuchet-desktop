using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Stroyuchet {
public class Choice {
 public string Key {get;set;} public string Label {get;set;}
 public Choice(string k,string l){Key=k;Label=l;}
 public override string ToString(){return Label;}
}
public class Editor:Form {
 readonly object item;readonly string kind;readonly TableLayoutPanel fields;readonly Dictionary<string,Control> inputs=new Dictionary<string,Control>();
 public Action Commit;
 public Editor(object value,string kind,Project project){
  item=value;this.kind=kind;Text=(kind=="project"?"Карточка объекта":MainWindow.Titles[kind])+" • Редактирование";
  Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterParent;Size=new Size(660,660);MinimumSize=new Size(540,480);BackColor=Color.White;MinimizeBox=false;MaximizeBox=false;
  var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(20)};
  fields=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2};fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,190));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));scroll.Controls.Add(fields);Controls.Add(scroll);
  var footer=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=58,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(10),BackColor=Color.FromArgb(245,245,242)};
  var save=new Button{Text="Записать и закрыть",AutoSize=true,Height=32,BackColor=MainWindow.Yellow,FlatStyle=FlatStyle.Flat};save.Click+=(s,e)=>Save();footer.Controls.Add(save);
  var cancel=new Button{Text="Отмена",AutoSize=true,Height=32,DialogResult=DialogResult.Cancel};footer.Controls.Add(cancel);Controls.Add(footer);CancelButton=cancel;
  AddText("name",kind=="project"?"Название объекта *":"Наименование *");
  if(kind=="project") {AddText("address","Адрес");AddText("customer","Заказчик");AddText("contractor","Подрядчик");AddText("number","Номер договора");AddDate("date","Дата договора",false);AddNumber("remainingCost","Осталось затрат, ₽",2);((NumericUpDown)inputs["remainingCost"]).Maximum=1000000000000m;AddBool("budgetConfirmed","Бюджет остатка проверен");Hint("Укажите будущие закупки, работы, услуги и налоги, ещё НЕ записанные в учёте. Уже закупленные материалы повторно не включайте. Ноль допустим, если все затраты внесены.");}
  else {
   if(kind=="estimate"||kind=="extras"){
    AddChoice("category","Вид позиции",new[]{"work|Работа","material|Материал","service|Услуга","rental|Аренда / техника","other|Прочее"});
    AddText("unit","Единица измерения *");AddNumber("qty","Количество *",3);AddNumber("price","Цена, ₽",2);
   }
   if(kind=="stages"){
    AddText("actor","Ответственный");AddDate("deadline","Плановый срок",false);AddDate("done","Выполнено",false);AddDate("accepted","Принято",false);AddDate("paydate","Оплата по графику",false);AddNumber("payplan","Сумма по графику, ₽",2);
   }
   if(kind=="materials"||kind=="purchases"){
    if(kind=="materials"){AddChoice("owner","Владелец материала",new[]{"firm|Фирма","client|Заказчик"});AddChoice("flow","Операция",new[]{"in|Поступление","use|Использование"});}AddText("unit","Единица измерения *");AddNumber("qty","Количество *",3);AddDate("date","Дата движения *",true);AddText("supplier","Поставщик");AddText("document","Номер документа");AddNumber("price","Закупочная цена, ₽",2);AddNumber("delivery","Доставка / доп. затраты, ₽",2);AddBool("costKnown","Себестоимость подтверждена");Hint("Цена и доставка относятся только к поступлению материалов фирмы. Включайте все затраты на закупку, в том числе невозмещаемые налоги. Доставка включена в стоимость закупки: не добавляйте её ещё раз в расходы. Для списания стоимость рассчитывается по FIFO.");
   }
   if(kind=="expenses"){AddChoice("category","Статья затрат",new[]{"work|Оплата работ","service|Услуги","rental|Аренда / техника","tax|Налоги","other|Прочие затраты"});AddNumber("amount","Начислено, ₽ *",2);AddDate("date","Дата расхода *",true);AddText("supplier","Исполнитель / получатель");AddText("document","Документ");Hint("Запишите стоимость работ или услуг независимо от оплаты. Фактический платёж внесите отдельно и свяжите с этим расходом. Материалы оформляйте через «Закупки».");}
   if(kind=="money") {AddChoice("flow","Вид платежа",new[]{"in|От заказчика","out|Оплачено фирмой"});AddNumber("amount","Сумма, ₽ *",2);AddDate("date","Дата платежа *",true);AddChoice("paymentKind","Назначение выплаты",new[]{"unclassified|Требует распределения","purchase|Оплата закупки","expense|Оплата расхода","transfer|Вывод средств (не затраты)"});var purchases=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};purchases.Items.Add(new Choice("","Не выбрано"));foreach(var v in project.materials.Where(x=>x.owner=="firm"&&x.flow=="in"))purchases.Items.Add(new Choice(v.id,v.date+" • "+v.name+" • "+v.document));BindChoice("purchaseId","Закупка",purchases);var expenses=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};expenses.Items.Add(new Choice("","Не выбрано"));foreach(var v in project.expenses)expenses.Items.Add(new Choice(v.id,v.date+" • "+v.name+" • "+v.amount.ToString("N2")));BindChoice("expenseId","Расход",expenses);Hint("Для выплат выберите закупку или расход. Оплата не добавляет себестоимость повторно. Частичную оплату и аванс можно записать несколькими платежами. Для поступлений от заказчика эти связи не применяются.");}
   if(kind=="estimate"||kind=="money"){
    var cb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};cb.Items.Add(new Choice("","Без привязки"));foreach(var st in project.stages)cb.Items.Add(new Choice(st.id,st.name));BindChoice("stage","Этап",cb);
   }
   if(kind=="extras") {AddChoice("state","Статус",new[]{"pending|На согласовании","approved|Согласовано","rejected|Отклонено"});AddDate("date","Дата предложения *",true);AddDate("approved","Дата согласования",false);AddDate("extend","Новый срок",false);}
   AddText("note","Комментарий",true);
  }
 }
 void Hint(string text){var l=new Label{Text=text,AutoSize=true,MaximumSize=new Size(560,0),ForeColor=Color.DimGray,Margin=new Padding(0,8,0,12)};int row=fields.RowCount++;fields.Controls.Add(l,0,row);fields.SetColumnSpan(l,2);}
 void AddBool(string key,string title){Add(key,title,new CheckBox{Checked=(bool)Value(key),Height=28,AccessibleName=title});}
 object Value(string key){return item.GetType().GetField(key).GetValue(item);}
 void Add(string key,string title,Control control){int row=fields.RowCount++;fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));fields.Controls.Add(new Label{Text=title,AutoSize=true,Margin=new Padding(0,10,8,8)},0,row);control.Dock=DockStyle.Top;control.Margin=new Padding(0,5,0,7);fields.Controls.Add(control,1,row);inputs[key]=control;}
 void AddText(string key,string title,bool multi=false){Add(key,title,new TextBox{Text=(string)Value(key),Multiline=multi,Height=multi?72:28,MaxLength=multi?1500:300});}
 void AddNumber(string key,string title,int places){Add(key,title,new NumericUpDown{DecimalPlaces=places,Maximum=1000000000,ThousandsSeparator=true,Value=(decimal)Value(key)});}
 void AddDate(string key,string title,bool required){string raw=(string)Value(key);DateTime d;bool present=DateTime.TryParse(raw,out d);Add(key,title,new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",ShowCheckBox=!required,Value=present?d:DateTime.Today,Checked=required||present});}
 void AddChoice(string key,string title,string[] items){var cb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};foreach(var str in items){var a=str.Split('|');cb.Items.Add(new Choice(a[0],a[1]));}BindChoice(key,title,cb);}
 void BindChoice(string key,string title,ComboBox cb){cb.SelectedIndex=0;foreach(Choice c in cb.Items)if(c.Key==(string)Value(key))cb.SelectedItem=c;Add(key,title,cb);}
 void Save(){try{foreach(var pair in inputs){object val;var c=pair.Value;if(c is CheckBox)val=((CheckBox)c).Checked;else if(c is NumericUpDown)val=((NumericUpDown)c).Value;else if(c is DateTimePicker){var d=(DateTimePicker)c;val=d.Checked?d.Value.ToString("yyyy-MM-dd"):"";}else if(c is ComboBox)val=((Choice)((ComboBox)c).SelectedItem).Key;else val=c.Text.Trim();item.GetType().GetField(pair.Key).SetValue(item,val);}if(kind=="money"){var row=(Entry)item;if(row.flow=="in"){row.paymentKind="unclassified";row.purchaseId="";row.expenseId="";}else{if(row.paymentKind!="purchase")row.purchaseId="";if(row.paymentKind!="expense")row.expenseId="";}}Commit();DialogResult=DialogResult.OK;Close();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Не удалось записать",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
}
}
