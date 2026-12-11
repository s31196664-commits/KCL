using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace LumaLauncher;

internal sealed class LoopbackLogin : IDisposable
{
 const string CallbackPath="/oauth/callback";
 static readonly byte[] HeaderEnd="\r\n\r\n"u8.ToArray();
 readonly TcpListener listener=new(IPAddress.Loopback,0);
 internal Uri Redirect {get;}

 internal LoopbackLogin()
 {
  listener.Start();
  Redirect=new Uri($"http://localhost:{((IPEndPoint)listener.LocalEndpoint).Port}{CallbackPath}");
 }

 public void Dispose()=>listener.Stop();

 internal async Task<string> WaitAsync(string expectedState,CancellationToken ct)
 {
  while(true)
  {
   using var client=await listener.AcceptTcpClientAsync(ct);
   using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);
   deadline.CancelAfter(TimeSpan.FromSeconds(2));
   var stream=client.GetStream();
   var values=await ReadCallback(stream,expectedState,deadline.Token);
   try{await Respond(stream,values,deadline.Token);}catch(IOException){}catch(OperationCanceledException)when(!ct.IsCancellationRequested){}
   ct.ThrowIfCancellationRequested();
   if(values==null)continue;
   listener.Stop();
   if(values.TryGetValue("error",out var error))throw new IOException(MicrosoftOAuth.LoginError(error));
   return values["code"];
  }
 }

 async Task<Dictionary<string,string>?> ReadCallback(NetworkStream stream,string state,CancellationToken ct)
 {
  try
  {
   var buffer=new byte[16*1024];
   int size=0,end=-1;
   while(size<buffer.Length)
   {
    int read=await stream.ReadAsync(buffer.AsMemory(size),ct);
    if(read==0)return null;
    size+=read;
    end=buffer.AsSpan(0,size).IndexOf(HeaderEnd);
    if(end>=0)break;
   }
   if(end<0)return null;
   var headers=Encoding.ASCII.GetString(buffer,0,end).Split("\r\n");
   var request=headers[0].Split(' ');
   var hosts=headers.Skip(1).Where(x=>x.StartsWith("Host:",StringComparison.OrdinalIgnoreCase)).ToList();
   if(request.Length!=3||request[0]!="GET"||request[2] is not ("HTTP/1.1" or "HTTP/1.0")||hosts.Count!=1||
      !hosts[0][5..].Trim().Equals(Redirect.Authority,StringComparison.OrdinalIgnoreCase))return null;
   int split=request[1].IndexOf('?');
   if(split<0||request[1][..split]!=CallbackPath)return null;
   var values=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(var pair in request[1][(split+1)..].Split('&'))
   {
    int separator=pair.IndexOf('=');
    if(separator<=0)continue;
    var key=WebUtility.UrlDecode(pair[..separator]);
    if(key is not ("code" or "state" or "error"))continue;
    var decoded=WebUtility.UrlDecode(pair[(separator+1)..]);
    if(decoded.Length==0||decoded.Length>8192||decoded.Any(char.IsControl)||!values.TryAdd(key,decoded))return null;
   }
   if(!values.TryGetValue("state",out var actual)||actual.Length!=state.Length||
      !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(actual),Encoding.UTF8.GetBytes(state)))return null;
   return values.ContainsKey("code")!=values.ContainsKey("error")?values:null;
  }
  catch(IOException){return null;}
  catch(OperationCanceledException){return null;}
 }

 static async Task Respond(NetworkStream stream,Dictionary<string,string>? values,CancellationToken ct)
 {
  var message=values==null?"此请求与 KCL 的登录会话不匹配。":values.ContainsKey("error")?"登录未完成，请返回 KCL。":"已收到浏览器授权，请返回 KCL 继续。";
  var body=Encoding.UTF8.GetBytes("<!doctype html><html lang=\"zh-CN\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>KCL</title><body><p>"+message+"</p></body></html>");
  string status=values==null?"400 Bad Request":"200 OK";
  var header=Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: default-src 'none'\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n");
  await stream.WriteAsync(header,ct);
  await stream.WriteAsync(body,ct);
 }
}
