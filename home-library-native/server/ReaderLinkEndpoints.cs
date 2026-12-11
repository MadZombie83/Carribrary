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
 public static void Map(WebApplication app,Settings settings,Store store,BorrowerAccounts accounts,ReaderLinkStore links){
  bool Public(HttpContext c)=>c.Connection.LocalPort==settings.CatalogPort&&settings.PublicCatalogOrigin!="";
  string Origin()=>settings.PublicCatalogOrigin.TrimEnd('/');
  ReaderLink BearerLink(HttpContext c){var link=links.Resolve(Bearer(c))??throw new LibraryError("This reading link is invalid or was revoked.",401);if(link.Revoked!=0)throw new LibraryError("This reading link was revoked in Carribrary.",401);return link;}
  app.MapPost("/account/reader-link/code",(JsonElement input,HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var account=AccountEndpoints.Account(c,accounts);var reader=BorrowerAccounts.ApprovedReader(account,store);
   return Results.Json(links.IssueCode(reader,Origin(),store),Library.Json);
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
   return Results.Json(links.ReaderProgress(reader,Field(input,"entryId"),Number(input,"currentPage"),Number(input,"totalPages"),Long(input,"expectedRevision"),store),Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapPost("/reader-link/claim",(JsonElement input,HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   return Results.Json(links.Claim(Field(input,"code"),Origin(),Field(input,"clientName"),store,accounts),Library.Json);
  }).RequireRateLimiting("account-login");
  app.MapGet("/reader-link/state",(HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var link=BearerLink(c);return Results.Json(links.State(link,store,Origin()),Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapPost("/reader-link/revoke",(HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   links.RevokeSelf(BearerLink(c));return Results.Json(new{revoked=true},Library.Json);
  }).RequireRateLimiting("personal-reading");
  app.MapPost("/reader-link/progress",(JsonElement input,HttpContext c)=>{
   if(!Public(c))return Results.NotFound();
   var link=BearerLink(c);
   var write=new ReaderProgressWrite(Field(input,"entryId"),Field(input,"copyId"),Number(input,"currentPage"),Number(input,"totalPages"),Long(input,"expectedRevision"),Field(input,"requestId"));
   return Results.Json(links.Update(link,write,store),Library.Json);
  }).RequireRateLimiting("personal-reading");
 }
}
