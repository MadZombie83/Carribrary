using System.Text.Json;
namespace HomeLibrary;
// Reader-scoped endpoints. The claim endpoint is called by a household server,
// not a browser, so it uses a one-time code and returns one reader's token. It
// never accepts a password and never exposes library-wide records.
public static class ReaderLinkEndpoints {
 static string Bearer(HttpContext c){var header=c.Request.Headers.Authorization.ToString();if(!header.StartsWith("Bearer ",StringComparison.Ordinal))throw new LibraryError("This reading link needs its private token.",401);var token=header[7..].Trim();if(token.Length!=43)throw new LibraryError("This reading link is invalid or was revoked.",401);return token;}
 static string Field(JsonElement e,string name)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(name,out var value)&&value.ValueKind==JsonValueKind.String?value.GetString()??"":"";
 static int Number(JsonElement e,string name){if(e.ValueKind!=JsonValueKind.Object||!e.TryGetProperty(name,out var value)||value.ValueKind!=JsonValueKind.Number||!value.TryGetInt32(out var number))throw new LibraryError("Enter a whole page number.");return number;}
 static long Long(JsonElement e,string name){if(e.ValueKind!=JsonValueKind.Object||!e.TryGetProperty(name,out var value)||value.ValueKind!=JsonValueKind.Number||!value.TryGetInt64(out var number))throw new LibraryError("Refresh the book before saving.");return number;}
 public static void Map(WebApplication app,Settings settings,Store store,BorrowerAccounts accounts,ReaderLinkStore links,Func<HttpContext,bool> admin,Func<HttpContext,bool> mobile){
  bool Public(HttpContext c)=>c.Connection.LocalPort==settings.CatalogPort&&settings.PublicCatalogOrigin!="";
  string Origin()=>settings.PublicCatalogOrigin.TrimEnd('/');
  ReaderLink BearerLink(HttpContext c){var link=links.Resolve(Bearer(c))??throw new LibraryError("This reading link is invalid or was revoked.",401);if(link.Revoked!=0)throw new LibraryError("This reading link was revoked in Carribrary.",401);return link;}
  app.MapPost("/account/reader-link/code",(JsonElement input,HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var account=AccountEndpoints.Account(c,accounts);var reader=BorrowerAccounts.ApprovedReader(account,store);
   return Results.Json(links.IssueCode(reader,Origin(),store,accounts,account.Id),Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapGet("/account/reader-links",(HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var account=AccountEndpoints.Account(c,accounts);var reader=BorrowerAccounts.ApprovedReader(account,store);
   return Results.Json(new{links=links.List(reader),entries=links.Shelf(reader,store)},Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapPost("/account/reader-links/revoke",(JsonElement input,HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var account=AccountEndpoints.Account(c,accounts);var reader=BorrowerAccounts.ApprovedReader(account,store);
   links.Revoke(reader,Field(input,"linkId"));
   return Results.Json(new{revoked=true,links=links.List(reader)},Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapPost("/account/reader-link/progress",(JsonElement input,HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var account=AccountEndpoints.Account(c,accounts);var reader=BorrowerAccounts.ApprovedReader(account,store);
   return Results.Json(accounts.WithActiveAccount(account.Id,store,approved=>links.ReaderProgress(approved.ReaderId,Field(input,"entryId"),Number(input,"currentPage"),Number(input,"totalPages"),Long(input,"expectedRevision"),store)),Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapPost("/reader-link/claim",(JsonElement input,HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   return Results.Json(links.Claim(Field(input,"code"),Origin(),Field(input,"clientName"),store,accounts),Library.Json);
  }).RequireRateLimiting("account-login");
  app.MapGet("/reader-link/state",(HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var link=BearerLink(c);return Results.Json(links.State(link,store,Origin(),accounts),Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapPost("/reader-link/revoke",(HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var link=BearerLink(c);links.Revoke(link.ReaderId,link.Id);return Results.Json(new{revoked=true},Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapPost("/reader-link/progress",(JsonElement input,HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var link=BearerLink(c);
   var write=new ReaderProgressWrite(Field(input,"entryId"),Field(input,"copyId"),Number(input,"currentPage"),Number(input,"totalPages"),Long(input,"expectedRevision"),Field(input,"requestId"));
   return Results.Json(links.Update(link,write,store,accounts),Library.Json);
  }).RequireRateLimiting("personal-reading");
  // Household profiles have no borrower account. An admin or paired phone can
  // issue the same one-time code from the reader profile. Borrower-linked
  // profiles stay on the account flow so an admin cannot bypass that control.
  foreach(var prefix in new[]{"/api","/mobile"}){
   bool Allowed(HttpContext c)=>prefix=="/api"?admin(c):mobile(c);
   ReaderProfile Household(string readerId){
    var reader=store.AdminRead().State.Readers.Find(r=>r.Id==readerId)??throw new LibraryError("Choose an existing reader.",404);
    if(reader.BorrowerId!="")throw new LibraryError("Family Command Center sharing for a borrower account is managed from that account's Connected reading settings.",403);
    return reader;
   }
   app.MapGet(prefix+"/readers/{readerId}/fcc-links",(string readerId,HttpContext c)=>{
    if(!Allowed(c))return Results.NotFound();
    Household(readerId);
    return Results.Json(new{links=links.List(readerId),configured=settings.PublicCatalogOrigin!=""},Library.Json);
   }).RequireRateLimiting("personal-reading");
   app.MapPost(prefix+"/readers/{readerId}/fcc-code",(string readerId,HttpContext c)=>{
    if(!Allowed(c))return Results.NotFound();
    Household(readerId);
    if(settings.PublicCatalogOrigin=="")throw new LibraryError("Configure public HTTPS sharing first, then create a Family Command Center code.");
    return Results.Json(links.IssueCode(readerId,settings.PublicCatalogOrigin,store,accounts),Library.Json);
   }).RequireRateLimiting("personal-reading");
   app.MapPost(prefix+"/readers/{readerId}/fcc-links/revoke",(string readerId,JsonElement input,HttpContext c)=>{
    if(!Allowed(c))return Results.NotFound();
    Household(readerId);
    links.Revoke(readerId,Field(input,"linkId"));
    return Results.Json(new{revoked=true,links=links.List(readerId)},Library.Json);
   }).RequireRateLimiting("personal-reading");
  }
 }
}
