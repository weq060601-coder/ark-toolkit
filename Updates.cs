using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;

// Downloads are opt-in. Only the configured repositories and known asset names are used.
internal sealed class Updates {
    internal static readonly string[] BuiltIn={Kit.SaveVersion,"1.1.0","UE4SS","1.0.0-beta.1","1.1.0",Digest.PatchVersion};
    static readonly string[] Projects={"ark-ascended-save-manager","ark-maplite",null,"ark-dlssg","ark-nondedicated-pve-fix","ArkPatch"};
    static readonly string[] Patterns={"ARKSaveManager-Setup-v{0}.exe","MapLite-v{0}-Windows-x64.zip",null,"ARK-DLSSG-Setup.exe","ARK-PvE-Fix.exe","ArkPatch-v{0}-win-x64.zip"};
    const string Owner="weq060601-coder/";
    const int MaxSize=160*1024*1024;
    readonly string folder;
    internal Updates(string path=null){folder=path??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ARK-Toolkit","packages");}
    public sealed class Asset {public string name{get;set;} public string digest{get;set;} public long size{get;set;}}
    public sealed class Release {public string tag_name{get;set;} public bool draft{get;set;} public bool prerelease{get;set;} public Asset[] assets{get;set;}}
    public sealed class Package {
        public int Index{get;set;} public string Version{get;set;} public string Hash{get;set;} public long Size{get;set;} public bool Preview{get;set;}
        internal string Name{get{return String.Format(Patterns[Index],Version);}}
        internal string Url{get{return "https://github.com/"+Owner+Projects[Index]+"/releases/download/v"+Version+"/"+Name;}}
    }
    static Version Rank(string v){
        var m=Regex.Match(v??"",@"\A(\d{1,6}\.\d{1,6}\.\d{1,6})(?:-(alpha|beta|rc)\.(\d{1,5}))?\z");
        if(!m.Success)return null;
        int rank=300000;
        if(m.Groups[2].Success)rank=Array.IndexOf(new[]{"alpha","beta","rc"},m.Groups[2].Value)*100000+Int32.Parse(m.Groups[3].Value);
        return new Version(m.Groups[1].Value+"."+rank);
    }
    static bool Valid(Package p,int i){
        if(p==null || p.Index!=i || i==2 || Rank(p.Version)==null)return false;
        // The ArkPatch repository also publishes the Universal edition under v3.
        if(i==5 && !p.Version.StartsWith("2.",StringComparison.Ordinal))return false;
        return p.Size>0&&p.Size<=MaxSize&&Regex.IsMatch(p.Hash??"",@"\A[0-9a-fA-F]{64}\z");
    }
    internal static Package Choose(int i,string current,Release[] releases){
        Package best=null;
        foreach(var r in releases){
            if(r.draft||r.tag_name==null||!r.tag_name.StartsWith("v")||i==2)continue;
            var v=r.tag_name.Substring(1);var rank=Rank(v);
            if(rank==null||rank<=Rank(current)||(best!=null&&rank<=Rank(best.Version)))continue;
            var p=new Package{Index=i,Version=v,Preview=r.prerelease||v.Contains("-")};
            var a=(r.assets??new Asset[0]).SingleOrDefault(x=>x.name==p.Name);
            if(a==null||a.digest==null||!a.digest.StartsWith("sha256:"))continue;
            p.Size=a.size;p.Hash=a.digest.Substring(7).ToUpperInvariant();
            if(Valid(p,i))best=p;
        }
        return best;
    }
    static void Get(string url,Stream destination,long limit){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        for(int jump=0;jump<5;jump++){
            var uri=new Uri(url);
            if(uri.Scheme!="https"||!uri.IsDefaultPort||!new[]{"github.com","api.github.com","release-assets.githubusercontent.com","objects.githubusercontent.com"}.Contains(uri.Host))throw new IOException("下载地址异常");
            var req=(HttpWebRequest)WebRequest.Create(uri);
            req.UserAgent="ARK-Toolkit/"+Kit.Version;req.Timeout=16000;req.ReadWriteTimeout=30000;req.AllowAutoRedirect=false;
            using(var res=(HttpWebResponse)req.GetResponse()){
                if((int)res.StatusCode>=300&&(int)res.StatusCode<400){url=new Uri(uri,res.Headers["Location"]).AbsoluteUri;continue;}
                if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>limit)throw new IOException("下载响应异常");
                using(var input=res.GetResponseStream()){
                    var block=new byte[81920];int count;
                    while((count=input.Read(block,0,block.Length))>0){
                        if(destination.Position+count>limit)throw new IOException("文件超出预期大小");
                        destination.Write(block,0,count);
                    }
                }
                return;
            }
        }
        throw new IOException("重定向过多");
    }
    internal static Package Check(int i,string version){
        if(i==2)return null;
        using(var m=new MemoryStream()){
            Get("https://api.github.com/repos/"+Owner+Projects[i]+"/releases?per_page=20",m,4194304);
            var list=new JavaScriptSerializer{MaxJsonLength=4194304}.Deserialize<Release[]>(Encoding.UTF8.GetString(m.ToArray()));
            return Choose(i,version,list);
        }
    }
    string Record(int i){return Path.Combine(folder,Kit.Keys[i]+".json");}
    string FileOf(Package p){return Path.Combine(folder,p.Hash+".asset");}
    internal Package Cached(int i,bool verify=false){
        if(i==2)return null;
        try{
            var file=Record(i);Kit.Guard(file);
            if(!File.Exists(file)||new FileInfo(file).Length>4096)return null;
            var p=new JavaScriptSerializer().Deserialize<Package>(File.ReadAllText(file));
            if(!Valid(p,i)||Rank(p.Version)<=Rank(BuiltIn[i]))return null;
            Kit.Guard(FileOf(p));if(!File.Exists(FileOf(p)))return null;
            if(verify)using(var f=File.OpenRead(FileOf(p)))Verify(p,f);
            return p;
        }catch(Exception){return null;}
    }
    static void Verify(Package p,Stream f){
        f.Position=0;
        if(f.Length!=p.Size||Kit.Hash(f)!=p.Hash)throw new IOException("组件校验失败，请重新下载或选用内置版本。");
        f.Position=0;
    }
    internal void Download(Package p,Action<Stream> fixture=null){
        if(!Valid(p,p.Index))throw new InvalidDataException();
        Kit.Guard(folder);Directory.CreateDirectory(folder);
        var temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".part");
        var target=FileOf(p);var meta=Record(p.Index);Kit.Guard(target);Kit.Guard(meta);
        try{
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
                if(fixture==null)Get(p.Url,f,p.Size);else fixture(f);
                f.Flush(true);Verify(p,f);
                if(p.Name.EndsWith(".zip"))using(var z=new ZipArchive(f,ZipArchiveMode.Read,true))Kit.ValidateZip(p.Index,z);
            }
            if(File.Exists(target))File.Replace(temp,target,null);else File.Move(temp,target);
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))using(var writer=new StreamWriter(f))writer.Write(new JavaScriptSerializer().Serialize(p));
            if(File.Exists(meta))File.Replace(temp,meta,null);else File.Move(temp,meta);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    internal string Extract(Package p,string parent){
        string path=Path.Combine(Path.GetFullPath(parent),Kit.DirName,Kit.Keys[p.Index]+"-v"+p.Version+"-"+p.Hash.Substring(0,10));
        Kit.Guard(path);Kit.Guard(FileOf(p));
        using(var f=File.OpenRead(FileOf(p))){
            Verify(p,f);
            if(p.Name.EndsWith(".zip"))using(var z=new ZipArchive(f,ZipArchiveMode.Read,true))return Kit.ExtractZip(p.Index,z,path);
            string entry=Path.Combine(path,p.Name);Kit.Guard(entry);
            if(Directory.Exists(path)&&Directory.GetFileSystemEntries(path).Any(x=>!x.Equals(entry,StringComparison.OrdinalIgnoreCase)))throw new IOException("组件目录存在额外文件，请更换解包位置。");
            Directory.CreateDirectory(path);
            if(!File.Exists(entry))using(var dst=new FileStream(entry,FileMode.CreateNew,FileAccess.Write))f.CopyTo(dst);
            using(var verify=File.OpenRead(entry))Verify(p,verify);
            return entry;
        }
    }
}
