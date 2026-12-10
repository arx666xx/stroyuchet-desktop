using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace Stroyuchet {
public class SoftButton:Button {
 bool hover;
 public SoftButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 protected override void OnMouseEnter(System.EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(System.EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaint(PaintEventArgs e){
  e.Graphics.Clear(Parent==null?SystemColors.Control:Parent.BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  var rect=new Rectangle(1,1,Width-3,Height-3);int d=12;using(var shape=new GraphicsPath()){
   shape.AddArc(rect.Left,rect.Top,d,d,180,90);shape.AddArc(rect.Right-d,rect.Top,d,d,270,90);shape.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90);shape.AddArc(rect.Left,rect.Bottom-d,d,d,90,90);shape.CloseFigure();
   using(var fill=new SolidBrush(hover?ControlPaint.Light(BackColor,.18f):BackColor))e.Graphics.FillPath(fill,shape);
   using(var pen=new Pen(Focused?Color.FromArgb(198,151,35):Color.FromArgb(185,189,198),Focused?2:1))e.Graphics.DrawPath(pen,shape);
  }
  TextRenderer.DrawText(e.Graphics,Text,Font,rect,Enabled?ForeColor:SystemColors.GrayText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
 }
}
}
