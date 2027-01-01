using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Collections.Generic;

[assembly: AssemblyTitle("方舟全能工具箱")]
[assembly: AssemblyVersion(Kit.Version+".0")]
[assembly: AssemblyInformationalVersion(Kit.Version)]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

internal static class Setup {
    internal static string Fs(string s){return s;}
}

internal sealed class Kit : IDisposable {
    internal const string Bin=@"ShooterGame\Binaries\Win64";
    internal const string Game=Bin+@"\ArkAscended.exe";
    internal const string Loader=Bin+@"\ue4ss\UE4SS.dll";
    internal const string Weather=Bin+@"\ue4ss\Mods\ASAClearWeather";
    internal const string Version="1.1.2";
    internal const string SaveVersion="1.2.1";
    internal const string DirName="ARK-Tools-"+Version;
    internal static readonly string[] Keys={"Save","Map","Weather","DLSS","PvE","ArkPatch"};
    static readonly string[] Entries={"ARKSaveManager-Setup-v"+SaveVersion+".exe","MapLite.exe","main.lua","ARK-DLSSG-Setup.exe","ARK-PvE-Fix.exe","ArkPatch.exe"};
    internal static bool Running(){
        bool found=false;
        foreach(var p in Process.GetProcessesByName("ArkAscended")){found=true;p.Dispose();}
        return found;
    }
    internal static string[] Detect(string root){
        var result=new[]{"自动识别","自动识别","需 UE4SS","单机限定","仅私人房主","含 Python 运行环境"};
        if(String.IsNullOrEmpty(root))return result;
        Func<string,bool> file=p=>File.Exists(Path.Combine(root,p));
        if(file(@"Save Backups\ark_save_gui.pyw") ||
           file(@"Save Backups\ARKSaveManagerApp\v"+SaveVersion+@"\ARKSaveManager.exe") ||
           file(@"Save Backups\ARKSaveManagerApp\v1.2.0\ARKSaveManager.exe"))result[0]="发现程序";
        if(file(@"ShooterGame\Content\Paks\ShooterGame-MapLite-Windows_P.utoc"))result[1]="发现补丁";
        if(file(Loader))result[2]=file(Weather+@"\enabled.txt")?"发现启用标记":"发现 UE4SS";
        if(file(Bin+@"\dlssg_sm86.ini"))result[3]="发现配置";
        return result;
    }
    internal static int[] Plan(bool[] selected){return Enumerable.Range(0,6).Where(i=>selected[i]).ToArray();}
    internal static string ValidateSelection(bool[] selected){
        if(selected.Length!=6 || !selected.Any(x=>x))return "请先勾选组件。";
        return null;
    }
    internal static string Hash(Stream stream){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    readonly ZipArchive zip;
    internal Kit(){
        var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("Tools.zip");
        if(raw==null||Hash(raw)!=Digest.Value)throw new IOException("内置文件校验失败，请重新下载工具箱。");
        raw.Position=0;
        zip=new ZipArchive(raw,ZipArchiveMode.Read);
    }
    public void Dispose(){zip.Dispose();}
    internal static void Guard(string path){
        var dir=new DirectoryInfo(Path.GetFullPath(path));
        while(dir!=null){
            if((dir.Exists||File.Exists(dir.FullName))&&(File.GetAttributes(dir.FullName)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("为避免写入其他位置，不支持链接目录或文件。\n"+dir.FullName);
            dir=dir.Parent;
        }
    }
    static string FileHash(string path){
        using(var s=File.OpenRead(path))return Hash(s);
    }
    static void WriteChecked(ZipArchiveEntry e,string dest){
        Guard(dest);
        string expected;
        using(var s=e.Open())expected=Hash(s);
        if(!File.Exists(dest)){
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            using(var s=e.Open())using(var f=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None))s.CopyTo(f);
        }
        if(FileHash(dest)!=expected)throw new IOException("同名文件内容不同，已停止。请保留原文件并换个目录解包。\n"+dest);
    }
    internal string Extract(int i,string parent){
        if(i==2)throw new InvalidOperationException("天气插件需单独确认。");
        string path=Path.Combine(Path.GetFullPath(parent),DirName,Keys[i]);
        return Unpack(i,zip,path,Keys[i]+"/");
    }
    internal static void ValidateZip(int i,ZipArchive archive){ExtractZip(i,archive,null);}
    internal static string ExtractZip(int i,ZipArchive archive,string path){
        if(i!=1&&i!=5)throw new InvalidDataException();
        return Unpack(i,archive,path,i==5?"ArkPatch/":"");
    }
    static string Unpack(int i,ZipArchive archive,string path,string prefix){
        bool validate=path==null;
        if(validate)path=Path.GetFullPath("validation");else Guard(path);
        long total=0;
        var jobs=new Dictionary<string,ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        foreach(var e in archive.Entries){
            string key=e.FullName.Replace('\\','/');
            if(!key.StartsWith(prefix,StringComparison.Ordinal)||key.EndsWith("/"))continue;
            string name=key.Substring(prefix.Length);
            if(name.Split('/').Any(n=>n==""||n.TrimEnd(' ','.')!=n||n.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
                System.Text.RegularExpressions.Regex.IsMatch(n,@"(?i)^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)")))throw new InvalidDataException("无效的压缩包路径");
            if(e.Length<0||e.Length>536870912-total||jobs.Count>=5000)throw new InvalidDataException("组件过大");
            total+=e.Length;
            jobs.Add(Path.GetFullPath(Path.Combine(path,name)),e);
        }
        string entry=Path.Combine(path,Entries[i]);
        if(!jobs.ContainsKey(entry))throw new InvalidDataException("找不到内置组件。");
        if(i==5&&(!jobs.ContainsKey(Path.Combine(path,@"runtime\python.exe"))||!jobs.ContainsKey(Path.Combine(path,@"v2\bridge.py"))))throw new InvalidDataException("缺少更新器运行环境");
        if(validate)return entry;
        if(Directory.Exists(path)){
            var dirs=new Stack<string>();dirs.Push(path);
            while(dirs.Count!=0){
                foreach(string f in Directory.GetFileSystemEntries(dirs.Pop())){
                    Guard(f);
                    if(Directory.Exists(f)){dirs.Push(f);continue;}
                    if(!jobs.ContainsKey(f)&&!(i==3&&f.Equals(Path.Combine(path,"dlssg-release-0.4.2-x64.zip"),StringComparison.OrdinalIgnoreCase)))
                        throw new IOException("组件目录里有额外文件，请换个空目录解包。\n"+f);
                }
            }
        }
        foreach(var j in jobs)WriteChecked(j.Value,j.Key);
        return entry;
    }
    internal static void CheckWeather(string root){
        if(String.IsNullOrEmpty(root)||!File.Exists(Path.Combine(root,Game)))throw new IOException("请选择包含 ShooterGame 的游戏根目录。");
        if(!File.Exists(Path.Combine(root,Loader)))throw new IOException("未检测到 ue4ss\\UE4SS.dll。请先配置兼容的 UE4SS，再启用去云去雾。");
        Guard(Path.Combine(root,Weather));
    }
    internal string SetWeather(string root,bool on){
        if(Running())throw new IOException("请先完全退出方舟。");
        CheckWeather(root);
        var dir=Path.Combine(root,Weather);
        var script=Path.Combine(dir,@"Scripts\main.lua");
        var flag=Path.Combine(dir,"enabled.txt");
        var off=Path.Combine(dir,"disabled.by-ark-toolkit");
        Guard(script);Guard(flag);Guard(off);
        var e=zip.Entries.Single(x=>x.FullName.Replace('\\','/')=="Weather/main.lua");
        if(Directory.Exists(dir)&&!File.Exists(script))throw new IOException("发现不完整的同名插件，已保留原目录。");
        if(File.Exists(script) && Directory.GetFiles(Path.GetDirectoryName(script),"*.lua").Length!=1)throw new IOException("发现额外的脚本，已保留原目录。");
        if(!on&&!File.Exists(script))return "未安装";
        if(File.Exists(flag)&&File.Exists(off))throw new IOException("启用标记冲突，已停止。");
        WriteChecked(e,script);
        if(on){
            if(File.Exists(off))File.Move(off,flag);
            else if(!File.Exists(flag))using(File.Open(flag,FileMode.CreateNew,FileAccess.Write)){}
        }else if(File.Exists(flag))File.Move(flag,off);
        return on?"已设置启用标记":"已移除启用标记，保留脚本";
    }
}
