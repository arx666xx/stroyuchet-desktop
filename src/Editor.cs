using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Stroyuchet {
public class Choice {
 public string Key,Label;
 public Choice(string k,string l){Key=k;Label=l;}
 public override string ToString(){return Label;}
}
public class Editor:Form {
 readonly object item;readonly TableLayoutPanel fields;readonly Dictionary<string,Control> inputs=new Dictionary<string,Control>();
 public Action Commit;
 public Editor(object value,string kind,Project project){
  item=value;Text=(kind=="project"?"Карточка объекта":MainWindow.Titles[kind])+" • Редактирование";
  Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterParent;Size=new Size(660,660);MinimumSize=new Size(540,480);BackColor=Color.White;MinimizeBox=false;MaximizeBox=false;
  var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(20)};
  fields=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2};fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,190));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));scroll.Controls.Add(fields);Controls.Add(scroll);
  var footer=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=58,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(10),BackColor=Color.FromArgb(245,245,242)};
  var save=new Button{Text="Записать и закрыть",AutoSize=true,Height=32,BackColor=MainWindow.Yellow,FlatStyle=FlatStyle.Flat};save.Click+=(s,e)=>Save();footer.Controls.Add(save);
  var cancel=new Button{Text="Отмена",AutoSize=true,Height=32,DialogResult=DialogResult.Cancel};footer.Controls.Add(cancel);Controls.Add(footer);CancelButton=cancel;
  AddText("name",kind=="project"?"Название объекта *":"Наименование *");
  if(kind=="project") {AddText("address","Адрес");AddText("customer","Заказчик");AddText("contractor","Подрядчик");AddText("number","Номер договора");AddDate("date","Дата договора",false);}
  else {
   if(kind=="estimate"||kind=="extras"){
    AddChoice("category","Вид позиции",new[]{"work|Работа","material|Материал","service|Услуга","rental|Аренда / техника","other|Прочее"});
    AddText("unit","Единица измерения *");AddNumber("qty","Количество *",3);AddNumber("price","Цена, ₽",2);
   }
   if(kind=="stages"){
    AddText("actor","Ответственный");AddDate("deadline","Плановый срок",false);AddDate("done","Выполнено",false);AddDate("accepted","Принято",false);AddDate("paydate","Оплата по графику",false);AddNumber("payplan","Сумма по графику, ₽",2);
   }
   if(kind=="materials"){
    AddChoice("owner","Владелец материала",new[]{"firm|Фирма","client|Заказчик"});AddChoice("flow","Операция",new[]{"in|Поступление","use|Использование"});AddText("unit","Единица измерения *");AddNumber("qty","Количество *",3);AddDate("date","Дата движения *",true);
   }
   if(kind=="money") {AddChoice("flow","Вид платежа",new[]{"in|От заказчика","out|Оплачено фирмой"});AddNumber("amount","Сумма, ₽ *",2);AddDate("date","Дата платежа *",true);}
   if(kind=="estimate"||kind=="money"){
    var cb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};cb.Items.Add(new Choice("","Без привязки"));foreach(var st in project.stages)cb.Items.Add(new Choice(st.id,st.name));BindChoice("stage","Этап",cb);
   }
   if(kind=="extras") {AddChoice("state","Статус",new[]{"pending|На согласовании","approved|Согласовано","rejected|Отклонено"});AddDate("date","Дата предложения *",true);AddDate("approved","Дата согласования",false);AddDate("extend","Новый срок",false);}
   AddText("note","Комментарий",true);
  }
 }
 object Value(string key){return item.GetType().GetField(key).GetValue(item);}
 void Add(string key,string title,Control control){int row=fields.RowCount++;fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));fields.Controls.Add(new Label{Text=title,AutoSize=true,Margin=new Padding(0,10,8,8)},0,row);control.Dock=DockStyle.Top;control.Margin=new Padding(0,5,0,7);fields.Controls.Add(control,1,row);inputs[key]=control;}
 void AddText(string key,string title,bool multi=false){Add(key,title,new TextBox{Text=(string)Value(key),Multiline=multi,Height=multi?72:28,MaxLength=multi?1500:300});}
 void AddNumber(string key,string title,int places){Add(key,title,new NumericUpDown{DecimalPlaces=places,Maximum=1000000000,ThousandsSeparator=true,Value=(decimal)Value(key)});}
 void AddDate(string key,string title,bool required){string raw=(string)Value(key);DateTime d;bool present=DateTime.TryParse(raw,out d);Add(key,title,new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",ShowCheckBox=!required,Value=present?d:DateTime.Today,Checked=required||present});}
 void AddChoice(string key,string title,string[] items){var cb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};foreach(var str in items){var a=str.Split('|');cb.Items.Add(new Choice(a[0],a[1]));}BindChoice(key,title,cb);}
 void BindChoice(string key,string title,ComboBox cb){cb.SelectedIndex=0;foreach(Choice c in cb.Items)if(c.Key==(string)Value(key))cb.SelectedItem=c;Add(key,title,cb);}
 void Save(){try{foreach(var pair in inputs){object val;var c=pair.Value;if(c is NumericUpDown)val=((NumericUpDown)c).Value;else if(c is DateTimePicker){var d=(DateTimePicker)c;val=d.Checked?d.Value.ToString("yyyy-MM-dd"):"";}else if(c is ComboBox)val=((Choice)((ComboBox)c).SelectedItem).Key;else val=c.Text.Trim();item.GetType().GetField(pair.Key).SetValue(item,val);}Commit();DialogResult=DialogResult.OK;Close();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Не удалось записать",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
}
}
