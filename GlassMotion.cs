using System.Windows;
using System.Windows.Media.Animation;

namespace LumaLauncher;

internal static class GlassMotion
{
 internal static bool Enabled=>SmoothScroll.AnimationsEnabled&&SystemParameters.ClientAreaAnimation;
 static readonly IEasingFunction Ease=new QuinticEase{EasingMode=EasingMode.EaseOut};
 internal static DoubleAnimation From(double from,double to,int duration)=>
  new(from,to,TimeSpan.FromMilliseconds(duration)){EasingFunction=Ease,FillBehavior=FillBehavior.Stop};

 internal static void To(Animatable target,DependencyProperty property,double to,int duration)
 {
  var from=(double)target.GetValue(property);
  target.BeginAnimation(property,null);
  target.SetValue(property,to);
  if(duration>0&&Math.Abs(from-to)>.001)target.BeginAnimation(property,From(from,to,duration));
 }

 internal static void To(Animatable target,DependencyProperty property,Point to,int duration)
 {
  var from=(Point)target.GetValue(property);
  target.BeginAnimation(property,null);
  target.SetValue(property,to);
  if(duration>0&&from!=to)
   target.BeginAnimation(property,new PointAnimation(from,to,TimeSpan.FromMilliseconds(duration)){EasingFunction=Ease,FillBehavior=FillBehavior.Stop});
 }
}

