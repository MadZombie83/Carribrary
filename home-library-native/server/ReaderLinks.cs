using Microsoft.Data.Sqlite;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace HomeLibrary;
public sealed record ReaderLink(string Id,string ReaderId,string Label,long Created,long LastUsed,long Revoked);
public sealed record ReaderProgressWrite(string EntryId,string CopyId,int CurrentPage,int TotalPages,long ExpectedRevision,string RequestId);
// Mirror metadata only. Status, pages and finish date always come from the
// reader's real ReadingEntries record; this table adds the link revision that
// lets a linked app detect an edit made in Carribrary's normal views.
sealed record LinkMirror(string EntryId,string CopyId,string Status,int Current,int Total,long Revision,string Updated,string Finished);
// A linked app gets one revocable token for one reader. The token is hashed at
// rest and can read or change only that reader's current reading entry. Notes,
// history and the encrypted personal vault stay outside this store.
public sealed class ReaderLinkStore:IDisposable {
 const string Alphabet="ABCDEFGHJKMNPQRSTVWXYZ23456789";
 readonly object gate=new();readonly SqliteConnection db;
 public ReaderLinkStore(string directory){Directory.CreateDirectory(directory);db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.Combine(directory,"reader-links.sqlite")}.ToString());db.Open();Run("PRAGMA journal_mode=WAL; PRAGMA secure_delete=ON; PRAGMA synchronous=FULL; CREATE TABLE IF NOT EXISTS link_codes(hash TEXT PRIMARY KEY,reader TEXT NOT NULL,created INTEGER NOT NULL,expires INTEGER NOT NULL,used INTEGER NOT NULL DEFAULT 0); CREATE TABLE IF NOT EXISTS links(id TEXT PRIMARY KEY,reader TEXT NOT NULL,label TEXT NOT NULL,token TEXT NOT NULL UNIQUE,created INTEGER NOT NULL,last_used INTEGER NOT NULL DEFAULT 0,revoked INTEGER NOT NULL DEFAULT 0); CREATE TABLE IF NOT EXISTS progress(entry TEXT PRIMARY KEY,reader TEXT NOT NULL,copy TEXT NOT NULL,status TEXT NOT NULL,current INTEGER NOT NULL,total INTEGER NOT NULL,revision INTEGER NOT NULL,updated TEXT NOT NULL,finished TEXT NOT NULL DEFAULT '',UNIQUE(reader,copy)); CREATE TABLE IF NOT EXISTS receipts(link TEXT NOT NULL,request TEXT NOT NULL,hash TEXT NOT NULL,result TEXT NOT NULL,PRIMARY KEY(link,request));");if(!OperatingSystem.IsWindows())try{File.SetUnixFileMode(Path.Combine(directory,"reader-links.sqlite"),UnixFileMode.UserRead|UnixFileMode.UserWrite);}catch(IOException){}catch(UnauthorizedAccessException){}}
 static long Now=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
 static string NowIso()=>DateTimeOffset.UtcNow.ToString("O");
 static string Token()=>Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_');
 static string Digest(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 static string Code()=>new(Enumerable.Range(0,8).Select(_=>Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]).ToArray());
 static string Clean(string? value)=>Regex.Replace((value??"").Trim().ToUpperInvariant(),@"[\s-]","");
 static string Label(string? value){var label=(value??"").Trim();if(label.Length==0)label="Family Command Center";if(label.Length>80||label.Any(char.IsControl))throw new LibraryError("Enter a device name of 1–80 characters.");return label;}
 static bool LocalHost(string host){if(host.Equals("localhost",StringComparison.OrdinalIgnoreCase))return true;if(!IPAddress.TryParse(host.Trim('[',']'),out var ip))return host.EndsWith(".local",StringComparison.OrdinalIgnoreCase)||host.EndsWith(".lan",StringComparison.OrdinalIgnoreCase)||host.EndsWith(".internal",StringComparison.OrdinalIgnoreCase);if(IPAddress.IsLoopback(ip))return true;var b=ip.GetAddressBytes();if(b.Length==4)return b[0]==10||b[0]==127||(b[0]==192&&b[1]==168)||(b[0]==172&&b[1]>=16&&b[1]<=31)||(b[0]==169&&b[1]==254);return ip.IsIPv6LinkLocal||(b[0]&0xfe)==0xfc;}
 static string Origin(string value){if(!Uri.TryCreate((value??"").Trim(),UriKind.Absolute,out var uri)||uri.Host==""||uri.AbsolutePath!="/"||uri.UserInfo!=""||uri.Query!=""||uri.Fragment!="")throw new LibraryError("Reader links need a public HTTPS address.");if(uri.Scheme!="https"&&!(uri.Scheme=="http"&&LocalHost(uri.Host)))throw new LibraryError("Remote reader links need HTTPS. HTTP is accepted only on this machine or the home network.");return uri.GetLeftPart(UriPartial.Authority);}
 void Run(string sql,params (string,object)[] values){using var c=db.CreateCommand();c.CommandText=sql;foreach(var (name,value) in values)c.Parameters.AddWithValue(name,value);c.ExecuteNonQuery();}
 SqliteCommand Command(SqliteConnection connection,string sql,params (string,object)[] values){var c=connection.CreateCommand();c.CommandText=sql;foreach(var (name,value) in values)c.Parameters.AddWithValue(name,value);return c;}
 ReaderLink Link(SqliteDataReader r)=>new(r.GetString(0),r.GetString(1),r.GetString(2),r.GetInt64(3),r.GetInt64(4),r.GetInt64(5));
 static string Iso(long seconds)=>DateTimeOffset.FromUnixTimeSeconds(seconds).ToString("O");
 public object IssueCode(string readerId,string origin,Store store,int ttlSeconds=600){lock(gate){
  if(!store.Read().State.Readers.Any(r=>r.Id==readerId))throw new LibraryError("Choose an existing reader.",404);
  origin=Origin(origin);var code=Code();var normalized=Clean(code);var created=Now;var expires=created+Math.Max(1,ttlSeconds);
  Run("DELETE FROM link_codes WHERE expires<$now-3600",("$now",created));
  Run("INSERT INTO link_codes(hash,reader,created,expires,used) VALUES($hash,$reader,$created,$expires,0)",("$hash",Digest(normalized)),("$reader",readerId),("$created",created),("$expires",expires));
  return new{code=code[..4]+"-"+code[4..],expiresAt=Iso(expires),serverUrl=origin,readerName=store.Read().State.Readers.Find(r=>r.Id==readerId)?.Name??"",libraryName=store.Read().State.LibraryName};
 }}
 public object Claim(string code,string origin,string clientName,Store store,BorrowerAccounts accounts){lock(gate){
  origin=Origin(origin);var normalized=Clean(code);if(normalized.Length!=8||normalized.Any(c=>!Alphabet.Contains(c)))throw new LibraryError("This link code is invalid or has expired.",401);
  Run("BEGIN IMMEDIATE");try{
   string readerId="";long expires=0;int used=1;
   using(var lookup=Command(db,"SELECT reader,expires,used FROM link_codes WHERE hash=$hash",("$hash",Digest(normalized))))using(var row=lookup.ExecuteReader()){if(row.Read()){readerId=row.GetString(0);expires=row.GetInt64(1);used=row.GetInt32(2);} }
   if(readerId==""||used!=0||expires<Now)throw new LibraryError("This link code is invalid or has expired.",401);
   using(var consume=Command(db,"UPDATE link_codes SET used=1 WHERE hash=$hash AND used=0 AND expires>=$now",("$hash",Digest(normalized)),("$now",Now)))if(consume.ExecuteNonQuery()!=1)throw new LibraryError("This link code is invalid or has expired.",401);
   var state=store.Read().State;var reader=state.Readers.Find(r=>r.Id==readerId)??throw new LibraryError("This reading profile is unavailable.",401);
   // A household profile has no sign-in account. The one-time code is its authorization.
   // If this profile is linked to an account, keep the approval check at claim time.
   var account=accounts.List().Find(a=>a.ReaderId==readerId);
   if(account!=null)BorrowerAccounts.ApprovedReader(account,store);
   var id=Guid.NewGuid().ToString("N");var token=Token();var label=Label(clientName);var created=Now;
   using(var insert=Command(db,"INSERT INTO links(id,reader,label,token,created,last_used,revoked) VALUES($id,$reader,$label,$token,$created,0,0)",("$id",id),("$reader",readerId),("$label",label),("$token",Digest(token)),("$created",created)))insert.ExecuteNonQuery();
   SyncLocked(readerId,state);
   Run("COMMIT");
   return new{linkId=id,serverUrl=origin,libraryName=state.LibraryName,readerId,readerName=reader.Name,token,scopes=new[]{"reading:read","reading:write"},label};
  }catch{Run("ROLLBACK");throw;}
 }}
 public ReaderLink? Resolve(string token){lock(gate){if(token.Length!=43)return null;using var c=Command(db,"SELECT id,reader,label,created,last_used,revoked FROM links WHERE token=$token",("$token",Digest(token)));using var r=c.ExecuteReader();return r.Read()?Link(r):null;}}
 public object[] List(string readerId){lock(gate){using var c=Command(db,"SELECT id,reader,label,created,last_used,revoked FROM links WHERE reader=$reader ORDER BY created DESC",("$reader",readerId));using var r=c.ExecuteReader();var rows=new List<object>();while(r.Read()){var link=Link(r);rows.Add(new{id=link.Id,label=link.Label,createdAt=Iso(link.Created),lastUsedAt=link.LastUsed==0?"":Iso(link.LastUsed),revoked=link.Revoked!=0});}return rows.ToArray();}}
 public void Revoke(string readerId,string linkId){lock(gate){using var c=Command(db,"UPDATE links SET revoked=1 WHERE id=$id AND reader=$reader",("$id",linkId),("$reader",readerId));if(c.ExecuteNonQuery()!=1)throw new LibraryError("That connected app was not found.",404);}}
 public void RevokeSelf(ReaderLink link){lock(gate)Run("UPDATE links SET revoked=1 WHERE id=$id",("$id",link.Id));}
 public void RevokeAll(string readerId){lock(gate)Run("UPDATE links SET revoked=1 WHERE reader=$reader AND revoked=0",("$reader",readerId));}
 public object State(ReaderLink link,Store store,string origin){lock(gate){
  if(link.Revoked!=0)throw new LibraryError("This reading link was revoked. Connect again from Carribrary.",401);
  var snapshot=store.Read();var reader=snapshot.State.Readers.Find(r=>r.Id==link.ReaderId)??throw new LibraryError("This reading profile is unavailable.",401);
  var entries=EntriesLocked(link.ReaderId,snapshot.State);Run("UPDATE links SET last_used=$now WHERE id=$id",("$now",Now),("$id",link.Id));
  var year=DateTime.Now.Year;var yearStart=year.ToString("D4")+"-";
  var completed=snapshot.State.ReadingEntries.Count(e=>e.ReaderId==link.ReaderId&&e.Status=="finished"&&e.FinishedDate.StartsWith(yearStart,StringComparison.Ordinal));
  var loans=snapshot.State.Loans.Where(l=>reader.BorrowerId!=""&&l.BorrowerId==reader.BorrowerId&&(l.ReturnedDate==null||string.CompareOrdinal(l.ReturnedDate,DateOnly.FromDateTime(DateTime.Now.AddDays(-90)).ToString("yyyy-MM-dd"))>=0)).OrderBy(l=>l.ReturnedDate==null?0:1).ThenBy(l=>l.DueDate).Select(l=>{var book=snapshot.State.Books.Find(b=>b.Id==l.CopyId);return new{loanId=l.Id,copyId=l.CopyId,title=book?.Title??"",author=book?.Author??"",coverUrl=book?.CoverUrl??"",checkoutDate=l.CheckoutDate,dueDate=l.DueDate,returnedDate=l.ReturnedDate??"",overdue=l.ReturnedDate==null&&l.DueDate!=""&&string.CompareOrdinal(l.DueDate,Library.Today)<0,renewalCount=l.Renewals.Count};}).ToArray();
  var requests=snapshot.State.Requests.Where(r=>r.ReaderId==link.ReaderId).ToDictionary(r=>r.Id);
  var holds=snapshot.State.Holds.Where(h=>h.RequestId!=""?requests.ContainsKey(h.RequestId):h.BorrowerId==reader.BorrowerId&&reader.BorrowerId!="").Select(h=>{var book=snapshot.State.Books.Find(b=>b.Id==h.CopyId);var request=h.RequestId!=""&&requests.TryGetValue(h.RequestId,out var r)?r.Status:"";return new{holdId=h.Id,requestId=h.RequestId,copyId=h.CopyId,title=book?.Title??"",author=book?.Author??"",stage=h.Stage,status=request,createdAt=h.CreatedAt};}).ToArray();
  return new{serverUrl=Origin(origin),libraryName=snapshot.State.LibraryName,readerId=link.ReaderId,readerName=reader.Name,updatedAt=DateTimeOffset.UtcNow.ToString("O"),year,annualGoal=reader.AnnualGoals.TryGetValue(year,out var goal)?goal:0,completedThisYear=completed,entries,loans,holds};
 }}
 public object[] Shelf(string readerId,Store store){lock(gate){
  var state=store.Read().State;if(state.Readers.Find(r=>r.Id==readerId)==null)throw new LibraryError("Choose an existing reader.",404);
  return EntriesLocked(readerId,state).ToArray();
 }}
 List<object> EntriesLocked(string readerId,LibraryState state){
  var reader=state.Readers.Find(r=>r.Id==readerId);var borrower=reader?.BorrowerId??"";
  return SyncLocked(readerId,state).Select(row=>{
   var book=state.Books.Find(b=>b.Id==row.CopyId);var entry=state.ReadingEntries.Find(e=>e.ReaderId==readerId&&e.CopyId==row.CopyId);var loan=borrower==""?null:state.Loans.Find(l=>l.CopyId==row.CopyId&&l.BorrowerId==borrower&&l.ReturnedDate==null);
   var status=entry?.Status??row.Status;var current=entry?.CurrentPage??row.Current;var total=entry?.TotalPages??row.Total;var finished=entry?.FinishedDate??row.Finished;
   return (object)new{entryId=row.EntryId,copyId=row.CopyId,title=book?.Title??"",author=book?.Author??"",status,currentPage=current,totalPages=total,unit="page",revision=row.Revision,updatedAt=row.Updated,finishedAt=finished,dueDate=loan?.DueDate??"",coverUrl=book?.CoverUrl??"",rating=entry?.Rating??0,startedDate=entry?.StartedDate??"",sessions=entry?.Sessions.Select(s=>new{id=s.Id,startedDate=s.StartedDate,finishedDate=s.FinishedDate,currentPage=s.CurrentPage,totalPages=s.TotalPages,rating=s.Rating}).ToArray()??[],annotationCount=entry?.Annotations.Count??0};
  }).ToList();
 }
 // ReadingEntries is the authority. This method mirrors each real entry, drops
 // mirror rows whose record or loan disappeared, and adds a synthetic row for
 // an active loan that has no reading entry yet. A changed real entry advances
 // the link revision so a stale linked-app page cannot overwrite it.
 List<LinkMirror> SyncLocked(string readerId,LibraryState state){
  var reader=state.Readers.Find(r=>r.Id==readerId);var borrower=reader?.BorrowerId??"";
  var entries=state.ReadingEntries.Where(e=>e.ReaderId==readerId).ToList();
  var active=borrower==""?new List<Loan>():state.Loans.Where(l=>l.BorrowerId==borrower&&l.ReturnedDate==null).ToList();
  var activeByCopy=active.GroupBy(l=>l.CopyId).ToDictionary(g=>g.Key,g=>g.First().Id);
  var rows=new Dictionary<string,LinkMirror>(StringComparer.Ordinal);
  using(var c=Command(db,"SELECT entry,copy,status,current,total,revision,updated,finished FROM progress WHERE reader=$reader",("$reader",readerId)))using(var r=c.ExecuteReader())while(r.Read())rows[r.GetString(0)]=new(r.GetString(0),r.GetString(1),r.GetString(2),r.GetInt32(3),r.GetInt32(4),r.GetInt64(5),r.GetString(6),r.GetString(7));
  foreach(var row in rows.Values.ToArray()){
   var current=entries.Any(e=>e.CopyId==row.CopyId);var loanOnly=row.EntryId.StartsWith("loan:",StringComparison.Ordinal)&&activeByCopy.ContainsKey(row.CopyId);
   if(!current&&!loanOnly){Run("DELETE FROM progress WHERE reader=$reader AND entry=$entry",("$reader",readerId),("$entry",row.EntryId));rows.Remove(row.EntryId);}
  }
  foreach(var entry in entries){
   var match=rows.Values.FirstOrDefault(x=>x.CopyId==entry.CopyId);
   if(match!=null&&match.EntryId==entry.Id&&match.Status==entry.Status&&match.Current==entry.CurrentPage&&match.Total==entry.TotalPages&&match.Finished==entry.FinishedDate)continue;
   var revision=match==null?1:match.Revision+1;var updated=NowIso();
   if(match!=null){Run("DELETE FROM progress WHERE reader=$reader AND entry=$entry",("$reader",readerId),("$entry",match.EntryId));rows.Remove(match.EntryId);}
   var row=new LinkMirror(entry.Id,entry.CopyId,entry.Status,entry.CurrentPage,entry.TotalPages,revision,updated,entry.FinishedDate);
   Run("INSERT INTO progress(entry,reader,copy,status,current,total,revision,updated,finished) VALUES($entry,$reader,$copy,$status,$current,$total,$revision,$updated,$finished)",("$entry",row.EntryId),("$reader",readerId),("$copy",row.CopyId),("$status",row.Status),("$current",row.Current),("$total",row.Total),("$revision",row.Revision),("$updated",row.Updated),("$finished",row.Finished));
   rows[row.EntryId]=row;
  }
  foreach(var (copy,loanId) in activeByCopy){
   if(entries.Any(e=>e.CopyId==copy)||rows.Values.Any(x=>x.CopyId==copy))continue;
   var row=new LinkMirror("loan:"+loanId,copy,"reading",0,0,1,NowIso(),"");
   Run("INSERT INTO progress(entry,reader,copy,status,current,total,revision,updated,finished) VALUES($entry,$reader,$copy,$status,$current,$total,$revision,$updated,$finished)",("$entry",row.EntryId),("$reader",readerId),("$copy",row.CopyId),("$status",row.Status),("$current",row.Current),("$total",row.Total),("$revision",row.Revision),("$updated",row.Updated),("$finished",row.Finished));
   rows[row.EntryId]=row;
  }
  return rows.Values.OrderBy(x=>x.Status=="reading"?0:x.Status=="want"?1:2).ThenByDescending(x=>x.Updated,StringComparer.Ordinal).ToList();
 }
 // Upgrade rows saved by the earlier page-only bridge. A row with no real
 // reading entry but real page data becomes a ReadingEntries record once.
 public void Migrate(Store store){lock(gate){
  var rows=new List<(string Reader,string Entry,string Copy,string Status,int Current,int Total,string Finished)>();
  using(var c=Command(db,"SELECT reader,entry,copy,status,current,total,finished FROM progress"))using(var r=c.ExecuteReader())while(r.Read())rows.Add((r.GetString(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt32(4),r.GetInt32(5),r.GetString(6)));
  foreach(var item in rows){
   var snapshot=store.Read();var state=snapshot.State;
   if(!state.Readers.Any(x=>x.Id==item.Reader)||state.Books.All(x=>x.Id!=item.Copy)||state.ReadingEntries.Any(x=>x.ReaderId==item.Reader&&x.CopyId==item.Copy))continue;
   if(item.Current<=0&&item.Total<=0&&item.Status!="finished")continue;
   var status=item.Status=="finished"?"finished":"reading";
   var finished=status=="finished"?(DateOnly.TryParseExact(item.Finished,"yyyy-MM-dd",out _)&&string.CompareOrdinal(item.Finished,Library.Today)<=0?item.Finished:Library.Today):"";
   var started=status=="finished"&&finished!=""?finished:Library.Today;
   for(var retry=0;retry<4;retry++){
    try{store.Apply(new("saveReading",JsonSerializer.SerializeToElement(new{readerId=item.Reader,copyId=item.Copy,status,startedDate=started,finishedDate=finished,rating=0,notes="",currentPage=item.Current,totalPages=item.Total},Library.Json),snapshot.Revision));break;}
    catch(LibraryError error) when(error.Status==409&&retry<3){snapshot=store.Read();state=snapshot.State;}
    catch(LibraryError){break;}
   }
   var saved=store.Read().State.ReadingEntries.Find(x=>x.ReaderId==item.Reader&&x.CopyId==item.Copy);
   if(saved!=null)Run("UPDATE progress SET entry=$entry,status=$status,current=$current,total=$total,finished=$finished,updated=$updated WHERE entry=$old AND reader=$reader",("$entry",saved.Id),("$status",saved.Status),("$current",saved.CurrentPage),("$total",saved.TotalPages),("$finished",saved.FinishedDate),("$updated",NowIso()),("$old",item.Entry),("$reader",item.Reader));
  }
 }}
 public object Update(ReaderLink link,ReaderProgressWrite input,Store store){lock(gate){
  if(link.Revoked!=0)throw new LibraryError("This reading link was revoked. Connect again from Carribrary.",401);
  if(string.IsNullOrWhiteSpace(input.RequestId)||input.RequestId.Length>120)throw new LibraryError("A valid request ID is required.");
  if(input.CurrentPage<0||input.TotalPages<0||input.TotalPages>100000||input.CurrentPage>100000||(input.TotalPages>0&&input.CurrentPage>input.TotalPages))throw new LibraryError("Pages must be whole numbers from 0 to 100000, with current page no greater than total.");
  var copy=Library.Copy(input.CopyId);var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(input,Library.Json))));
  var snapshot=store.Read();var book=snapshot.State.Books.Find(b=>b.Id==copy)??throw new LibraryError("Choose an existing catalog book.",404);
   Run("BEGIN IMMEDIATE");try{
    using(var receipt=Command(db,"SELECT hash,result FROM receipts WHERE link=$link AND request=$request",("$link",link.Id),("$request",input.RequestId))){using var r=receipt.ExecuteReader();if(r.Read()){if(r.GetString(0)!=hash)throw new LibraryError("This request ID was already used for a different change.",409);var prior=JsonSerializer.Deserialize<JsonElement>(r.GetString(1));r.Close();Run("COMMIT");return prior;}}
    if(input.ExpectedRevision<0)throw new LibraryError("Refresh the book before saving.",409);
    LinkMirror? FindRow(List<LinkMirror> list)=>list.Find(x=>x.EntryId==input.EntryId&&x.CopyId==book.Id)??(input.EntryId.StartsWith("loan:",StringComparison.Ordinal)?list.Find(x=>x.CopyId==book.Id):null);
    var rows=SyncLocked(link.ReaderId,snapshot.State);
    var row=FindRow(rows)??throw new LibraryError("This book is not on the reader's linked shelf.",404);
    var nextTotal=input.TotalPages>0?input.TotalPages:row.Total;var nextCurrent=input.CurrentPage;
    var status=nextTotal>0&&nextCurrent>=nextTotal?"finished":"reading";
    if(input.ExpectedRevision!=row.Revision){
     if(row.Revision==input.ExpectedRevision+1&&row.Current==nextCurrent&&row.Total==nextTotal&&row.Status==status){
      var replay=Entry(row.EntryId,book,row.Status,row.Current,row.Total,row.Revision,row.Updated,row.Finished,link.ReaderId,snapshot.State);
      using var saveReplay=Command(db,"INSERT INTO receipts(link,request,hash,result) VALUES($link,$request,$hash,$result)",("$link",link.Id),("$request",input.RequestId),("$hash",hash),("$result",JsonSerializer.Serialize(replay,Library.Json)));saveReplay.ExecuteNonQuery();Run("COMMIT");return replay;
     }
     throw new LibraryError("Reading progress changed in Carribrary. Refresh before saving so a newer page is not overwritten.",409);
    }
    object? result=null;var state=snapshot.State;var stateRevision=snapshot.Revision;
    for(var retry=0;retry<4;retry++){
     var existing=state.ReadingEntries.Find(e=>e.ReaderId==link.ReaderId&&e.CopyId==book.Id);
     var started=existing?.StartedDate??"";var finished=existing?.FinishedDate??"";
     if(status=="finished"&&finished=="")finished=Library.Today;
     if(started==""&&(nextCurrent>0||status=="finished"))started=Library.Today;
     var payload=new{readerId=link.ReaderId,copyId=book.Id,status,startedDate=started,finishedDate=finished,rating=existing?.Rating??0,notes=existing?.Notes??"",currentPage=nextCurrent,totalPages=nextTotal};
     try{store.Apply(new("saveReading",JsonSerializer.SerializeToElement(payload,Library.Json),stateRevision));}
     catch(LibraryError error) when(error.Status==409&&retry<3){
      var fresh=store.Read();state=fresh.State;stateRevision=fresh.Revision;
      var refreshed=FindRow(SyncLocked(link.ReaderId,state))??throw new LibraryError("This book is not on the reader's linked shelf.",404);
      if(input.ExpectedRevision!=refreshed.Revision)throw new LibraryError("Reading progress changed in Carribrary. Refresh before saving so a newer page is not overwritten.",409);
      row=refreshed;continue;
     }
     var updated=store.Read().State;
     var saved=updated.ReadingEntries.Find(e=>e.ReaderId==link.ReaderId&&e.CopyId==book.Id)??throw new LibraryError("Carribrary did not save the reading entry.",500);
     var revision=row.Revision+1;var stamp=NowIso();
     Run("DELETE FROM progress WHERE reader=$reader AND entry=$entry",("$reader",link.ReaderId),("$entry",row.EntryId));
     Run("INSERT INTO progress(entry,reader,copy,status,current,total,revision,updated,finished) VALUES($entry,$reader,$copy,$status,$current,$total,$revision,$updated,$finished)",("$entry",saved.Id),("$reader",link.ReaderId),("$copy",book.Id),("$status",saved.Status),("$current",saved.CurrentPage),("$total",saved.TotalPages),("$revision",revision),("$updated",stamp),("$finished",saved.FinishedDate));
     result=Entry(saved.Id,book,saved.Status,saved.CurrentPage,saved.TotalPages,revision,stamp,saved.FinishedDate,link.ReaderId,updated);break;
    }
    if(result==null)throw new LibraryError("Carribrary changed while saving. Refresh and try again.",409);
    using var save=Command(db,"INSERT INTO receipts(link,request,hash,result) VALUES($link,$request,$hash,$result)",("$link",link.Id),("$request",input.RequestId),("$hash",hash),("$result",JsonSerializer.Serialize(result,Library.Json)));save.ExecuteNonQuery();
    Run("COMMIT");return result;
  }catch{Run("ROLLBACK");throw;}
 }}
 public object ReaderProgress(string readerId,string entryId,int currentPage,int totalPages,long expectedRevision,Store store){lock(gate){
  var link=new ReaderLink("reader-ui",readerId,"Carribrary",Now,Now,0);var state=store.Read().State;
  var row=SyncLocked(readerId,state).Find(x=>x.EntryId==entryId)??throw new LibraryError("This book is not on the linked shelf.",404);
  return Update(link,new ReaderProgressWrite(entryId,row.CopyId,currentPage,totalPages,expectedRevision,Guid.NewGuid().ToString("N")),store);
 }}
 object Entry(string entryId,Book book,string status,int current,int total,long revision,string updated,string finished,string readerId,LibraryState state){
  var reader=state.Readers.Find(r=>r.Id==readerId);var loan=reader?.BorrowerId==""?null:state.Loans.Find(l=>l.CopyId==book.Id&&l.BorrowerId==reader!.BorrowerId&&l.ReturnedDate==null);var legacy=state.ReadingEntries.Find(e=>e.ReaderId==readerId&&e.CopyId==book.Id);
  return new{entryId,copyId=book.Id,title=book.Title,author=book.Author,status,currentPage=current,totalPages=total,unit="page",revision,updatedAt=updated,finishedAt=finished,dueDate=loan?.DueDate??"",coverUrl=book.CoverUrl,rating=legacy?.Rating??0,startedDate=legacy?.StartedDate??"",sessions=legacy?.Sessions.Select(s=>new{id=s.Id,startedDate=s.StartedDate,finishedDate=s.FinishedDate,currentPage=s.CurrentPage,totalPages=s.TotalPages,rating=s.Rating}).ToArray()??[],annotationCount=legacy?.Annotations.Count??0};
 }
 public void Dispose(){lock(gate)db.Dispose();}
}
