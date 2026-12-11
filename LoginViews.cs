using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace LumaLauncher;

public partial class MainWindow
{
 async Task<bool> LoginDialog()
 {
  bool deviceMode=false;
  while(true)
  {
   var client=MicrosoftOAuth.ClientId(settings.ClientId);
   if(client=="")
   {
    if(!ConfigureLoginClient())return false;
    continue;
   }
   using var expiry=new CancellationTokenSource(deviceMode?TimeSpan.FromMinutes(16):TimeSpan.FromMinutes(7));
   var dialog=NewLoginWindow("登录 Microsoft");
   var title=Text(deviceMode?"设备码登录":"Microsoft 正版登录",24);
   var description=Text(deviceMode?"正在向 Microsoft 请求登录代码…":"正在打开 Microsoft 登录…",13,Muted);
   description.Margin=new(0,9,0,14);
   var code=Text("",28,Mint);code.Margin=new(0,0,0,10);code.Visibility=Visibility.Collapsed;
   var progress=new ProgressBar{IsIndeterminate=true,Height=4,Margin=new(0,0,0,14)};
   Uri? page=null;string activeCode="";bool switchMode=false,retryRequested=false;
   var copy=Button("复制代码",()=>{Clipboard.SetText(activeCode);description.Text="代码已复制，请粘贴到 Microsoft 网页。";});
   copy.Visibility=Visibility.Collapsed;
   var browser=Button("打开 Microsoft",()=>{if(page!=null)Open(page.AbsoluteUri);},true);browser.IsEnabled=false;
   var alternate=Button(deviceMode?"改用浏览器":"改用设备码",()=>{switchMode=true;dialog.Close();});
   var retry=Button("重试",()=>{retryRequested=true;dialog.Close();},true);retry.Visibility=Visibility.Collapsed;
   dialog.Content=new Border{Padding=new(25),Child=Column(title,description,code,progress,Row(browser,copy,alternate,retry,Button("关闭",()=>dialog.Close())))};
   dialog.Closed+=(_,_)=>expiry.Cancel();
   Task<Account?>? worker=null;
   dialog.Loaded+=(_,_)=>worker=Run();

   void Present(Uri target,string hint)
   {
    if(!dialog.IsVisible)return;
    page=target;browser.IsEnabled=true;description.Text=hint;
    try{Open(target.AbsoluteUri);}catch{description.Text=hint+" 浏览器未自动打开，可以手动打开。";}
   }
   void Checking()
   {
    if(!dialog.IsVisible)return;
    description.Text="正在验证 Minecraft Java 档案…";
    code.Visibility=copy.Visibility=Visibility.Collapsed;browser.IsEnabled=false;
   }
   async Task<Account?> Run()
   {
    try
    {
     var account=deviceMode
      ?await Accounts.LoginWithDeviceCode(client,(value,uri)=>{
        if(!dialog.IsVisible)return;
        activeCode=value;code.Text=value;code.Visibility=copy.Visibility=Visibility.Visible;
        Present(uri,"在 Microsoft 网页中输入下面的代码。");
       },Checking,expiry.Token)
      :await Accounts.LoginInBrowser(client,uri=>Present(uri,"请在系统浏览器中登录并授权，完成后返回 KCL。"),Checking,expiry.Token);
     if(dialog.IsVisible)dialog.Close();
     return account;
    }
    catch(OperationCanceledException){Fail("本次登录已超时，可以重新登录。");}
    catch(HttpRequestException){Fail("连接 Microsoft 或 Minecraft 服务失败，请检查网络后重试。");}
    catch(JsonException){Fail("登录服务返回了异常响应，请重试。");}
    catch(IOException ex){Fail(ex.Message);}
    catch(Exception){Fail("本次登录未完成，请重试。");}
    return null;
   }
   void Fail(string message)
   {
    if(!dialog.IsVisible)return;
    description.Text=message;progress.Visibility=code.Visibility=copy.Visibility=browser.Visibility=Visibility.Collapsed;
    retry.Visibility=Visibility.Visible;
   }
   dialog.ShowDialog();
   if(worker!=null&&await worker is Account account)
   {
    settings.UseMicrosoft=true;settings.Save();avatarKey="";
    RefreshVersions();Status("已登录："+account.Name);return true;
   }
   if(switchMode){deviceMode=!deviceMode;continue;}
   if(!retryRequested)return false;
  }
 }

 Window NewLoginWindow(string title)=>new()
 {
  Owner=this,Title=title,Width=550,MinHeight=175,
  SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,
  Background=Brush("#172C38"),Foreground=Brush("#EFF9FB"),ResizeMode=ResizeMode.NoResize,Icon=Icon
 };

 bool ConfigureLoginClient()
 {
  var dialog=NewLoginWindow("KCL 登录应用未配置");
  var message=Text("这份 KCL 还没有配置获准的登录应用。正版账号用于登录；应用 Client ID 由 KCL 发布者登记。",13,Muted);
  message.Margin=new(0,9,0,15);
  var box=new TextBox{Text=settings.ClientId,ToolTip="仅填写应用 Client ID，不填密码或密钥",Visibility=Visibility.Collapsed};
  System.Windows.Automation.AutomationProperties.SetName(box,"获准的 Microsoft 应用 Client ID");
  var save=Button("保存并继续",()=>
  {
   var valid=MicrosoftOAuth.SelectClientId(box.Text,null);
   if(valid==""){message.Text="请输入获准应用的 Client ID（GUID）。";return;}
   settings.ClientId=valid;settings.Save();dialog.DialogResult=true;
  },true);
  save.Visibility=Visibility.Collapsed;
  var configure=Button("已有 Client ID",()=>{box.Visibility=save.Visibility=Visibility.Visible;box.Focus();});
  dialog.Content=new Border{Padding=new(25),Child=Column(Text("尚未启用正版登录",23),message,box,
   Row(Button("查看 Mojang 申请说明 ↗",()=>Open(MicrosoftOAuth.ReviewArticle)),configure,save,Button("关闭",()=>dialog.Close())))};
  return dialog.ShowDialog()==true;
 }
}
