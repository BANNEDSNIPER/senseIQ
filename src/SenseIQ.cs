using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace SenseIQ {
    static class Program {
        [STAThread] static void Main(string[] args){
            if(args.Length>0&&args[0]=="--apply-update"){Environment.Exit(Updater.Apply(args));return;}
            if(args.Length>0&&args[0]=="--uninstall-helper"){Environment.Exit(Uninstaller.Apply(args));return;}
            if(args.Length>0&&args[0]=="--self-test"){Environment.Exit(LiveChecks.Run());return;}
            Native.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length>1&&args[0]=="--preview"){
                using(var window=new MainWindow(true)){window.Show();if(args.Length>2)window.PreviewPage(int.Parse(args[2]));if(args.Length>3&&args[3]=="min")window.Size=window.MinimumSize;Application.DoEvents();using(var image=new Bitmap(window.Width,window.Height)){window.DrawToBitmap(image,new Rectangle(0,0,image.Width,image.Height));image.Save(args[1]);}window.Close();}return;
            }
            using(var mutex=new Mutex(false,SingleInstance.Name)){
                if(!SingleInstance.Take(mutex,0)){SingleInstance.ActivateExisting();return;}
                try{Updater.StartCleanup();using(var window=new MainWindow(false))Application.Run(window);}finally{mutex.ReleaseMutex();}
            }
        }
    }
    sealed class MainWindow:Form {
        const string Model="qwen3-vl:2b-instruct";
        static readonly Color Bg=Color.FromArgb(19,20,24),PanelColor=Color.FromArgb(27,29,34),InputColor=Color.FromArgb(37,38,46),Ink=Color.FromArgb(240,241,245),Muted=Color.FromArgb(170,175,190),Accent=Color.FromArgb(176,157,244),Green=Color.FromArgb(104,223,175);
        readonly Panel[] pages=new Panel[3];readonly Button[] tabs=new Button[3];readonly Stopwatch clock=Stopwatch.StartNew();
        readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer();readonly bool diagnostic;
        Button game;readonly string[] profiles={"Warzone","Minecraft Java","Counter-Strike 2","Valorant","Fortnite","Apex Legends","Overwatch 2"};NumericUpDown sens,fov;CheckBox gpu;Button sessionButton,finishButton,setupButton,testButton,checkUpdate,installUpdate,uninstallButton;
        Label sessionStatus,summary,diagnostics,selectedWindow,hitLabel,missLabel,unknownLabel,result,detail,aiStatus,modelProgress,updateStatus,latestVersion;
        ProgressBar progress;IntPtr rawBuffer=Marshal.AllocHGlobal(128);bool raw,hotkey,pending,closing,settingUp,updating,uninstalling;
        long deadline;LiveSession session;SessionResult final;string sessionGame,sessionWindow="";double sessionSens;
        volatile DownloadProgress download;volatile string setupNotice="";LocalModelReadiness receipt;bool checkedThisRun;
        ReleaseManifest release;string updateNotice="Check the official signed GitHub channel.";
        public MainWindow(bool diagnostic){
            this.diagnostic=diagnostic;Text="SenseIQ | Gameplay analysis";StartPosition=FormStartPosition.CenterScreen;Size=new Size(960,690);MinimumSize=new Size(900,650);BackColor=Bg;ForeColor=Ink;Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;
            var header=new Panel{Dock=DockStyle.Top,Height=111,BackColor=Bg};Controls.Add(header);
            header.Controls.Add(LabelAt("SenseIQ",24,true,Ink,24,17,280,42));header.Controls.Add(LabelAt("Local gameplay sensitivity coach",10,false,Muted,26,60,360,23));
            var version=LabelAt("v"+Updater.Current.ToString(3)+" • Test build",9,false,Muted,670,24,205,22);version.Anchor=AnchorStyles.Top|AnchorStyles.Right;version.TextAlign=ContentAlignment.MiddleRight;header.Controls.Add(version);
            for(int i=0;i<3;i++){int index=i;tabs[i]=ButtonAt(new[]{"Session","Local AI","App & updates"}[i],24+146*i,86,136,34,false);tabs[i].Click+=(s,e)=>ShowPage(index);header.Controls.Add(tabs[i]);}header.Height=132;
            var body=new Panel{Dock=DockStyle.Fill,Padding=new Padding(24,0,24,22),BackColor=Bg};Controls.Add(body);body.BringToFront();
            for(int i=0;i<pages.Length;i++){pages[i]=new Panel{Dock=DockStyle.Fill,BackColor=Bg,Visible=false};body.Controls.Add(pages[i]);}
            BuildSession();BuildModel();BuildUpdates();
            if(!diagnostic){LoadPreferences();receipt=LocalModelReadiness.Load(PortableRuntime.Root);}
            ShowPage(0);tick.Interval=250;tick.Tick+=(s,e)=>UpdateTick();tick.Start();RefreshUi();
        }
        Label LabelAt(string value,int size,bool bold,Color color,int x,int y,int w,int h){return new Label{Text=value,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,Location=new Point(x,y),Size=new Size(w,h),AutoEllipsis=false};}
        Button ButtonAt(string value,int x,int y,int w,int h,bool primary){
            var b=new Button{Text=value,Location=new Point(x,y),Size=new Size(w,h),FlatStyle=FlatStyle.Flat,BackColor=primary?Accent:InputColor,ForeColor=primary?Bg:Ink,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderColor=primary?Accent:Color.FromArgb(62,65,76);b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(193,179,249):Color.FromArgb(54,56,67);return b;
        }
        Panel Card(Panel page,int y,int h){
            var c=new Panel{Location=new Point(0,y),Size=new Size(page.Width>100?page.Width:840,h),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right,BackColor=PanelColor};page.Controls.Add(c);return c;
        }
        public void PreviewPage(int i){ShowPage(Math.Max(0,Math.Min(2,i)));}
        void ShowPage(int i){for(int j=0;j<pages.Length;j++){pages[j].Visible=j==i;tabs[j].BackColor=j==i?Accent:InputColor;tabs[j].ForeColor=j==i?Bg:Ink;}RefreshUi();}
        NumericUpDown Numeric(int x,int y,int w,decimal min,decimal max,decimal val,int decimals){
            return new NumericUpDown{Location=new Point(x,y),Size=new Size(w,30),Minimum=min,Maximum=max,Value=val,DecimalPlaces=decimals,Increment=decimals==0?1:.05m,BackColor=InputColor,ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle};
        }
        void BuildSession(){
            var page=pages[0];
            var top=Card(page,0,156);
            top.Controls.Add(LabelAt("Game",9,true,Muted,18,13,180,20));game=ButtonAt("Warzone",18,37,204,30,false);var games=new ContextMenuStrip{BackColor=InputColor,ForeColor=Ink,ShowImageMargin=false};foreach(string profile in profiles){string chosen=profile;var item=games.Items.Add(profile);item.Click+=(a,b)=>SelectGame(chosen);}game.Click+=(a,b)=>games.Show(game,new Point(0,game.Height));game.Disposed+=(a,b)=>games.Dispose();top.Controls.Add(game);
            top.Controls.Add(LabelAt("Current sensitivity",9,true,Muted,242,13,160,20));sens=Numeric(242,37,150,.001m,1000,5.5m,3);top.Controls.Add(sens);
            top.Controls.Add(LabelAt("Horizontal FOV",9,true,Muted,413,13,150,20));fov=Numeric(413,37,115,50,150,100,0);top.Controls.Add(fov);

            sessionButton=ButtonAt("Start session",18,82,170,38,true);sessionButton.Click+=(s,e)=>ToggleSession();top.Controls.Add(sessionButton);
            finishButton=ButtonAt("Skip remaining review",200,82,185,38,false);finishButton.Click+=(s,e)=>{if(session!=null&&session.IsStopping)session.DropPending();};finishButton.Visible=false;top.Controls.Add(finishButton);
            sessionStatus=LabelAt("Ready",10,false,Muted,405,82,418,58);top.Controls.Add(sessionStatus);
            selectedWindow=LabelAt("Switch to your game after starting. Press F8 to finish.",9,false,Muted,18,129,790,22);top.Controls.Add(selectedWindow);
            var stats=Card(page,169,137);
            stats.Controls.Add(LabelAt("AI-observed combat samples",10,true,Ink,18,10,320,23));
            hitLabel=LabelAt("0 hits",22,true,Green,18,36,220,40);stats.Controls.Add(hitLabel);
            missLabel=LabelAt("0 misses",22,true,Ink,280,36,240,40);stats.Controls.Add(missLabel);
            unknownLabel=LabelAt("0 uncertain",17,true,Muted,545,42,260,36);stats.Controls.Add(unknownLabel);
            summary=LabelAt("No samples yet.",9,false,Muted,18,80,800,24);stats.Controls.Add(summary);
            diagnostics=LabelAt("Input and capture diagnostics appear during the session.",9,false,Muted,18,105,800,25);stats.Controls.Add(diagnostics);
            var rec=Card(page,318,124);
            rec.Controls.Add(LabelAt("Recommended sensitivity",10,true,Muted,18,10,720,26));
            result=LabelAt("—",25,true,Ink,18,36,800,45);rec.Controls.Add(result);
            detail=LabelAt("Finish a gameplay session to see a recommendation.",9,false,Muted,18,82,800,40);rec.Controls.Add(detail);
            var privacy=LabelAt("Local AI only • No gameplay files, cloud uploads or in-game overlay",9,false,Muted,2,442,830,20);page.Controls.Add(privacy);
        }
        void SelectGame(string profile){game.Text=profile;sens.Value=Calibration.DefaultSensitivity(profile);fov.Value=Calibration.DefaultFov(profile);}
        void BuildModel(){
            var page=pages[1];var card=Card(page,0,284);
            card.Controls.Add(LabelAt("Local vision model",21,true,Ink,18,14,750,40));
            card.Controls.Add(LabelAt("Qwen3-VL 2B Instruct • approximately 1.9 GB model, plus portable runtime",10,false,Muted,18,58,780,30));
            aiStatus=LabelAt("Checking model status…",10,true,Muted,18,94,790,38);card.Controls.Add(aiStatus);
            gpu=new CheckBox{Text="Use GPU acceleration (can reduce gaming FPS)",Location=new Point(18,137),Size=new Size(630,28),ForeColor=Ink,Checked=false};card.Controls.Add(gpu);
            setupButton=ButtonAt("Download local AI",18,179,186,36,true);setupButton.Click+=(s,e)=>SetupModel(true);card.Controls.Add(setupButton);
            testButton=ButtonAt("Test local AI",216,179,155,36,false);testButton.Click+=(s,e)=>SetupModel(false);card.Controls.Add(testButton);
            var folderButton=ButtonAt("Open AI installation",383,179,200,36,false);folderButton.Click+=(s,e)=>OpenAiInstallation();card.Controls.Add(folderButton);
            modelProgress=LabelAt("",9,false,Muted,18,219,780,27);card.Controls.Add(modelProgress);
            card.Controls.Add(LabelAt("Installation folder",9,true,Muted,18,250,135,25));
            var folderPath=new TextBox{Location=new Point(155,249),Size=new Size(Math.Max(100,card.ClientSize.Width-173),27),ReadOnly=true,BackColor=InputColor,ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle,Text=PortableRuntime.Root,AccessibleName="Local AI installation folder"};card.Controls.Add(folderPath);card.SizeChanged+=(s,e)=>folderPath.Width=Math.Max(100,card.ClientSize.Width-173);
            progress=new ProgressBar{Location=new Point(1,288),Size=new Size(824,8),Visible=false};page.Controls.Add(progress);
            var info=Card(page,310,134);info.Controls.Add(LabelAt("Performance and privacy",12,true,Ink,18,12,750,28));
            var t=LabelAt("One request at a time, two CPU threads by default, a five-sample queue and small temporary frames. Samples are discarded if the model falls behind. GPU mode is optional. The app stops its private model runtime after the session.",10,false,Muted,18,48,790,79);info.Controls.Add(t);
        }
        void OpenAiInstallation(){
            try{
                string folder=PortableRuntime.Root;
                if(!Directory.Exists(folder)){
                    MessageBox.Show(this,"The local AI installation folder does not exist yet. Use Download local AI to install it.\n\nExpected folder:\n"+folder,"Local AI installation",MessageBoxButtons.OK,MessageBoxIcon.Information);
                    return;
                }
                Process.Start(new ProcessStartInfo{FileName=folder,UseShellExecute=true});
            }catch(Exception ex){
                MessageBox.Show(this,"Could not open the local AI installation folder:\n"+ex.Message,"Local AI installation",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
        void BuildUpdates(){
            var page=pages[2];var card=Card(page,0,245);
            card.Controls.Add(LabelAt("GitHub signed update channel",20,true,Ink,18,14,780,40));
            card.Controls.Add(LabelAt("Installed: "+Updater.Current.ToString(3)+" (test build)",12,true,Ink,18,60,380,30));
            latestVersion=LabelAt("Latest signed: —",12,true,Ink,430,60,360,30);card.Controls.Add(latestVersion);
            checkUpdate=ButtonAt("Check for updates",18,115,180,36,true);checkUpdate.Click+=(s,e)=>CheckUpdates();card.Controls.Add(checkUpdate);
            installUpdate=ButtonAt("Update & restart",210,115,175,36,false);installUpdate.Click+=(s,e)=>InstallUpdate();card.Controls.Add(installUpdate);
            var gh=ButtonAt("Open GitHub",397,115,150,36,false);gh.Click+=(s,e)=>{try{Process.Start("https://github.com/BANNEDSNIPER/senseIQ/tree/main/updates");}catch(Exception ex){updateNotice=ex.Message;RefreshUi();}};card.Controls.Add(gh);
            updateStatus=LabelAt(updateNotice,10,false,Muted,18,168,790,65);card.Controls.Add(updateStatus);
            var remove=Card(page,258,153);remove.Controls.Add(LabelAt("Uninstall SenseIQ",16,true,Ink,18,12,750,35));remove.Controls.Add(LabelAt("Remove this app, downloaded AI models, portable runtime and app data. You can choose whether to keep older recordings.",10,false,Muted,18,53,790,48));uninstallButton=ButtonAt("Uninstall SenseIQ",18,105,190,36,false);uninstallButton.ForeColor=Color.FromArgb(255,155,155);uninstallButton.FlatAppearance.BorderColor=Color.FromArgb(175,79,79);uninstallButton.Click+=(a,b)=>RequestUninstall();remove.Controls.Add(uninstallButton);
        }
        bool Busy{get{return session!=null||pending||settingUp||updating||uninstalling;}}
        bool ModelVerified{get{return PortableRuntime.Installed&&receipt!=null&&receipt.Matches(Model)&&receipt.Verified;}}
        void LoadPreferences(){
            try{string p=Path.Combine(PortableRuntime.Root,"live-settings.json");if(!File.Exists(p))return;
                var d=VisionAI.Dict(VisionAI.Json().DeserializeObject(File.ReadAllText(p)));string g=VisionAI.Str(d,"game");if(Array.IndexOf(profiles,g)>=0)SelectGame(g);
                sens.Value=Math.Max(sens.Minimum,Math.Min(sens.Maximum,Convert.ToDecimal(d["sensitivity"],CultureInfo.InvariantCulture)));
                fov.Value=Math.Max(fov.Minimum,Math.Min(fov.Maximum,Convert.ToDecimal(d["fov"],CultureInfo.InvariantCulture)));gpu.Checked=VisionAI.Bool(d,"gpu");
            }catch{}
        }
        void SavePreferences(){if(diagnostic)return;try{Directory.CreateDirectory(PortableRuntime.Root);File.WriteAllText(Path.Combine(PortableRuntime.Root,"live-settings.json"),VisionAI.Json().Serialize(new{game=game.Text,sensitivity=sens.Value,fov=fov.Value,gpu=gpu.Checked}));}catch{}}
        void ToggleSession(){
            if(session!=null){if(!session.IsStopping)EndSession();return;}
            if(pending){pending=false;sessionStatus.Text="Start cancelled.";RefreshUi();return;}
            if(settingUp||updating)return;
            if(!ModelVerified){ShowPage(1);setupNotice="Download or test the local model first.";RefreshUi();return;}
            if(Calibration.DegreesPerCount(game.Text,(double)sens.Value)<=0){sessionStatus.Text="Enter a valid sensitivity for this game.";return;}
            SavePreferences();final=null;sessionWindow="";pending=true;deadline=clock.ElapsedMilliseconds+5000;RefreshUi();
        }
        void StartSession(){
            pending=false;IntPtr window=Native.GetForegroundWindow();uint pid;
            Native.GetWindowThreadProcessId(window,out pid);
            if(window==IntPtr.Zero||pid==0||pid==(uint)Process.GetCurrentProcess().Id){sessionStatus.Text="No game selected. Try again and switch within five seconds.";RefreshUi();return;}
            try{
                raw=Native.RegisterRawInputDevices(new[]{new Native.RawDevice{Page=1,Usage=2,Flags=0x100,Target=Handle}},1,(uint)Marshal.SizeOf(typeof(Native.RawDevice)));
                // Passive Windows key-state polling remains available if raw registration fails.
                hotkey=Native.RegisterHotKey(Handle,1,0x4000,0x77);
                sessionGame=game.Text;sessionSens=(double)sens.Value;
                session=new LiveSession(window,pid,sessionGame,sessionSens,(double)fov.Value,Model,gpu.Checked,raw);sessionWindow=session.WindowTitle+(raw?"":" (raw input unavailable; polling only)");session.Start();
            }catch(Exception ex){UnregisterInput();session=null;sessionStatus.Text="Could not start: "+ex.Message;}RefreshUi();
        }
        void EndSession(){if(session==null)return;UnregisterInput();session.Stop();RefreshUi();}
        void UnregisterInput(){
            if(raw)Native.RegisterRawInputDevices(new[]{new Native.RawDevice{Page=1,Usage=2,Flags=1,Target=IntPtr.Zero}},1,(uint)Marshal.SizeOf(typeof(Native.RawDevice)));raw=false;
            if(hotkey)Native.UnregisterHotKey(Handle,1);hotkey=false;
        }
        void SetupModel(bool downloadModel){
            if(Busy)return;
            if(downloadModel&&MessageBox.Show("Download the portable local AI runtime and 1.9 GB vision model into SenseIQ's dependencies folder? No system installation or gameplay upload.","SenseIQ local AI",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            if(!downloadModel&&!PortableRuntime.Installed){setupNotice="Download the portable runtime first.";RefreshUi();return;}
            settingUp=true;setupNotice="Preparing local model…";download=null;RefreshUi();
            new Thread(()=>{
                bool installed=false,ok=false;string message;
                try{
                    if(downloadModel)PortableRuntime.Install(p=>download=p);
                    using(var local=new LocalModelProcess()){
                        if(downloadModel)VisionAI.Pull(local.BaseUrl,Model,p=>download=p);
                        VisionAI.CheckLocal(local.BaseUrl,Model);installed=true;download=new DownloadProgress("Testing a private image with the model…");
                        VisionAI.CheckLocalVision(local.BaseUrl,Model);ok=true;
                    }
                    message="Downloaded and working. Private vision test passed.";
                }catch(Exception ex){message="Local AI not verified: "+ex.Message;}
                var r=new LocalModelReadiness(Model,ok?"verified":"failed",installed,DateTime.UtcNow);
                try{r.Save(PortableRuntime.Root);}catch(Exception ex){message+=" Could not save check: "+ex.Message;}
                if(!closing)try{BeginInvoke(new Action(()=>{receipt=r;checkedThisRun=true;settingUp=false;download=null;setupNotice=message;RefreshUi();}));}catch{}
            }){IsBackground=true,Priority=ThreadPriority.BelowNormal}.Start();
        }
        void CheckUpdates(){
            if(Busy)return;release=null;updating=true;updateNotice="Checking signed GitHub manifest…";RefreshUi();
            new Thread(()=>{try{var m=Updater.Check(Updater.GetFeed());if(!closing)BeginInvoke(new Action(()=>{release=m;updating=false;updateNotice=m.Version>Updater.Current?"Signed update available.":m.Version==Updater.Current?"You're up to date.":"This test build is newer than the signed channel.";RefreshUi();}));}catch(Exception ex){if(!closing)try{BeginInvoke(new Action(()=>{updating=false;updateNotice=ex.Message;RefreshUi();}));}catch{}}}){IsBackground=true,Priority=ThreadPriority.BelowNormal}.Start();
        }
        void InstallUpdate(){
            if(Busy||release==null||release.Version<=Updater.Current)return;
            if(MessageBox.Show("Update this SenseIQ executable in place and restart? Dependencies and settings stay where they are.","SenseIQ",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            var m=release;string target=Application.ExecutablePath;updating=true;updateNotice="Staging signed update…";RefreshUi();
            new Thread(()=>{try{string stage=Updater.Stage(Updater.GetFeed(),m);if(!closing)BeginInvoke(new Action(()=>{try{Updater.BeginInstall(stage,target);Close();}catch(Exception ex){updating=false;updateNotice=ex.Message;RefreshUi();}}));}catch(Exception ex){if(!closing)try{BeginInvoke(new Action(()=>{updating=false;updateNotice=ex.Message;RefreshUi();}));}catch{}}}){IsBackground=true,Priority=ThreadPriority.BelowNormal}.Start();
        }
        void RequestUninstall(){
            if(Busy||diagnostic)return;
            bool recordings;
            using(var dialog=new Form()){
                dialog.Text="Uninstall SenseIQ";dialog.StartPosition=FormStartPosition.CenterParent;dialog.Size=new Size(590,340);dialog.MinimumSize=dialog.MaximumSize=dialog.Size;dialog.FormBorderStyle=FormBorderStyle.FixedDialog;dialog.MaximizeBox=false;dialog.MinimizeBox=false;dialog.ShowInTaskbar=false;dialog.BackColor=Bg;dialog.ForeColor=Ink;dialog.Font=Font;
                dialog.Controls.Add(LabelAt("Remove SenseIQ?",20,true,Ink,20,15,540,42));
                dialog.Controls.Add(LabelAt("This permanently removes the current executable, downloaded local AI models, portable runtime, settings and shared SenseIQ app data. It does not remove other apps or unrelated files beside SenseIQ.",10,false,Muted,20,65,535,75));
                var keepChoice=new CheckBox{Text="Also delete recordings saved by older versions",Location=new Point(20,147),Size=new Size(530,30),Checked=true,ForeColor=Ink};dialog.Controls.Add(keepChoice);
                dialog.Controls.Add(LabelAt("This cannot be undone. Choose Cancel to keep your app and data.",9,false,Muted,20,190,535,40));
                var cancel=ButtonAt("Cancel",298,242,112,38,false);cancel.DialogResult=DialogResult.Cancel;dialog.Controls.Add(cancel);
                var remove=ButtonAt("Uninstall",422,242,130,38,false);remove.BackColor=Color.FromArgb(178,66,72);remove.ForeColor=Ink;remove.FlatAppearance.BorderColor=Color.FromArgb(210,94,94);remove.DialogResult=DialogResult.OK;dialog.Controls.Add(remove);
                dialog.CancelButton=cancel;dialog.AcceptButton=cancel;dialog.Shown+=(a,b)=>cancel.Focus();
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                recordings=keepChoice.Checked;
            }
            uninstalling=true;RefreshUi();
            try{Uninstaller.Begin(Application.ExecutablePath,recordings);Close();}
            catch(Exception ex){uninstalling=false;updateNotice="Uninstall could not start: "+ex.Message;RefreshUi();MessageBox.Show(ex.Message,"SenseIQ uninstall",MessageBoxButtons.OK,MessageBoxIcon.Error);}
        }
        void UpdateTick(){
            if(pending&&clock.ElapsedMilliseconds>=deadline)StartSession();
            if(session!=null&&session.Done){UnregisterInput();final=session.Snapshot();sessionStatus.Text=session.Status;session=null;}
            RefreshUi();
        }
        void RefreshUi(){
            if(sessionButton==null||setupButton==null||checkUpdate==null)return;
            bool running=session!=null;sessionButton.Enabled=!settingUp&&!updating&&!uninstalling&&(!running||!session.IsStopping);
            sessionButton.Text=pending?"Cancel start":running?(session.IsStopping?"Finishing session…":"End session  (F8)"):"Start session";
            finishButton.Visible=running&&session.IsStopping;finishButton.Enabled=running&&session.IsStopping;
            game.Enabled=sens.Enabled=fov.Enabled=!Busy;gpu.Enabled=!Busy;
            if(pending)sessionStatus.Text="Switch to your game in "+Math.Max(1,(deadline-clock.ElapsedMilliseconds+999)/1000)+"s.";
            else if(running){
                if(session.IsStopping)sessionStatus.Text="Finishing queued local samples…";
                else if(!session.Ready)sessionStatus.Text="Starting private local vision model…";
                else sessionStatus.Text=session.IsActive()?(String.IsNullOrEmpty(session.CaptureNotice)?session.Status:session.CaptureNotice):"Paused: return to selected game, or end session.";
                if(!hotkey&&!session.IsStopping)sessionStatus.Text+=" F8 unavailable; use End session.";
            }else if(final==null&&(sessionStatus.Text=="Ready"||sessionStatus.Text=="Set up your local AI first."||sessionStatus.Text=="Ready."))sessionStatus.Text=ModelVerified?"Ready.":"Set up your local AI first.";
            selectedWindow.Text=String.IsNullOrEmpty(sessionWindow)?"Switch to your game after starting. Press F8 to finish.":"Selected window: "+sessionWindow;
            var r=running?session.Snapshot():final;
            if(r==null){diagnostics.Text="Input and capture diagnostics appear during the session.";hitLabel.Text="0 hits";missLabel.Text="0 misses";unknownLabel.Text="0 uncertain";summary.Text="No samples yet.";result.Text="—";result.ForeColor=Ink;detail.Text="Finish a gameplay session to see a recommendation.";}
            else{
                hitLabel.Text=r.Hits+" hits";missLabel.Text=r.Misses+" misses";unknownLabel.Text=r.Unknown+" uncertain";
                summary.Text=r.Presses+" presses · "+r.Sampled+" sampled · "+r.Reviewed+" reviewed · "+r.Skipped+" skipped · "+r.Pending+" pending";
                diagnostics.Text=r.Frames+" frames · "+r.RawPresses+" raw / "+r.PollPresses+" polled presses · "+r.RawEvents+" raw events · "+r.Ignored+" ignored · "+r.Errors+" AI errors";
                if(running){result.Text="Review in progress";result.ForeColor=Ink;detail.Text=r.LastModelError.Length>0?"Last AI error: "+r.LastModelError:r.Presses==0?"Waiting for mouse presses in the selected game. Use left-click and check the selected window.":r.Frames==0?"Mouse input detected; waiting for visible gameplay. Try borderless windowed mode.":"Recommendation appears after the session; no live aim guidance.";}
                else if(!r.Enough){result.Text="Not enough reliable data";result.ForeColor=Ink;detail.Text=r.LastModelError.Length>0?"Last AI error: "+r.LastModelError:r.Presses==0?"No left-click presses detected. Check the selected window and play in borderless windowed mode.":r.Frames==0?"No visible gameplay frames captured. Try borderless windowed mode.":r.Reviewed==0?"No samples reached AI review. Keep the game selected and wait for the model.":r.RawEvents==0?"No raw mouse motion available; hits/misses can be reviewed, but sensitivity needs usable aim evidence.":r.Usable+" usable aim outcomes; at least 5 needed. Play more combat and try GPU acceleration if many samples were skipped.";}

                else{result.Text=Calibration.Display(sessionGame,sessionSens,r.Gain,true);result.ForeColor=Green;
                    detail.Text="Current "+Calibration.Display(sessionGame,sessionSens,1,true)+" · "+r.Usable+" usable outcomes · "+(r.Gain==1?"Retest current setting":r.Gain<1?"Try a lower sensitivity":"Try a higher sensitivity")+". Estimated, not a proven optimum.";}
            }
            setupButton.Enabled=testButton.Enabled=!Busy;checkUpdate.Enabled=!Busy;if(uninstallButton!=null)uninstallButton.Enabled=!Busy;installUpdate.Enabled=!Busy&&release!=null&&release.Version>Updater.Current;
            aiStatus.Text=settingUp?"Preparing local vision…":receipt!=null&&receipt.Matches(Model)?receipt.Display(checkedThisRun):PortableRuntime.Installed?"Runtime installed. Test the model or download it.":"Local AI not downloaded.";
            aiStatus.ForeColor=ModelVerified?Green:Muted;var dp=download;modelProgress.Text=settingUp&&dp!=null?dp.Display:setupNotice;
            progress.Visible=settingUp&&dp!=null&&dp.HasPercent;if(progress.Visible)progress.Value=dp.Percent;
            latestVersion.Text="Latest signed: "+(release==null?"—":release.Version.ToString(3));updateStatus.Text=updateNotice;
        }
        protected override void WndProc(ref Message m){
            if((uint)m.Msg==SingleInstance.ActivateMessage){if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Show();Activate();return;}
            if(m.Msg==0x0312&&m.WParam.ToInt32()==1){EndSession();return;}
            if(m.Msg==0x00FF&&raw&&session!=null&&!session.IsStopping){
                uint len=128,h=(uint)Marshal.SizeOf(typeof(Native.RawHeader));uint got=Native.GetRawInputData(m.LParam,0x10000003,rawBuffer,ref len,h);
                if(got!=uint.MaxValue&&got>=h+24){var header=(Native.RawHeader)Marshal.PtrToStructure(rawBuffer,typeof(Native.RawHeader));if(header.Type==0){var rm=(Native.RawMouse)Marshal.PtrToStructure(IntPtr.Add(rawBuffer,(int)h),typeof(Native.RawMouse));session.Input((rm.Flags&1)==0?rm.X:0,rm.Buttons);}}
            }
            base.WndProc(ref m);
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(session!=null&&!diagnostic&&MessageBox.Show("Close this session? Any unreviewed samples and in-memory results will be discarded.","SenseIQ",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes){e.Cancel=true;return;}
            closing=true;tick.Stop();pending=false;UnregisterInput();if(session!=null){session.Stop();session.DropPending();}
            if(rawBuffer!=IntPtr.Zero){Marshal.FreeHGlobal(rawBuffer);rawBuffer=IntPtr.Zero;}base.OnFormClosing(e);
        }
    }
}
