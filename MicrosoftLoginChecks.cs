using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text;

namespace LumaLauncher;

internal static class MicrosoftLoginChecks
{
 const string Owner="11111111-1111-4111-8111-111111111111";
 const string Override="22222222-2222-4222-8222-222222222222";
 internal static async Task Run(Action<bool,string> check)
 {
  check(MicrosoftOAuth.SelectClientId("",Owner)==Owner&&MicrosoftOAuth.SelectClientId(Override,Owner)==Override&&MicrosoftOAuth.SelectClientId("bad-id",Owner)==""&&MicrosoftOAuth.SelectClientId("",null)=="","Approved build identity is used automatically; explicit overrides remain supported");
  var verifier="dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
  var challenge=MicrosoftOAuth.Challenge(verifier);
  check(challenge=="E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM","PKCE S256 matches the published RFC example");
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(12));
  using var local=new LoopbackLogin();
  var state=MicrosoftOAuth.NewProof();
  var url=MicrosoftOAuth.AuthorizationUrl(Owner,local.Redirect,state,verifier);
  check(url.Host=="login.microsoftonline.com"&&url.Query.Contains("code_challenge_method=S256")&&url.Query.Contains(challenge)&&url.Query.Contains(state)&&url.Query.Contains(Uri.EscapeDataString(local.Redirect.AbsoluteUri))&&!url.Query.Contains(verifier),"System browser uses the official endpoint and never includes its PKCE verifier");
  var result=local.WaitAsync(state,timeout.Token);
  using var http=new HttpClient(new HttpClientHandler{UseProxy=false});
  using var bad=await http.GetAsync(local.Redirect+"?state=not-the-issued-state&code=invalid",timeout.Token);
  using var duplicate=await http.GetAsync(local.Redirect+"?state="+state+"&state="+state+"&code=invalid",timeout.Token);
  check(bad.StatusCode==HttpStatusCode.BadRequest&&duplicate.StatusCode==HttpStatusCode.BadRequest&&!result.IsCompleted,"Invalid and duplicated states cannot complete the loopback flow");
  const string sample="fixture-code";
  using var accepted=await http.GetAsync(local.Redirect+"?state="+state+"&code="+sample,timeout.Token);
  check(accepted.StatusCode==HttpStatusCode.OK&&await result==sample&&!(await accepted.Content.ReadAsStringAsync(timeout.Token)).Contains(sample),"Browser callback completes once and does not echo tokens or code");
  using var next=new LoopbackLogin();
  var denied=next.WaitAsync(state,timeout.Token);
  using var deniedPage=await http.GetAsync(next.Redirect+"?state="+state+"&error=access_denied",timeout.Token);
  bool refused=false;try{_ = await denied;}catch(IOException){refused=true;}
  check(refused,"Declining Microsoft authorization is reported as a canceled sign-in");
  using var canceled=new LoopbackLogin();using var cancel=new CancellationTokenSource();
  var waiting=canceled.WaitAsync(state,cancel.Token);cancel.Cancel();
  bool canceledWait=false;try{_ = await waiting;}catch(OperationCanceledException){canceledWait=true;}
  check(canceledWait,"Closing the dialog cancels local callback waiting without a user account");
  check(MicrosoftOAuth.DeviceVerification("https://www.microsoft.com/link").Host=="www.microsoft.com"&&MicrosoftOAuth.DeviceVerification("https://microsoft.com/devicelogin").Host=="microsoft.com","Device fallback accepts official HTTPS verification URLs");
  bool blocked=false;try{_ = MicrosoftOAuth.DeviceVerification("https://microsoft.com.example.org/link");}catch(IOException){blocked=true;}
  check(blocked,"Device login does not open look-alike domains");
  var token=JsonNode.Parse("""{"access_token":"fixture-ms","refresh_token":"fixture-refresh"}""")!;
  var sandbox=new GameServices(HttpStatusCode.OK,HttpStatusCode.OK);
  using var game=new HttpClient(sandbox);
  var acquired=await Accounts.ExchangeProfile(game,token,Owner,timeout.Token);
  check(sandbox.Calls==4&&acquired.Name=="DemoPlayer"&&acquired.ClientId==Owner&&acquired.RefreshToken=="fixture-refresh"&&acquired.AccessToken=="fixture-mc","Microsoft token exchanges through Xbox and XSTS and attaches the expected Minecraft Java profile");
  using var rejectedClient=new HttpClient(new GameServices(HttpStatusCode.Forbidden,HttpStatusCode.OK));
  bool missingApproval=false;try{_ = await Accounts.ExchangeProfile(rejectedClient,token,Owner,timeout.Token);}catch(IOException ex){missingApproval=ex.Message.Contains("Mojang");}
  check(missingApproval,"Minecraft rejecting an unapproved app is distinct from an invalid player account");
  using var unlicensed=new HttpClient(new GameServices(HttpStatusCode.OK,HttpStatusCode.NotFound));
  bool noProfile=false;try{_ = await Accounts.ExchangeProfile(unlicensed,token,Owner,timeout.Token);}catch(IOException ex){noProfile=ex.Message.Contains("没有 Minecraft Java 档案");}
  check(noProfile,"Missing Java profile reports ownership or missing player name");
 }
 sealed class GameServices(HttpStatusCode minecraft,HttpStatusCode profile):HttpMessageHandler
 {
  public int Calls {get;private set;}
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
  {
   var payload=request.Content==null?"":await request.Content.ReadAsStringAsync(ct);
   var host=request.RequestUri!.Host;var path=request.RequestUri.AbsolutePath;Calls++;
   return (host,path,request.Method.Method) switch
   {
    ("user.auth.xboxlive.com","/user/authenticate","POST") when payload.Contains("d=fixture-ms")=>Response(HttpStatusCode.OK,"""{"Token":"fixture-xbl"}"""),
    ("xsts.auth.xboxlive.com","/xsts/authorize","POST") when payload.Contains("fixture-xbl")&&payload.Contains("rp://api.minecraftservices.com/")=>Response(HttpStatusCode.OK,"""{"Token":"fixture-xsts","DisplayClaims":{"xui":[{"uhs":"fake-hash","xid":"42"}]}}"""),
    ("api.minecraftservices.com","/authentication/login_with_xbox","POST") when payload.Contains("XBL3.0 x=fake-hash;fixture-xsts")=>Response(minecraft,"""{"access_token":"fixture-mc","expires_in":3600}"""),
    ("api.minecraftservices.com","/minecraft/profile","GET") when request.Headers.Authorization?.ToString()=="Bearer fixture-mc"=>Response(profile,"""{"name":"DemoPlayer","id":"00000000000040008000000000000001"}"""),
    _=>throw new InvalidOperationException("Unexpected login stage: "+host+path)
   };
  }
  static HttpResponseMessage Response(HttpStatusCode code,string json)=>new(code){Content=new StringContent(json,Encoding.UTF8,"application/json")};

 }
}
