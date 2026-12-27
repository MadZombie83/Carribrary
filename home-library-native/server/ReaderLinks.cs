using Microsoft.Data.Sqlite;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HomeLibrary;

public sealed record ReaderLink(string Id, string ReaderId, string Label, long Created, long LastUsed, long Revoked, string OwnerAccount);
public sealed record ReaderProgressWrite(string EntryId, string CopyId, int CurrentPage, int TotalPages, long ExpectedRevision, string RequestId);

// This is the public connected-reading contract. Keep domain entities out of it.
public sealed record LinkedReadingEntry(string EntryId, string CopyId, string Title, string Status, int CurrentPage, int TotalPages, long Revision)
{
    public string Unit => "page";
}

public sealed class ReaderLinkStore : IDisposable
{
    const string Alphabet = "ABCDEFGHJKMNPQRSTVWXYZ23456789";
    internal object Gate { get; } = new();
    readonly SqliteConnection db;

    public ReaderLinkStore(string directory)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "reader-links.sqlite");
        db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        db.Open();
        Run("""
            PRAGMA journal_mode=WAL;
            PRAGMA secure_delete=ON;
            PRAGMA synchronous=FULL;
            CREATE TABLE IF NOT EXISTS link_codes(hash TEXT PRIMARY KEY,reader TEXT NOT NULL,created INTEGER NOT NULL,expires INTEGER NOT NULL,used INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS links(id TEXT PRIMARY KEY,reader TEXT NOT NULL,label TEXT NOT NULL,token TEXT NOT NULL UNIQUE,created INTEGER NOT NULL,last_used INTEGER NOT NULL DEFAULT 0,revoked INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS progress(entry TEXT PRIMARY KEY,reader TEXT NOT NULL,copy TEXT NOT NULL,status TEXT NOT NULL,current INTEGER NOT NULL,total INTEGER NOT NULL,revision INTEGER NOT NULL,updated TEXT NOT NULL,finished TEXT NOT NULL DEFAULT '',UNIQUE(reader,copy));
            CREATE TABLE IF NOT EXISTS receipts(link TEXT NOT NULL,request TEXT NOT NULL,hash TEXT NOT NULL,result TEXT NOT NULL,PRIMARY KEY(link,request));
            """);
        using var version = Command(db, "PRAGMA user_version");
        if (Convert.ToInt32(version.ExecuteScalar()) == 0)
        {
            // Old grants did not record their owner. Do not guess at ownership or
            // migrate old mirrors back into the tracker after reading erasure.
            Transaction(() => Run("""
                DELETE FROM receipts;
                DELETE FROM progress;
                DELETE FROM link_codes;
                DELETE FROM links;
                ALTER TABLE links ADD COLUMN owner_account TEXT NOT NULL DEFAULT '';
                ALTER TABLE link_codes ADD COLUMN owner_account TEXT NOT NULL DEFAULT '';
                PRAGMA user_version=1;
                """));
        }
        // Finish clearing the WAL even if the server stopped after committing the upgrade.
        Checkpoint();
        if (!OperatingSystem.IsWindows())
        {
            try { File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

 static long Now=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
 static string Token()=>Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_');
 static string Digest(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 static string Code()=>new(Enumerable.Range(0,8).Select(_=>Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]).ToArray());
 static string Clean(string? value)=>Regex.Replace((value??"").Trim().ToUpperInvariant(),@"[\s-]","");
 static string Label(string? value){var label=(value??"").Trim();if(label.Length==0)label="Family Command Center";if(label.Length>80||label.Any(char.IsControl))throw new LibraryError("Enter a device name of 1–80 characters.");return label;}
 static bool LocalHost(string host){if(host.Equals("localhost",StringComparison.OrdinalIgnoreCase))return true;if(!IPAddress.TryParse(host.Trim('[',']'),out var ip))return host.EndsWith(".local",StringComparison.OrdinalIgnoreCase)||host.EndsWith(".lan",StringComparison.OrdinalIgnoreCase)||host.EndsWith(".internal",StringComparison.OrdinalIgnoreCase);if(IPAddress.IsLoopback(ip))return true;var b=ip.GetAddressBytes();if(b.Length==4)return b[0]==10||b[0]==127||(b[0]==192&&b[1]==168)||(b[0]==172&&b[1]>=16&&b[1]<=31)||(b[0]==169&&b[1]==254);return ip.IsIPv6LinkLocal||(b[0]&0xfe)==0xfc;}
 static string Origin(string value){if(!Uri.TryCreate((value??"").Trim(),UriKind.Absolute,out var uri)||uri.Host==""||uri.AbsolutePath!="/"||uri.UserInfo!=""||uri.Query!=""||uri.Fragment!="")throw new LibraryError("Reader links need a public HTTPS address.");if(uri.Scheme!="https"&&!(uri.Scheme=="http"&&LocalHost(uri.Host)))throw new LibraryError("Remote reader links need HTTPS. HTTP is accepted only on this machine or the home network.");return uri.GetLeftPart(UriPartial.Authority);}
 void Run(string sql,params (string,object)[] values){using var c=db.CreateCommand();c.CommandText=sql;foreach(var (name,value) in values)c.Parameters.AddWithValue(name,value);c.ExecuteNonQuery();}
 SqliteCommand Command(SqliteConnection connection,string sql,params (string,object)[] values){var c=connection.CreateCommand();c.CommandText=sql;foreach(var (name,value) in values)c.Parameters.AddWithValue(name,value);return c;}

    void Transaction(Action action)
    {
        Run("BEGIN IMMEDIATE");
        try
        {
            action();
            Run("COMMIT");
        }
        catch
        {
            Run("ROLLBACK");
            throw;
        }
    }

    void Checkpoint() => Run("PRAGMA wal_checkpoint(TRUNCATE)");

    static ReaderLink Link(SqliteDataReader row) => new(
        row.GetString(0), row.GetString(1), row.GetString(2), row.GetInt64(3),
        row.GetInt64(4), row.GetInt64(5), row.GetString(6));

    static string Iso(long seconds) => DateTimeOffset.FromUnixTimeSeconds(seconds).ToString("O");

    static ReaderProfile RequireOwner(string readerId, string accountId, LibraryState state, BorrowerAccounts accounts)
    {
        var reader = state.Readers.Find(r => r.Id == readerId);
        if (reader is null || !accounts.AllowsReadingLink(reader, accountId, state))
            throw new LibraryError("This reading link is unavailable. Connect again from Carribrary.", 401);
        return reader;
    }

    public object IssueCode(string readerId, string origin, Store store, BorrowerAccounts accounts, string ownerAccount = "")
    {
        lock (Gate)
        {
            var state = store.Read().State;
            var reader = RequireOwner(readerId, ownerAccount, state, accounts);
            origin = Origin(origin);
            var code = Code();
            var created = Now;
            var expires = created + 600;
            Run("DELETE FROM link_codes WHERE expires<$now", ("$now", created));
            Run("""
                INSERT INTO link_codes(hash,reader,created,expires,used,owner_account)
                VALUES($hash,$reader,$created,$expires,0,$owner)
                """, ("$hash", Digest(code)), ("$reader", readerId), ("$created", created),
                ("$expires", expires), ("$owner", ownerAccount));
            return new { code = code[..4] + "-" + code[4..], expiresAt = Iso(expires), serverUrl = origin, readerName = reader.Name, state.LibraryName };
        }
    }

    public object Claim(string code, string origin, string clientName, Store store, BorrowerAccounts accounts)
    {
        lock (Gate)
        {
            origin = Origin(origin);
            var normalized = Clean(code);
            if (normalized.Length != 8 || normalized.Any(c => !Alphabet.Contains(c)))
                throw new LibraryError("This link code is invalid or has expired.", 401);

            var hash = Digest(normalized);
            string readerId, ownerAccount;
            using (var lookup = Command(db, """
                SELECT reader,owner_account FROM link_codes WHERE hash=$hash AND used=0 AND expires>=$now
                """, ("$hash", hash), ("$now", Now)))
            using (var row = lookup.ExecuteReader())
            {
                if (!row.Read()) throw new LibraryError("This link code is invalid or has expired.", 401);
                readerId = row.GetString(0);
                ownerAccount = row.GetString(1);
            }

            var state = store.Read().State;
            var reader = RequireOwner(readerId, ownerAccount, state, accounts);
            var id = Guid.NewGuid().ToString("N");
            var token = Token();
            var label = Label(clientName);
            Transaction(() =>
            {
                Run("DELETE FROM link_codes WHERE hash=$hash", ("$hash", hash));
                Run("""
                    INSERT INTO links(id,reader,label,token,created,owner_account)
                    VALUES($id,$reader,$label,$token,$created,$owner)
                    """, ("$id", id), ("$reader", readerId), ("$label", label), ("$token", Digest(token)),
                    ("$created", Now), ("$owner", ownerAccount));
            });
            return new { linkId = id, serverUrl = origin, state.LibraryName, readerId, readerName = reader.Name, token, scopes = new[] { "reading:read", "reading:write" }, label };
        }
    }

    const string LinkFields = "id,reader,label,created,last_used,revoked,owner_account";

    public ReaderLink? Resolve(string token)
    {
        lock (Gate)
        {
            if (token.Length != 43) return null;
            using var command = Command(db, $"SELECT {LinkFields} FROM links WHERE token=$token", ("$token", Digest(token)));
            using var row = command.ExecuteReader();
            return row.Read() ? Link(row) : null;
        }
    }

    public object[] List(string readerId)
    {
        lock (Gate)
        {
            using var command = Command(db, $"SELECT {LinkFields} FROM links WHERE reader=$reader ORDER BY created DESC", ("$reader", readerId));
            using var row = command.ExecuteReader();
            var result = new List<object>();
            while (row.Read())
            {
                var link = Link(row);
                result.Add(new { link.Id, link.Label, createdAt = Iso(link.Created), lastUsedAt = link.LastUsed == 0 ? "" : Iso(link.LastUsed), revoked = link.Revoked != 0 });
            }
            return result.ToArray();
        }
    }

    public void Revoke(string readerId, string linkId)
    {
        lock (Gate)
        {
            Transaction(() =>
            {
                using var command = Command(db, "UPDATE links SET revoked=1 WHERE id=$id AND reader=$reader", ("$id", linkId), ("$reader", readerId));
                if (command.ExecuteNonQuery() != 1) throw new LibraryError("That connected app was not found.", 404);
                Run("DELETE FROM receipts WHERE link=$id", ("$id", linkId));
            });
            Checkpoint();
        }
    }

    public void PurgeReader(string readerId)
    {
        lock (Gate)
        {
            if (readerId == "") return;
            Transaction(() =>
            {
                DeleteReceipts(readerId);
                Run("DELETE FROM progress WHERE reader=$reader", ("$reader", readerId));
                Run("DELETE FROM link_codes WHERE reader=$reader", ("$reader", readerId));
                Run("DELETE FROM links WHERE reader=$reader", ("$reader", readerId));
            });
            Checkpoint();
        }
    }

    public void PurgeAll()
    {
        lock (Gate)
        {
            Transaction(() => Run("DELETE FROM receipts; DELETE FROM progress; DELETE FROM link_codes; DELETE FROM links;"));
            Checkpoint();
        }
    }

    void DeleteReceipts(string readerId) => Run(
        "DELETE FROM receipts WHERE link IN (SELECT id FROM links WHERE reader=$reader)", ("$reader", readerId));

    public void ForgetEntry(string readerId, string entryId)
    {
        lock (Gate)
        {
            Transaction(() =>
            {
                DeleteReceipts(readerId);
                Run("DELETE FROM progress WHERE reader=$reader AND entry=$entry", ("$reader", readerId), ("$entry", entryId));
            });
            Checkpoint();
        }
    }

    ReaderProfile Authorize(ReaderLink link, LibraryState state, BorrowerAccounts accounts)
    {
        using var command = Command(db, """
            SELECT 1 FROM links WHERE id=$id AND reader=$reader AND owner_account=$owner AND revoked=0
            """, ("$id", link.Id), ("$reader", link.ReaderId), ("$owner", link.OwnerAccount));
        if (command.ExecuteScalar() is null)
            throw new LibraryError("This reading link was revoked. Connect again from Carribrary.", 401);
        return RequireOwner(link.ReaderId, link.OwnerAccount, state, accounts);
    }

    public object State(ReaderLink link, Store store, string origin, BorrowerAccounts accounts)
    {
        lock (Gate)
        {
            var state = store.Read().State;
            var reader = Authorize(link, state, accounts);
            var entries = Entries(reader.Id, state);
            Run("UPDATE links SET last_used=$now WHERE id=$id", ("$now", Now), ("$id", link.Id));
            return new { serverUrl = Origin(origin), state.LibraryName, readerId = reader.Id, readerName = reader.Name, entries };
        }
    }

    public LinkedReadingEntry[] Shelf(string readerId, Store store)
    {
        lock (Gate)
        {
            var state = store.Read().State;
            if (!state.Readers.Any(reader => reader.Id == readerId))
                throw new LibraryError("Choose an existing reader.", 404);
            return Entries(readerId, state);
        }
    }

    LinkedReadingEntry[] Entries(string readerId, LibraryState state) => state.ReadingEntries
        .Where(entry => entry.ReaderId == readerId && entry.Status is "reading" or "finished")
        .Select(entry => Mirror(entry, state.Books.Single(book => book.Id == entry.CopyId)))
        .ToArray();

    LinkedReadingEntry Mirror(ReadingEntry entry, Book book)
    {
        long revision = 1;
        bool changed = true;
        using (var command = Command(db, """
            SELECT entry,status,current,total,revision,finished FROM progress WHERE reader=$reader AND copy=$copy
            """, ("$reader", entry.ReaderId), ("$copy", entry.CopyId)))
        using (var row = command.ExecuteReader())
        {
            if (row.Read())
            {
                changed = row.GetString(0) != entry.Id || row.GetString(1) != entry.Status ||
                    row.GetInt32(2) != entry.CurrentPage || row.GetInt32(3) != entry.TotalPages ||
                    row.GetString(5) != entry.FinishedDate;
                revision = row.GetInt64(4) + (changed ? 1 : 0);
            }
        }

        if (changed)
        {
            Run("""
                INSERT INTO progress(entry,reader,copy,status,current,total,revision,updated,finished)
                VALUES($entry,$reader,$copy,$status,$current,$total,$revision,'',$finished)
                ON CONFLICT(reader,copy) DO UPDATE SET entry=excluded.entry,status=excluded.status,
                    current=excluded.current,total=excluded.total,revision=excluded.revision,finished=excluded.finished
                """, ("$entry", entry.Id), ("$reader", entry.ReaderId), ("$copy", entry.CopyId),
                ("$status", entry.Status), ("$current", entry.CurrentPage), ("$total", entry.TotalPages),
                ("$revision", revision), ("$finished", entry.FinishedDate));
        }

        return new(entry.Id, entry.CopyId, book.Title, entry.Status, entry.CurrentPage, entry.TotalPages, revision);
    }

    public LinkedReadingEntry Update(ReaderLink link, ReaderProgressWrite input, Store store, BorrowerAccounts accounts)
    {
        lock (Gate)
        {
            var snapshot = store.Read();
            Authorize(link, snapshot.State, accounts);
            if (string.IsNullOrWhiteSpace(input.RequestId) || input.RequestId.Length > 120)
                throw new LibraryError("A valid request ID is required.");

            var entry = FindEntry(snapshot.State, link.ReaderId, input.EntryId, Library.Copy(input.CopyId));
            var book = snapshot.State.Books.Single(item => item.Id == entry.CopyId);
            var hash = Digest(JsonSerializer.Serialize(input, Library.Json));
            using (var receipt = Command(db, "SELECT hash,result FROM receipts WHERE link=$link AND request=$request",
                ("$link", link.Id), ("$request", input.RequestId)))
            using (var row = receipt.ExecuteReader())
            {
                if (row.Read())
                {
                    if (row.GetString(0) != hash) throw new LibraryError("This request ID was already used for a different change.", 409);
                    return JsonSerializer.Deserialize<LinkedReadingEntry>(row.GetString(1), Library.Json)!;
                }
            }

            var result = SaveProgress(store, snapshot, entry, book, input.CurrentPage, input.TotalPages, input.ExpectedRevision);
            Run("INSERT INTO receipts(link,request,hash,result) VALUES($link,$request,$hash,$result)",
                ("$link", link.Id), ("$request", input.RequestId), ("$hash", hash),
                ("$result", JsonSerializer.Serialize(result, Library.Json)));
            return result;
        }
    }

    public LinkedReadingEntry ReaderProgress(string readerId, string entryId, int currentPage, int totalPages, long expectedRevision, Store store)
    {
        lock (Gate)
        {
            var snapshot = store.Read();
            var entry = FindEntry(snapshot.State, readerId, entryId);
            var book = snapshot.State.Books.Single(item => item.Id == entry.CopyId);
            return SaveProgress(store, snapshot, entry, book, currentPage, totalPages, expectedRevision);
        }
    }

    static ReadingEntry FindEntry(LibraryState state, string readerId, string entryId, string? copyId = null) =>
        state.ReadingEntries.Find(entry => entry.ReaderId == readerId && entry.Id == entryId &&
            (copyId is null || entry.CopyId == copyId) && entry.Status is "reading" or "finished")
        ?? throw new LibraryError("This book is not on the reader's linked shelf.", 404);

    LinkedReadingEntry SaveProgress(Store store, Snapshot snapshot, ReadingEntry entry, Book book, int page, int total, long expectedRevision)
    {
        var current = Mirror(entry, book);
        if (total == 0) total = current.TotalPages;
        if (page < 0 || total < 0 || total > 100000 || page > 100000 || (total > 0 && page > total))
            throw new LibraryError("Pages must be whole numbers from 0 to 100000, with current page no greater than total.");
        var status = total > 0 && page == total ? "finished" : "reading";
        if (expectedRevision != current.Revision)
        {
            // A retry after an interrupted receipt write may already be saved in the tracker.
            if (expectedRevision >= 1 && expectedRevision == current.Revision - 1 &&
                current.CurrentPage == page && current.TotalPages == total && current.Status == status)
                return current;
            throw new LibraryError("Reading progress changed in Carribrary. Refresh before saving so a newer page is not overwritten.", 409);
        }

        var payload = new
        {
            entry.ReaderId, entry.CopyId, status,
            startedDate = entry.StartedDate == "" ? Library.Today : entry.StartedDate,
            finishedDate = status == "finished" ? (entry.FinishedDate == "" ? Library.Today : entry.FinishedDate) : "",
            entry.Rating, entry.Notes, currentPage = page, totalPages = total
        };
        store.Apply(new("saveReading", JsonSerializer.SerializeToElement(payload, Library.Json), snapshot.Revision));
        var saved = store.Read().State.ReadingEntries.Single(item => item.Id == entry.Id);
        return Mirror(saved, book);
    }

    public void Dispose()
    {
        lock (Gate) db.Dispose();
    }
}
