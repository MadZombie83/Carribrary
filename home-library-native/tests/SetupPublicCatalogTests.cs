using System.Text.RegularExpressions;
static class SetupPublicCatalogTests {
 static void Check(bool value,string name){if(!value)throw new Exception("FAILED: "+name);Console.WriteLine("PASS "+name);}
 static string FindScript(){
  foreach(var start in new[]{AppContext.BaseDirectory,Environment.CurrentDirectory})
   for(var directory=new DirectoryInfo(start);directory!=null;directory=directory.Parent){
    var path=Path.Combine(directory.FullName,"Setup-PublicCatalog.ps1");if(File.Exists(path))return path;
   }
  throw new Exception("Setup-PublicCatalog.ps1 was not found for its regression test.");
 }
 public static void Run(){
  var script=File.ReadAllText(FindScript());
  Check(script.Contains("$CaddyVersion = '2.11.7'",StringComparison.Ordinal)&&script.Contains("https://github.com/caddyserver/caddy/releases/download/v$CaddyVersion/caddy_$($CaddyVersion)_windows_amd64.zip",StringComparison.Ordinal),"public catalog setup pins the Caddy release URL");
  Check(script.Contains("$CaddyArchiveSha256 = '0a1edc0b799512051c57071ce0e798d3f2cf67dc98171366f1d2b326072e3b06'",StringComparison.Ordinal)&&script.Contains("$CaddyExeSha256 = '5f93a9bd555f3aac9d33af2756ba14b3519d8cca4ffd55256bdaeab444c9db2a'",StringComparison.Ordinal),"public catalog setup pins archive and executable SHA-256 digests");
  Check(!script.Contains("caddyserver.com/api/download",StringComparison.Ordinal)&&script.Contains("Get-FileHash -LiteralPath $Path -Algorithm SHA256",StringComparison.Ordinal),"public catalog setup verifies hashes instead of using an unpinned download");
  var existing=script.IndexOf("if (-not (Test-CaddyFileHash -Path $Caddy -ExpectedSha256 $CaddyExeSha256))",StringComparison.Ordinal);
  var download=script.IndexOf("Invoke-WebRequest -UseBasicParsing -Uri $CaddyUrl -OutFile $CaddyArchive",StringComparison.Ordinal);
  var archiveCheck=script.IndexOf("Test-CaddyFileHash -Path $CaddyArchive -ExpectedSha256 $CaddyArchiveSha256",StringComparison.Ordinal);
  var expand=script.IndexOf("Expand-Archive -LiteralPath $CaddyArchive -DestinationPath $CaddyExtract -Force",StringComparison.Ordinal);
  var exeCheck=script.IndexOf("Test-CaddyFileHash -Path $DownloadedCaddy -ExpectedSha256 $CaddyExeSha256",StringComparison.Ordinal);
  var install=script.IndexOf("Move-Item -LiteralPath $DownloadedCaddy -Destination $Caddy -Force",StringComparison.Ordinal);
  var validate=script.IndexOf("& $Caddy validate --config $Caddyfile --adapter caddyfile",StringComparison.Ordinal);
  Check(existing>=0&&download>existing&&archiveCheck>download&&expand>archiveCheck&&exeCheck>expand&&install>exeCheck&&validate>install&&script.Contains("throw 'The downloaded Caddy archive failed SHA-256 verification.",StringComparison.Ordinal)&&script.Contains("throw 'The extracted Caddy executable failed SHA-256 verification.",StringComparison.Ordinal),"public catalog setup verifies an existing executable and downloaded Caddy before install or validation");
  Check(Regex.IsMatch(script,@"\{\r?\n\s+admin off\r?\n\}\r?\n\$\{Hostname\} \{\r?\n\s+reverse_proxy 127\.0\.0\.1:\$\(\$Config\.Library\.CatalogPort\)\r?\n\}"),"public catalog setup disables the Caddy admin API and proxies only the catalog");
 }
}
