using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace LumaLauncher;

internal static class LauncherArt
{
 static ImageSource? mark, landscape;
 internal static ImageSource Mark()
 {
  if(mark!=null)return mark;
  var image=new BitmapImage(new Uri("pack://application:,,,/KCL;component/Assets/kcl-mark.png"));
  image.Freeze();return mark=image;
 }
 internal static ImageSource Landscape()=>landscape??=BuildLandscape();
 static DrawingImage BuildLandscape()
 {
  var drawing=new DrawingGroup();
  using(var dc=drawing.Open())
  {
   dc.PushClip(new RectangleGeometry(new Rect(0,0,760,270)));
   dc.DrawRectangle(new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#337178"),(Color)ColorConverter.ConvertFromString("#172D3D"),90),null,new Rect(0,0,760,270));
   Circle(dc,636,57,37,"#CBD8AC");Circle(dc,636,57,31,"#DCE5BE");
   Poly(dc,"#547D79",new(0,160),new(108,99),new(173,139),new(238,89),new(325,146),new(389,112),new(473,151),new(553,104),new(592,126),new(671,87),new(760,142),new(760,270),new(0,270));
   Poly(dc,"#356065",new(0,163),new(82,140),new(130,163),new(226,113),new(284,140),new(331,133),new(391,166),new(470,128),new(519,154),new(584,120),new(620,151),new(689,118),new(760,160),new(760,270),new(0,270));
   Poly(dc,"#244956",new(0,198),new(69,179),new(160,202),new(258,155),new(330,170),new(386,150),new(437,180),new(561,145),new(655,159),new(713,145),new(760,165),new(760,270),new(0,270));
   for(int k=0;k<8;k++)
   {
    var y=169+k*k*2.0; if(y>270)break;
    var pat=new Pen(Brush(k%2==0?"#4F6E8A86":"#255E9D9D"),1);
    dc.DrawLine(pat,new(250+(k*27)%76,y),new(430+(k*41)%102,y));
    dc.DrawLine(pat,new(547+(k*31)%45,y+3),new(723+(k*14)%58,y+3));
   }
   for(int row=0;row<5;row++)
    for(int col=0;col<12;col++)
    {
     if((col*41+row*11)%7>1)continue;
     var x=440+col*26.0;var y=22+row*11.0;
     dc.DrawRectangle(Brush("#52C8E1CE"),null,new Rect(x,y,2,2));
    }
   var cells=new (int x,int z,int level)[]
   {
    (1,0,1),(2,0,1),(3,0,1),(0,1,1),(1,1,2),(2,1,3),(3,1,3),(4,1,2),(5,1,1),
    (0,2,2),(1,2,2),(2,2,3),(3,2,3),(4,2,2),(5,2,2),(6,2,1),
    (0,3,1),(1,3,2),(2,3,2),(3,3,2),(4,3,2),(5,3,1),(6,3,1),
    (1,4,1),(2,4,1),(3,4,1),(4,4,1),(5,4,1),(2,5,1),(3,5,1),(4,5,1),
    (3,6,0),(4,6,0),(5,6,0)
   };
   dc.DrawEllipse(Brush("#3712212C"),null,new(528,202),132,22);
   foreach(var c in cells.OrderBy(c=>c.x+c.z).ThenBy(c=>c.z))
   {
    double x=c.x,z=c.z;
    var tops=new[]{"#89AF83","#84A981","#9ABB8C","#AAC699","#7BA481"};
    var top=c.level==0?"#5D8D87":tops[(c.x*7+c.z*3)%tops.Length];
    var y=c.level*11.0+3;
    Box(dc,x,z,y-25,y,"#54746B","#46615D",top);
    Box(dc,x,z,y-7,y,"#6F956F","#55775D",top);
    if(c is {x:2,z:1} or {x:4,z:2} or {x:1,z:3})
    {
     var h=c.x==2?30:20;const double a=.32,b=.61;
     BoxBounds(dc,x+.45,z+.45,x+.54,z+.54,y,y+h,"#6E6E4E","#40574C","#9DA67B");
     BoxBounds(dc,x+a,z+a,x+b,z+b,y+h-14,y+h-7,"#548765","#35655C","#7FA479");
     BoxBounds(dc,x+.23,z+.23,x+.72,z+.72,y+h-7,y+h,"#659A75","#40715F","#A4C492");
     BoxBounds(dc,x+.34,z+.34,x+.63,z+.63,y+h,y+h+11,"#7AAA7D","#59886D","#B8CC99");
    }
   }
   dc.Pop();
  }
  drawing.Freeze();var result=new DrawingImage(drawing);result.Freeze();return result;
 }
 static Point Iso(double x,double z,double y)=>new(506+(x-z)*20.5,123+(x+z)*7.0-y*1.11);
 static void Box(DrawingContext dc,double x,double z,double lo,double hi,string left,string right,string top)=>BoxBounds(dc,x,z,x+1,z+1,lo,hi,left,right,top);
 static void BoxBounds(DrawingContext dc,double x,double z,double X,double Z,double lo,double hi,string left,string right,string top)
 {
  Poly(dc,left,Iso(x,Z,hi),Iso(X,Z,hi),Iso(X,Z,lo),Iso(x,Z,lo));
  Poly(dc,right,Iso(X,z,hi),Iso(X,Z,hi),Iso(X,Z,lo),Iso(X,z,lo));
  Poly(dc,top,Iso(x,z,hi),Iso(X,z,hi),Iso(X,Z,hi),Iso(x,Z,hi));
 }
 static Brush Brush(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
 static void Circle(DrawingContext dc,double x,double y,double r,string color)=>dc.DrawEllipse(Brush(color),null,new(x,y),r,r);
 static void Poly(DrawingContext dc,string color,params Point[] p)
 {
  var g=new StreamGeometry();using(var stream=g.Open()){stream.BeginFigure(p[0],true,true);stream.PolyLineTo(p.Skip(1).ToArray(),true,false);}
  dc.DrawGeometry(Brush(color),null,g);
 }
}

public partial class MainWindow
{
 bool Animate=>settings.Animations&&SystemParameters.ClientAreaAnimation;
 void WindowSizeChanged(object sender,SizeChangedEventArgs e)
 {
  double radius=WindowState==WindowState.Maximized?0:16;
  WindowSurface.CornerRadius=new(radius);
  WindowSurface.Clip=new RectangleGeometry(new Rect(new Point(),e.NewSize),radius,radius);
 }
 void HeroSizeChanged(object sender,SizeChangedEventArgs e)=>
  HeroPanel.Clip=new RectangleGeometry(new Rect(new Point(),e.NewSize),20,20);

 void Ambient()
 {
  if(HeroShine.IsFrozen)return;
  HeroShine.BeginAnimation(RadialGradientBrush.CenterProperty,null);
  HeroShine.BeginAnimation(RadialGradientBrush.GradientOriginProperty,null);
  if(!Animate){HeroShine.Center=HeroShine.GradientOrigin=new(.56,-.2);GlassMotion.To(LandscapeOffset,TranslateTransform.XProperty,0,0);GlassMotion.To(LandscapeOffset,TranslateTransform.YProperty,0,0);}
 }
 void HeroPointerMoved(object sender,MouseEventArgs e)
 {
  if(!Animate||HeroShine.IsFrozen||HeroPanel.ActualWidth<=0||HeroPanel.ActualHeight<=0)return;
  var p=e.GetPosition(HeroPanel);
  var nx=Math.Clamp(p.X/HeroPanel.ActualWidth,0,1);var ny=Math.Clamp(p.Y/HeroPanel.ActualHeight,0,1);
  MoveShine(new(nx,.01+ny*.84),220);
  GlassMotion.To(LandscapeOffset,TranslateTransform.XProperty,(.5-nx)*10,270);
  GlassMotion.To(LandscapeOffset,TranslateTransform.YProperty,(.5-ny)*5,270);
 }
 void HeroPointerLeft(object sender,MouseEventArgs e)
 {
  if(!Animate)return;
  MoveShine(new(.56,-.2),375);
  GlassMotion.To(LandscapeOffset,TranslateTransform.XProperty,0,410);
  GlassMotion.To(LandscapeOffset,TranslateTransform.YProperty,0,410);
 }
 void MoveShine(Point point,int duration)
 {
  if(HeroShine.IsFrozen)return;
  GlassMotion.To(HeroShine,RadialGradientBrush.CenterProperty,point,duration);
  GlassMotion.To(HeroShine,RadialGradientBrush.GradientOriginProperty,point,duration);
 }
}
