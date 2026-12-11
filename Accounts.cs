using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace LumaLauncher;
public record Account(string Name,string Uuid,string AccessToken,string RefreshToken,DateTime Expires,string Xuid,string SkinUrl="",string ClientId="");
public class Accounts
{
 const string Endpoint=MicrosoftOAuth.Endpoint;
 const string Scope=MicrosoftOAuth.Scope;
 static readonly HttpClient AuthHttp=new(new SocketsHttpHandler{AllowAutoRedirect=false,ConnectTimeout=TimeSpan.FromSeconds(15),PooledConnectionLifetime=TimeSpan.FromMinutes(5)}){Timeout=TimeSpan.FromSeconds(35)};
 static readonly AccountStore Store=new(Path.Combine(Settings.Data,"accounts.bin"),Path.Combine(Settings.Data,"account.bin"));
 public static Account? Load(){try{return Store.Current();}catch{return null;}}
 public static IReadOnlyList<Account> List(){try{return Store.List();}catch{return [];}}
 public static bool Switch(string uuid)=>Store.Select(uuid);
 public static void Save(Account a)=>Store.Put(a);
 public static void Forget()=>Store.RemoveCurrent();
 static async Task<JsonNode> Post(HttpClient http,string url,object body,string service,CancellationToken ct)
 {
  using var content=new StringContent(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json");
  using var res=await http.PostAsync(url,content,ct);
  if(!res.IsSuccessStatusCode)throw new IOException(service switch
  {
   "Xbox 安全验证"=>"Xbox 安全验证未通过。请检查 Xbox 档案、年龄或家庭设置。",
   "Minecraft" when res.StatusCode==HttpStatusCode.Forbidden=>"Minecraft 拒绝了此登录应用（403）。请确认 KCL Client ID 已通过 Mojang API 审核。",
   _=>service+"未完成验证（"+(int)res.StatusCode+"）。请稍后重试。"
  });
  return JsonNode.Parse(await res.Content.ReadAsStringAsync(ct))??throw new IOException(service+"没有返回登录结果。");
 }
 static async Task<Account> Exchange(JsonNode token,string clientId,CancellationToken ct,bool activate=true,string expectedUuid="",Action? checkingProfile=null)
 {
  checkingProfile?.Invoke();
  var a=await ExchangeProfile(AuthHttp,token,clientId,ct);
  ct.ThrowIfCancellationRequested();
  if(expectedUuid!=""&&!a.Uuid.Equals(expectedUuid,StringComparison.OrdinalIgnoreCase))throw new IOException("账户刷新返回了不同的玩家档案，请重新登录。");
  Store.Put(a,activate);return a;
 }
 internal static async Task<Account> ExchangeProfile(HttpClient http,JsonNode token,string clientId,CancellationToken ct)
 {
  var access=token.S("access_token");var refresh=token.S("refresh_token");
  if(access.Length==0||refresh.Length==0)throw new IOException("Microsoft 没有返回完整的登录信息，请重新授权。");
  var xbox=await Post(http,"https://user.auth.xboxlive.com/user/authenticate",new{Properties=new{AuthMethod="RPS",SiteName="user.auth.xboxlive.com",RpsTicket="d="+access},RelyingParty="http://auth.xboxlive.com",TokenType="JWT"},"Xbox",ct);
  var xsts=await Post(http,"https://xsts.auth.xboxlive.com/xsts/authorize",new{Properties=new{SandboxId="RETAIL",UserTokens=new[]{xbox.S("Token")}},RelyingParty="rp://api.minecraftservices.com/",TokenType="JWT"},"Xbox 安全验证",ct);
  var claim=xsts["DisplayClaims"]?["xui"]?[0];
  if(claim.S("uhs")==""||xsts.S("Token")=="")throw new IOException("Xbox 没有返回完整的身份信息。");
  var mc=await Post(http,"https://api.minecraftservices.com/authentication/login_with_xbox",new{identityToken="XBL3.0 x="+claim.S("uhs")+";"+xsts.S("Token")},"Minecraft",ct);
  if(mc.S("access_token")=="")throw new IOException("Minecraft 没有返回游戏登录信息。");
  using var request=new HttpRequestMessage(HttpMethod.Get,"https://api.minecraftservices.com/minecraft/profile");
  request.Headers.Authorization=new("Bearer",mc.S("access_token"));using var response=await http.SendAsync(request,ct);
  if(response.StatusCode==HttpStatusCode.NotFound)throw new IOException("此账户没有 Minecraft Java 档案。请确认拥有 Java 版，并在官方启动器中创建游戏名称。");
  if(!response.IsSuccessStatusCode)throw new IOException("Minecraft 档案验证失败（"+(int)response.StatusCode+"）。请重试。");
  var profile=JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))??throw new IOException("Minecraft 档案为空。");
  if(!Guid.TryParse(profile.S("id"),out _)||profile.S("name")=="")throw new IOException("Minecraft 档案不完整，请在官方启动器中检查。");
  return new Account(profile.S("name"),profile.S("id"),mc.S("access_token"),refresh,DateTime.UtcNow.AddSeconds(mc.I("expires_in",3600)-120),claim.S("xid"),ProfileSkin(profile),clientId);
 }
 public static string ProfileSkin(JsonNode profile)=>profile.A("skins").FirstOrDefault(x=>x.S("state")=="ACTIVE")?.S("url")??"";
 public static async Task<Account> UpdateSkin(Account a,CancellationToken ct)
 {
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(18));
  using var req=new HttpRequestMessage(HttpMethod.Get,"https://api.minecraftservices.com/minecraft/profile");req.Headers.Authorization=new("Bearer",a.AccessToken);
  using var res=await AuthHttp.SendAsync(req,timeout.Token);if(!res.IsSuccessStatusCode)throw new IOException("无法读取正版账户头像，请重新登录后重试");
  var profile=JsonNode.Parse(await res.Content.ReadAsStringAsync(timeout.Token))!;var updated=a with{Name=profile.S("name",a.Name),SkinUrl=ProfileSkin(profile)};
  // Do not restore credentials if the user logged out while the request was in flight.
  ct.ThrowIfCancellationRequested();Store.UpdateProfile(updated);return updated;
 }
 internal static async Task<Account> LoginInBrowser(string clientId,Action<Uri> showBrowser,Action checkingProfile,CancellationToken ct)
 {
  if(MicrosoftOAuth.SelectClientId(clientId,null)=="")throw new IOException("尚未配置有效的 KCL 登录应用。");
  LoopbackLogin local;
  try{local=new LoopbackLogin();}catch(SocketException){throw new IOException("无法开启本机登录回调，可以改用设备码。");}
  using(local)
  {
   var state=MicrosoftOAuth.NewProof();var verifier=MicrosoftOAuth.NewProof();
   showBrowser(MicrosoftOAuth.AuthorizationUrl(clientId,local.Redirect,state,verifier));
   var code=await local.WaitAsync(state,ct);
   using var form=new FormUrlEncodedContent(new Dictionary<string,string>
   {
    ["grant_type"]="authorization_code",["client_id"]=clientId,["code"]=code,["scope"]=Scope,
    ["redirect_uri"]=local.Redirect.AbsoluteUri,["code_verifier"]=verifier
   });
   using var res=await AuthHttp.PostAsync(Endpoint+"token",form,ct);
   var token=JsonNode.Parse(await res.Content.ReadAsStringAsync(ct));
   if(!res.IsSuccessStatusCode||token==null)throw new IOException(MicrosoftOAuth.LoginError(token.S("error")));
   return await Exchange(token,clientId,ct,checkingProfile:checkingProfile);
  }
 }
 internal static async Task<Account> LoginWithDeviceCode(string clientId,Action<string,Uri> showCode,Action checkingProfile,CancellationToken ct)
 {
  if(MicrosoftOAuth.SelectClientId(clientId,null)=="")throw new IOException("尚未配置有效的 KCL 登录应用。");
  using var form=new FormUrlEncodedContent(new Dictionary<string,string>{{"client_id",clientId},{"scope",Scope}});
  using var res=await AuthHttp.PostAsync(Endpoint+"devicecode",form,ct);
  var device=JsonNode.Parse(await res.Content.ReadAsStringAsync(ct));
  if(!res.IsSuccessStatusCode||device==null)throw new IOException(MicrosoftOAuth.LoginError(device.S("error")));
  var uri=MicrosoftOAuth.DeviceVerification(device.S("verification_uri"));
  var userCode=device.S("user_code");var deviceCode=device.S("device_code");
  if(userCode.Length is <4 or >32||userCode.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='-')||deviceCode.Length==0)
   throw new IOException("Microsoft 返回了无效的登录设备码。");
  showCode(userCode,uri);
  var end=DateTime.UtcNow.AddSeconds(Math.Clamp(device.I("expires_in",900),5,960));
  int interval=Math.Clamp(device.I("interval",5),1,120);
  while(DateTime.UtcNow.AddSeconds(interval)<end)
  {
   await Task.Delay(TimeSpan.FromSeconds(interval),ct);
   using var poll=new FormUrlEncodedContent(new Dictionary<string,string>{{"grant_type","urn:ietf:params:oauth:grant-type:device_code"},{"client_id",clientId},{"device_code",deviceCode}});
   using var response=await AuthHttp.PostAsync(Endpoint+"token",poll,ct);
   var token=JsonNode.Parse(await response.Content.ReadAsStringAsync(ct));
   if(response.IsSuccessStatusCode&&token!=null)return await Exchange(token,clientId,ct,checkingProfile:checkingProfile);
   if(token.S("error")=="authorization_pending")continue;
   if(token.S("error")=="slow_down"){interval+=5;continue;}
   throw new IOException(MicrosoftOAuth.LoginError(token.S("error")));
  }
  throw new IOException("登录代码已过期，请重新登录。");
 }
 public static async Task<Account> Valid(string clientId,CancellationToken ct)
 {
  var a=Load()??throw new IOException("请先登录 Microsoft 账户"); if(a.Expires>DateTime.UtcNow)return a;clientId=MicrosoftOAuth.ClientId(a.ClientId!=""?a.ClientId:clientId);
  if(clientId==""||a.RefreshToken=="")throw new IOException("该账户需要重新登录 Microsoft。");
  using var res=await AuthHttp.PostAsync(Endpoint+"token",new FormUrlEncodedContent(new Dictionary<string,string>{{"grant_type","refresh_token"},{"client_id",clientId},{"refresh_token",a.RefreshToken},{"scope",Scope}}),ct); if(!res.IsSuccessStatusCode)throw new IOException("登录已失效，请重新登录 Microsoft 账户");var token=JsonNode.Parse(await res.Content.ReadAsStringAsync(ct))!;if(token.S("refresh_token")=="")token["refresh_token"]=a.RefreshToken;return await Exchange(token,clientId,ct,false,a.Uuid);
 }
}
