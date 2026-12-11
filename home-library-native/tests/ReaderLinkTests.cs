using HomeLibrary;using Microsoft.AspNetCore.DataProtection;using Microsoft.Data.Sqlite;using System.Text.Json;
public static class ReaderLinkTests {
 static void Check(bool ok,string why){if(!ok)throw new Exception("Reader link: "+why);}
 static void Bad(Action action,int? status=null){try{action();throw new Exception("Expected reader-link rejection");}catch(LibraryError e){if(status!=null)Check(e.Status==status,"expected status "+status);}}
 static JsonElement Obj(object value)=>JsonSerializer.SerializeToElement(value,Library.Json);
 public static void Run(string dir,IDataProtectionProvider protection){
  Directory.CreateDirectory(dir);using var store=new Store(dir,protection);using var accounts=new BorrowerAccounts(dir);using var links=new ReaderLinkStore(dir);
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

  var issued=Obj(links.IssueCode(readerOne,"https://books.example",store));var code=issued.GetProperty("code").GetString()!;
  Bad(()=>links.Claim(code,"http://books.example","FCC",store,accounts));
  var claimed=Obj(links.Claim(code,"https://books.example","Family Command Center",store,accounts));var tokenOne=claimed.GetProperty("token").GetString()!;var linkOne=claimed.GetProperty("linkId").GetString()!;
  Check(tokenOne.Length==43&&links.Resolve(tokenOne)?.ReaderId==readerOne,"claim returns one reader-scoped token");
  Bad(()=>links.Claim(code,"https://books.example","Again",store,accounts),401);
  var secondCode=Obj(links.IssueCode(readerTwo,"https://books.example",store)).GetProperty("code").GetString()!;
  var claimedTwo=Obj(links.Claim(secondCode,"https://books.example","Friend FCC",store,accounts));var tokenTwo=claimedTwo.GetProperty("token").GetString()!;var linkTwo=claimedTwo.GetProperty("linkId").GetString()!;
  var household=JsonSerializer.Deserialize<ReaderProfile>(Change("addReader",new{name="Household Only"}),Library.Json)!;
  var householdCode=Obj(links.IssueCode(household.Id,"https://books.example",store)).GetProperty("code").GetString()!;
  var householdClaim=Obj(links.Claim(householdCode,"https://books.example","Household FCC",store,accounts));var householdToken=householdClaim.GetProperty("token").GetString()!;
  Check(links.Resolve(householdToken)?.ReaderId==household.Id,"household profile without an account can claim a code");
  var householdState=Obj(links.State(links.Resolve(householdToken)!,store,"https://books.example"));
  Check(householdState.GetProperty("readerName").GetString()=="Household Only"&&householdState.GetProperty("loans").GetArrayLength()==0&&householdState.GetProperty("holds").GetArrayLength()==0,"household link stays scoped to reading only");
  var a=Obj(links.State(links.Resolve(tokenOne)!,store,"https://books.example"));
  var b=Obj(links.State(links.Resolve(tokenTwo)!,store,"https://books.example"));
  Check(a.GetProperty("entries").GetArrayLength()==1&&a.GetProperty("entries")[0].GetProperty("title").GetString()=="Matilda","first reader sees only own current loan");
  Check(b.GetProperty("entries").GetArrayLength()==1&&b.GetProperty("entries")[0].GetProperty("title").GetString()=="Pride and Prejudice","second reader is isolated");
  Check(a.GetProperty("annualGoal").GetInt32()==12&&a.GetProperty("completedThisYear").GetInt32()==0,"annual goal and completed count are reader-scoped");
  Check(a.GetProperty("entries")[0].GetProperty("sessions").GetArrayLength()==1,"earlier reading attempts reach the linked app");
  Check(a.GetProperty("entries")[0].GetProperty("rating").GetInt32()==4,"rating is included");
  Check(a.GetProperty("loans").GetArrayLength()==1&&a.GetProperty("loans")[0].GetProperty("dueDate").GetString()==dueDate,"current loan reaches the linked app");
  Check(!a.GetRawText().Contains("Private annotation")&&!a.GetRawText().Contains("Private household note"),"private notes and annotations are not exposed to the linked app");
  Check(b.GetProperty("annualGoal").GetInt32()==0&&b.GetProperty("loans").GetArrayLength()==1,"second reader does not inherit the first goal");
  var loanEntry=b.GetProperty("entries")[0];var loanEntryId=loanEntry.GetProperty("entryId").GetString()!;var loanRequest=Guid.NewGuid().ToString("N");
  var loanWrite=Obj(links.Update(links.Resolve(tokenTwo)!,new(loanEntryId,"BK-0002",25,300,loanEntry.GetProperty("revision").GetInt64(),loanRequest),store));
  Check(loanWrite.GetProperty("entryId").GetString()!=loanEntryId&&loanWrite.GetProperty("currentPage").GetInt32()==25,"saving a page for a loan creates a real reading entry");
  var loanTracked=store.Read().State.ReadingEntries.Find(e=>e.ReaderId==readerTwo&&e.CopyId=="BK-0002");
  Check(loanTracked?.CurrentPage==25,"loan page update is stored in Carribrary's tracker");
  var loanView=JsonSerializer.SerializeToElement(ReadingAccess.View(store.Read(),readerTwo),Library.Json);
  Check(loanView.GetProperty("entries")[0].GetProperty("currentPage").GetInt32()==25,"loan page update appears in Carribrary's normal reading view");
  using(var db=new SqliteConnection("Data Source="+Path.Combine(dir,"reader-links.sqlite"))){db.Open();using var delete=db.CreateCommand();delete.CommandText="DELETE FROM receipts WHERE request=$request";delete.Parameters.AddWithValue("$request",loanRequest);delete.ExecuteNonQuery();}
  var replayedLoan=Obj(links.Update(links.Resolve(tokenTwo)!,new(loanEntryId,"BK-0002",25,300,loanEntry.GetProperty("revision").GetInt64(),loanRequest),store));
  Check(replayedLoan.GetProperty("entryId").GetString()==loanWrite.GetProperty("entryId").GetString()&&replayedLoan.GetProperty("revision").GetInt64()==loanWrite.GetProperty("revision").GetInt64(),"lost receipt replay returns the saved reading entry");
  var entryOne=a.GetProperty("entries")[0].GetProperty("entryId").GetString()!;var revisionOne=a.GetProperty("entries")[0].GetProperty("revision").GetInt64();
  var request=Guid.NewGuid().ToString("N");
  var write=new ReaderProgressWrite(entryOne,"BK-0001",42,200,revisionOne,request);
  var first=Obj(links.Update(links.Resolve(tokenOne)!,write,store));Check(first.GetProperty("currentPage").GetInt32()==42&&first.GetProperty("revision").GetInt64()==revisionOne+1,"page update advances revision");
  var repeated=Obj(links.Update(links.Resolve(tokenOne)!,write,store));Check(repeated.GetProperty("revision").GetInt64()==revisionOne+1,"repeat submission is idempotent");
  Bad(()=>links.Update(links.Resolve(tokenOne)!,new(entryOne,"BK-0001",90,200,revisionOne,Guid.NewGuid().ToString("N")),store),409);
  Check(Obj(links.State(links.Resolve(tokenOne)!,store,"https://books.example")).GetProperty("entries")[0].GetProperty("currentPage").GetInt32()==42,"stale edit does not overwrite newer progress");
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
  var fromNormal=Obj(links.State(links.Resolve(tokenOne)!,store,"https://books.example")).GetProperty("entries")[0];
  Check(fromNormal.GetProperty("currentPage").GetInt32()==120,"normal Carribrary page edit reaches the linked app");
  var normalRevision=fromNormal.GetProperty("revision").GetInt64();
  var finished=Obj(links.Update(links.Resolve(tokenOne)!,new(entryOne,"BK-0001",200,200,normalRevision,Guid.NewGuid().ToString("N")),store));
  Check(finished.GetProperty("status").GetString()=="finished","link finishes the shared reading entry");
  var finishedEntry=store.Read().State.ReadingEntries.Find(e=>e.ReaderId==readerOne&&e.CopyId=="BK-0001");
  Check(finishedEntry?.Status=="finished"&&finishedEntry.Notes=="Private household note"&&finishedEntry.Sessions.Count==1,"finishing keeps private notes and sessions in Carribrary's tracker");
  var afterFinish=Obj(links.State(links.Resolve(tokenOne)!,store,"https://books.example"));
  Check(afterFinish.GetProperty("completedThisYear").GetInt32()==1,"annual count uses finished Carribrary reading entries");
  var normalFinished=JsonSerializer.SerializeToElement(ReadingAccess.View(store.Read(),readerOne),Library.Json).GetProperty("entries")[0];
  Check(normalFinished.GetProperty("status").GetString()=="finished","finished state appears in Carribrary's normal reading view");
  var due=Obj(links.State(links.Resolve(tokenOne)!,store,"https://books.example")).GetProperty("entries")[0].GetProperty("dueDate").GetString();Check(due==dueDate,"the reader's real loan due date is preserved");
  Change("updateBook",new{copyId="BK-0001",isbn="9780140328721",title="Matilda",author="Roald Dahl"});
  var expiryCode=Obj(links.IssueCode(readerOne,"https://books.example",store)).GetProperty("code").GetString()!;
  using(var db=new SqliteConnection("Data Source="+Path.Combine(dir,"reader-links.sqlite"))){db.Open();using var update=db.CreateCommand();update.CommandText="UPDATE link_codes SET expires=0 WHERE used=0";update.ExecuteNonQuery();}
  Bad(()=>links.Claim(expiryCode,"https://books.example","Late",store,accounts),401);
  links.Revoke(readerOne,linkOne);Check(links.Resolve(tokenOne)?.Revoked==1&&links.Resolve(tokenTwo)?.ReaderId==readerTwo,"revocation is per reader link");
  links.Revoke(household.Id,householdClaim.GetProperty("linkId").GetString()!);Check(links.Resolve(householdToken)?.Revoked==1,"household link revokes");
  Bad(()=>links.State(links.Resolve(tokenOne)!,store,"https://books.example"),401);
  Check(Obj(links.State(links.Resolve(tokenTwo)!,store,"https://books.example")).GetProperty("readerName").GetString()=="Friend Reader","other household-style link stays intact");
  using(var restarted=new ReaderLinkStore(dir)){Check(restarted.Resolve(tokenTwo)?.ReaderId==readerTwo,"link survives server restart");var persisted=Obj(restarted.State(restarted.Resolve(tokenTwo)!,store,"https://books.example"));Check(persisted.GetProperty("entries")[0].GetProperty("currentPage").GetInt32()==25,"progress persists");}
  Check(!File.ReadAllText(Path.Combine(dir,"reader-links.sqlite")).Contains(tokenTwo),"plaintext token is never stored");
  var legacyDir=Path.Combine(dir,"legacy-progress");Directory.CreateDirectory(legacyDir);
  using(var legacyStore=new Store(legacyDir,protection)){
   JsonElement LegacyChange(string action,object input)=>JsonSerializer.SerializeToElement(legacyStore.Apply(new(action,Obj(input),legacyStore.Read().Revision)),Library.Json).GetProperty("result");
   LegacyChange("addBook",new{isbn="9780140328721",title="Old Bridge Book",author="Example Author"});
   var oldReader=JsonSerializer.Deserialize<ReaderProfile>(LegacyChange("addReader",new{name="Old Bridge Reader"}),Library.Json)!;
   using var legacyLinks=new ReaderLinkStore(legacyDir);
   using(var db=new SqliteConnection("Data Source="+Path.Combine(legacyDir,"reader-links.sqlite"))){db.Open();using var insert=db.CreateCommand();insert.CommandText="INSERT INTO progress(entry,reader,copy,status,current,total,revision,updated,finished) VALUES($entry,$reader,$copy,$status,$current,$total,7,$updated,$finished)";insert.Parameters.AddWithValue("$entry",Guid.NewGuid().ToString("N"));insert.Parameters.AddWithValue("$reader",oldReader.Id);insert.Parameters.AddWithValue("$copy","BK-0001");insert.Parameters.AddWithValue("$status","reading");insert.Parameters.AddWithValue("$current",55);insert.Parameters.AddWithValue("$total",100);insert.Parameters.AddWithValue("$updated",DateTimeOffset.UtcNow.ToString("O"));insert.Parameters.AddWithValue("$finished","");insert.ExecuteNonQuery();}
   legacyLinks.Migrate(legacyStore);
   var migrated=legacyStore.Read().State.ReadingEntries.Find(e=>e.ReaderId==oldReader.Id&&e.CopyId=="BK-0001");
   Check(migrated?.CurrentPage==55&&migrated.Status=="reading","old bridge page is upgraded to a real reading entry");
   var legacyView=JsonSerializer.SerializeToElement(ReadingAccess.View(legacyStore.Read(),oldReader.Id),Library.Json);
   Check(legacyView.GetProperty("entries")[0].GetProperty("currentPage").GetInt32()==55,"upgraded page appears in Carribrary's normal reading view");
   legacyLinks.Migrate(legacyStore);
   Check(legacyStore.Read().State.ReadingEntries.Count(e=>e.ReaderId==oldReader.Id)==1,"old bridge upgrade is idempotent");
   var legacyShelf=JsonSerializer.SerializeToElement(legacyLinks.Shelf(oldReader.Id,legacyStore),Library.Json);
   Check(migrated!=null&&legacyShelf[0].GetProperty("entryId").GetString()==migrated.Id,"upgraded mirror uses the real reading entry ID");
  }
  Console.WriteLine("PASS reader link one-time codes, reader isolation, shared ReadingEntries two-way page edits, idempotency, stale edits, notes privacy, upgrade and revocation");
 }
}
