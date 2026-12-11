using System.Windows;
using System.Windows.Media;

namespace LumaLauncher;
public partial class MainWindow
{
 static readonly Geometry PlaySymbol=IconShape("M 2,1 L 12,7 L 2,13 Z");
 static readonly Geometry StopSymbol=IconShape("M 2,2 H 12 V 12 H 2 Z");
 static readonly Geometry DownloadSymbol=IconShape("M 5,0 H 9 V 7 H 13 L 7,13 L 1,7 H 5 Z");
 static Geometry IconShape(string path){var shape=Geometry.Parse(path);shape.Freeze();return shape;}
 readonly Dictionary<string,GameSession> gameSessions=new(StringComparer.OrdinalIgnoreCase);
 bool windowClosing;
 GameSession? shownSession;
 GameState? shownState;
 bool GameActive(LocalVersion v)=>gameSessions.TryGetValue(v.GameDir,out var session)&&session.Active;

 async void LaunchClick(object sender,RoutedEventArgs e)
 {
  var v=Selected;if(v==null){Show("download");return;}
  if(deletingVersions.Contains(v.GameDir)||deletingGameRoots.Count>0){Status("游戏文件正在删除，请等待操作完成。");return;}
  if(gameSessions.TryGetValue(v.GameDir,out var existing)&&existing.Active)
  {
   if(existing.State==GameState.Preparing){existing.Cancel();RefreshLaunchState();}
   else if(existing.State==GameState.Running){var close=existing.CloseAsync();RefreshLaunchState();await close;RefreshLaunchState();}
   return;
  }
  if(settings.UseMicrosoft&&Accounts.Load()==null)
  {
   try{if(!await LoginDialog())return;}catch(Exception ex){Error(ex);return;}
   v=Selected;if(v==null||deletingVersions.Contains(v.GameDir)||deletingGameRoots.Count>0)return;
  }
  if(settings.UseMicrosoft&&Accounts.Load()==null)
  {
   LaunchButton.IsEnabled=false;
   try{if(!await LoginDialog())return;}
   catch(Exception ex){Error(ex);return;}
   finally{RefreshLaunchState();}
   v=Selected;if(v==null)return;
  }
  if(!settings.UseMicrosoft&&!CommitOfflineName(true))return;
  // Snapshot preferences before the worker starts; later account/settings changes
  // apply to the next launch, rather than changing an in-flight launch.
  var snapshot=System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(settings))!;
  snapshot.GameRoot=v.Root;if(snapshot.GameWindowMode=="launcher"){var dpi=System.Windows.Media.VisualTreeHelper.GetDpi(this);snapshot.GameWindowWidth=(int)(ActualWidth*dpi.DpiScaleX);snapshot.GameWindowHeight=(int)(ActualHeight*dpi.DpiScaleY);}
  rootRegistrationRevision++;var session=new GameSession();gameSessions[v.GameDir]=session;RefreshLaunchState();
  await session.StartAsync(async progress=>
  {
   var account=snapshot.UseMicrosoft?await Accounts.Valid(snapshot.ClientId,progress.Cancellation.Token):null;
   progress.Cancellation.Token.ThrowIfCancellationRequested();
   return await mc.Launch(v,snapshot,account,progress);
  });
  if(windowClosing)return;
  RefreshLaunchState();Status(session.Message);
  if(session.State==GameState.Failed)
  {
   try{System.IO.Directory.CreateDirectory(Settings.Logs);System.IO.File.AppendAllText(System.IO.Path.Combine(Settings.Logs,"errors.log"),DateTime.Now+" Launch "+v.Id+" "+session.Message+"\n");}catch{}
  }
 }

 void RefreshLaunchState()
 {
  if(LaunchButton==null)return;
  var selected=Selected;
  var session=selected!=null&&gameSessions.TryGetValue(selected.GameDir,out var found)?found:null;
  var state=session?.State;
  if(session!=null&&(session!=shownSession||state!=shownState))Status(state==GameState.Preparing?"正在启动："+selected!.Id:session.Message);
  shownSession=session;shownState=state;
  bool preparing=state==GameState.Preparing,running=state==GameState.Running,closing=state==GameState.Closing;
  if(preparing||running||closing)LaunchButton.Background=Brush(preparing?"#F3CA70":"#EE777E");else LaunchButton.ClearValue(System.Windows.Controls.Control.BackgroundProperty);
  LaunchIcon.Data=preparing||running||closing?StopSymbol:selected==null?DownloadSymbol:PlaySymbol;
  LaunchLabel.Text=preparing?"取消启动":closing?"正在关闭…":running?(session!.CanForceClose?"强制关闭游戏":"关闭游戏"):selected==null?"下载游戏":"启动游戏";
  LaunchButton.ToolTip=preparing?"取消这次启动，保留已下载的游戏文件":running?session!.Message:selected==null?"打开版本下载":"启动当前选择的游戏版本";
  LaunchButton.IsEnabled=deletingGameRoots.Count==0&&!closing&&!(preparing&&session!.Progress.Cancellation.IsCancellationRequested)&&!(selected!=null&&deletingVersions.Contains(selected.GameDir));
  System.Windows.Automation.AutomationProperties.SetName(LaunchButton,LaunchLabel.Text);
  LaunchProgressPanel.Visibility=session==null?Visibility.Collapsed:Visibility.Visible;
  if(session==null)return;
  LaunchProgressTitle.Text=preparing?"正在启动游戏":running?"游戏运行中":closing?"正在关闭游戏":state==GameState.Cancelled?"启动已取消":state==GameState.Failed?"启动未完成":"游戏已退出";
  LaunchProgressDetail.Text=preparing?session.Progress.Detail:session.Message;
  LaunchProgressDetail.ToolTip=LaunchProgressDetail.Text;
  var waiting=preparing&&(session.Progress.Percent<=0||session.Progress.Detail.StartsWith("等待游戏窗口")||session.Progress.Detail.StartsWith("游戏仍在加载"));
  LaunchProgressBar.IsIndeterminate=waiting;
  LaunchProgressBar.Value=preparing?Math.Clamp(session.Progress.Percent*.9,0,90):running||closing?100:0;
  LaunchProgressBar.Foreground=Brush(preparing?"#F3CA70":state==GameState.Failed?"#EE777E":"#8CE8C2");
 }
}

