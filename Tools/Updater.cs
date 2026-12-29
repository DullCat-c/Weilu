// Windows companion for the portable build. Compiled with the .NET Framework compiler.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;

internal static class Updater {
    const string Release="https://github.com/DullCat-c/Weilu/releases/";
    const string Mirror="https://raw.githubusercontent.com/DullCat-c/Weilu/downloads/";
    const string Package="Weilu-Win64.zip";
    const int Chunk=6000000;
    static readonly string root=Environment.CurrentDirectory;
    static readonly string[] owned={"伪鹿_Data","MonoBleedingEdge","TuanjiePlayer.dll","GFSDK_Aftermath_Lib.x64.dll","TuanjieCrashHandler64.exe","README.md","VERSION","Weilu.Update.exe","伪鹿.exe"};
    internal sealed class Manifest {
        public string version {get;set;}
        public string sha256 {get;set;}
        public long bytes {get;set;}
        public string signature {get;set;}
    }
    static void Require(bool value,string error){
        if(!value)throw new InvalidDataException(error);
    }
    static Version Parse(string v){
        Require(Regex.IsMatch(v??"",@"\A(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}\z"),"Invalid version");
        return new Version(v);
    }
    internal static Manifest Verify(string json){
        var m=new JavaScriptSerializer{MaxJsonLength=8192}.Deserialize<Manifest>(json);
        Parse(m.version);
        Require(m.bytes>0&&m.bytes<800000000&&Regex.IsMatch(m.sha256??"",@"\A[a-f0-9]{64}\z"),"Invalid metadata");
        byte[] data=Encoding.UTF8.GetBytes("DullCat-c/Weilu\n"+m.version+"\n"+Package+"\n"+m.bytes+"\n"+m.sha256+"\n");
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("release.pub.xml")))
        using(var key=new RSACryptoServiceProvider(new CspParameters(24){Flags=CspProviderFlags.CreateEphemeralKey})){
            key.FromXmlString(reader.ReadToEnd());
            Require(key.VerifyData(data,"SHA256",Convert.FromBase64String(m.signature)),"Invalid release signature");
        }
        return m;
    }
    static string Digest(string path){
        using(var sha=SHA256.Create())
        using(var file=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant();
    }
    static int last=-1;
    static void ReadUrl(string uri,Stream dest,long limit,long total){
        var q=(HttpWebRequest)WebRequest.Create(uri);
        q.UserAgent="Weilu-Update/1.0";q.Timeout=total==0?6500:25000;q.ReadWriteTimeout=q.Timeout;
        q.AllowAutoRedirect=false;q.KeepAlive=false;
        for(int redirects=0;redirects<6;redirects++){
            using(var r=(HttpWebResponse)q.GetResponse()){
                if((int)r.StatusCode>=300&&(int)r.StatusCode<400){
                    var next=new Uri(q.RequestUri,r.Headers["Location"]);
                    Require(next.Scheme=="https"&&next.IsDefaultPort&&(next.Host=="github.com"||next.Host.EndsWith(".githubusercontent.com",StringComparison.OrdinalIgnoreCase)),"Unexpected redirect");
                    var other=(HttpWebRequest)WebRequest.Create(next);
                    other.AllowAutoRedirect=false;other.UserAgent=q.UserAgent;other.Timeout=other.ReadWriteTimeout=q.Timeout;other.KeepAlive=false;q=other;continue;
                }
                Require(r.StatusCode==HttpStatusCode.OK&&r.ContentLength<=limit,"Unexpected response");
                long size=0;
                using(var input=r.GetResponseStream()){
                    byte[] b=new byte[65536];
                    int n;
                    while((n=input.Read(b,0,b.Length))>0){
                        size+=n;Require(size<=limit,"Too much data");
                        dest.Write(b,0,n);
                        if(total!=0){
                            int percent=(int)(dest.Position*100/total);
                            if(last!=percent){last=percent;Console.WriteLine("progress "+percent);}
                        }
                    }
                }
                if(total!=0)Require(size==limit,"Truncated package");
                return;
            }
        }
        throw new IOException("Too many redirects");
    }
    static Manifest Latest(){
        foreach(string url in new[]{Release+"latest/download/update.json",Mirror+"update.json"}){
            try{
                using(var s=new MemoryStream()){
                    ReadUrl(url,s,8192,0);return Verify(Encoding.UTF8.GetString(s.ToArray()).TrimStart('\uFEFF'));
                }
            }catch(Exception e){Console.Error.WriteLine(e.GetType().Name);}
        }
        throw new IOException("No authenticated release available");
    }
    static void Download(Manifest m,string path,bool mirror){
        using(var f=new FileStream(path,FileMode.Create,FileAccess.Write,FileShare.None)){
            if(!mirror)ReadUrl(Release+"download/v"+m.version+"/"+Package,f,m.bytes,m.bytes);
            else for(int i=0;f.Position<m.bytes;i++){
                var offset=f.Position;
                try{ReadUrl(Mirror+"windows/part-"+i.ToString("D3"),f,Math.Min(Chunk,m.bytes-offset),m.bytes);}
                catch(IOException){f.SetLength(offset);f.Position=offset;ReadUrl(Mirror+"windows/part-"+i.ToString("D3"),f,Math.Min(Chunk,m.bytes-offset),m.bytes);}
            }
        }
        Require(Digest(path)==m.sha256,"Package digest mismatch");
    }
    static void ValidateFolder(string dir,string expected){
        foreach(string entry in owned){
            string p=Path.Combine(dir,entry);
            Require((File.GetAttributes(p)&FileAttributes.ReparsePoint)==0,"Unexpected junction");
        }
        Require(File.Exists(Path.Combine(dir,@"伪鹿_Data\StreamingAssets\Host\node.exe"))&&File.Exists(Path.Combine(dir,@"伪鹿_Data\Managed\Assembly-CSharp.dll")),"Incomplete game");
        Require(File.ReadAllText(Path.Combine(dir,"VERSION")).Trim()==expected,"Unexpected version");
    }
    static void Extract(string zip,string dest,Manifest m){
        Require(new FileInfo(zip).Length==m.bytes&&Digest(zip)==m.sha256,"Archive mismatch");
        Directory.CreateDirectory(dest);
        string prefix=Path.GetFullPath(dest)+Path.DirectorySeparatorChar;
        using(var file=ZipFile.OpenRead(zip)){
            long expanded=0;
            foreach(var item in file.Entries){
                Require(item.FullName.StartsWith("Weilu/",StringComparison.Ordinal)&&!item.FullName.Contains("\\")&&!item.FullName.Contains(":"),"Invalid archive root");
                string rel=item.FullName.Substring(6);
                string full=Path.GetFullPath(Path.Combine(dest,rel));
                Require(full.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&Array.IndexOf(owned,rel.Split('/')[0])>=0&&!rel.Contains(".."),"Invalid archive entry");
                expanded+=item.Length;Require(expanded<2000000000,"Archive too large");
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                item.ExtractToFile(full,false);
            }
        }
        ValidateFolder(dest,m.version);
    }
    static void MoveEntry(string from,string to,string name){
        var src=Path.Combine(from,name);var dst=Path.Combine(to,name);
        if(Directory.Exists(src))Directory.Move(src,dst);else File.Move(src,dst);
    }
    static Process Launch(){
        return Process.Start(new ProcessStartInfo(Path.Combine(root,"伪鹿.exe")){WorkingDirectory=root,UseShellExecute=false});
    }
    static void Apply(string stage,string backup,string expected){
        Directory.CreateDirectory(backup);
        var saved=new Stack<string>();var moved=new Stack<string>();
        try{
            foreach(var item in owned){MoveEntry(root,backup,item);saved.Push(item);}
            foreach(var item in owned){MoveEntry(stage,root,item);moved.Push(item);}
            ValidateFolder(root,expected);
            using(var p=Launch()){if(p==null||p.WaitForExit(3000))throw new IOException("Launch failed");}
        }catch{
            while(moved.Count>0)MoveEntry(root,stage,moved.Pop());
            while(saved.Count>0)MoveEntry(backup,root,saved.Pop());
            Launch();throw;
        }
    }
    static int Main(string[] args){
        bool closed=false;
        try{
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            if(args.Length==3&&args[0]=="--verify"){
                var manifest=Verify(File.ReadAllText(args[1]));
                Require(new FileInfo(args[2]).Length==manifest.bytes&&Digest(args[2])==manifest.sha256,"Package digest mismatch");
                Console.WriteLine("verified "+manifest.version);return 0;
            }
            if(args.Length==0||!(args[0]=="--check"||args[0]=="--install"||args[0]=="--test-download"))return 2;
            var release=Latest();
            string local=File.ReadAllText(Path.Combine(root,"VERSION")).Trim();
            if(args[0]!="--test-download"&&Parse(release.version)<=Parse(local)){Console.WriteLine("current "+release.version);return 0;}
            if(args[0]=="--check"){Console.WriteLine("available "+release.version+" "+release.bytes);return 0;}
            ValidateFolder(root,local);
            var work=Path.Combine(root,".weilu-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            string zip=Path.Combine(work,Package),stage=Path.Combine(work,"new");
            try{
                if(args[0]=="--test-download"&&args.Length==2&&args[1]=="mirror")Download(release,zip,true);
                else try{Download(release,zip,false);}catch{Console.WriteLine("mirror");Download(release,zip,true);}
                Console.WriteLine("verify");
                Extract(zip,stage,release);
                if(args[0]=="--test-download"){Console.WriteLine("verified "+release.version);return 0;}
                Require(args.Length==3&&args[2]==release.version,"Version changed while checking");
                using(var game=Process.GetProcessById(int.Parse(args[1]))){
                    Require(string.Equals(game.MainModule.FileName,Path.Combine(root,"伪鹿.exe"),StringComparison.OrdinalIgnoreCase),"Unexpected parent");
                    Console.WriteLine("ready");
                    if(Console.ReadLine()!="apply")return 3;
                    Require(game.WaitForExit(20000),"Game is still running");closed=true;
                }
                Apply(stage,Path.Combine(root,"Weilu-backup-"+local+"-"+Guid.NewGuid().ToString("N").Substring(0,6)),release.version);
            }finally{
                if(!closed||!Directory.Exists(stage)||Directory.GetFileSystemEntries(stage).Length==0)
                    try{Directory.Delete(work,true);}catch(IOException){}
            }
            return 0;
        }catch(Exception ex){
            Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message);
            Console.WriteLine("failed");
            if(closed)System.Windows.Forms.MessageBox.Show("更新未完成。请关闭其他游戏窗口再试，或从 Weilu-backup 文件夹恢复旧版。","伪鹿");
            return 1;
        }
    }
}
