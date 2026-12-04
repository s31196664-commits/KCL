using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LumaLauncher;
public static class ButtonMotion
{
 public static readonly DependencyProperty EnabledProperty=DependencyProperty.RegisterAttached("Enabled",typeof(bool),typeof(ButtonMotion),new PropertyMetadata(false,Changed));
 public static bool GetEnabled(DependencyObject o)=>(bool)o.GetValue(EnabledProperty);
 public static void SetEnabled(DependencyObject o,bool value)=>o.SetValue(EnabledProperty,value);
 static void Changed(DependencyObject o,DependencyPropertyChangedEventArgs e)
 {
  if(o is not Button button||e.NewValue is not true)return;
  ScaleTransform? scale=null;TranslateTransform? offset=null;
  void Ready()
  {
   if(scale!=null||!button.RenderTransform.Value.IsIdentity)return;
   scale=new ScaleTransform();offset=new TranslateTransform();var group=new TransformGroup();group.Children.Add(scale);group.Children.Add(offset);button.RenderTransform=group;button.RenderTransformOrigin=new(.5,.5);
  }
  void Move(double amount,double lift,int duration)
  {
   Ready();if(scale==null||offset==null)return;
   bool animate=GlassMotion.Enabled&&duration>0;
   GlassMotion.To(scale,ScaleTransform.ScaleXProperty,animate?amount:1,animate?duration:0);
   GlassMotion.To(scale,ScaleTransform.ScaleYProperty,animate?amount:1,animate?duration:0);
   GlassMotion.To(offset,TranslateTransform.YProperty,animate?lift:0,animate?duration:0);
  }
  button.Loaded+=(_,_)=>Ready();button.MouseEnter+=(_,_)=>Move(1.014,-1.4,220);button.MouseLeave+=(_,_)=>Move(1,0,260);
  button.PreviewMouseLeftButtonDown+=(_,_)=>Move(.972,.8,105);button.PreviewMouseLeftButtonUp+=(_,_)=>Move(button.IsMouseOver?1.014:1,button.IsMouseOver?-1.4:0,240);
  button.IsEnabledChanged+=(_,_)=>{if(!button.IsEnabled)Move(1,0,0);};
  button.Unloaded+=(_,_)=>Move(1,0,0);
 }
}
