using System.Text.Json;
using System.Net;
namespace HomeLibrary;
public sealed record BrowserEnrollment(string Code,string Name);
public static class CompanionEndpoints {
 public static bool BlockedAdminPath(string leaf,bool demo)=>leaf.StartsWith("desktop/",StringComparison.OrdinalIgnoreCase)||leaf.Equals("browser-admins",StringComparison.OrdinalIgnoreCase)||leaf.StartsWith("browser-admins/",StringComparison.OrdinalIgnoreCase)||(demo&&leaf.StartsWith("local-admin",StringComparison.OrdinalIgnoreCase));
 // Demo mode and demo devices must never reach local administrator management.
 public static bool AllowsMobileAdmin(Device? device,bool demoEnabled)=>!demoEnabled&&device is {Demo:false};
 public static void Map(WebApplication app,Settings settings,Store store,Func<HttpContext,bool> admin,Func<HttpContext,bool> mobile){
  bool Public(HttpContext c)=>c.Connection.LocalPort==settings.CatalogPort&&settings.PublicCatalogOrigin!="";
  foreach(var prefix in new[]{"/api","/mobile"}){
   app.MapGet(prefix+"/browser-admins",(HttpContext c,BrowserAdmins browsers)=>(prefix=="/api"?admin(c):mobile(c))?Results.Json(new{devices=browsers.List()}):Results.NotFound());
   app.MapPost(prefix+"/browser-admins/pair",(HttpContext c,BrowserAdmins browsers)=>(prefix=="/api"?admin(c):mobile(c))?Results.Json(browsers.Pair()):Results.NotFound());
   app.MapPost(prefix+"/browser-admins/revoke",(JsonElement input,HttpContext c,BrowserAdmins browsers,PushNotifications push)=>{if(!(prefix=="/api"?admin(c):mobile(c)))return Results.NotFound();var id=input.GetProperty("deviceId").GetString()??"";browsers.Revoke(id);push.RemoveOwner("admin:"+id);return Results.Ok(new{revoked=true});});
  }
  app.MapPost("/companion/enroll",(BrowserEnrollment input,HttpContext c,BrowserAdmins browsers)=>{if(!Public(c))return Results.NotFound();var enrolled=browsers.Enroll(input.Code,input.Name);c.Response.Cookies.Append(BrowserAdmins.Cookie,enrolled.Token,new CookieOptions{Path="/companion",Secure=true,HttpOnly=true,SameSite=SameSiteMode.Strict,MaxAge=TimeSpan.FromDays(30)});return Results.Ok(new{paired=true});}).RequireRateLimiting("pair");
  app.MapPost("/companion/logout",(HttpContext c,BrowserAdmins browsers,PushNotifications push)=>{if(!Public(c))return Results.NotFound();var d=browsers.Resolve(c);if(d!=null){browsers.Revoke(d.Id);push.RemoveOwner("admin:"+d.Id);}c.Response.Cookies.Delete(BrowserAdmins.Cookie,new CookieOptions{Path="/companion",Secure=true,HttpOnly=true,SameSite=SameSiteMode.Strict});return Results.Ok(new{signedOut=true});});
  app.MapMethods("/companion/api/{**leaf}",new[]{"GET","POST"},async(string? leaf,HttpContext c,BrowserAdmins browsers,IHttpClientFactory factory)=>{
   if(!Public(c))return Results.NotFound();var browser=browsers.Resolve(c);if(browser==null)throw new LibraryError("Pair this iPhone/browser with your library server.",401);
   // Authenticated, same-origin browser admin only. Never proxy arbitrary paths/hosts or redirects.
   if(leaf==null||!System.Text.RegularExpressions.Regex.IsMatch(leaf,@"^[a-zA-Z0-9/_-]+$")||leaf.Contains(".."))return Results.NotFound();
   if(BlockedAdminPath(leaf,browsers.DemoEnabled||browser.Demo))throw new LibraryError("Manage paired browsers and administrator accounts on the library server. The demo access code cannot change them.",403);
   using var req=new HttpRequestMessage(new HttpMethod(c.Request.Method),$"http://127.0.0.1:{settings.AdminPort}/api/"+leaf+c.Request.QueryString);
   req.Headers.TryAddWithoutValidation(LocalAdministrators.CompanionHeader,c.Request.Cookies[BrowserAdmins.Cookie]);
   req.Headers.TryAddWithoutValidation("Origin",$"http://127.0.0.1:{settings.AdminPort}");if(c.Request.Method=="POST"){req.Content=new StreamContent(c.Request.Body);req.Content.Headers.ContentType=new(leaf=="backup/verify"&&BackupVerification.Binary(c.Request)?"application/octet-stream":"application/json");}
   using var result=await factory.CreateClient(leaf=="backup/verify"?"backup-verification-proxy":"companion-proxy").SendAsync(req,HttpCompletionOption.ResponseHeadersRead,c.RequestAborted);c.Response.StatusCode=(int)result.StatusCode;c.Response.ContentType=result.Content.Headers.ContentType?.ToString()??"application/json";await result.Content.CopyToAsync(c.Response.Body,c.RequestAborted);return Results.Empty;
  }).RequireRateLimiting("personal-reading");
  app.MapGet("/companion/{**leaf}",(string? leaf,HttpContext c,BrowserAdmins browsers)=>{
   if(!Public(c))return Results.NotFound();if(string.IsNullOrEmpty(leaf)&&c.Request.Path=="/companion")return Results.Redirect("/companion/"+c.Request.QueryString);var root=Path.Combine(app.Environment.ContentRootPath,"wwwroot");
   c.Response.Headers["Content-Security-Policy"]="default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https: http:; connect-src 'self' https://openlibrary.org; media-src 'self' blob:; object-src 'none'; base-uri 'self'; frame-ancestors 'none'";
   if(leaf=="branding"){var state=store.Read().State;return Results.Json(new{libraryName=state.LibraryName,libraryTheme=LibraryAppearance.Theme(state),palette=CustomThemes.Selected(state)});}
   if(leaf=="branding-icon.png")return LibraryAppearance.IconFile(store,192,app.Environment.ContentRootPath);
   if(leaf is "accessibility.css" or "styles.css" or "theme-palette.js" or "theme-branding.js")return Results.File(Path.Combine(root,leaf),leaf.EndsWith(".js")?"text/javascript":"text/css");
   if(leaf=="manifest.webmanifest")return BorrowerApp.Manifest(store,true);
   if(leaf=="admin-sw.js")return Results.File(Path.Combine(root,"admin-sw.js"),"text/javascript");
   if(leaf=="companion-login.js")return Results.File(Path.Combine(root,leaf),"text/javascript");
   if(string.IsNullOrEmpty(leaf)){
    if(browsers.Resolve(c)==null)return Results.File(Path.Combine(root,"companion-login.html"),"text/html");
    var html=File.ReadAllText(Path.Combine(root,"index.html")).Replace("</head>","<link rel=\"manifest\" href=\"/companion/manifest.webmanifest\"><link rel=\"apple-touch-icon\" href=\"/account/library-icon-192.png\"><link rel=\"stylesheet\" href=\"companion.css\"><script src=\"companion-boot.js\"></script></head>").Replace("href=\"/help.html\"","href=\"help.html\"");return Results.Content(html,"text/html");
   }
   var files=new HashSet<string>{"server-updates.js","dashboard-shell.js","dashboard-shell.css","ui-icons.js","form-workflow.js","library-artwork.js","library-artwork.css","public-connection.js","network-hosting.js","patron-cards.js","self-service-admin.js","scanner-ui.js","library-insights.js","appearance.js","portable-backups.js","backup-verification.js","catalog-import.js","renewals.js","theme-branding.js","theme-palette.js","theme-editor.js","sidebar-artwork.js","dashboard-accounts.js","admin-dashboard.js","admin-pages.js","admin-tool-inventory.js","settings-navigation.js","title-fit.js","admin-shell.css","reading-features.js","reading-list.js","app.js","companion-boot.js","companion.css","library-branding.js","book-about.js","styles.css","library.js","copy-labels.js","camera.js","qr.js","qrcodegen.js","devices.js","history.js","quick-start.html","quick-start.css","quick-start.js","guide/catalog.png","guide/add-book.png","guide/checkout.png","help.html","help.js","help.json","favicon.svg","favicon.ico","cover-credit.js","powered-by-google.png","vendor/zxing-browser-0.2.1.min.js","push-client.js"};
   if(!files.Contains(leaf)||browsers.Resolve(c)==null)return Results.NotFound();var type=leaf.EndsWith(".js")?"text/javascript":leaf.EndsWith(".css")?"text/css":leaf.EndsWith(".html")?"text/html":leaf.EndsWith(".json")?"application/json":leaf.EndsWith(".png")?"image/png":leaf.EndsWith(".svg")?"image/svg+xml":"image/x-icon";
   return Results.File(Path.Combine(root,leaf),type);
  });
 }
}
