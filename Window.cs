using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;

class Surface:Panel{
    public Surface(){DoubleBuffered=true;}
}
class Window:Form{
    internal static readonly string[] Names={"存档管理器","MapLite 清晰地图","自动去云去雾","DLSS 帧生成","PvE 抓取修复","ArkPatch 原地更新"};
    static readonly string[] Info={
        "按地图定时备份，查看时间线和回档。","使用本地底图，保留探索遮罩与标记。",
        "进入地图后关闭云雾，报告当前地图。","RTX 20 / 30 单机选装，另下载约 86 MiB。",
        "仅私人非专用房主。将修改游戏主程序。","实验性工具。更新会改写游戏和 Steam 记录。"};
    readonly Updates updates=new Updates();
    readonly Updates.Package[] installed=new Updates.Package[6];
    readonly Button update=new Button();
    readonly CheckBox offline=new CheckBox();
    string VersionOf(int i){return installed[i]==null?Updates.BuiltIn[i]:installed[i].Version;}
    internal static Color C(string v){return ColorTranslator.FromHtml("#"+v);}
    static Color bg=C("0B131E"),text=C("F1F6FC"),muted=C("ABBED1"),teal=C("61E6C3");
    static Color[] accents={teal,C("84C7FF"),C("EFD18D"),C("ADDA79"),C("FFAC8C"),C("BAA6FF")};
    readonly Surface page=new Surface();
    readonly CheckBox[] cards=new CheckBox[6];
    readonly Button start=new Button(),folder=new Button(),refresh=new Button();
    string output=AppDomain.CurrentDomain.BaseDirectory;
    string root;
    string[] status;
    bool busy;
    float scale=1;
    internal Window(bool mock=false){
        Text="方舟全能工具箱   /   ARK Toolkit";
        BackColor=bg;AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        using(var g=CreateGraphics())scale=Math.Min(2f,Math.Max(1f,g.DpiX/96f));
        var area=Screen.PrimaryScreen.WorkingArea;
        scale=Math.Max(.76f,Math.Min(scale,Math.Min((area.Width-34)/912f,(area.Height-58)/666f)));
        ClientSize=new Size(U(912),U(666));AutoScroll=true;
        page.Size=ClientSize;page.Paint+=PaintPage;Controls.Add(page);
        for(int i=0;i<6;i++){
            int n=i;
            var b=cards[i]=new CheckBox{Appearance=Appearance.Button,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,AccessibleName=Names[i],TabIndex=i};
            b.FlatAppearance.BorderSize=0;b.FlatAppearance.CheckedBackColor=bg;b.FlatAppearance.MouseOverBackColor=bg;
            Add(b,32+(i%2)*432,171+(i/2)*112,416,100);
            b.Paint+=(s,e)=>PaintCard(n,e.Graphics);
            b.CheckedChanged+=delegate{UpdateCount();};
            b.GotFocus+=delegate{b.Invalidate();};b.LostFocus+=delegate{b.Invalidate();};
        }
        AddButton(update,608,109,132,35,"检查组件更新",false);
        update.Click+=delegate{CheckUpdates();};
        offline.Text="只用内置版";offline.ForeColor=muted;offline.BackColor=bg;
        offline.Font=new Font("Microsoft YaHei UI",14*scale,FontStyle.Regular,GraphicsUnit.Pixel);
        Add(offline,749,513,134,35);offline.CheckedChanged+=delegate{Scan(mock);};
        AddButton(refresh,754,109,125,35,"重新检测",false);refresh.Click+=delegate{Scan(false);};
        AddButton(folder,32,592,138,42,"更改解包位置",false);
        folder.Click+=delegate{using(var f=new FolderBrowserDialog{Description="选择可写目录，仅存放选中的工具。游戏目录由各组件独立确认。",SelectedPath=output}){
            if(f.ShowDialog(this)==DialogResult.OK){output=f.SelectedPath;page.Invalidate();}
        }};
        AddButton(start,632,587,247,50,"",true);
        start.Click+=delegate{RunQueue();};
        Scan(mock);UpdateCount();
    }
    int U(int x){return (int)Math.Round(x*scale);}
    void Add(Control c,int x,int y,int w,int h){
        c.SetBounds(U(x),U(y),U(w),U(h));page.Controls.Add(c);
    }
    void AddButton(Button b,int x,int y,int w,int h,string title,bool primary){
        b.Text=title;b.Cursor=Cursors.Hand;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.BackColor=primary?teal:C("213449");b.ForeColor=primary?bg:text;
        b.Font=new Font("Microsoft YaHei UI",(primary?16:14)*scale,FontStyle.Bold,GraphicsUnit.Pixel);Add(b,x,y,w,h);
    }
    void Scan(bool mock){
        root=null;
        if(!mock)try{var roots=SteamLocator.Find(null).ToArray();if(roots.Length==1)root=roots[0];}catch{}
        status=Kit.Detect(root);
        for(int i=0;i<6;i++){
            installed[i]=mock||offline.Checked?null:updates.Cached(i);
            if(installed[i]!=null)status[i]+="   ·   已更新"+(installed[i].Preview?"（预发布）":"");
        }
        if(mock){root=@"D:\SteamLibrary\steamapps\common\ARK Survival Ascended";status=new[]{"自动识别","发现补丁","需 UE4SS","单机限定","仅私人房主","含 Python 运行环境"};}
        page.Invalidate(true);
    }
    void UpdateCount(){
        int n=cards.Count(x=>x.Checked);
        start.Enabled=n>0&&!busy;start.BackColor=n==0?C("31475A"):teal;
        start.Text=n==0?"请勾选组件":("开始选装   ·   "+n+" 项   →");
        page.Invalidate();
    }
    static void T(Graphics g,string s,int x,int y,int w,int h,float size,Color color,bool bold=false){
        using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(color))
        using(var format=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(s,f,brush,new RectangleF(x,y,w,h),format);
    }
    static void Box(Graphics g,int x,int y,int w,int h,int r,Color fill,Color edge){
        using(var path=new GraphicsPath())using(var b=new SolidBrush(fill))using(var p=new Pen(edge)){
            path.AddArc(x,y,r,r,180,90);path.AddArc(x+w-r,y,r,r,270,90);path.AddArc(x+w-r,y+h-r,r,r,0,90);path.AddArc(x,y+h-r,r,r,90,90);
            path.CloseFigure();g.FillPath(b,path);g.DrawPath(p,path);
        }
    }
    void PaintPage(object sender,PaintEventArgs e){
        var g=e.Graphics;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var b=new LinearGradientBrush(new Point(0,0),new Point(910,80),C("112437"),C("123538")))g.FillRectangle(b,0,0,912,97);
        using(var p=new Pen(C("24605B"),1)){
            for(int i=0;i<9;i++)g.DrawLines(p,new[]{new Point(383+i*7,96),new Point(556+i*3,45+i*4),new Point(627+i*3,68+i*3),new Point(762+i*2,6+i*5),new Point(911,61+i*5)});
        }
        using(var p=new Pen(teal,4)){g.DrawLines(p,new[]{new Point(33,67),new Point(56,24),new Point(79,67),new Point(65,67),new Point(56,50),new Point(47,67),new Point(33,67)});}
        T(g,"方舟全能工具箱",97,12,350,46,28,text,true);
        T(g,"ARK   /   SURVIVAL ASCENDED      +      TOOLKIT",99,54,410,27,12,teal,true);
        T(g,"v"+Kit.Version,760,32,140,31,14,text,true);
        T(g,"STEAM",32,112,72,28,14,teal,true);
        T(g,root??"未定位到唯一的游戏目录，请在各组件中核对路径",110,112,480,28,14,muted);
        for(int i=0;i<6;i++){
            using(var b=new SolidBrush(cards[i].Checked?accents[i]:C("33475C")))g.FillRectangle(b,33+i*29,529,23,5);
        }
        T(g,"仅打开所选工具，按顺序分别确认。关闭当前工具后继续下一项。",222,514,520,34,14,text);
        T(g,"解包位置    "+Path.Combine(output,Kit.DirName),32,546,847,30,13,muted);
        T(g,"已选 "+cards.Count(c=>c.Checked)+" / 6     ·     选装前请退出游戏并暂停更新",187,593,435,40,14,muted);
    }
    void PaintCard(int i,Graphics g){
        var c=cards[i];var a=accents[i];bool check=c.Checked;
        g.Clear(bg);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
        bool hover=c.ClientRectangle.Contains(c.PointToClient(Cursor.Position));
        Box(g,1,1,413,97,22,check?C("17313A"):hover?C("1B2D40"):C("142232"),check||c.Focused?a:C("2A3D51"));
        T(g,"0"+(i+1),17,10,39,32,16,a,true);
        T(g,Names[i],57,9,231,34,18,text,true);
        T(g,VersionOf(i),265,12,104,29,12,a,true);
        Box(g,372,15,23,23,9,check?a:bg,check?a:muted);
        if(check)using(var p=new Pen(bg,2.6f))g.DrawLines(p,new[]{new Point(377,26),new Point(382,31),new Point(391,21)});
        T(g,Info[i],16,41,387,28,14,muted);
        T(g,status[i],16,68,380,23,12,a,true);
    }
    bool Ask(string msg,string title){
        return MessageBox.Show(this,msg,title,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    }
    async void CheckUpdates(){
        if(busy)return;
        busy=true;page.Enabled=false;update.Text="正在检查…";
        var selected=Kit.Plan(cards.Select(c=>c.Checked).ToArray());
        if(selected.Length==0)selected=new[]{0,1,3,4,5};
        var notes=new List<string>();
        try{
            int number=0;
            foreach(int i in selected){
                number++;
                if(i==2){notes.Add(Names[i]+"  随工具箱更新");continue;}
                try{
                    var old=await Task.Run(()=>updates.Cached(i,true));string current=old==null?Updates.BuiltIn[i]:old.Version;
                    update.Text="检查 "+number+" / "+selected.Length;
                    var pkg=await Task.Run(()=>Updates.Check(i,current));
                    if(pkg==null){notes.Add(Names[i]+"  "+current+"  暂无可用更新");continue;}
                    if(!Ask(Names[i]+"    "+current+"  →  "+pkg.Version+(pkg.Preview?" （预发布版）":"")+
                        "\n\nGitHub  /  weq060601-coder\n"+pkg.Name+"    "+(pkg.Size/1048576.0).ToString("0.00")+" MiB\n\n下载并校验后，下次选装将使用新版。现在不会打开安装器或改动游戏。\n\n确认下载？","更新组件")){
                        notes.Add(Names[i]+"  已跳过");continue;
                    }
                    update.Text="正在下载…";
                    await Task.Run(()=>updates.Download(pkg));
                    notes.Add(Names[i]+"  已下载 "+pkg.Version);
                }catch(Exception ex){notes.Add(Names[i]+"  更新失败，保留原版本。"+ex.Message);}
            }
            if(offline.Checked)notes.Add("当前只用内置版。取消勾选即可使用下载的组件。");
            MessageBox.Show(this,String.Join("\n",notes),"组件更新");
        }finally{busy=false;page.Enabled=true;update.Text="检查组件更新";Scan(false);UpdateCount();}
    }
    async void RunQueue(){
        if(busy)return;
        bool[] picked=cards.Select(c=>c.Checked).ToArray();
        if(Kit.ValidateSelection(picked)!=null)return;
        if(Kit.Running()){MessageBox.Show(this,"请完全退出方舟后重试。");return;}
        string overview=String.Join("\n",Enumerable.Range(0,6).Where(i=>picked[i]).Select(i=>"  •  "+Names[i]));
        if(!Ask("按顺序打开以下组件，安装或卸载由你分别确认。\n\n"+overview+
            "\n\n请先备份重要存档，确保 Steam 没有写入游戏文件。"+
            (picked[3]&&picked[4]?"\n\n帧生成仅限离线单机，私人联机前请先卸载。两个工具可用于切换和还原。":"")+
            "\n\n继续吗？","确认选装清单"))return;
        busy=true;page.Enabled=false;
        var log=new List<string>();
        try{
            using(var kit=new Kit()){
                foreach(int i in Kit.Plan(picked)){
                    if(Kit.Running()){log.Add("游戏正在运行，已停止后续操作。");break;}
                    start.Text="处理中   ·   "+Names[i];
                    try{
                        if(i==2){log.Add(Names[i]+"  /  "+Weather(kit));continue;}

                        string caution=i==3?"仅供 RTX 20 / 30 离线单机。需要合适驱动和硬件加速 GPU 计划。请勿在联机或反作弊环境使用。":
                            i==4?"只用于私人非专用房主。安装会修改 ArkAscended.exe，原签名将失效。受保护联机前必须还原。":
                            i==5?"ArkPatch 方舟专版 v"+VersionOf(i)+"。执行更新会改写游戏文件和 Steam 记录。请先备份存档，更新前还原游戏补丁。\n\n请在更新器的「磁盘空间」中核对缓存和恢复位置。已有未完成的写入或回滚时，请用原版本完成恢复。":null;
                        if(caution!=null&&!Ask(caution+"\n\n打开管理界面吗？",Names[i])){log.Add(Names[i]+"  /  已跳过");continue;}
                        int index=i;
                        string path=null;
                        if(installed[index]!=null)try{path=await Task.Run(()=>updates.Extract(installed[index],output));}
                        catch(Exception ex){
                            if(!Ask(ex.Message+"\n改用内置版 "+Updates.BuiltIn[index]+" 吗？",Names[index]))continue;
                        }
                        if(path==null)path=await Task.Run(()=>kit.Extract(index,output));
                        if(Kit.Running())throw new IOException("请先退出方舟。");
                        using(var child=Process.Start(new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)})){
                            await Task.Run(()=>child.WaitForExit());
                            log.Add(Names[i]+(child.ExitCode==0?"  /  已关闭，请以组件提示为准":"  /  退出码 "+child.ExitCode));
                        }
                    }catch(Exception ex){log.Add(Names[i]+"  /  "+ex.Message);}
                    if(picked.Skip(i+1).Any(x=>x)&&MessageBox.Show(this,"上一项结果\n"+log.Last()+"\n\n下一项为 "+Names[Array.IndexOf(picked,true,i+1)]+"。是否继续？","选装进度",MessageBoxButtons.OKCancel)!=DialogResult.OK){log.Add("后续项目已取消");break;}
                }
            }
            MessageBox.Show(this,String.Join("\n",log),"选装记录");
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"无法处理");}
        finally{busy=false;page.Enabled=true;Scan(false);UpdateCount();}
    }
    string Weather(Kit kit){
        string game=root;
        if(game==null)using(var f=new FolderBrowserDialog{Description="选择方舟根目录，包含 ShooterGame"}){if(f.ShowDialog(this)!=DialogResult.OK)return "已跳过";game=f.SelectedPath;}
        Kit.CheckWeather(game);
        bool active=File.Exists(Path.Combine(game,Kit.Weather,"enabled.txt"));
        if(!Ask(game+"\n\n仅限单机。脚本会执行 r.fog 0 和 r.volumetricCloud 0，并向本地 Saved 写入 ARKSaveManager.map。需已配置的 UE4SS，工具箱不安装加载器。"+
            (active?"\n\n发现启用标记。要停用此脚本并保留文件吗？":"\n\n安装并启用去云去雾吗？"),Names[2]))return "未更改";
        return kit.SetWeather(game,!active);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){if(busy&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;base.OnFormClosing(e);}
    internal void Preview(string target){
        Opacity=0;Show();cards[0].Checked=true;cards[1].Checked=true;output=@"D:\ARK";Application.DoEvents();
        using(var bmp=new Bitmap(page.Width,page.Height)){page.DrawToBitmap(bmp,page.ClientRectangle);bmp.Save(target,System.Drawing.Imaging.ImageFormat.Png);}
        Close();
    }
    [STAThread] static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Window());}
}
