using System;
using System.Linq;
using System.IO;
using System.Windows.Forms;

internal static class Verify {
    static void Expect(bool ok){if(!ok)throw new Exception("Verification failed");}
    static void Blocked(Action a){try{a();}catch(IOException){return;}throw new Exception("Expected refusal");}
    static void VerifyUpdates(string folder,bool online){
        string cache=Path.Combine(folder,"cache");
        var u=new Updates(cache);
        if(online){
            foreach(int n in new[]{0,1,3,4,5}){
                var pkg=Updates.Check(n,"0.0.0");
                Expect(pkg!=null);Console.WriteLine(Kit.Keys[n]+" v"+pkg.Version+" "+pkg.Name);
                if(n==1||n==4){u.Download(pkg);Expect(File.Exists(u.Extract(pkg,Path.Combine(folder,"test-online"))));}
                Expect(Updates.Check(n,Updates.BuiltIn[n])==null||pkg.Version!=Updates.BuiltIn[n]);
            }
        }
        foreach(int i in new[]{1,4,5}){
            string source=new[]{"","MapLite-v1.1.0-Windows-x64.zip","","",@"v1.1.0\ARK-PvE-Fix.exe","ArkPatch-v"+Updates.BuiltIn[5]+"-win-x64.zip"}[i];
            byte[] bytes=File.ReadAllBytes(Path.Combine("inputs",source));
            var pkg=new Updates.Package{Index=i,Version="2.2.0",Hash=Kit.Hash(new MemoryStream(bytes)),Size=bytes.Length};
            var rel=new Updates.Release{tag_name="v2.2.0",assets=new[]{new Updates.Asset{name=pkg.Name,digest="sha256:"+pkg.Hash,size=pkg.Size}}};
            Expect(Updates.Choose(i,"2.2.0-beta.2",new[]{rel})!=null);
            Expect(Updates.Choose(i,"2.2.0",new[]{rel})==null);
            Expect(Updates.Choose(i,"2.2.1",new[]{rel})==null);
            if(i==5){
                var universal=new Updates.Release{tag_name="v3.0.0",assets=new[]{new Updates.Asset{
                    name="ArkPatch-v3.0.0-win-x64.zip",digest="sha256:"+pkg.Hash,size=pkg.Size}}};
                Expect(Updates.Choose(i,Updates.BuiltIn[i],new[]{universal})==null);
                Expect(Updates.Choose(i,Updates.BuiltIn[i],new[]{universal,rel}).Version==pkg.Version);
            }
            u.Download(pkg,f=>f.Write(bytes,0,bytes.Length));
            var again=new Updates(cache);Expect(again.Cached(i).Version==pkg.Version);
            var path=again.Extract(again.Cached(i),Path.Combine(folder,"test-updates"));Expect(File.Exists(path));
            if(i==5)Expect(File.Exists(Path.Combine(Path.GetDirectoryName(path),@"runtime\python.exe")));
            try{u.Download(pkg,f=>f.WriteByte(0));throw new Exception("bad download accepted");}catch(IOException){}
            Expect(File.Exists(again.Extract(pkg,Path.Combine(folder,"test-updates"))));
            File.AppendAllText(Path.Combine(cache,pkg.Hash+".asset"),"edited");
            Blocked(()=>again.Extract(pkg,Path.Combine(folder,"test-updates")));
            Expect(again.Cached(i,true)==null);
        }
        Console.WriteLine("Component upgrades, no downgrade, ZIP/EXE extraction, cache validation and failed download recovery passed");
    }
    [STAThread] public static void Main(string[] args){
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        string folder=Path.GetFullPath(Path.Combine("work",Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        VerifyUpdates(folder,args.Contains("--online"));
        for(int mask=0;mask<64;mask++){
            bool[] flags=Enumerable.Range(0,6).Select(i=>(mask&(1<<i))!=0).ToArray();
            Expect((Kit.ValidateSelection(flags)==null)==(mask!=0));
            var plan=Kit.Plan(flags);
            Expect(plan.Distinct().Count()==plan.Length&&plan.Sum(n=>1<<n)==mask);
        }
        Console.WriteLine("Selection plans: all 64 masks verified");
        using(var kit=new Kit()){
            foreach(int n in new[]{1,3,4,5,0}){
                var path=kit.Extract(n,folder);
                Expect(File.Exists(path)&&kit.Extract(n,folder)==path);
                Console.WriteLine(Kit.Keys[n]+" "+new FileInfo(path).Length);
                if(n==5){
                    var version=System.Reflection.AssemblyName.GetAssemblyName(path).Version.ToString(3);
                    Expect(version==Updates.BuiltIn[n]);
                    Expect(File.Exists(Path.Combine(Path.GetDirectoryName(path),@"v2\acf_state.py")));
                    Console.WriteLine("Bundled ArkPatch v"+version+" verified");
                }
                if(n==1){
                    Expect(Directory.GetDirectories(Path.Combine(folder,Kit.DirName)).Length==1);
                    Expect(File.Exists(Path.Combine(Path.GetDirectoryName(path),"Source.zip")));
                    File.WriteAllText(path,"foreign");Blocked(()=>kit.Extract(n,folder));Expect(File.ReadAllText(path)=="foreign");
                }
            }
            Expect(!Directory.Exists(Path.Combine(folder,Kit.DirName,"Weather")));
            if(!Kit.Running()){
                Directory.CreateDirectory(Path.Combine(folder,Kit.Bin,"ue4ss"));
                File.WriteAllText(Path.Combine(folder,Kit.Game),"stub");
                Blocked(()=>kit.SetWeather(folder,true));
                Expect(!Directory.Exists(Path.Combine(folder,Kit.Weather)));
                File.WriteAllText(Path.Combine(folder,Kit.Loader),"stub");
                kit.SetWeather(folder,true);
                string flag=Path.Combine(folder,Kit.Weather,"enabled.txt");
                Expect(File.Exists(flag));
                kit.SetWeather(folder,false); Expect(!File.Exists(flag));
                kit.SetWeather(folder,true); Expect(File.Exists(flag));
                var script=Path.Combine(folder,Kit.Weather,@"Scripts\main.lua");
                File.WriteAllText(script,"custom");Blocked(()=>kit.SetWeather(folder,false));
                Expect(File.ReadAllText(script)=="custom"&&File.Exists(flag));
                Console.WriteLine("Weather: missing dependency, enable, disable, restore and conflict passed");
            }else Console.WriteLine("Game is running. Weather file tests skipped.");
        }
        using(var w=new Window(true))w.Preview(@"work\preview.png");
        Console.WriteLine("Verified isolated components. No game or installer launched.");
    }
}
