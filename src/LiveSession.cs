using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;

namespace SenseIQ {
    sealed class LiveFrame { public long T; public byte[] Bytes; }
    sealed class LiveMoment {
        public LiveFrame Pre,Post; public long Click; public int Fight;
        public bool Burst; public double MoveDeg,Consistency;
    }
    sealed class SessionResult {
        public int Presses,Sampled,Reviewed,Hits,Misses,Unknown,Ignored,Skipped,Usable,Over,Under,Fights,Pending,Frames,RawEvents,RawPresses,PollPresses,Errors; public string LastModelError="";
        public double Gain=1; public bool Enough;
    }
    // Only scalar totals survive an observation. No gameplay images, raw replies,
    // or individual aim coordinates are retained after review.
    sealed class SessionAccumulator {
        int hits,misses,unknown,ignored,reviewed,usable,over,under,fights,lastFight=-1;
        double sum;
        public void Invalid(){reviewed++;unknown++;}
        public void Add(LiveMoment m,VisionObservation o,double fov){
            reviewed++;
            if(o==null||string.IsNullOrWhiteSpace(o.Raw)){unknown++;return;}
            if(o.Status=="none"||o.Status=="friendly"){ignored++;return;}
            if(m.Post==null||!o.KnownOutcome){unknown++;return;}
            if(m.Fight!=lastFight){fights++;lastFight=m.Fight;}
            bool hit=o.Outcome=="hit";if(hit)hits++;else misses++;
            if(!o.Eligible||Math.Abs(m.MoveDeg)<.75||m.Consistency<.55||fov<50||fov>150)return;
            if(hit){usable++;return;} // a visibly connected, usable aim sample anchors current sensitivity
            double target=Math.Atan((o.TargetX-500)/500*Math.Tan(fov*Math.PI/360))*180/Math.PI;
            double reticle=Math.Atan((o.ReticleX-500)/500*Math.Tan(fov*Math.PI/360))*180/Math.PI;
            double error=target-reticle,residual=error/m.MoveDeg;
            if(Math.Abs(error)<.35||Math.Abs(residual)>.8||double.IsNaN(residual))return;
            usable++;if(residual<0)over++;else under++;
            sum+=Math.Max(-.25,Math.Min(.25,residual));
        }
        public SessionResult Result(){
            var r=new SessionResult{Hits=hits,Misses=misses,Unknown=unknown,Ignored=ignored,Reviewed=reviewed,Usable=usable,Over=over,Under=under,Fights=fights};
            r.Enough=usable>=5;
            if(!r.Enough)return r;
            // Mean correction over every usable observed outcome, including hit
            // anchors. Require repeated same-direction misses; damp changes
            // when direction conflicts or few useful samples exist.
            int errors=over+under,major=Math.Max(over,under);
            if(major<2||major*5<errors*3)return r;
            double mean=sum/usable;
            if((over>under&&mean>=0)||(under>over&&mean<=0))return r;
            double limit=usable<15?.08:.15;
            r.Gain=1+Math.Max(-limit,Math.Min(limit,mean));return r;
        }
    }
    // Merge passive raw input with ordinary Windows button-state polling.
    // No simulated input, hooks, game memory, or game-process modification.
    sealed class FireTracker {
        bool primed; long lastRaw=-10000;
        public bool Held{get;private set;}
        public bool Raw(bool down,long t){lastRaw=t;primed=true;return Set(down);}
        public bool Poll(bool down,long t){
            if(!primed){primed=true;Held=down;return false;}
            if(t-lastRaw<250)return false;
            return Set(down);
        }
        bool Set(bool down){bool press=down&&!Held;Held=down;return press;}
        public void Reset(){primed=false;Held=false;lastRaw=-10000;}
    }
    sealed class LiveSession {
        const int MaxQueue=5,IntervalMs=125,SampleGap=1300;
        struct Delta {public long T; public int X,Abs;}
        readonly object gate=new object(); readonly Queue<LiveMoment> queue=new Queue<LiveMoment>();
        readonly List<Delta> motion=new List<Delta>(); readonly SessionAccumulator totals=new SessionAccumulator();
        readonly AutoResetEvent signal=new AutoResetEvent(false);
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly IntPtr target; readonly uint pid; readonly string game,model; readonly double sensitivity,fov; readonly bool gpu;
        Thread capture,review,poll; LiveFrame latest; LiveMoment pending; readonly FireTracker fire=new FireTracker(); long lastSample=-10000,lastFire=-10000; int fight,presses,sampled,skipped,frames,rawEvents,rawPresses,pollPresses,errors; string lastModelError=""; bool busy;
        volatile bool stop,captureDone,done,ready,active;
        public volatile string Error="",Status="Starting local vision...",CaptureNotice=""; public readonly string WindowTitle; public readonly bool RawRegistered;
        public bool Done{get{return done;}} public bool Ready{get{return ready;}} public bool IsStopping{get{return stop;}}
        public LiveSession(IntPtr target,uint pid,string game,double sensitivity,double fov,string model,bool gpu,bool rawRegistered){
            this.target=target;this.pid=pid;this.game=game;this.sensitivity=sensitivity;this.fov=fov;this.model=model;this.gpu=gpu;this.RawRegistered=rawRegistered;
            var title=new System.Text.StringBuilder(160);Native.GetWindowText(target,title,title.Capacity);WindowTitle=title.Length>0?title.ToString():"Window (PID "+pid+")";
        }
        public void Start(){
            review=new Thread(Review){IsBackground=true,Priority=ThreadPriority.BelowNormal,Name="SenseIQ local vision"};
            capture=new Thread(Capture){IsBackground=true,Priority=ThreadPriority.BelowNormal,Name="SenseIQ transient sampling"};
            poll=new Thread(PollInput){IsBackground=true,Priority=ThreadPriority.BelowNormal,Name="SenseIQ passive mouse state"};review.Start();capture.Start();poll.Start();
        }
        IntPtr ActiveWindow(){
            if(stop)return IntPtr.Zero;
            IntPtr hwnd=Native.GetForegroundWindow();uint id;
            return hwnd!=IntPtr.Zero&&Native.GetWindowThreadProcessId(hwnd,out id)!=0&&id==pid&&!Native.IsIconic(hwnd)?hwnd:IntPtr.Zero;
        }
        public bool IsActive(){return ActiveWindow()!=IntPtr.Zero;}
        void PollInput(){
            while(!stop){
                bool visible=IsActive();
                bool down=visible&&(Native.GetAsyncKeyState(1)&0x8000)!=0;
                lock(gate){
                    if(stop)return;
                    if(!visible)fire.Reset();
                    else if(fire.Poll(down,clock.ElapsedMilliseconds))Pressed(clock.ElapsedMilliseconds,true);
                }
                Thread.Sleep(12);
            }
        }
        void Pressed(long t,bool viaPoll){
            presses++;if(viaPoll)pollPresses++;else rawPresses++;
            if(ready){if(pending!=null)pending.Burst=true;Trigger(t,false);}
            lastFire=t;
        }
        public void Stop(){lock(gate){stop=true;fire.Reset();if(pending!=null){skipped++;pending=null;}latest=null;motion.Clear();}signal.Set();}
        public void DropPending(){lock(gate){skipped+=queue.Count;queue.Clear();}signal.Set();}
        public SessionResult Snapshot(){lock(gate){var r=totals.Result();r.Presses=presses;r.Sampled=sampled;r.Skipped=skipped;r.Frames=frames;r.RawEvents=rawEvents;r.RawPresses=rawPresses;r.PollPresses=pollPresses;r.Errors=errors;r.LastModelError=lastModelError;r.Pending=queue.Count+(pending==null?0:1)+(busy?1:0);return r;}}
        void Trigger(long t,bool burst){
            if(!ready||t-lastSample<SampleGap||pending!=null)return;
            lastSample=t;
            if(latest==null||latest.T>t||t-latest.T>220){skipped++;return;}
            sampled++;if(t-lastFire>4000||fight==0)fight++;
            int dx=0,abs=0;
            foreach(Delta d in motion)if(d.T>=latest.T-250&&d.T<=latest.T){dx+=d.X;abs+=d.Abs;}
            pending=new LiveMoment{Click=t,Pre=latest,Fight=fight,Burst=burst,MoveDeg=dx*Calibration.DegreesPerCount(game,sensitivity),Consistency=abs==0?0:Math.Abs((double)dx)/abs};
        }
        public void Input(int dx,ushort buttons){
            if(stop)return;
            bool visible=IsActive();
            lock(gate){
                if(stop)return;
                if(!visible){fire.Reset();return;}
                rawEvents++;long t=clock.ElapsedMilliseconds;
                if(dx!=0){
                    long bucket=t/10*10;int n=motion.Count;
                    if(n>0&&motion[n-1].T==bucket){var d=motion[n-1];d.X+=dx;d.Abs+=Math.Abs(dx);motion[n-1]=d;}
                    else motion.Add(new Delta{T=bucket,X=dx,Abs=Math.Abs(dx)});
                    int remove=0;while(remove<motion.Count&&motion[remove].T<t-500)remove++;if(remove>0)motion.RemoveRange(0,remove);
                }
                if((buttons&1)!=0&&fire.Raw(true,t))Pressed(t,false);
                if((buttons&2)!=0)fire.Raw(false,t);
            }
        }
        void Enqueue(LiveMoment m){
            // Preserve new fights where possible; when severely backlogged
            // discard the oldest queued moment rather than retain video/history.
            if(queue.Count>=MaxQueue){queue.Dequeue();skipped++;}
            queue.Enqueue(m);signal.Set();
        }
        void FrameArrived(LiveFrame frame){
            lock(gate){
                if(stop)return;
                frames++;
                if(pending!=null){
                    long dt=frame.T-pending.Click;
                    if(dt>450){skipped++;pending=null;}
                    else if(dt>=100){pending.Post=frame;pending.Burst|=fire.Held;Enqueue(pending);pending=null;}
                }
                latest=frame;
                if(fire.Held&&frame.T-lastSample>=SampleGap){Trigger(frame.T,true);lastFire=frame.T;}
            }
        }
        void ClearVisible(bool lostFocus=false){lock(gate){if(lostFocus)fire.Reset();latest=null;motion.Clear();if(pending!=null){skipped++;pending=null;}}}
        void Capture(){
            Bitmap bmp=null;Graphics graphics=null;IntPtr screen=IntPtr.Zero;
            try{
                while(!ready&&!stop&&!done)Thread.Sleep(40);
                if(stop||done)return;
                screen=Native.GetDC(IntPtr.Zero);if(screen==IntPtr.Zero)throw new IOException("Screen sampling unavailable.");
                var codec=CompactJpeg.Codec();
                using(var quality=CompactJpeg.Parameters())using(var jpeg=new MemoryStream(65536)){
                    while(!stop){
                        long started=clock.ElapsedMilliseconds;
                        IntPtr window=ActiveWindow();active=window!=IntPtr.Zero;if(!active){CaptureNotice="Return to the selected game window.";ClearVisible(true);Thread.Sleep(125);continue;}
                        Native.RECT rc;Native.POINT p=new Native.POINT();
                        if(Native.GetClientRect(window,out rc)&&Native.ClientToScreen(window,ref p)){
                            int sw=rc.Right-rc.Left,sh=rc.Bottom-rc.Top;
                            if(sw>100&&sh>100&&System.Windows.Forms.SystemInformation.VirtualScreen.Contains(new Rectangle(p.X,p.Y,sw,sh))){
                                int w=Math.Min(640,sw),h=Math.Max(1,(int)Math.Round(sh*(double)w/sw));if(h>460){w=(int)Math.Round(w*460.0/h);h=460;}
                                if(bmp==null||bmp.Width!=w||bmp.Height!=h){if(graphics!=null)graphics.Dispose();if(bmp!=null)bmp.Dispose();bmp=new Bitmap(w,h,PixelFormat.Format24bppRgb);graphics=Graphics.FromImage(bmp);}
                                IntPtr dest=graphics.GetHdc();bool ok;
                                long stamp=clock.ElapsedMilliseconds;
                                try{Native.SetStretchBltMode(dest,3);ok=Native.StretchBlt(dest,0,0,w,h,screen,p.X,p.Y,sw,sh,0x00CC0020);}finally{graphics.ReleaseHdc(dest);}
                                long time=stamp+(clock.ElapsedMilliseconds-stamp)/2;
                                if(ok&&ActiveWindow()==window){
                                    bool dark=true;for(int y=1;y<4&&dark;y++)for(int x=1;x<4;x++){Color c=bmp.GetPixel(x*w/4,y*h/4);if(c.R+c.G+c.B>24){dark=false;break;}}
                                    if(!dark){CaptureNotice="";jpeg.SetLength(0);jpeg.Position=0;bmp.Save(jpeg,codec,quality);if(jpeg.Length<=524288&&ActiveWindow()==window)FrameArrived(new LiveFrame{T=time,Bytes=jpeg.ToArray()});}
                                    else{CaptureNotice="No visible image. Try borderless windowed mode.";ClearVisible();}
                                }else{CaptureNotice="Screen capture unavailable. Use borderless windowed mode.";ClearVisible();}
                            }else{CaptureNotice="Game window outside the visible desktop. Use borderless windowed mode.";ClearVisible();}
                        }else{CaptureNotice="Unable to read selected window dimensions.";ClearVisible();}
                        int wait=Math.Max(5,IntervalMs-(int)(clock.ElapsedMilliseconds-started));Thread.Sleep(wait);
                    }
                }
            }catch(Exception ex){Error="Screen sampling stopped: "+ex.Message;}
            finally{Stop();active=false;if(graphics!=null)graphics.Dispose();if(bmp!=null)bmp.Dispose();if(screen!=IntPtr.Zero)Native.ReleaseDC(IntPtr.Zero,screen);captureDone=true;signal.Set();}
        }
        void Review(){
            try{
                using(var local=new LocalModelProcess()){
                    VisionAI.CheckLocal(local.BaseUrl,model);if(stop)return;
                    ready=true;Status="Watching the selected game locally.";
                    int consecutive=0;
                    while(true){
                        LiveMoment m=null;
                        lock(gate){if(queue.Count>0){m=queue.Dequeue();busy=true;}else if(captureDone)break;}
                        if(m==null){signal.WaitOne(200);continue;}
                        try{
                            Status="AI analyzing a combat sample (CPU may take time)…";
                            var o=VisionAI.InspectLive(local.BaseUrl,model,game,m,gpu);
                            lock(gate)totals.Add(m,o,fov);consecutive=0;Status="Watching the selected game locally.";
                        }catch(Exception ex){
                            lock(gate){totals.Invalid();errors++;lastModelError=ex.Message;}consecutive++;Status="Local model could not classify a sample: "+ex.Message;
                            if(consecutive>=3)throw new IOException("Three consecutive local model errors. Check the model and hardware settings.",ex);
                        }finally{m.Pre=m.Post=null;lock(gate)busy=false;}
                    }
                }
            }catch(Exception ex){Error="Local AI stopped: "+ex.Message;Stop();DropPending();}
            finally{ready=false;Stop();DropPending();done=true;Status=Error.Length>0?Error:"Session finished. No images saved.";}
        }
    }
}
