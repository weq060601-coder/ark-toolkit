using System;
using System.Linq;
using System.IO;
using System.Windows.Forms;

internal static class Verify {
    static void Expect(bool ok){if(!ok)throw new Exception("Verification failed");}
    static void Blocked(Action a){try{a();}catch(IOException){return;}throw new Exception("Expected refusal");}
    [STAThread] public static void Main(){
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        string folder=Path.GetFullPath(Path.Combine("work",Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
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
