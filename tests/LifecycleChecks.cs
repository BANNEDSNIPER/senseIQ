using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace SenseIQ {
    static class LifecycleChecks {
        static void Require(bool value,string message) {
            if(!value)throw new Exception(message);
            Console.WriteLine("PASS: "+message);
        }
        static void CheckUpdateTlsTransport(){
            // Refuse a plaintext URL without opening a socket.
            bool refused=false;
            using(var output=new MemoryStream()){
                try{NativeUpdateTransport.Get(new Uri("http://127.0.0.1/manifest.txt"),output,8192);}catch(IOException){refused=true;}
                Require(refused&&output.Length==0,"native updater refuses plaintext HTTP");
            }
            // A controlled loopback server observes a genuine TLS ClientHello
            // but deliberately replies with plaintext. No bytes may be accepted.
            var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();
            int port=((IPEndPoint)listener.LocalEndpoint).Port;int first=-1;Exception serverError=null;
            var server=new Thread(()=>{try{using(var c=listener.AcceptTcpClient()){c.ReceiveTimeout=5000;c.SendTimeout=5000;using(var stream=c.GetStream()){first=stream.ReadByte();byte[] reply=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 4\r\nConnection: close\r\n\r\nfake");stream.Write(reply,0,reply.Length);stream.Flush();}}}catch(Exception ex){serverError=ex;}finally{listener.Stop();}}){IsBackground=true};
            server.Start();
            try{using(var output=new MemoryStream()){
                refused=false;
                try{NativeUpdateTransport.Get(new Uri("https://127.0.0.1:"+port+"/manifest.txt"),output,8192);}catch(IOException){refused=true;}
                if(!server.Join(6000))throw new IOException("TLS fixture received no connection");
                if(serverError!=null)throw new IOException("TLS fixture: "+serverError.Message);
                Require(first==0x16&&refused&&output.Length==0,"native updater sends TLS handshake and refuses untrusted plaintext reply");
            }}finally{listener.Stop();server.Join(6000);}
        }
        static void CheckStreamingTransport(){
            // Local protocol fixture: the server waits for a progress callback
            // before sending success. A buffered/non-streaming implementation fails.
            var listener=new TcpListener(IPAddress.Loopback,0);
            listener.Start();
            int port=((IPEndPoint)listener.LocalEndpoint).Port;
            var received=new ManualResetEvent(false);
            Exception serverError=null;
            var server=new Thread(()=>{
                try{
                    using(var client=listener.AcceptTcpClient())
                    using(var stream=client.GetStream())
                    using(var reader=new StreamReader(stream,Encoding.ASCII,false,1024,true)){
                        client.ReceiveTimeout=5000;client.SendTimeout=5000;
                        string first=reader.ReadLine();if(first==null||!first.StartsWith("POST /api/pull "))throw new IOException("Wrong pull request");
                        int bodyLength=0;bool expect=false;string header;
                        while(!string.IsNullOrEmpty(header=reader.ReadLine())){
                            if(header.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))bodyLength=int.Parse(header.Substring(15).Trim());
                            if(header.StartsWith("Expect:",StringComparison.OrdinalIgnoreCase))expect=true;
                        }
                        if(expect){byte[] interim=Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");stream.Write(interim,0,interim.Length);}
                        if(bodyLength<=0||bodyLength>1024)throw new IOException("Fixture pull request body missing");
                        char[] requestBody=new char[bodyLength];if(reader.ReadBlock(requestBody,0,bodyLength)!=bodyLength||!new string(requestBody).Contains("\"stream\":true"))throw new IOException("Pull did not request streaming");
                        string part1="{\"status\":\"pulling a\",\"digest\":\"sha256:abcdef123456\",\"total\":1000,\"completed\":500}\n";
                        string part2="{\"status\":\"success\"}\n";
                        byte[] bytes=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/x-ndjson\r\nContent-Length: "+(part1.Length+part2.Length)+"\r\nConnection: close\r\n\r\n"+part1);
                        stream.Write(bytes,0,bytes.Length);stream.Flush();
                        if(!received.WaitOne(5000))throw new IOException("Progress was not delivered before success");
                        bytes=Encoding.ASCII.GetBytes(part2);stream.Write(bytes,0,bytes.Length);stream.Flush();
                    }
                }catch(Exception ex){serverError=ex;}
            }){IsBackground=true};
            server.Start();
            try{
                VisionAI.Pull("http://127.0.0.1:"+port,"fixture-model",p=>{if(p.HasPercent&&p.Percent==50)received.Set();});
                if(!server.Join(6000))throw new IOException("Streaming fixture did not stop");
                if(serverError!=null)throw new IOException("Streaming fixture: "+serverError.Message);
                Require(received.WaitOne(0),"live HTTP progress delivered before terminal success (local protocol fixture)");
            }finally{listener.Stop();server.Join(6000);received.Dispose();}
        }
        static string RetentionFixture(string root,string name,string note){
            string dir=Path.Combine(root,name);Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir,"session.tsv"),"SenseIQ3\nWarzone\nSynthetic fixture\n800\t5\t0\t110\t15\t1024\t1000\n"+note+"\n");
            foreach(string file in new[]{"frames.tsv","clicks.tsv","mouse.tsv"})File.WriteAllText(Path.Combine(dir,file),"");
            File.WriteAllBytes(Path.Combine(dir,"frame000000.jpg"),new byte[1024]);
            return dir;
        }
        static void CheckRetention(string root){
            string lib=Path.Combine(root,"retention-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(lib);
            string recovered=RetentionFixture(lib,"20261222-080000-000","Recovered recording checkpoint; capture may have been interrupted.");
            string oldest=RetentionFixture(lib,"20261222-090000-000","Completed.");
            string next=RetentionFixture(lib,"20261222-100000-000","Completed.");
            string current=RetentionFixture(lib,"20261222-110000-000","Completed.");
            string unknown=RetentionFixture(lib,"20261222-070000-000","Completed.");File.WriteAllText(Path.Combine(unknown,"user-file.txt"),"Do not delete");
            var options=new StoragePreferences{LimitGB=1,AutoClear=false};
            string reason;
            var off=new RecordingBudget(lib,current,options);
            long pressure=options.LimitBytes-off.EstimateUsage(0,0)+1;
            Require(!off.Allow(pressure,0,out reason)&&Directory.Exists(oldest)&&Directory.Exists(next),"cleanup disabled: quota breach preserves old recordings");
            options.AutoClear=true;
            var budget=new RecordingBudget(lib,current,options);
            Require(budget.Allow(pressure,0,out reason)&&budget.ClearedCount==1&&!Directory.Exists(oldest)&&Directory.Exists(next),"storage pressure clears exactly the oldest completed recording first");
            Require(Directory.Exists(current)&&Directory.Exists(recovered)&&Directory.Exists(unknown),"active match, interrupted checkpoint, and unknown file are protected");
            Require(!budget.Allow(options.LimitBytes+1,0,out reason)&&Directory.Exists(current)&&Directory.Exists(recovered)&&Directory.Exists(unknown)&&budget.ClearedCount==2,"oversized current recording stops at limit without deleting protected sessions");
        }
        static void CheckLongIndex(string root,string fixture){
            string dir=Path.Combine(root,"long-index");Directory.CreateDirectory(dir);
            File.Copy(Path.Combine(fixture,"session.tsv"),Path.Combine(dir,"session.tsv"));
            var sample=Directory.GetFiles(fixture,"frame*.jpg")[0];File.Copy(sample,Path.Combine(dir,"frame1000000.jpg"));
            using(var w=new StreamWriter(Path.Combine(dir,"frames.tsv")))for(int i=0;i<18001;i++)w.WriteLine(i*66L+"\tframe1000000.jpg");
            using(var w=new StreamWriter(Path.Combine(dir,"clicks.tsv")))for(int i=0;i<20001;i++)w.WriteLine(i*175L);
            using(var w=new StreamWriter(Path.Combine(dir,"mouse.tsv")))for(int i=0;i<150001;i++)w.WriteLine(i*10L+"\t1\t0\t1");
            var loaded=Recording.Load(dir);
            Require(loaded.Frames.Count==18001&&loaded.Shots.Count==20001&&loaded.Moves.Count==150001&&loaded.Frames[0].File=="frame1000000.jpg","long session indexes load beyond previous frame, click, and motion limits");
        }
        static void CheckCompression(){
            using(var b=new Bitmap(640,360))using(var baseline=new MemoryStream())using(var compact=new MemoryStream())using(var p=CompactJpeg.Parameters()){
                var random=new Random(41);
                for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)b.SetPixel(x,y,Color.FromArgb((x+y+random.Next(64))%256,(y*2+random.Next(64))%256,(x*2+random.Next(64))%256));
                b.Save(baseline,ImageFormat.Jpeg);b.Save(compact,CompactJpeg.Codec(),p);
                Require(compact.Length<baseline.Length,"compact JPEG fixture is smaller ("+compact.Length+" vs "+baseline.Length+" bytes)");
                compact.Position=0;using(var decoded=new Bitmap(compact))Require(decoded.Width==640&&decoded.Height==360,"compact JPEG remains a valid full-frame image");
            }
        }
        static void CheckLocalReadiness(string root){
            string isolated=Path.Combine(root,"local-readiness-fixture");
            Require(LocalModelReadiness.Load(isolated)==null,"no local check receipt means no working claim");
            var now=DateTime.UtcNow;var success=new LocalModelReadiness("fixture:latest","verified",true,now);
            success.Save(isolated);var restored=LocalModelReadiness.Load(isolated);
            Require(restored!=null&&restored.Verified&&restored.Matches("fixture:latest")&&!restored.Matches("other:latest")&&restored.Display(false).Contains("last vision test passed"),"successful local-check receipt restores as historical evidence, tied to model name");
            new LocalModelReadiness("fixture:latest","checking",false,now).Save(isolated);
            Require(!LocalModelReadiness.Load(isolated).Verified&&LocalModelReadiness.Load(isolated).Display(false).Contains("interrupted"),"interrupted retry cannot restore a stale successful check");
            new LocalModelReadiness("fixture:latest","failed",true,now).Save(isolated);
            Require(!LocalModelReadiness.Load(isolated).Verified&&LocalModelReadiness.Load(isolated).Display(false).Contains("did not pass"),"downloaded but failed test is not marked working");
            var response=VisionAI.Dict(VisionAI.Json().DeserializeObject("{\"done\":true,\"model\":\"fixture:latest\",\"message\":{\"content\":\"{\\\"color\\\":\\\"red\\\"}\"}}"));
            VisionAI.ValidateLocalVisionReply(response,"fixture:latest","red");
            bool wrong=false;try{VisionAI.ValidateLocalVisionReply(response,"fixture:latest","blue");}catch(IOException){wrong=true;}
            bool other=false;try{VisionAI.ValidateLocalVisionReply(response,"other:latest","red");}catch(IOException){other=true;}
            response["done"]=false;bool incomplete=false;try{VisionAI.ValidateLocalVisionReply(response,"fixture:latest","red");}catch(IOException){incomplete=true;}
            Require(wrong&&other&&incomplete,"vision test rejects wrong image answer, different model, and incomplete response");
        }
        static void CheckLocalVisionProtocol(){
            // Test-only protocol fixture checks the real request carries a PNG.
            // It does NOT perform AI or simulate game analysis in the application.
            var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();
            int port=((IPEndPoint)listener.LocalEndpoint).Port;Exception serverError=null;
            var server=new Thread(()=>{
                try{
                    using(var client=listener.AcceptTcpClient())using(var stream=client.GetStream())using(var reader=new StreamReader(stream,Encoding.UTF8,false,1024,true)){
                        client.ReceiveTimeout=5000;client.SendTimeout=5000;
                        if(!reader.ReadLine().StartsWith("POST /api/chat "))throw new IOException("Expected a local chat image request");
                        string h;int length=0;bool expect=false;
                        while(!string.IsNullOrEmpty(h=reader.ReadLine())){if(h.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))length=int.Parse(h.Substring(15).Trim());if(h.StartsWith("Expect:",StringComparison.OrdinalIgnoreCase))expect=true;}
                        if(expect){byte[] interim=Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");stream.Write(interim,0,interim.Length);}
                        if(length<=0||length>100000)throw new IOException("Missing challenge request");
                        char[] body=new char[length];if(reader.ReadBlock(body,0,length)!=length)throw new IOException("Truncated challenge request");
                        var d=VisionAI.Dict(VisionAI.Json().DeserializeObject(new string(body)));var messages=(object[])d["messages"];var message=VisionAI.Dict(messages[0]);var images=(object[])message["images"];
                        if(images.Length!=1||VisionAI.Str(d,"model")!="fixture:latest"||VisionAI.Bool(d,"stream"))throw new IOException("Invalid challenge request fields");
                        string color;
                        using(var mem=new MemoryStream(Convert.FromBase64String((string)images[0])))using(var bmp=new Bitmap(mem)){
                            if(bmp.Width!=224||bmp.Height!=224)throw new IOException("Challenge image not transmitted");
                            Color pixel=bmp.GetPixel(100,100);
                            color=pixel.R>200&&pixel.G>200?"yellow":pixel.R>200?"red":pixel.G>200?"green":"blue";
                        }
                        string answer=VisionAI.Json().Serialize(new{done=true,model="fixture:latest",message=new{content=VisionAI.Json().Serialize(new{color=color})}});
                        byte[] bytes=Encoding.UTF8.GetBytes(answer);byte[] header=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: "+bytes.Length+"\r\nConnection: close\r\n\r\n");
                        stream.Write(header,0,header.Length);stream.Write(bytes,0,bytes.Length);stream.Flush();
                    }
                }catch(Exception ex){serverError=ex;}
            }){IsBackground=true};server.Start();
            try{
                VisionAI.CheckLocalVision("http://127.0.0.1:"+port,"fixture:latest");
                if(!server.Join(6000)||serverError!=null)throw new IOException("Local image protocol fixture failed: "+(serverError==null?"timeout":serverError.Message));
                Require(true,"local vision check transmits an image and requires a valid completed answer (protocol fixture only)");
            }finally{listener.Stop();server.Join(6000);}
        }
        static void CheckInPlaceUpdate(string root,string feed){
            var release=Updater.Check(feed);string payload=Path.Combine(feed,release.FileName);
            string previous=null;Version older=null;
            foreach(string f in Directory.GetFiles(feed,"SenseIQ-*.exe")){
                var v=System.Reflection.AssemblyName.GetAssemblyName(f).Version;
                if(v<release.Version&&(older==null||v>older)){older=v;previous=f;}
            }
            if(previous==null)throw new IOException("In-place test needs a previous executable in the signed channel.");
            string install=Path.Combine(root,"isolated-install");Directory.CreateDirectory(install);
            string target=Path.Combine(install,"SenseIQ.exe");File.Copy(previous,target);
            string dependencies=Path.Combine(install,"dependencies");Directory.CreateDirectory(dependencies);
            string model=Path.Combine(dependencies,"synthetic-model-marker.txt"),settings=Path.Combine(dependencies,"synthetic-settings.txt");
            File.WriteAllText(model,"untouched fixture model");File.WriteAllText(settings,"untouched fixture settings");
            string originalBytes=Convert.ToBase64String(File.ReadAllBytes(target));
            string tampered=Path.Combine(root,"corrupted-update.exe");File.Copy(payload,tampered);
            using(var fs=new FileStream(tampered,FileMode.Open,FileAccess.Write)){fs.Position=0;fs.WriteByte(0);}
            bool rejected=false;try{Updater.ReplaceVerified(target,tampered,release);}catch(IOException){rejected=true;}
            Require(rejected&&Convert.ToBase64String(File.ReadAllBytes(target))==originalBytes,"tampered update leaves existing executable unchanged");
            Updater.ReplaceVerified(target,payload,release);release.VerifyFile(target);
            Require(Directory.GetFiles(install).Length==1&&File.Exists(target),"signed update replaces exact original path and leaves only one executable");
            Require(File.ReadAllText(model)=="untouched fixture model"&&File.ReadAllText(settings)=="untouched fixture settings","in-place update preserves app-owned dependencies and settings");
            string renamed=Path.Combine(install,"SenseIQ (1).exe");File.Copy(previous,renamed);
            Updater.ReplaceVerified(renamed,payload,release);release.VerifyFile(renamed);
            Require(File.Exists(renamed)&&Directory.GetFiles(install).Length==2,"renamed SenseIQ updates in place without creating a different app file");
            string stageRoot=Path.Combine(root,"isolated-stages");Directory.CreateDirectory(stageRoot);
            string stage=Path.Combine(stageRoot,"stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
            File.Copy(payload,Path.Combine(stage,release.FileName));File.Copy(previous,Path.Combine(stage,"SenseIQ.UpdateHelper.exe"));
            File.WriteAllText(Path.Combine(stage,"manifest.txt"),release.Text());
            string unknownStage=Path.Combine(stageRoot,"stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(unknownStage);
            File.Copy(payload,Path.Combine(unknownStage,release.FileName));File.WriteAllText(Path.Combine(unknownStage,"manifest.txt"),release.Text());File.WriteAllText(Path.Combine(unknownStage,"user-file.txt"),"preserve");
            string pendingTarget=Path.Combine(install,"SenseIQ old.exe");File.Copy(previous,pendingTarget);
            Updater.CleanupCompletedUpdates(pendingTarget,stageRoot);
            Require(Directory.Exists(stage)&&Directory.Exists(unknownStage),"not-yet-installed signed staging and unknown files preserved");
            string legacy=target+".previous-"+Guid.NewGuid().ToString("N");File.Copy(previous,legacy);
            Updater.CleanupCompletedUpdates(target,stageRoot);
            Require(!Directory.Exists(stage)&&!File.Exists(legacy)&&Directory.Exists(unknownStage)&&File.Exists(pendingTarget)&&File.Exists(renamed)&&File.Exists(target),"verified completed helper and legacy rollback cleaned; other executable copies and unknown stage preserved");
        }
        // Parser/math fixtures only. These are not model calls, gameplay or
        // production-generated observations.
        static VisionObservation OutcomeFixture(string outcome,double target,string confidence="high"){
            string json=VisionAI.Json().Serialize(new{status="opponent",confidence="high",usable_flick=true,target_x=target,target_y=500,reticle_x=500,reticle_y=500,evidence="Synthetic fixture for response structure only",outcome=outcome,outcome_confidence=confidence,outcome_evidence="Synthetic fixture outcome evidence only"});
            var o=VisionAI.Parse(json);o.Provider="QA protocol fixture";o.ActualModel="fixture-model";return o;
        }
        static Sample OutcomeSample(Recording r,int n,string outcome,double target,bool after=true){
            long t=1000+n*1000;var s=new Sample{Click=t,Frame=new Frame{T=t-20,File=r.Frames[0].File},Before=new Frame{T=t-160,File=r.Frames[0].File},After=after?new Frame{T=t+180,File=r.Frames[0].File}:null,MoveDeg=10,Consistency=1};
            Analyzer.ApplyObservation(r,s,OutcomeFixture(outcome,target));return s;
        }
        static void CheckSensitivityReview(Recording r,string root){
            var under=new List<Sample>{OutcomeSample(r,0,"hit",500),OutcomeSample(r,1,"miss",520),OutcomeSample(r,2,"miss",520)};
            var u=Analyzer.Summarize(under);
            Require(u.Enough&&u.Hits==1&&u.Misses==2&&u.Under==2&&u.Gain>1&&u.Gain<=1.08,"evidence-based test: repeated undershoots increase sensitivity, hit stabilizes estimate");
            var over=new List<Sample>{OutcomeSample(r,0,"hit",500),OutcomeSample(r,1,"miss",480),OutcomeSample(r,2,"miss",480)};
            var o=Analyzer.Summarize(over);
            Require(o.Enough&&o.Hits==1&&o.Misses==2&&o.Over==2&&o.Gain<1&&o.Gain>=.92,"evidence-based test: repeated overshoots reduce sensitivity");
            var mixed=new List<Sample>{OutcomeSample(r,0,"hit",500),OutcomeSample(r,1,"miss",480),OutcomeSample(r,2,"miss",520)};
            Require(Analyzer.Summarize(mixed).Gain==1,"contradictory miss directions do not force a sensitivity change");
            Require(!Analyzer.Summarize(new List<Sample>{under[0],under[1]}).Enough,"too few usable observations do not produce a recommendation");
            var alignment=new List<Sample>{OutcomeSample(r,0,"unknown",520),OutcomeSample(r,1,"unknown",520,false),OutcomeSample(r,2,"unknown",520)};
            var a=Analyzer.Summarize(alignment);
            Require(a.Enough&&a.Hits==0&&a.Misses==0&&a.Unknown==3&&a.AlignmentOnly==3&&a.Gain>1&&a.Gain<=1.05,"clear model aim alignment can support cautious adjustment without inventing hits or misses");
            var withoutAfter=OutcomeSample(r,0,"hit",500,false);
            Require(!Analyzer.KnownOutcome(withoutAfter),"no post-shot frame means no claimed hit or miss");
            var poor=OutcomeFixture("miss",520,"low");Analyzer.ApplyObservation(r,withoutAfter,poor);
            Require(!Analyzer.KnownOutcome(withoutAfter),"low confidence outcome remains uncertain");
            bool invalid=false;try{VisionAI.Parse("{\"status\":\"opponent\",\"confidence\":\"high\",\"usable_flick\":true,\"target_x\":500,\"target_y\":500,\"reticle_x\":500,\"reticle_y\":500,\"evidence\":\"fixture\"}");}catch(IOException){invalid=true;}
            Require(invalid,"parser rejects old missing-outcome response rather than inventing result");
            var temporal=new Recording{Folder=r.Folder,Game=r.Game,DPI=r.DPI,Sens=r.Sens,Cm=r.Cm,Fov=r.Fov,Fps=r.Fps};
            for(int i=0;i<12;i++){
                long t=1000+i*1000;temporal.Shots.Add(t);
                temporal.Frames.Add(new Frame{T=t-160,File=r.Frames[0].File});
                temporal.Frames.Add(new Frame{T=t-20,File=r.Frames[0].File});
                temporal.Frames.Add(new Frame{T=t+180,File=r.Frames[0].File});
            }
            var small=Analyzer.SelectShots(temporal,4);var large=Analyzer.SelectShots(temporal,8);
            Require(small.Count==4&&large.Count==8&&small[0].Click==1000&&small[3].Click==12000&&small.TrueForAll(x=>large.Exists(y=>x.Click==y.Click)),"progressive samples span entire match and extend budget without discarding earlier shot IDs");
            Require(small.TrueForAll(x=>x.MoveDeg==0&&x.After!=null),"static aim shots retained for genuine AI outcome review; later frame selected");
        }
        public static int Main(string[] args) {
            try {
                Require(Updater.GetFeed()=="https://raw.githubusercontent.com/BANNEDSNIPER/senseIQ/main/updates/"&&Updater.ValidateFeed(Updater.GetFeed())==Updater.GetFeed(),"updates always use official GitHub channel regardless of old local settings");
                // This fixture is generated by --fixture; it is never user footage.
                string fixture=args[0], root=Path.GetDirectoryName(fixture);
                var r=Recording.Load(fixture);
                Require(r.Frames.Count==12 && r.Shots.Count==12,"synthetic recording persisted and loaded");
                r.Save("Recovered recording checkpoint; capture may have been interrupted.");
                var saved=Recording.Load(fixture);
                Require(saved.Frames.Count==12 && saved.Note.StartsWith("Recovered recording checkpoint"),"atomic checkpoint replacement and reload");
                Require(Directory.GetFiles(fixture,"*.tmp").Length==0,"no checkpoint staging files left on successful save");
                string broken=Path.Combine(root,"damaged-fixture");
                Directory.CreateDirectory(broken);
                foreach(string f in new[]{"session.tsv","frames.tsv","clicks.tsv","mouse.tsv"})
                    File.Copy(Path.Combine(fixture,f),Path.Combine(broken,f),true);
                File.SetLastWriteTime(Path.Combine(broken,"session.tsv"),DateTime.Now.AddSeconds(10));
                var entries=RecordingLibrary.List(root);
                var latest=RecordingLibrary.RestoreLatest(entries);
                Require(latest!=null && latest.Folder==fixture,"newer damaged recording skipped; intact checkpoint restored");
                var shots=Analyzer.SelectShots(latest,24);
                int n,o,u,c;Analyzer.Recommendation(shots,out n,out o,out u,out c);
                Require(shots.Count==12 && n==0,"shot selection produces no invented AI results");CheckSensitivityReview(latest,root);
                bool noKey=false;try{VisionAI.CheckCloud(new AiSettings());}catch(IOException e){noKey=e.Message.Contains("API key");}
                Require(noKey,"cloud model request rejected locally without a key");
                Require(!PortableRuntime.Installed,"no app-owned runtime installed in isolated test directory");
                bool noRuntime=false;try{using(var local=new LocalModelProcess()){}}catch(IOException){noRuntime=true;}
                Require(noRuntime,"local runtime missing: fail closed instead of system fallback");
                var measured=new DownloadProgress("Runtime",1200L*1024*1024,1600L*1024*1024);
                Require(measured.HasPercent&&measured.Percent==75&&measured.Display.Contains("75%"),"runtime byte-count progress is determinate");
                var unknown=new DownloadProgress("Runtime",1024,-1);
                Require(!unknown.HasPercent&&!unknown.Display.Contains("%")&&unknown.Display.Contains("downloaded"),"unknown runtime size shows bytes without invented percent");
                // Synthetic transport/parser data; no actual model or network download.
                var progress=new List<DownloadProgress>();
                string ndjson="{\"status\":\"pulling manifest\"}\n"+
                    "{\"status\":\"pulling abc\",\"digest\":\"sha256:abcdef123456\",\"total\":4294967296,\"completed\":3221225472}\n"+
                    "{\"status\":\"pulling def\",\"digest\":\"sha256:defabc123456\",\"total\":1048576,\"completed\":0}\n"+
                    "{\"status\":\"verifying sha256 digest\"}\n"+
                    "{\"status\":\"success\"}\n";
                using(var reader=new StringReader(ndjson))VisionAI.ReadPullProgress(reader,p=>progress.Add(p));
                Require(progress.Count==5&&!progress[0].HasPercent&&progress[1].Percent==75&&progress[1].Total==4294967296L&&progress[1].Display.Contains("per-file"),"stream parses 64-bit model blob bytes and labels per-file progress");
                Require(progress[2].HasPercent&&progress[2].Percent==0&&!progress[3].HasPercent&&!progress[4].HasPercent,"new blob resets progress and verification/completion show truthful phases");
                bool interrupted=false;try{using(var reader=new StringReader("{\"status\":\"pulling manifest\"}\n"))VisionAI.ReadPullProgress(reader,null);}catch(IOException){interrupted=true;}
                Require(interrupted,"stream ending without success is rejected");
                bool failed=false;try{using(var reader=new StringReader("{\"error\":\"download interrupted\"}\n"))VisionAI.ReadPullProgress(reader,null);}catch(IOException e){failed=e.Message.Contains("download interrupted");}
                Require(failed,"stream error is surfaced rather than success");
                CheckUpdateTlsTransport();CheckStreamingTransport();CheckRetention(root);CheckLongIndex(root,fixture);CheckCompression();CheckLocalReadiness(root);CheckLocalVisionProtocol();
                string name=@"Local\SenseIQ.QA."+Guid.NewGuid().ToString("N");
                using(var a=new Mutex(false,name)){
                    Require(SingleInstance.Take(a,0),"named mutex can be acquired");
                    bool second=false;var t=new Thread(()=>{using(var b=new Mutex(false,name)){second=SingleInstance.Take(b,0);if(second)b.ReleaseMutex();}});t.Start();t.Join();
                    Require(!second,"second acquisition of held mutex is denied");
                    a.ReleaseMutex();
                }
                if(args.Length>1){var m=Updater.Check(args[1]);m.VerifyFile(Path.Combine(args[1],m.FileName));Require(true,"signed release manifest, executable hash and assembly version verified: "+m.Version);CheckInPlaceUpdate(root,args[1]);}
                return 0;
            }catch(Exception ex){Console.Error.WriteLine("FAIL: "+ex.Message);return 1;}
        }
    }
}
