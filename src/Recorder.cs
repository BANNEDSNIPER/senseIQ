using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace SenseIQ {
    sealed class Frame { public long T; public string File; }
    struct Motion { public long T; public int X,Y,AbsX; }
    sealed class Recording {
        public string Folder,Game,Window;public bool AutoCalibration; public double DPI,Sens,Cm,Fov; public int Fps; public long Bytes,ActiveMs; public string Note="";
        readonly object inputLock=new object();public List<Frame> Frames=new List<Frame>(); public List<Motion> Moves=new List<Motion>(); public List<long> Shots=new List<long>();
        public long IndexReserve(){lock(inputLock){return RecordingBudget.IndexReserve(Frames.Count+1,Shots.Count,Moves.Count);}}
        public void Raw(int dx,int dy,bool click,long t) {lock(inputLock){
            if(click && (Shots.Count==0 || t-Shots[Shots.Count-1]>=175)) Shots.Add(t);
            if(dx==0 && dy==0)return; long bucket=t/10*10; int i=Moves.Count-1;
            if(i>=0&&Moves[i].T==bucket){var m=Moves[i];m.X+=dx;m.Y+=dy;m.AbsX+=Math.Abs(dx);Moves[i]=m;}
            else Moves.Add(new Motion{T=bucket,X=dx,Y=dy,AbsX=Math.Abs(dx)});}
        }
        static string Clean(string s){return (s??"").Replace('\t',' ').Replace('\r',' ').Replace('\n',' ');}
        // Commit the index logs with atomic replacement, then the session marker last.
        // Each periodic checkpoint is recoverable even if capture ends unexpectedly.
        static void AtomicWrite(string path,Action<StreamWriter> write){
            string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false))){write(writer);writer.Flush();stream.Flush(true);}
                if(File.Exists(path))File.Replace(temporary,path,null,true);else File.Move(temporary,path);
            }finally{if(File.Exists(temporary))File.Delete(temporary);}
        }
        public void Save(string checkpointNote=null){
            var inv=CultureInfo.InvariantCulture;
            List<Motion> moves;List<long> shots;
            // The worker owns Frames/Bytes/ActiveMs; final save is called after joining it.
            lock(inputLock){moves=new List<Motion>(Moves);shots=new List<long>(Shots);}
            AtomicWrite(Path.Combine(Folder,"frames.tsv"),w=>{foreach(var f in Frames)w.WriteLine(f.T.ToString(inv)+"\t"+f.File);});
            AtomicWrite(Path.Combine(Folder,"clicks.tsv"),w=>{foreach(long t in shots)w.WriteLine(t.ToString(inv));});
            AtomicWrite(Path.Combine(Folder,"mouse.tsv"),w=>{foreach(var m in moves)w.WriteLine(m.T.ToString(inv)+"\t"+m.X.ToString(inv)+"\t"+m.Y.ToString(inv)+"\t"+m.AbsX.ToString(inv));});
            AtomicWrite(Path.Combine(Folder,"session.tsv"),w=>{
                w.WriteLine(AutoCalibration?"SenseIQ3":"SenseIQ2");w.WriteLine(Clean(Game));w.WriteLine(Clean(Window));
                w.WriteLine(string.Join("\t",new[]{DPI.ToString(inv),Sens.ToString(inv),Cm.ToString(inv),Fov.ToString(inv),Fps.ToString(inv),Bytes.ToString(inv),ActiveMs.ToString(inv)}));
                w.WriteLine(Clean(checkpointNote??Note));
            });
        }
        public static Recording Load(string folder){var inv=CultureInfo.InvariantCulture;string[] h=File.ReadAllLines(Path.Combine(folder,"session.tsv"));if(h.Length<5||(h[0]!="SenseIQ2"&&h[0]!="SenseIQ3"))throw new IOException("Not a supported SenseIQ recording folder.");bool auto=h[0]=="SenseIQ3";string[] n=h[3].Split('\t');if(n.Length!=7)throw new IOException("Invalid session metadata.");var r=new Recording{AutoCalibration=auto,Folder=folder,Game=h[1],Window=h[2],DPI=double.Parse(n[0],inv),Sens=double.Parse(n[1],inv),Cm=double.Parse(n[2],inv),Fov=double.Parse(n[3],inv),Fps=int.Parse(n[4],inv),Bytes=long.Parse(n[5],inv),ActiveMs=long.Parse(n[6],inv),Note=h[4]};if(!(r.DPI>=100&&r.DPI<=32000&&r.Fov>=50&&r.Fov<=150&&r.Fps>=5&&r.Fps<=30&&r.Sens>=0&&r.Sens<=1000))throw new IOException("Invalid recording calibration.");if(auto){r.Cm=Calibration.Distance(r.Game,r.DPI,r.Sens);}else if(!(r.Cm>0&&r.Cm<=1000000))throw new IOException("Invalid legacy calibration.");
            foreach(string l in File.ReadLines(Path.Combine(folder,"frames.tsv"))){var p=l.Split('\t');if(p.Length!=2||!System.Text.RegularExpressions.Regex.IsMatch(p[1],@"^frame[0-9]{6,10}\.jpg$"))throw new IOException("Invalid frame index.");if(!File.Exists(Path.Combine(folder,p[1])))throw new IOException("Recording frame missing: "+p[1]);r.Frames.Add(new Frame{T=long.Parse(p[0],inv),File=p[1]});}
            foreach(string l in File.ReadLines(Path.Combine(folder,"clicks.tsv"))) {r.Shots.Add(long.Parse(l,inv));}
            foreach(string l in File.ReadLines(Path.Combine(folder,"mouse.tsv"))){var p=l.Split('\t');if(p.Length!=4)throw new IOException("Invalid mouse log.");r.Moves.Add(new Motion{T=long.Parse(p[0],inv),X=int.Parse(p[1],inv),Y=int.Parse(p[2],inv),AbsX=int.Parse(p[3],inv)});}return r;}
    }
    static class Native {
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left,Top,Right,Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X,Y; }
        [StructLayout(LayoutKind.Sequential)] public struct RawDevice { public ushort Page,Usage;public uint Flags; public IntPtr Target; }
        [StructLayout(LayoutKind.Sequential)] public struct RawHeader { public uint Type,Size;public IntPtr Device,WParam; }
        [StructLayout(LayoutKind.Explicit,Size=24)] public struct RawMouse { [FieldOffset(0)] public ushort Flags; [FieldOffset(4)] public ushort Buttons; [FieldOffset(12)] public int X; [FieldOffset(16)] public int Y; }
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern int GetWindowText(IntPtr hwnd,System.Text.StringBuilder b,int capacity);
        [DllImport("user32.dll")]public static extern bool GetClientRect(IntPtr hwnd,out RECT rect);
        [DllImport("user32.dll")]public static extern bool ClientToScreen(IntPtr hwnd,ref POINT point);
        [DllImport("user32.dll")]public static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")]public static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")]public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")]public static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
        [DllImport("gdi32.dll")]public static extern bool StretchBlt(IntPtr dest,int xd,int yd,int wd,int hd,IntPtr src,int xs,int ys,int ws,int hs,uint rop);
        [DllImport("gdi32.dll")]public static extern int SetStretchBltMode(IntPtr dc,int mode);
        [DllImport("user32.dll",SetLastError=true)]public static extern bool RegisterRawInputDevices(RawDevice[] d,uint count,uint size);
        [DllImport("user32.dll",SetLastError=true)]public static extern uint GetRawInputData(IntPtr h,uint cmd,IntPtr data,ref uint size,uint headerSize);
        [DllImport("user32.dll",SetLastError=true)]public static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mod,uint key);
        [DllImport("user32.dll")]public static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        [DllImport("user32.dll")]public static extern bool SetProcessDPIAware();
    }
    static class CompactJpeg {
        public const long Quality=50L;
        public static ImageCodecInfo Codec(){
            foreach(var codec in ImageCodecInfo.GetImageEncoders())if(codec.FormatID==ImageFormat.Jpeg.Guid)return codec;
            throw new IOException("Windows JPEG encoder is unavailable.");
        }
        public static EncoderParameters Parameters(){
            var p=new EncoderParameters(1);p.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,Quality);return p;
        }
    }
    sealed class CaptureWorker {
        public readonly Recording Rec;public readonly IntPtr Target;public readonly uint Pid;
        readonly Stopwatch clock;readonly Thread thread;readonly StoragePreferences preferences;
        volatile bool stop;
        public volatile bool Done,Active;
        public volatile int Count,ClearedCount;
        public volatile string Error="",Warning="";
        long usage;
        public long LibraryUsage{get{return Interlocked.Read(ref usage);}}
        public CaptureWorker(Recording r,IntPtr target,uint pid,Stopwatch clock,StoragePreferences storage){
            Rec=r;Target=target;Pid=pid;this.clock=clock;preferences=storage.Copy();
            thread=new Thread(Run){IsBackground=true,Priority=ThreadPriority.BelowNormal,Name="SenseIQ capture"};
        }
        public void Start(){thread.Start();}
        public void Stop(){stop=true;}
        public void Join(){if(thread.IsAlive)thread.Join();}
        bool TargetExists(){uint pid;return Native.IsWindow(Target)&&Native.GetWindowThreadProcessId(Target,out pid)!=0&&pid==Pid;}
        public bool IsActive(){return Native.GetForegroundWindow()==Target&&TargetExists()&&!Native.IsIconic(Target);}
        void Run(){
            Bitmap bitmap=null;Graphics g=null;IntPtr screen=IntPtr.Zero;
            long last=clock.ElapsedMilliseconds,lastCheckpoint=0,lastDisk=-5000;int black=0,checkpointFrames=0;
            try{
                var budget=new RecordingBudget(RecordingLibrary.Root,Rec.Folder,preferences);
                string reason;
                bool allowed=budget.Allow(Rec.Bytes,Rec.IndexReserve(),out reason);
                Interlocked.Exchange(ref usage,budget.EstimateUsage(Rec.Bytes,Rec.IndexReserve()));ClearedCount=budget.ClearedCount;if(!allowed){Error=reason;return;}
                screen=Native.GetDC(IntPtr.Zero);if(screen==IntPtr.Zero)throw new IOException("Screen capture unavailable.");
                var codec=CompactJpeg.Codec();
                using(var parameters=CompactJpeg.Parameters())using(var jpeg=new MemoryStream(64*1024)){
                    while(!stop){
                        long before=clock.ElapsedMilliseconds;
                        if(!TargetExists()){Error="Selected game window closed.";break;}
                        if(before-lastDisk>=5000){
                            lastDisk=before;
                            long required=RecordingBudget.DiskReserve+Rec.IndexReserve();
                            var drive=new DriveInfo(Path.GetPathRoot(Rec.Folder));
                            if(drive.AvailableFreeSpace<required){Error="Disk space is low. Recording saved to protect your storage.";break;}
                        }
                        Active=IsActive();Warning="";
                        if(Active){
                            Rec.ActiveMs+=Math.Min(500,before-last);
                            Native.RECT rc;Native.POINT p=new Native.POINT();
                            if(Native.GetClientRect(Target,out rc)&&Native.ClientToScreen(Target,ref p)){
                                int sw=rc.Right-rc.Left,sh=rc.Bottom-rc.Top;
                                var desktop=System.Windows.Forms.SystemInformation.VirtualScreen;
                                if(sw>100&&sh>100&&desktop.Contains(new Rectangle(p.X,p.Y,sw,sh))){
                                    int w=Math.Min(640,sw),h=Math.Max(1,(int)Math.Round(sh*(double)w/sw));
                                    if(h>460){w=(int)Math.Round(w*460.0/h);h=460;}
                                    if(bitmap==null||bitmap.Width!=w||bitmap.Height!=h){
                                        if(g!=null)g.Dispose();if(bitmap!=null)bitmap.Dispose();
                                        bitmap=new Bitmap(w,h,PixelFormat.Format24bppRgb);g=Graphics.FromImage(bitmap);
                                    }
                                    long stamp=clock.ElapsedMilliseconds;IntPtr dest=g.GetHdc();bool ok=false;
                                    try{Native.SetStretchBltMode(dest,3);ok=Native.StretchBlt(dest,0,0,w,h,screen,p.X,p.Y,sw,sh,0x00CC0020);}finally{g.ReleaseHdc(dest);}
                                    long captured=stamp+(clock.ElapsedMilliseconds-stamp)/2;
                                    if(ok&&IsActive()&&!stop){
                                        bool dark=true;
                                        for(int y=1;y<4&&dark;y++)for(int x=1;x<4;x++){Color c=bitmap.GetPixel(x*w/4,y*h/4);if(c.R+c.G+c.B>24){dark=false;break;}}
                                        black=dark?black+1:0;
                                        if(black>Rec.Fps*3)Warning="Picture appears black; capture continues. Try borderless/windowed mode if needed.";
                                        jpeg.SetLength(0);jpeg.Position=0;bitmap.Save(jpeg,codec,parameters);
                                        long nextBytes=checked(Rec.Bytes+jpeg.Length),index=Rec.IndexReserve();
                                        allowed=budget.Allow(nextBytes,index,out reason);
                                        Interlocked.Exchange(ref usage,budget.EstimateUsage(allowed?nextBytes:Rec.Bytes,index));ClearedCount=budget.ClearedCount;if(!allowed){Error=reason;break;}
                                        string filename="frame"+Count.ToString("D6")+".jpg";
                                        string path=Path.Combine(Rec.Folder,filename);
                                        using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))jpeg.WriteTo(file);
                                        Rec.Bytes=nextBytes;Rec.Frames.Add(new Frame{T=captured,File=filename});Count=Rec.Frames.Count;
                                    }
                                }else{Active=false;Warning="Capture paused while game is outside the visible desktop.";}
                            }else{Active=false;Warning="Capture paused while game window is unavailable.";}
                        }
                        if(Count>checkpointFrames&&(checkpointFrames==0||before-lastCheckpoint>=30000)){
                            Rec.Save("Recovered recording checkpoint; capture may have been interrupted.");
                            checkpointFrames=Count;lastCheckpoint=before;
                        }
                        // No elapsed-time, fixed byte, or frame count cutoff.
                        last=before;int wait=Math.Max(2,1000/Rec.Fps-(int)(clock.ElapsedMilliseconds-before));Thread.Sleep(wait);
                    }
                }
            }catch(Exception ex){Error=ex.Message;}finally{
                Active=false;if(g!=null)g.Dispose();if(bitmap!=null)bitmap.Dispose();if(screen!=IntPtr.Zero)Native.ReleaseDC(IntPtr.Zero,screen);Done=true;
            }
        }
    }
    sealed class Sample {
        public Frame Frame,Before,After; public long Click; public double MoveDeg,Consistency; public int ImageWidth,ImageHeight; public VisionObservation Observation;
        public bool Reviewed,Accepted; public PointF Aim,Reticle; public double Ratio,Error;public string Reason;
    }
    sealed class ReviewSummary {
        public int Reviewed,Hits,Misses,Unknown,Usable,Over,Under,Centered,HitAnchors,AlignmentOnly;
        public double Gain=1;
        public bool Enough;
    }
    static class Analyzer {
        // Select recorded clicks throughout the session. This is temporal
        // sampling, not enemy classification. Low movement and inconsistent
        // movement are still reviewed for outcome; only math is gated later.
        public static List<Sample> SelectShots(Recording r,int limit){
            var all=new List<Sample>();if(r.Frames.Count==0||limit<=0)return all;
            int fi=0,mi=0;double deg=r.Cm>0&&r.DPI>0?360*2.54/(r.DPI*r.Cm):0;
            for(int si=0;si<r.Shots.Count;si++){
                long shot=r.Shots[si];
                if(all.Count>0&&shot-all[all.Count-1].Click<350)continue;
                while(fi+1<r.Frames.Count&&r.Frames[fi+1].T<=shot)fi++;
                Frame f=r.Frames[fi];if(f.T>shot||shot-f.T>150)continue;
                while(mi<r.Moves.Count&&r.Moves[mi].T<f.T-250)mi++;
                int dx=0,abs=0;for(int j=mi;j<r.Moves.Count&&r.Moves[j].T<=f.T;j++){dx+=r.Moves[j].X;abs+=r.Moves[j].AbsX;}
                var s=new Sample{Frame=f,Click=shot,MoveDeg=dx*deg,Consistency=abs==0?0:Math.Abs((double)dx)/abs};
                for(int j=fi-1;j>=0&&f.T-r.Frames[j].T<=350;j--){if(f.T-r.Frames[j].T>=125){s.Before=r.Frames[j];break;}}
                // Prefer feedback ~180ms after the click, never choose a frame
                // after another recorded click. Without a later frame, the
                // actual outcome is unknown even if the model guesses otherwise.
                long next=si+1<r.Shots.Count?r.Shots[si+1]:long.MaxValue;
                long best=long.MaxValue;
                for(int j=fi+1;j<r.Frames.Count;j++){
                    var after=r.Frames[j];long dt=after.T-shot;
                    if(dt>450||after.T>=next)break;
                    if(dt<40)continue;
                    long distance=Math.Abs(dt-180);
                    if(distance<best){best=distance;s.After=after;}
                }
                all.Add(s);
            }
            if(all.Count<=limit)return all;
            // Progressive spread: increasing the budget retains previously
            // sampled clicks while filling gaps throughout the match.
            var chosen=new List<int>{0};if(limit>1)chosen.Add(all.Count-1);
            while(chosen.Count<limit){
                chosen.Sort();int at=-1,gap=1;
                for(int i=1;i<chosen.Count;i++){int g=chosen[i]-chosen[i-1];if(g>gap){gap=g;at=i;}}
                if(at<0)break;chosen.Add(chosen[at-1]+gap/2);
            }
            chosen.Sort();var selected=new List<Sample>();foreach(int i in chosen)selected.Add(all[i]);return selected;
        }
        public static bool KnownOutcome(Sample s){
            return s.After!=null&&s.Observation!=null&&s.Observation.KnownOutcome;
        }
        public static void ApplyObservation(Recording r,Sample s,VisionObservation o){
            s.Observation=o;s.Reviewed=o!=null&&!string.IsNullOrEmpty(o.Raw);s.Accepted=false;s.Ratio=1;s.Error=0;
            if(o==null){s.Reason="Awaiting actual model output.";return;}
            if(!string.IsNullOrEmpty(o.Error)){s.Reason="Model request failed: "+o.Error;return;}
            using(var img=new Bitmap(Path.Combine(r.Folder,s.Frame.File))){
                s.ImageWidth=img.Width;s.ImageHeight=img.Height;s.Aim=new PointF((float)(o.TargetX*img.Width/1000),(float)(o.TargetY*img.Height/1000));s.Reticle=new PointF((float)(o.ReticleX*img.Width/1000),(float)(o.ReticleY*img.Height/1000));
            }
            if(o.ExcludedByUser){s.Reason="Excluded by user.";return;}
            bool known=KnownOutcome(s);if(!known&&o.Confidence!="high"){s.Reason="Shot outcome and aim confidence are insufficient.";return;}
            if(!o.Eligible){s.Reason=known?"Model outcome counted; no reliable simple horizontal aim correction.":"Outcome and aim alignment uncertain; excluded.";return;}
            if(r.Cm<=0||r.DPI<=0||Math.Abs(s.MoveDeg)<.75||s.Consistency<.55){
                s.Reason=known?"Model outcome counted; measured movement is too small or inconsistent for sensitivity math.":"Outcome uncertain; measured movement is too small or inconsistent for sensitivity math.";return;
            }
            double t=Math.Atan((o.TargetX-500)/500*Math.Tan(r.Fov*Math.PI/360));
            double q=Math.Atan((o.ReticleX-500)/500*Math.Tan(r.Fov*Math.PI/360));
            s.Error=(t-q)*180/Math.PI;
            if(known&&o.Outcome=="hit"){s.Ratio=1;s.Accepted=true;s.Reason="Model-observed hit supports testing the current setting.";return;}
            double residual=s.Error/s.MoveDeg;
            if(Math.Abs(s.Error)<.35||Math.Abs(residual)>.8){s.Reason=known?"Miss counted; direction or measured correction is unreliable.":"Outcome uncertain; directional correction is unreliable.";return;}
            s.Ratio=Math.Max(.75,Math.Min(1.25,1+residual));s.Accepted=true;
            s.Reason=known?(residual<0?"Model-observed miss with overshoot evidence.":"Model-observed miss with undershoot evidence."):(residual<0?"Model-observed overshoot; actual shot outcome uncertain.":"Model-observed undershoot; actual shot outcome uncertain.");
        }
        public static ReviewSummary Summarize(List<Sample> ss,int minimum=3){
            var r=new ReviewSummary();var ratios=new List<double>();
            if(ss==null)return r;
            foreach(var s in ss){
                var o=s.Observation;
                if(o==null||string.IsNullOrEmpty(o.Raw))continue;
                r.Reviewed++;bool known=KnownOutcome(s);if(!known)r.Unknown++;else if(o.Outcome=="hit")r.Hits++;else r.Misses++;
                if(!s.Accepted)continue;
                r.Usable++;if(!known)r.AlignmentOnly++;
                if(known&&o.Outcome=="hit"){r.HitAnchors++;r.Centered++;continue;}
                if(s.Ratio<1)r.Over++;else if(s.Ratio>1)r.Under++;else {r.Centered++;continue;}
                ratios.Add(s.Ratio);
            }
            r.Enough=r.Usable>=minimum;
            if(!r.Enough||ratios.Count==0)return r;
            // An adjustment needs repeated model-observed directional aim errors rather than a
            // single outlier. Successful shots and alignment-only evidence temper the correction. Conflicting
            // miss directions support retesting the current setting.
            int dominant=Math.Max(r.Over,r.Under);
            if(dominant<2||dominant*2<=ratios.Count)return r;
            ratios.Sort();double med=ratios.Count%2==1?ratios[ratios.Count/2]:(ratios[ratios.Count/2-1]+ratios[ratios.Count/2])/2;
            if((r.Over>r.Under&&med>=1)||(r.Under>r.Over&&med<=1))return r;
            double weightedMisses=ratios.Count-.5*r.AlignmentOnly;double gain=1+(med-1)*weightedMisses/r.Usable;
            double bound=r.AlignmentOnly==r.Usable?.05:r.Usable<10?.08:.15;
            r.Gain=Math.Max(1-bound,Math.Min(1+bound,gain));return r;
        }
        public static double Recommendation(List<Sample> ss,out int n,out int over,out int under,out int centered,int minimum=3){
            var review=Summarize(ss,minimum);n=review.Usable;over=review.Over;under=review.Under;centered=review.Centered;return review.Gain;
        }
    }
    static class AiCache {
        static string FilePath(Recording r){return Path.Combine(r.Folder,"ai-observations-v2.json");}
        public static void Save(Recording r,AiSettings settings,List<Sample> samples){var records=new List<object>();foreach(var s in samples){var o=s.Observation;if(o==null||string.IsNullOrEmpty(o.Raw))continue;records.Add(new{frame=s.Frame.File,click=s.Click,model=o.ActualModel,provider=o.Provider,response_id=o.ResponseId,raw=o.Raw,input_tokens=o.InputTokens,output_tokens=o.OutputTokens,excluded=o.ExcludedByUser});}
            string path=FilePath(r),tmp=path+".tmp-"+Guid.NewGuid().ToString("N");string data=VisionAI.Json().Serialize(new{format="SenseIQ-AI2",requested_model=settings.Model,cloud=settings.Cloud,limit=settings.Limit,records=records});File.WriteAllText(tmp,data,new System.Text.UTF8Encoding(false));if(File.Exists(path)){string backup=path+".backup-"+Guid.NewGuid().ToString("N");File.Replace(tmp,path,backup);File.Delete(backup);}else File.Move(tmp,path);}
        public static List<Sample> Load(Recording r,AiSettings settings){string path=FilePath(r);if(!File.Exists(path))return null;try{var d=VisionAI.Dict(VisionAI.Json().DeserializeObject(File.ReadAllText(path)));if(VisionAI.Str(d,"format")!="SenseIQ-AI2"||VisionAI.Str(d,"requested_model")!=settings.Model||VisionAI.Bool(d,"cloud")!=settings.Cloud)return null;object items;if(!d.TryGetValue("records",out items)||!(items is object[]))return null;var samples=Analyzer.SelectShots(r,settings.Limit);foreach(var item in (object[])items){var rec=VisionAI.Dict(item);string file=VisionAI.Str(rec,"frame");long click=Convert.ToInt64(rec["click"],CultureInfo.InvariantCulture);foreach(var s in samples){if(s.Frame.File!=file||s.Click!=click)continue;var o=VisionAI.Parse(VisionAI.Str(rec,"raw"));o.ActualModel=VisionAI.Str(rec,"model");o.Provider=VisionAI.Str(rec,"provider");o.ResponseId=VisionAI.Str(rec,"response_id");o.InputTokens=VisionAI.Int(rec,"input_tokens");o.OutputTokens=VisionAI.Int(rec,"output_tokens");o.ExcludedByUser=VisionAI.Bool(rec,"excluded");if(string.IsNullOrEmpty(o.ActualModel)||string.IsNullOrEmpty(o.Provider))break;Analyzer.ApplyObservation(r,s,o);break;}}return samples;}catch{return null;}}
    }
}
