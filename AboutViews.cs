using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LumaLauncher;
public partial class MainWindow
{
 void AboutPage()
 {
  Heading("关于","");
  var mark=VersionIcons.Create("launcher",63);
  var title=Text("KCL",27);title.FontWeight=FontWeights.Bold;
  var logoRow=Row(mark,Column(title,Text("v"+Updates.CurrentVersion+" · Windows x64",12,Muted)));
  logoRow.Margin=new(0);
  PageContent.Children.Add(Card(Column(logoRow,Row(Button("检查更新",()=>Show("updates")),Button("查看版本记录",()=>Show("updates"))))));
  var image=new BitmapImage(new Uri("pack://application:,,,/KCL;component/Assets/creator_kk.png"));image.Freeze();
  var avatar=new Border{Width=54,Height=54,CornerRadius=new(18),Background=new ImageBrush(image){Stretch=Stretch.UniformToFill}};
  PageContent.Children.Add(Card(Row(avatar,Column(Text("KK",17),Text("制作",12,Muted)),Button("个人主页 ↗",()=>Open("http://8.137.216.136:10000")))));
  PageContent.Children.Add(Card(Column(Text("界面参考",14),Text("布局参考 PCL2（龙腾猫跃）。KCL 使用独立实现的界面和图标。",12,Muted),Row(Button("PCL 项目 ↗",()=>Open("https://github.com/Meloong-Git/PCL"))))));
 }
}
