using System;
using System.Collections.Generic;
using System.Linq;

namespace Stroyuchet {
public class StockValue {
 public string Name,Unit,Owner;
 public decimal Received,Used,Quantity,Value;
 public bool Known=true;
}
public class FinancialResult {
 public decimal Contract,Cash,Expenses,Purchases,Consumed,Stock,Payable,Advances;
 public decimal? Forecast,CostToDate;
 public List<string> Issues=new List<string>();
 public List<StockValue> Balances=new List<StockValue>();
}
public static class Finance {
 class Lot {public decimal Qty,Cost;public bool Known;}
 public static decimal PurchaseTotal(Entry e){return Data.Total(e)+e.delivery;}
 public static decimal Paid(Project p,string id,bool purchase){return p.money.Where(e=>e.flow=="out"&&(purchase?e.purchaseId==id&&e.paymentKind=="purchase":e.expenseId==id&&e.paymentKind=="expense")).Sum(e=>e.amount);}
 public static FinancialResult Calculate(Project p){
  var r=new FinancialResult{Contract=Data.Plan(p)+Data.Extra(p),Cash=Data.Received(p)-Data.Spent(p),Expenses=p.expenses.Sum(e=>e.amount)};
  bool allCosts=true,usedKnown=true;
  foreach(var group in p.materials.GroupBy(Data.StockKey)){
   var first=group.First();var balance=new StockValue{Name=first.name,Unit=first.unit,Owner=first.owner};var lots=new Queue<Lot>();
   // Stable ordering: rows on the same day follow their recorded order.
   foreach(var e in group.OrderBy(x=>x.date)){
    if(e.flow=="in"){
     bool known=e.owner=="client"||e.costKnown;decimal cost=e.owner=="client"?0:PurchaseTotal(e);
     lots.Enqueue(new Lot{Qty=e.qty,Cost=cost,Known=known});balance.Received+=e.qty;
     if(e.owner=="firm"){
      if(!known){allCosts=false;r.Issues.Add("Не указана себестоимость закупки: "+e.name+" ("+e.date+")");}
      else {r.Purchases+=cost;decimal due=cost-Paid(p,e.id,true);r.Payable+=Math.Max(0,due);r.Advances+=Math.Max(0,-due);}
     }
    }else{
     decimal left=e.qty;balance.Used+=left;
     while(left>0){Data.Require(lots.Count>0,"Недостаточно материала: "+e.name);var lot=lots.Peek();decimal take=Math.Min(left,lot.Qty);decimal cost=take==lot.Qty?lot.Cost:Math.Round(lot.Cost*take/lot.Qty,2,MidpointRounding.AwayFromZero);
      if(!lot.Known)usedKnown=false;else r.Consumed+=cost;
      lot.Cost-=cost;lot.Qty-=take;left-=take;if(lot.Qty==0)lots.Dequeue();
     }
    }
   }
   balance.Quantity=balance.Received-balance.Used;balance.Value=lots.Sum(x=>x.Cost);balance.Known=lots.All(x=>x.Known);r.Stock+=balance.Value;r.Balances.Add(balance);
  }
  foreach(var e in p.expenses){decimal due=e.amount-Paid(p,e.id,false);r.Payable+=Math.Max(0,due);r.Advances+=Math.Max(0,-due);}
  int unclear=p.money.Count(e=>e.flow=="out"&&e.paymentKind=="unclassified");if(unclear>0)r.Issues.Add("Не распределены выплаты: "+unclear+". Свяжите их с закупкой, расходом или отметьте как вывод средств.");
  if(!p.budgetConfirmed)r.Issues.Add("Не подтверждён бюджет оставшихся затрат в карточке объекта.");
  if(usedKnown&&unclear==0)r.CostToDate=r.Consumed+r.Expenses;
  if(allCosts&&unclear==0&&p.budgetConfirmed)r.Forecast=r.Contract-r.Purchases-r.Expenses-p.remainingCost;
  return r;
 }
}
}
