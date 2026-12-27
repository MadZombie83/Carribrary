using HomeLibrary;using Microsoft.AspNetCore.DataProtection;using Microsoft.Data.Sqlite;using System.Text.Json;
public static class ReaderLinkTests {
 static void Check(bool ok,string why){if(!ok)throw new Exception("Reader link: "+why);}
 static void Bad(Action action,int? status=null){try{action();throw new Exception("Expected reader-link rejection");}catch(LibraryError e){if(status!=null)Check(e.Status==status,"expected status "+status);}}
 static JsonElement Obj(object value)=>JsonSerializer.SerializeToElement(value,Library.Json);
 public static void Run(string dir,IDataProtectionProvider protection){
  Directory.CreateDirectory(dir);using var links=new ReaderLinkStore(dir);using var store=new Store(dir,protection,links);using var accounts=new BorrowerAccounts(dir,links);
  JsonElement Change(string action,object input)=>JsonSerializer.SerializeToElement(store.Apply(new(action,Obj(input),store.Read().Revision)),Library.Json).GetProperty("result");
  Change("addBook",new{isbn="9780140328721",title="Matilda",author="Roald Dahl"});
  Change("addBook",new{isbn="9780141439518",title="Pride and Prejudice",author="Jane Austen"});
  Change("addBorrower",new{name="Household Reader",contact="reader@example.test"});
  Change("addBorrower",new{name="Friend Reader",contact="friend@example.test"});
  const string password="A long testing passphrase!";
  var one=accounts.Register(new("reader.one",password,"Reader One","reader@example.test","unused"));
  var two=accounts.Register(new("reader.two",password,"Reader Two","friend@example.test","unused"));
  accounts.Approve(new(one.Id,BorrowerId:"BR-0001"),store);accounts.Approve(new(two.Id,BorrowerId:"BR-0002"),store);
  var readerOne=BorrowerAccounts.ApprovedReader(accounts.Get(one.Id),store);var readerTwo=BorrowerAccounts.ApprovedReader(accounts.Get(two.Id),store);
  var dueDate=DateOnly.FromDateTime(DateTime.Now.AddDays(7)).ToString("yyyy-MM-dd");
  Change("checkout",new{copyId="BK-0001",borrowerId="BR-0001",checkoutDate=Library.Today,dueDate});
  Change("checkout",new{copyId="BK-0002",borrowerId="BR-0002",checkoutDate=Library.Today});
  Change("setReadingGoal",new{readerId=readerOne,year=DateTime.Now.Year,books=12});
  Change("saveReading",new{readerId=readerOne,copyId="BK-0001",status="finished",startedDate=Library.Today,finishedDate=Library.Today,currentPage=200,totalPages=200,rating=5});
  Change("startReread",new{readerId=readerOne,copyId="BK-0001"});
  Change("saveReading",new{readerId=readerOne,copyId="BK-0001",status="reading",startedDate=Library.Today,currentPage=10,totalPages=200,rating=4,notes="Private household note"});
  Change("saveReadingAnnotation",new{readerId=readerOne,copyId="BK-0001",kind="note",text="Private annotation must stay in Carribrary"});

  var issued=Obj(links.IssueCode(readerOne,"https://books.example",store,accounts,one.Id));var code=issued.GetProperty("code").GetString()!;
  Bad(()=>links.Claim(code,"http://books.example","FCC",store,accounts));
  var claimed=Obj(links.Claim(code,"https://books.example","Family Command Center",store,accounts));var tokenOne=claimed.GetProperty("token").GetString()!;var linkOne=claimed.GetProperty("linkId").GetString()!;
  Check(tokenOne.Length==43&&links.Resolve(tokenOne)?.ReaderId==readerOne,"claim returns one reader-scoped token");
  Bad(()=>links.Claim(code,"https://books.example","Again",store,accounts),401);
  var secondCode=Obj(links.IssueCode(readerTwo,"https://books.example",store,accounts,two.Id)).GetProperty("code").GetString()!;
  var claimedTwo=Obj(links.Claim(secondCode,"https://books.example","Friend FCC",store,accounts));var tokenTwo=claimedTwo.GetProperty("token").GetString()!;var linkTwo=claimedTwo.GetProperty("linkId").GetString()!;
  var household=JsonSerializer.Deserialize<ReaderProfile>(Change("addReader",new{name="Household Only"}),Library.Json)!;
  var householdCode=Obj(links.IssueCode(household.Id,"https://books.example",store,accounts)).GetProperty("code").GetString()!;
  var householdClaim=Obj(links.Claim(householdCode,"https://books.example","Household FCC",store,accounts));var householdToken=householdClaim.GetProperty("token").GetString()!;
  Check(links.Resolve(householdToken)?.ReaderId==household.Id,"household profile without an account can claim a code");
  var householdState=Obj(links.State(links.Resolve(householdToken)!,store,"https://books.example",accounts));
  Check(householdState.GetProperty("readerName").GetString()=="Household Only"&&householdState.GetProperty("entries").GetArrayLength()==0,"household link stays scoped to reading only");
  var a=Obj(links.State(links.Resolve(tokenOne)!,store,"https://books.example",accounts));
  var b=Obj(links.State(links.Resolve(tokenTwo)!,store,"https://books.example",accounts));
  Check(a.GetProperty("entries").GetArrayLength()==1&&a.GetProperty("entries")[0].GetProperty("title").GetString()=="Matilda","first reader sees only own current reading");
  Check(b.GetProperty("entries").GetArrayLength()==0,"a loan alone is not connected reading");
  void Keys(JsonElement value,params string[] allowed) =>
   Check(value.EnumerateObject().Select(p=>p.Name).ToHashSet().SetEquals(allowed),"connected response matches its allowlist");
  void EntryKeys(JsonElement value) => Keys(value,"entryId","copyId","title","status","currentPage","totalPages","unit","revision");
  Keys(a,"serverUrl","libraryName","readerId","readerName","entries");
  EntryKeys(a.GetProperty("entries")[0]);
  Check(!a.GetRawText().Contains("Private annotation")&&!a.GetRawText().Contains("Private household note"),"private notes and annotations are not exposed");
  Change("saveReading",new{readerId=readerTwo,copyId="BK-0002",status="reading",startedDate=Library.Today,currentPage=25,totalPages=300});
  var secondEntry=Obj(links.State(links.Resolve(tokenTwo)!,store,"https://books.example",accounts)).GetProperty("entries")[0];
  Check(secondEntry.GetProperty("title").GetString()=="Pride and Prejudice","second reader sees only their own progress");
  var entryOne=a.GetProperty("entries")[0].GetProperty("entryId").GetString()!;var revisionOne=a.GetProperty("entries")[0].GetProperty("revision").GetInt64();
  var request=Guid.NewGuid().ToString("N");
  var write=new ReaderProgressWrite(entryOne,"BK-0001",42,200,revisionOne,request);
  var first=Obj(links.Update(links.Resolve(tokenOne)!,write,store,accounts));Check(first.GetProperty("currentPage").GetInt32()==42&&first.GetProperty("revision").GetInt64()==revisionOne+1,"page update advances revision");
  EntryKeys(first);
  var repeated=Obj(links.Update(links.Resolve(tokenOne)!,write,store,accounts));EntryKeys(repeated);Check(repeated.GetProperty("revision").GetInt64()==revisionOne+1,"repeat submission is idempotent");
  Bad(()=>links.Update(links.Resolve(tokenOne)!,new(entryOne,"BK-0001",90,200,revisionOne,Guid.NewGuid().ToString("N")),store,accounts),409);
  Check(Obj(links.State(links.Resolve(tokenOne)!,store,"https://books.example",accounts)).GetProperty("entries")[0].GetProperty("currentPage").GetInt32()==42,"stale edit does not overwrite newer progress");
  var tracked=store.Read().State.ReadingEntries.Find(e=>e.ReaderId==readerOne&&e.CopyId=="BK-0001");
  Check(tracked?.Id==entryOne&&tracked.CurrentPage==42,"linked page update reaches Carribrary's real reading tracker");
  Check(tracked!=null&&tracked.Notes=="Private household note"&&tracked.Sessions.Count==1&&tracked.Annotations.Count==1,"linked page update preserves private notes and history");
  var normalView=JsonSerializer.SerializeToElement(ReadingAccess.View(store.Read(),readerOne),Library.Json);
  Check(normalView.GetProperty("entries")[0].GetProperty("currentPage").GetInt32()==42,"linked page update appears in Carribrary's normal reading view");
  var ui=Obj(links.ReaderProgress(readerOne,entryOne,80,200,revisionOne+1,store));Check(ui.GetProperty("currentPage").GetInt32()==80,"reader can update the linked page in Carribrary");
  var afterUi=store.Read().State.ReadingEntries.Find(e=>e.ReaderId==readerOne&&e.CopyId=="BK-0001");
  Check(afterUi?.Id==entryOne&&afterUi.CurrentPage==80,"page edit in Carribrary's reading page uses the same tracker");
  Check(afterUi!=null&&afterUi.Notes=="Private household note","page edit in Carribrary's reading page keeps private notes");
  Change("saveReading",new{readerId=readerOne,copyId="BK-0001",status="reading",startedDate=Library.Today,currentPage=120,totalPages=200,rating=4,notes="Private household note"});
  var fromNormal=Obj(links.State(links.Resolve(tokenOne)!,store,"https://books.example",accounts)).GetProperty("entries")[0];
  Check(fromNormal.GetProperty("currentPage").GetInt32()==120,"normal Carribrary page edit reaches the linked app");
  var normalRevision=fromNormal.GetProperty("revision").GetInt64();
  var finished=Obj(links.Update(links.Resolve(tokenOne)!,new(entryOne,"BK-0001",200,200,normalRevision,Guid.NewGuid().ToString("N")),store,accounts));
  Check(finished.GetProperty("status").GetString()=="finished","link finishes the shared reading entry");
  var finishedEntry=store.Read().State.ReadingEntries.Find(e=>e.ReaderId==readerOne&&e.CopyId=="BK-0001");
  Check(finishedEntry?.Status=="finished"&&finishedEntry.Notes=="Private household note"&&finishedEntry.Sessions.Count==1,"finishing keeps private notes and sessions in Carribrary's tracker");
  var normalFinished=JsonSerializer.SerializeToElement(ReadingAccess.View(store.Read(),readerOne),Library.Json).GetProperty("entries")[0];
  Check(normalFinished.GetProperty("status").GetString()=="finished","finished state appears in Carribrary's normal reading view");
  Change("updateBook",new{copyId="BK-0001",isbn="9780140328721",title="Matilda",author="Roald Dahl"});
  var expiryCode=Obj(links.IssueCode(readerOne,"https://books.example",store,accounts,one.Id)).GetProperty("code").GetString()!;
  using(var db=new SqliteConnection("Data Source="+Path.Combine(dir,"reader-links.sqlite"))){db.Open();using var update=db.CreateCommand();update.CommandText="UPDATE link_codes SET expires=0 WHERE used=0";update.ExecuteNonQuery();}
  Bad(()=>links.Claim(expiryCode,"https://books.example","Late",store,accounts),401);
  links.Revoke(readerOne,linkOne);Check(links.Resolve(tokenOne)?.Revoked==1&&links.Resolve(tokenTwo)?.ReaderId==readerTwo,"revocation is per reader link");
  Bad(()=>links.State(links.Resolve(tokenOne)!,store,"https://books.example",accounts),401);
  Check(Obj(links.State(links.Resolve(tokenTwo)!,store,"https://books.example",accounts)).GetProperty("readerName").GetString()=="Friend Reader","other household-style link stays intact");
  using(var restarted=new ReaderLinkStore(dir)){Check(restarted.Resolve(tokenTwo)?.ReaderId==readerTwo,"link survives server restart");var persisted=Obj(restarted.State(restarted.Resolve(tokenTwo)!,store,"https://books.example",accounts));Check(persisted.GetProperty("entries")[0].GetProperty("currentPage").GetInt32()==25,"progress persists");}
  Check(!File.ReadAllText(Path.Combine(dir,"reader-links.sqlite")).Contains(tokenTwo),"plaintext token is never stored");
  var secondLink=links.Resolve(tokenTwo)!;
  var pending=Obj(links.IssueCode(readerTwo,"https://books.example",store,accounts,two.Id)).GetProperty("code").GetString()!;
  var secondWrite=new ReaderProgressWrite(secondEntry.GetProperty("entryId").GetString()!,"BK-0002",30,300,secondEntry.GetProperty("revision").GetInt64(),Guid.NewGuid().ToString("N"));
  links.Update(secondLink,secondWrite,store,accounts);
  using var reminders=new Reminders(dir,protection,store,new NoMail());
  var access=new ReadingAccess(dir,"https://books.example",protection);
  void DeleteAccount(string accountId,bool eraseInformation){
   var account=accounts.Get(accountId);
   var selection=new AccountDeletionInput(accountId,eraseInformation);
   var preview=store.PreviewAccountDeletion(account,selection,accounts.List());
   accounts.Delete(selection with{PreviewToken=preview.PreviewToken,Confirmation=preview.Username},store,access,reminders);
  }
  DeleteAccount(two.Id,false);
  Check(links.Resolve(tokenTwo)==null,"account-only deletion invalidates the connected token");
  Bad(()=>links.State(secondLink,store,"https://books.example",accounts),401);
  Bad(()=>links.Update(secondLink,secondWrite,store,accounts),401);
  Bad(()=>links.Claim(pending,"https://books.example","FCC",store,accounts),401);
  Bad(()=>links.IssueCode(readerTwo,"https://books.example",store,accounts),401);
  Check(store.Read().State.Loans.Any(l=>l.BorrowerId=="BR-0002"),"account-only deletion retains loans");
  Check(Count("progress","reader",readerTwo)==0&&Count("receipts","link",secondLink.Id)==0&&Count("link_codes","reader",readerTwo)==0,"account erasure purges all connected data");
  using(var restarted=new ReaderLinkStore(dir))
   Check(restarted.Resolve(tokenTwo)==null,"deleted grant remains invalid after restart");

  var historyCode=Obj(links.IssueCode(readerOne,"https://books.example",store,accounts,one.Id)).GetProperty("code").GetString()!;
  var historyGrant=Obj(links.Claim(historyCode,"https://books.example","History FCC",store,accounts));
  var historyToken=historyGrant.GetProperty("token").GetString()!;
  var historyLink=links.Resolve(historyToken)!;
  var history=store.PersonalHistory(readerOne,new());
  store.PersonalAction(readerOne,new("clearHistory",Obj(new HistorySelection(Confirmation:"CLEAR HISTORY",PreviewToken:history.PreviewToken)),history.Revision));
  Check(links.Resolve(historyToken)==null&&Count("progress","reader",readerOne)==0,"clearing reading history revokes old access and removes mirrored progress");
  Check(links.Resolve(householdToken)!=null,"cleanup leaves unrelated household data alone");

  var blockCode=Obj(links.IssueCode(readerOne,"https://books.example",store,accounts,one.Id)).GetProperty("code").GetString()!;
  accounts.Block(one.Id);
  accounts.Unblock(one.Id);
  accounts.Approve(new(one.Id),store);
  Bad(()=>links.Claim(blockCode,"https://books.example","FCC",store,accounts),401);
  var fullCode=Obj(links.IssueCode(readerOne,"https://books.example",store,accounts,one.Id)).GetProperty("code").GetString()!;
  Change("returnBook",new{copyId="BK-0001"});
  DeleteAccount(one.Id,true);
  Bad(()=>links.Claim(fullCode,"https://books.example","FCC",store,accounts),401);
  Check(store.Read().State.Readers.All(r=>r.Id!=readerOne),"full deletion removes the profile");

  int Count(string table,string column,string value){
   using var db=new SqliteConnection("Data Source="+Path.Combine(dir,"reader-links.sqlite"));db.Open();
   using var cmd=db.CreateCommand();cmd.CommandText=$"SELECT count(*) FROM {table} WHERE {column}=$value";cmd.Parameters.AddWithValue("$value",value);
   return Convert.ToInt32(cmd.ExecuteScalar());
  }

  var encrypted=accounts.Register(new("reader.vault",password,"Vault Reader","vault@example.test","unused"));
  encrypted=accounts.Approve(new(encrypted.Id,CreateBorrower:true),store);
  Change("saveReading",new{readerId=encrypted.ReaderId,copyId="BK-0001",status="reading",startedDate=Library.Today,currentPage=11,totalPages=200});
  var vaultCode=Obj(links.IssueCode(encrypted.ReaderId,"https://books.example",store,accounts,encrypted.Id)).GetProperty("code").GetString()!;
  var vaultToken=Obj(links.Claim(vaultCode,"https://books.example","Vault test",store,accounts)).GetProperty("token").GetString()!;
  var vaultLink=links.Resolve(vaultToken)!;
  var vaultEntry=Obj(links.State(vaultLink,store,"https://books.example",accounts)).GetProperty("entries")[0];
  links.Update(vaultLink,new(vaultEntry.GetProperty("entryId").GetString()!,"BK-0001",12,200,vaultEntry.GetProperty("revision").GetInt64(),Guid.NewGuid().ToString("N")),store,accounts);
  using var vault=new BorrowerVault(dir);
  string Bytes(int count)=>Convert.ToBase64String(new byte[count]);
  var envelope=new VaultEnvelope(1,encrypted.Id,Bytes(16),Bytes(12),Bytes(48),Bytes(12),Bytes(48),Bytes(12),Bytes(16));
  store.SaveVault(vault,encrypted.Id,encrypted.ReaderId,new(0,envelope,true,store.Read().Revision));
  Check(vault.Exists(encrypted.Id)&&links.Resolve(vaultToken)==null&&Count("receipts","link",vaultLink.Id)==0&&Count("progress","reader",encrypted.ReaderId)==0,"moving records into the encrypted vault purges the connected copy");
  var freshCode=Obj(links.IssueCode(encrypted.ReaderId,"https://books.example",store,accounts,encrypted.Id)).GetProperty("code").GetString()!;
  var freshToken=Obj(links.Claim(freshCode,"https://books.example","Vault test",store,accounts)).GetProperty("token").GetString()!;
  Check(Obj(links.State(links.Resolve(freshToken)!,store,"https://books.example",accounts)).GetProperty("entries").GetArrayLength()==0,"a new link cannot read migrated vault records");

  var stage=CompleteBackup.Capture(dir,new Settings(),default);
  try{
   using var zip=System.IO.Compression.ZipFile.OpenRead(Path.Combine(stage,"snapshot.zip"));
   var database=zip.GetEntry("data/reader-links.sqlite")??throw new Exception("Missing connected-reading database in snapshot");
   using var input=database.Open();
   using var contents=new MemoryStream();input.CopyTo(contents);
   var bytes=System.Text.Encoding.UTF8.GetString(contents.ToArray());
   Check(!bytes.Contains(secondLink.Id)&&!bytes.Contains(secondWrite.RequestId),"new complete backup omits erased link and receipt");
  }finally{Directory.Delete(stage,true);}
  links.Revoke(household.Id,householdClaim.GetProperty("linkId").GetString()!);
  Check(links.Resolve(householdToken)?.Revoked==1,"household link revokes");
  var reassignedCode=Obj(links.IssueCode(household.Id,"https://books.example",store,accounts)).GetProperty("code").GetString()!;
  var assignee=accounts.Register(new("reader.assignee",password,"New account","new@example.test","unused"));
  accounts.Approve(new(assignee.Id,ReaderId:household.Id,CreateBorrower:true),store);
  Bad(()=>links.Claim(reassignedCode,"https://books.example","FCC",store,accounts),401);

  UpgradeLegacyLinks(Path.Combine(dir,"legacy-links"));
  Console.WriteLine("PASS connected-reading allowlist, reader scope, progress, replay, grant lifecycle, erasure and migration");
 }

 static void UpgradeLegacyLinks(string dir){
  Directory.CreateDirectory(dir);
  using(var db=new SqliteConnection("Data Source="+Path.Combine(dir,"reader-links.sqlite"))){
   db.Open();using var cmd=db.CreateCommand();
   cmd.CommandText="""
    CREATE TABLE links(id TEXT PRIMARY KEY,reader TEXT NOT NULL,label TEXT NOT NULL,token TEXT NOT NULL UNIQUE,created INTEGER NOT NULL,last_used INTEGER NOT NULL DEFAULT 0,revoked INTEGER NOT NULL DEFAULT 0);
    CREATE TABLE receipts(link TEXT NOT NULL,request TEXT NOT NULL,hash TEXT NOT NULL,result TEXT NOT NULL,PRIMARY KEY(link,request));
    INSERT INTO links VALUES('old-link','old-reader','Fictional app','unused',0,0,0);
    INSERT INTO receipts VALUES('old-link','old-request','unused','{"rating":4,"sessions":[]}');
    """;
   cmd.ExecuteNonQuery();
  }
  using var links=new ReaderLinkStore(dir);
  Check(links.List("old-reader").Length==0,"unbound legacy grants are removed on upgrade");
  using var read=new SqliteConnection("Data Source="+Path.Combine(dir,"reader-links.sqlite"));read.Open();
  using var count=read.CreateCommand();count.CommandText="SELECT count(*) FROM receipts";
  Check(Convert.ToInt32(count.ExecuteScalar())==0,"legacy response payloads are removed on upgrade");
 }
 sealed class NoMail : IReminderSender {
  public Task Send(ReminderConfiguration configuration,ReminderMail mail,CancellationToken cancellationToken) => throw new InvalidOperationException("Tests do not send mail.");
 }
}
