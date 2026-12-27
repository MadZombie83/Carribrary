using HomeLibrary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
static class DemoAccessTests {
 sealed record Reply(HttpStatusCode Status,JsonElement Json,string Text,string[] SetCookies);
 sealed class PhoneClient : IDisposable {
  public HttpClient Http {get;} public RSA Key {get;} public X509Certificate2 Certificate {get;}
  public PhoneClient(HttpClient http,RSA key,X509Certificate2 certificate){Http=http;Key=key;Certificate=certificate;}
  public void Dispose(){Http.Dispose();Certificate.Dispose();Key.Dispose();}
 }
 static void Check(bool value,string name){if(!value)throw new Exception("FAILED: "+name);Console.WriteLine("PASS "+name);}
 public static async Task Run(string directory){
  Directory.CreateDirectory(directory);
  var demoCode=new string('d',43);
  if(!OperatingSystem.IsLinux())return;
  await RunDemo(directory,demoCode);
  await RunNormal(directory);
 }
 static async Task RunDemo(string directory,string demoCode){
  var dataDirectory=Path.Combine(directory,"demo-live");Directory.CreateDirectory(dataDirectory);
  var ports=FreePorts();var adminPort=ports[0];var catalogPort=ports[1];var phonePort=ports[2];var discoveryPort=ports[3];
  var log=new StringBuilder();var logGate=new object();
  var server=StartServer(dataDirectory,adminPort,catalogPort,phonePort,discoveryPort,demoCode,"https://demo.example",log,logGate);
  var adminBase=$"http://127.0.0.1:{adminPort}";var catalogBase=$"http://127.0.0.1:{catalogPort}";var phoneBase=$"https://127.0.0.1:{phonePort}";const string publicOrigin="https://demo.example";
  try{
   await WaitReady(server,adminBase,log,logGate);
   using var catalog=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(8)};
   var enrollment=await Send(catalog,HttpMethod.Post,catalogBase+"/companion/enroll",new{code=demoCode,name="Demo review browser"},publicOrigin);
   Check(enrollment.Status==HttpStatusCode.OK,"demo browser enrolls with the demo access code");
   var cookie=CookieFrom(enrollment,BrowserAdmins.Cookie);
   var blocked=await Send(catalog,HttpMethod.Post,catalogBase+"/companion/api/local-admin/users/add",new{username="Blocked",password="Disposable blocked password 260"},publicOrigin,cookie);
   Check(blocked.Status==HttpStatusCode.Forbidden,"demo browser cannot manage local administrators through the companion proxy");
   var pairing=await Send(catalog,HttpMethod.Post,catalogBase+"/companion/api/devices/pair",new{serverUrl=phoneBase},publicOrigin,cookie);
   Check(pairing.Status==HttpStatusCode.OK&&pairing.Json.ValueKind==JsonValueKind.Object,"demo browser can start phone pairing");
   using var phone=await EnrollPhone(phoneBase,pairing.Json.GetProperty("code").GetString()!,"Demo phone");
   Check((await Send(phone.Http,HttpMethod.Get,phoneBase+"/mobile/state")).Status==HttpStatusCode.OK,"demo phone still handles daily library work");
   Check((await Send(phone.Http,HttpMethod.Get,phoneBase+"/mobile/local-admin/users")).Status==HttpStatusCode.NotFound,"demo phone cannot list local administrators");
   Check((await Send(phone.Http,HttpMethod.Get,phoneBase+"/mobile/browser-admins")).Status==HttpStatusCode.NotFound,"demo phone cannot manage paired browsers");
   Check((await Send(phone.Http,HttpMethod.Post,phoneBase+"/mobile/local-admin/users/add",new{username="Blocked",password="Disposable blocked password 260"})).Status==HttpStatusCode.NotFound,"demo phone cannot add local administrators");
   Check((await Send(phone.Http,HttpMethod.Post,phoneBase+"/mobile/browser-admins/pair")).Status==HttpStatusCode.NotFound,"demo phone cannot create paired browser codes");
   Check((await Send(phone.Http,HttpMethod.Post,phoneBase+"/mobile/local-admin/setup-code")).Status==HttpStatusCode.NotFound,"demo phone cannot reveal the local administrator setup code");
   var chained=await Send(phone.Http,HttpMethod.Post,phoneBase+"/mobile/devices/pair",new{serverUrl=phoneBase});
   Check(chained.Status==HttpStatusCode.OK&&chained.Json.ValueKind==JsonValueKind.Object,"demo phone can still pair another phone for daily library work");
   using var second=await EnrollPhone(phoneBase,chained.Json.GetProperty("code").GetString()!,"Phone paired by demo phone");
   Check((await Send(second.Http,HttpMethod.Get,phoneBase+"/mobile/local-admin/users")).Status==HttpStatusCode.NotFound,"phone paired by a demo phone cannot list local administrators");
   Check((await Send(second.Http,HttpMethod.Get,phoneBase+"/mobile/browser-admins")).Status==HttpStatusCode.NotFound,"phone paired by a demo phone cannot manage paired browsers");
   Check((await Send(second.Http,HttpMethod.Get,phoneBase+"/mobile/state")).Status==HttpStatusCode.OK,"phone paired by a demo phone still handles daily library work");
   await Stop(server);
   ports=FreePorts();adminPort=ports[0];catalogPort=ports[1];phonePort=ports[2];discoveryPort=ports[3];
   adminBase=$"http://127.0.0.1:{adminPort}";catalogBase=$"http://127.0.0.1:{catalogPort}";phoneBase=$"https://127.0.0.1:{phonePort}";
   server=StartServer(dataDirectory,adminPort,catalogPort,phonePort,discoveryPort,null,"https://demo.example",log,logGate);
   await WaitReady(server,adminBase,log,logGate);
   Check((await Send(catalog,HttpMethod.Post,catalogBase+"/companion/api/local-admin/users/add",new{username="Blocked",password="Disposable blocked password 260"},publicOrigin,cookie)).Status==HttpStatusCode.Forbidden,"demo browser stays blocked after restart without the demo code");
   Check((await Send(phone.Http,HttpMethod.Get,phoneBase+"/mobile/local-admin/users")).Status==HttpStatusCode.NotFound,"demo phone stays blocked after restart without the demo code");
   Check((await Send(phone.Http,HttpMethod.Get,phoneBase+"/mobile/browser-admins")).Status==HttpStatusCode.NotFound,"demo phone still cannot manage paired browsers after restart");
   Check((await Send(phone.Http,HttpMethod.Get,phoneBase+"/mobile/state")).Status==HttpStatusCode.OK,"demo phone still handles daily library work after restart");
   var persistentPairing=await Send(catalog,HttpMethod.Post,catalogBase+"/companion/api/devices/pair",new{serverUrl=phoneBase},publicOrigin,cookie);
   Check(persistentPairing.Status==HttpStatusCode.OK&&persistentPairing.Json.ValueKind==JsonValueKind.Object,"persisted demo browser can still pair phones after restart");
   using var third=await EnrollPhone(phoneBase,persistentPairing.Json.GetProperty("code").GetString()!,"Phone paired by persisted demo browser");
   Check((await Send(third.Http,HttpMethod.Get,phoneBase+"/mobile/local-admin/users")).Status==HttpStatusCode.NotFound,"phone paired by a persisted demo browser cannot list local administrators");
  }finally{await Stop(server);}
 }
 static async Task RunNormal(string directory){
  var dataDirectory=Path.Combine(directory,"normal-live");Directory.CreateDirectory(dataDirectory);
  var ports=FreePorts();var adminPort=ports[0];var catalogPort=ports[1];var phonePort=ports[2];var discoveryPort=ports[3];
  var log=new StringBuilder();var logGate=new object();
  var server=StartServer(dataDirectory,adminPort,catalogPort,phonePort,discoveryPort,null,"",log,logGate);
  var adminBase=$"http://127.0.0.1:{adminPort}";var phoneBase=$"https://127.0.0.1:{phonePort}";
  try{
   await WaitReady(server,adminBase,log,logGate);
   using var admin=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(8)};
   var status=await Send(admin,HttpMethod.Get,adminBase+"/local-auth/status");
   Check(status.Status==HttpStatusCode.OK&&status.Json.ValueKind==JsonValueKind.Object,"server starts normally without demo mode");
   var setupFile=status.Json.GetProperty("setupFile").GetString()??throw new Exception("No setup file was created.");
   var setup=File.ReadAllText(setupFile).Trim();
   var enrollment=await Send(admin,HttpMethod.Post,adminBase+"/local-auth/enroll",new{username="Test administrator",password="Disposable library password 260",code=setup},adminBase);
   Check(enrollment.Status==HttpStatusCode.OK,"local administrator enrolls on the normal server");
   if(enrollment.SetCookies.Length==0)throw new Exception("Enrollment did not return a session cookie.");
   var adminCookie=enrollment.SetCookies[0].Split(';')[0];
   var pairing=await Send(admin,HttpMethod.Post,adminBase+"/api/devices/pair",new{serverUrl=phoneBase},adminBase,adminCookie);
   Check(pairing.Status==HttpStatusCode.OK&&pairing.Json.ValueKind==JsonValueKind.Object,"local administrator starts normal phone pairing");
   using var phone=await EnrollPhone(phoneBase,pairing.Json.GetProperty("code").GetString()!,"Normal phone");
   Check((await Send(phone.Http,HttpMethod.Get,phoneBase+"/mobile/local-admin/users")).Status==HttpStatusCode.OK,"normal phone keeps local administrator tools");
   Check((await Send(phone.Http,HttpMethod.Get,phoneBase+"/mobile/browser-admins")).Status==HttpStatusCode.OK,"normal phone keeps paired browser tools");
  }finally{await Stop(server);}
 }
 static int FreePort(){using var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();return ((IPEndPoint)listener.LocalEndpoint).Port;}
 static int[] FreePorts(){var ports=new HashSet<int>();while(ports.Count<4)ports.Add(FreePort());return ports.ToArray();}
 static JsonElement ParseJson(string text){
  if(string.IsNullOrWhiteSpace(text))return default;
  try{using var document=JsonDocument.Parse(text);return document.RootElement.Clone();}catch(JsonException){return default;}
 }
 static async Task<Reply> Send(HttpClient client,HttpMethod method,string url,object? data=null,string? origin=null,string? cookie=null){
  using var request=new HttpRequestMessage(method,url);
  if(origin!=null)request.Headers.TryAddWithoutValidation("Origin",origin);
  if(cookie!=null)request.Headers.TryAddWithoutValidation("Cookie",cookie);
  if(data!=null)request.Content=new StringContent(JsonSerializer.Serialize(data,Library.Json),Encoding.UTF8,"application/json");
  using var response=await client.SendAsync(request);
  var text=await response.Content.ReadAsStringAsync();
  var cookies=response.Headers.TryGetValues("Set-Cookie",out var values)?values.ToArray():[];
  return new(response.StatusCode,ParseJson(text),text,cookies);
 }
 static string CookieFrom(Reply reply,string name){
  foreach(var value in reply.SetCookies){var part=value.Split(';')[0];if(part.StartsWith(name+"=",StringComparison.Ordinal))return part;}
  throw new Exception("Missing cookie "+name+".");
 }
 static Process StartServer(string dataDirectory,int adminPort,int catalogPort,int phonePort,int discoveryPort,string? demoCode,string publicOrigin,StringBuilder log,object logGate){
  Directory.CreateDirectory(dataDirectory);
  var info=new ProcessStartInfo{UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=AppContext.BaseDirectory};
  var serverDll=Path.Combine(AppContext.BaseDirectory,"HomeLibrary.Server.dll");
  var dotnet=DotnetHost();
  if(File.Exists(serverDll)&&dotnet!=null){info.FileName=dotnet;info.ArgumentList.Add(serverDll);}
  else{
   var native=Path.Combine(AppContext.BaseDirectory,OperatingSystem.IsWindows()?"HomeLibrary.Server.exe":"HomeLibrary.Server");
   if(!File.Exists(native))throw new Exception("Test server program could not be found.");
   info.FileName=native;
  }
  foreach(var name in info.Environment.Keys.Where(x=>x.StartsWith("Library__",StringComparison.OrdinalIgnoreCase)||x.Equals("CARRIBRARY_DEMO_CODE",StringComparison.OrdinalIgnoreCase)).ToArray())info.Environment.Remove(name);
  info.Environment["HOME_LIBRARY_DATA"]=dataDirectory;
  info.Environment["Library__AdminPort"]=adminPort.ToString();
  info.Environment["Library__CatalogPort"]=catalogPort.ToString();
  info.Environment["Library__PhonePort"]=phonePort.ToString();
  info.Environment["Library__DiscoveryPort"]=discoveryPort.ToString();
  info.Environment["Library__EnableDiscovery"]="false";
  info.Environment["Library__PublicCatalogOrigin"]=publicOrigin;
  info.Environment["Library__RecoveryRehearsal"]="false";
  info.Environment["Library__RecoveryReviewRequired"]="false";
  if(demoCode!=null)info.Environment["CARRIBRARY_DEMO_CODE"]=demoCode;
  var process=Process.Start(info)??throw new Exception("Test server could not start.");
  process.OutputDataReceived+=(_,line)=>{if(line.Data!=null)lock(logGate)log.AppendLine(line.Data);};
  process.ErrorDataReceived+=(_,line)=>{if(line.Data!=null)lock(logGate)log.AppendLine(line.Data);};
  process.BeginOutputReadLine();process.BeginErrorReadLine();
  return process;
 }
 static string? DotnetHost(){
  var configured=Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
  if(!string.IsNullOrEmpty(configured)&&File.Exists(configured))return configured;
  var current=Environment.ProcessPath;
  if(current!=null&&Path.GetFileNameWithoutExtension(current).Equals("dotnet",StringComparison.OrdinalIgnoreCase))return current;
  var root=Path.GetFullPath(Path.Combine(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(),"..","..","..",OperatingSystem.IsWindows()?"dotnet.exe":"dotnet"));
  return File.Exists(root)?root:null;
 }
 static string LogText(StringBuilder log,object logGate){lock(logGate)return log.ToString();}
 static async Task WaitReady(Process process,string adminBase,StringBuilder log,object logGate){
  using var client=new HttpClient(new HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(2)};
  for(var i=0;i<80;i++){
   if(process.HasExited)throw new Exception("Test server exited with code "+process.ExitCode+":\n"+LogText(log,logGate));
   try{using var response=await client.GetAsync(adminBase+"/local-auth/health");if(response.IsSuccessStatusCode)return;}catch(HttpRequestException){}catch(TaskCanceledException){}
   await Task.Delay(150);
  }
  throw new Exception("Test server did not become ready:\n"+LogText(log,logGate));
 }
 static async Task Stop(Process process){
  try{if(!process.HasExited){process.Kill(true);await process.WaitForExitAsync();}}catch(Exception error) when(error is InvalidOperationException or ObjectDisposedException){}finally{process.Dispose();}
 }
 static X509Certificate2 ClientCertificate(byte[] der,RSA key)=>X509Certificate2.CreateFromPem(PemEncoding.WriteString("CERTIFICATE",der),key.ExportPkcs8PrivateKeyPem());
 static async Task<PhoneClient> EnrollPhone(string phoneBase,string code,string name){
  var key=RSA.Create(2048);
  try{
   var spki=Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
   var signature=Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes("home-library-pair:v1:"+code+":"+spki),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));
   Reply reply;
   using(var handler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,_,_,_)=>true,AllowAutoRedirect=false})
   using(var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(8)}){
    reply=await Send(client,HttpMethod.Post,phoneBase+"/mobile/pair",new{code,name,publicKey=spki,signature});
   }
   if(reply.Status!=HttpStatusCode.OK||reply.Json.ValueKind!=JsonValueKind.Object)throw new Exception("Phone enrollment failed ("+(int)reply.Status+"): "+reply.Text);
   var certificate=ClientCertificate(Convert.FromBase64String(reply.Json.GetProperty("certificate").GetString()!),key);
   var phoneHandler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,_,_,_)=>true,AllowAutoRedirect=false,ClientCertificateOptions=ClientCertificateOption.Manual};
   phoneHandler.ClientCertificates.Add(certificate);
   return new PhoneClient(new HttpClient(phoneHandler){Timeout=TimeSpan.FromSeconds(8)},key,certificate);
  }catch{key.Dispose();throw;}
 }
}
