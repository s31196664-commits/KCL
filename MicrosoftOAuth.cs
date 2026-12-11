using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace LumaLauncher;

internal static class MicrosoftOAuth
{
 internal const string Endpoint="https://login.microsoftonline.com/consumers/oauth2/v2.0/";
 internal const string Scope="XboxLive.signin offline_access";
 internal const string ReviewArticle="https://help.minecraft.net/hc/es-es/articles/16254801392141-New-Java-Edition-Game-Service-API-Review-or-Application-Process";
 internal static readonly string BuiltInClientId=SelectClientId(null,typeof(MicrosoftOAuth).Assembly
  .GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(x=>x.Key=="KclMicrosoftClientId")?.Value);

 internal static string SelectClientId(string? custom,string? builtIn)=>
  Guid.TryParse(string.IsNullOrWhiteSpace(custom)?builtIn:custom,out var id)&&id!=Guid.Empty?id.ToString("D"):"";
 internal static string ClientId(string? custom)=>SelectClientId(custom,BuiltInClientId);

 static string Base64Url(ReadOnlySpan<byte> bytes)=>Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');
 internal static string NewProof()=>Base64Url(RandomNumberGenerator.GetBytes(32));
 internal static string Challenge(string verifier)=>Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

 internal static Uri AuthorizationUrl(string clientId,Uri redirect,string state,string verifier)
 {
  var query=new Dictionary<string,string>
  {
   ["client_id"]=clientId,["response_type"]="code",["response_mode"]="query",
   ["redirect_uri"]=redirect.AbsoluteUri,["scope"]=Scope,["state"]=state,
   ["code_challenge"]=Challenge(verifier),["code_challenge_method"]="S256",["prompt"]="select_account"
  };
  return new Uri(Endpoint+"authorize?"+string.Join("&",query.Select(x=>x.Key+"="+Uri.EscapeDataString(x.Value))));
 }

 internal static Uri DeviceVerification(string value)
 {
  if(Uri.TryCreate(value,UriKind.Absolute,out var uri)&&uri.Scheme==Uri.UriSchemeHttps&&uri.IsDefaultPort&&uri.UserInfo.Length==0&&
     ((uri.Host is "microsoft.com" or "www.microsoft.com"&&uri.AbsolutePath is "/link" or "/devicelogin")||
      (uri.Host is "login.live.com" or "login.microsoftonline.com"&&uri.AbsolutePath is "/oauth20_remoteconnect.srf" or "/common/oauth2/deviceauth" or "/common/oauth2/v2.0/deviceauth" or "/consumers/oauth2/v2.0/deviceauth" or "/device" or "/devicelogin"))&&uri.Fragment.Length==0)
   return uri;
  throw new IOException("Microsoft 返回了无法识别的设备登录网址。");
 }

 internal static string LoginError(string error)=>error switch
 {
  "invalid_client" or "unauthorized_client"=>"登录应用未启用该方式。请检查 KCL 的 Microsoft 应用设置。",
  "access_denied" or "authorization_declined"=>"你已取消 Microsoft 授权。",
  "expired_token"=>"登录代码已过期，请重新登录。",
  "invalid_grant"=>"授权已经失效，请重新登录。",
  _=>"Microsoft 未完成授权。可以重试，或切换登录方式。"
 };
}
