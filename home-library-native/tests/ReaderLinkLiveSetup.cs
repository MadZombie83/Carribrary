using HomeLibrary;using Microsoft.AspNetCore.DataProtection;using System.Text.Json;
public static class ReaderLinkLiveSetup {
 public static void IssueOnly(string dir,string origin,string name){
  var protection=DataProtectionProvider.Create(new DirectoryInfo(Path.Combine(dir,"keyring")));
  using var links=new ReaderLinkStore(dir);using var store=new Store(dir,protection,links);using var accounts=new BorrowerAccounts(dir,links);
  var account=accounts.List().Find(a=>a.Name==name&&a.Status=="active")??throw new LibraryError("No active account with that name.");
  var result=JsonSerializer.SerializeToElement(links.IssueCode(BorrowerAccounts.ApprovedReader(account,store),origin,store,accounts,account.Id),Library.Json);
  Console.WriteLine(result.GetProperty("code").GetString());
 }
 public static void Run(string dir,string origin){
  Directory.CreateDirectory(dir);
  var protection=DataProtectionProvider.Create(new DirectoryInfo(Path.Combine(dir,"keyring")));
  using var links=new ReaderLinkStore(dir);using var store=new Store(dir,protection,links);using var accounts=new BorrowerAccounts(dir,links);
  JsonElement Change(string action,object input)=>JsonSerializer.SerializeToElement(store.Apply(new(action,JsonSerializer.SerializeToElement(input,Library.Json),store.Read().Revision)),Library.Json).GetProperty("result");
  Change("addBook",new{isbn="9780140328721",title="The Lantern Keeper",author="Mara Vale"});
  Change("addBook",new{isbn="9780141439518",title="River Maps",author="Jon Reed"});
  Change("addBorrower",new{name="Ada Reader",contact="ada@example.test"});
  Change("addBorrower",new{name="Bea Reader",contact="bea@example.test"});
  const string password="A long testing passphrase!";
  var one=accounts.Register(new("live.reader.one",password,"Ada Reader","ada@example.test","unused"));
  var two=accounts.Register(new("live.reader.two",password,"Bea Reader","bea@example.test","unused"));
  accounts.Approve(new(one.Id,BorrowerId:"BR-0001"),store);accounts.Approve(new(two.Id,BorrowerId:"BR-0002"),store);
  Change("checkout",new{copyId="BK-0001",borrowerId="BR-0001",checkoutDate=Library.Today,dueDate="2099-01-15"});
  Change("checkout",new{copyId="BK-0002",borrowerId="BR-0002",checkoutDate=Library.Today});
  Change("saveReading",new{readerId=accounts.Get(one.Id).ReaderId,copyId="BK-0001",status="reading",startedDate=Library.Today,currentPage=5,totalPages=200});
  Change("saveReading",new{readerId=accounts.Get(two.Id).ReaderId,copyId="BK-0002",status="reading",startedDate=Library.Today,currentPage=10,totalPages=250});
  var readerOne=JsonSerializer.SerializeToElement(links.IssueCode(BorrowerAccounts.ApprovedReader(accounts.Get(one.Id),store),origin,store,accounts,one.Id),Library.Json);
  var readerTwo=JsonSerializer.SerializeToElement(links.IssueCode(BorrowerAccounts.ApprovedReader(accounts.Get(two.Id),store),origin,store,accounts,two.Id),Library.Json);
  var manifest=new{serverUrl=origin,readers=new[]{
   new{name="Ada Reader",code=readerOne.GetProperty("code").GetString(),title="The Lantern Keeper",copyId="BK-0001"},
   new{name="Bea Reader",code=readerTwo.GetProperty("code").GetString(),title="River Maps",copyId="BK-0002"}}};
  File.WriteAllText(Path.Combine(dir,"manifest.json"),JsonSerializer.Serialize(manifest,Library.Json));
  Console.WriteLine("READER LINK LIVE DATA READY "+Path.Combine(dir,"manifest.json"));
 }
}
