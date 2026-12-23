using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace SenseIQ {
    // Immutable snapshots can be shared by the download thread and UI without
    // queuing thousands of progress callbacks. Unknown totals have no percentage.
    sealed class DownloadProgress {
        public readonly string Phase;
        public readonly long Completed,Total;
        public DownloadProgress(string phase,long completed=-1,long total=-1){
            Phase=phase;Completed=completed;Total=total;
        }
        public bool HasPercent{get{return Total>0&&Completed>=0&&Completed<=Total;}}
        public int Percent{get{return HasPercent?(int)Math.Floor(100.0*Completed/Total):0;}}
        public static string Size(long bytes){
            return bytes>=1073741824L?(bytes/1073741824.0).ToString("0.00",CultureInfo.CurrentCulture)+" GiB":
                bytes>=1048576?(bytes/1048576.0).ToString("0.0",CultureInfo.CurrentCulture)+" MiB":
                bytes>=1024?(bytes/1024.0).ToString("0.0",CultureInfo.CurrentCulture)+" KiB":bytes+" B";
        }
        public string Display{
            get{
                if(HasPercent)return Phase+"  |  "+Size(Completed)+" / "+Size(Total)+"  ("+Percent+"%)";
                if(Completed>=0)return Phase+"  |  "+Size(Completed)+" downloaded";
                return Phase;
            }
        }
    }
    sealed class VisionObservation {
        public string Status,Confidence,Evidence,Outcome,OutcomeConfidence,OutcomeEvidence,ActualModel,ResponseId,Raw,Provider,Error; public bool Usable,ExcludedByUser;public double TargetX,TargetY,ReticleX,ReticleY;public int InputTokens,OutputTokens;
        public bool Eligible {get{return string.IsNullOrEmpty(Error)&&Status=="opponent"&&(Confidence=="high"||Confidence=="medium")&&Usable&&!ExcludedByUser&&ValidPoint(TargetX,TargetY)&&ValidPoint(ReticleX,ReticleY)&&!string.IsNullOrWhiteSpace(Evidence);}}
        public bool KnownOutcome{get{return !ExcludedByUser&&string.IsNullOrEmpty(Error)&&!string.IsNullOrWhiteSpace(Raw)&&Status=="opponent"&&(Confidence=="high"||Confidence=="medium")&&(Outcome=="hit"||Outcome=="miss")&&(OutcomeConfidence=="high"||OutcomeConfidence=="medium")&&!string.IsNullOrWhiteSpace(OutcomeEvidence);}}
        static bool ValidPoint(double x,double y){return x>=0&&x<=1000&&y>=0&&y<=1000;}
    }
    sealed class AiSettings {
        public bool Cloud=true;public string CloudModel="gpt-6-luna",LocalModel="qwen3-vl:2b-instruct",Key="";public int Limit=24;public bool Remember;
        static string SettingsPath{get{return Path.Combine(PortableRuntime.Root,"ai-settings.json");}}
        static string KeyPath{get{return Path.Combine(PortableRuntime.Root,"cloud-key.dpapi");}}
        public string Model{get{return Cloud?CloudModel:LocalModel;}}
        public void Save(){Directory.CreateDirectory(PortableRuntime.Root);var data=new Dictionary<string,object>{{"cloud",Cloud},{"cloud_model",CloudModel},{"local_model",LocalModel},{"limit",Limit},{"remember",Remember}};File.WriteAllText(SettingsPath,VisionAI.Json().Serialize(data),new UTF8Encoding(false));if(Remember&&Key.Length>0){byte[] bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(Key),null,DataProtectionScope.CurrentUser);File.WriteAllBytes(KeyPath,bytes);}else if(File.Exists(KeyPath))File.Delete(KeyPath);}
        public static AiSettings Load(){var a=new AiSettings();try{if(!File.Exists(SettingsPath))return a;var d=VisionAI.Dict(VisionAI.Json().DeserializeObject(File.ReadAllText(SettingsPath)));a.Cloud=VisionAI.Bool(d,"cloud");a.CloudModel=VisionAI.Str(d,"cloud_model");a.LocalModel=VisionAI.Str(d,"local_model");a.Limit=Math.Max(1,Math.Min(60,VisionAI.Int(d,"limit")));a.Remember=VisionAI.Bool(d,"remember");if(a.Remember&&File.Exists(KeyPath))a.Key=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(KeyPath),null,DataProtectionScope.CurrentUser));}catch{a.Key="";}return a;}
    }
    // A receipt records the result of a real local check, not a promise that
    // files or drivers have not changed since that check. No runtime is kept idle.
    sealed class LocalModelReadiness {
        public readonly string Model,State;
        public readonly bool Downloaded;
        public readonly DateTime CheckedUtc;
        public LocalModelReadiness(string model,string state,bool downloaded,DateTime checkedUtc){
            Model=model;State=state;Downloaded=downloaded;CheckedUtc=checkedUtc;
        }
        public bool Matches(string model){return string.Equals(Model,model,StringComparison.OrdinalIgnoreCase);}
        public bool Verified{get{return State=="verified"&&Downloaded;}}
        public string Display(bool checkedThisSession){
            if(Verified)return (checkedThisSession?"Downloaded and working":"Downloaded | last vision test passed")+" ("+CheckedUtc.ToLocalTime().ToString("g")+")";
            if(State=="checking")return "Previous check interrupted or not completed. Test local model.";
            if(Downloaded)return "Downloaded | vision test did not pass. Test local model.";
            return "Local model not verified. Download or test local model.";
        }
        static string ReceiptPath(string root){return Path.Combine(root,"local-model-status.json");}
        public void Save(string root){
            Directory.CreateDirectory(root);string path=ReceiptPath(root),tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(tmp,VisionAI.Json().Serialize(new{model=Model,state=State,downloaded=Downloaded,checked_utc=CheckedUtc.ToUniversalTime().ToString("o",CultureInfo.InvariantCulture)}),new UTF8Encoding(false));
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        public static LocalModelReadiness Load(string root){
            try{
                string path=ReceiptPath(root);if(!File.Exists(path)||new FileInfo(path).Length>8192)return null;
                var d=VisionAI.Dict(VisionAI.Json().DeserializeObject(File.ReadAllText(path)));
                string model=VisionAI.Str(d,"model"),state=VisionAI.Str(d,"state");DateTime when;
                if(Array.IndexOf(new[]{"checking","verified","failed"},state)<0||!DateTime.TryParseExact(VisionAI.Str(d,"checked_utc"),"o",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out when))return null;
                VisionAI.ValidateModel(model);
                return new LocalModelReadiness(model,state,VisionAI.Bool(d,"downloaded"),when.ToUniversalTime());
            }catch{return null;}
        }
    }
    static class PortableRuntime {
        // Official standalone release asset, not the Windows installer.
        const string Version="0.40.18";
        const string ArchiveUrl="https://github.com/ollama/ollama/releases/download/v0.40.18/ollama-windows-amd64.zip";
        const string ArchiveSHA="ca97292ac1e9acc77fcf473bb2741fa6acd12e3798f261b419680068b7cc4c16";
        public static string Root{get{return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath),"dependencies");}}
        public static string RuntimeFolder{get{return Path.Combine(Root,"ollama-"+Version);}}
        public static string Executable{get{return Path.Combine(RuntimeFolder,"ollama.exe");}}
        public static bool Installed{get{return File.Exists(Executable);}}
        static bool Inside(string target,string root){return Path.GetFullPath(target).StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);}
        public static void Install(Action<DownloadProgress> progress){if(Installed)return;Directory.CreateDirectory(Root);string archive=Path.Combine(Root,"ollama-download-"+Guid.NewGuid().ToString("N")+".zip");string stage=Path.Combine(Root,"ollama-extract-"+Guid.NewGuid().ToString("N"));try{if(progress!=null)progress(new DownloadProgress("Connecting to the portable runtime download..."));ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;var request=(HttpWebRequest)WebRequest.Create(ArchiveUrl);request.AllowAutoRedirect=true;request.MaximumAutomaticRedirections=5;request.Timeout=60000;request.ReadWriteTimeout=120000;request.UserAgent="SenseIQ-portable";using(var response=(HttpWebResponse)request.GetResponse()){if(response.ResponseUri.Scheme!="https"||response.ContentLength>2200L*1024*1024)throw new IOException("Unexpected portable download size or protocol.");using(var input=response.GetResponseStream())using(var output=new FileStream(archive,FileMode.CreateNew,FileAccess.Write,FileShare.None)){byte[] buf=new byte[1024*1024];long copied=0,total=response.ContentLength;int n;
                var watch=Stopwatch.StartNew();long last=0;
                if(progress!=null)progress(new DownloadProgress("Downloading portable runtime",0,total));
                while((n=input.Read(buf,0,buf.Length))>0){
                    copied+=n;if(copied>2200L*1024*1024)throw new IOException("Portable runtime exceeds allowed download size.");
                    output.Write(buf,0,n);
                    if(progress!=null&&(watch.ElapsedMilliseconds-last>=200||copied==total)){
                        last=watch.ElapsedMilliseconds;progress(new DownloadProgress("Downloading portable runtime",copied,total));
                    }
                }
                if(total>=0&&copied!=total)throw new IOException("Portable runtime download was incomplete. Retry the download.");
                if(progress!=null)progress(new DownloadProgress("Downloading portable runtime",copied,total));}}
                if(progress!=null)progress(new DownloadProgress("Verifying portable runtime SHA-256..."));using(var f=File.OpenRead(archive))using(var sha=SHA256.Create()){string hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();if(hash!=ArchiveSHA)throw new IOException("Portable runtime SHA-256 mismatch; nothing will be executed.");}
                if(progress!=null)progress(new DownloadProgress("Extracting verified runtime into dependencies..."));Directory.CreateDirectory(stage);long size=0;using(var f=File.OpenRead(archive))using(var zip=new ZipArchive(f,ZipArchiveMode.Read)){foreach(var e in zip.Entries){string destination=Path.GetFullPath(Path.Combine(stage,e.FullName.Replace('/',Path.DirectorySeparatorChar)));if(!Inside(destination,stage))throw new IOException("Invalid archive entry path.");size+=e.Length;if(size>12L*1024*1024*1024)throw new IOException("Portable archive exceeds extraction limit.");if(e.Name.Length==0){Directory.CreateDirectory(destination);continue;}Directory.CreateDirectory(Path.GetDirectoryName(destination));using(var input=e.Open())using(var output=new FileStream(destination,FileMode.CreateNew))input.CopyTo(output);}}
                if(!File.Exists(Path.Combine(stage,"ollama.exe")))throw new IOException("Portable runtime archive is missing ollama.exe.");if(!Inside(stage,Root)||!Inside(RuntimeFolder,Root))throw new IOException("Invalid dependency destination.");if(Directory.Exists(RuntimeFolder))throw new IOException("A partial runtime directory exists. Rename it before retrying.");Directory.Move(stage,RuntimeFolder);if(progress!=null)progress(new DownloadProgress("Finishing portable runtime setup..."));
            }finally{if(File.Exists(archive)&&Inside(archive,Root))File.Delete(archive);}}
    }
    sealed class LocalModelProcess : IDisposable {
        Process proc;IntPtr job;public string BaseUrl;bool disposed;
        [StructLayout(LayoutKind.Sequential)]struct BasicLimit {public long PerProcessUserTimeLimit,PerJobUserTimeLimit;public uint LimitFlags;public UIntPtr MinimumWorkingSetSize,MaximumWorkingSetSize;public uint ActiveProcessLimit;public UIntPtr Affinity;public uint PriorityClass,SchedulingClass;}
        [StructLayout(LayoutKind.Sequential)]struct IOCounters {public ulong ReadOperationCount,WriteOperationCount,OtherOperationCount,ReadTransferCount,WriteTransferCount,OtherTransferCount;}
        [StructLayout(LayoutKind.Sequential)]struct ExtendedLimit {public BasicLimit BasicLimitInformation;public IOCounters IoInfo;public UIntPtr ProcessMemoryLimit,JobMemoryLimit,PeakProcessMemoryUsed,PeakJobMemoryUsed;}
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateJobObject(IntPtr attr,string name);
        [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetInformationJobObject(IntPtr h,int type,ref ExtendedLimit info,uint cb);
        [DllImport("kernel32.dll",SetLastError=true)]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
        public LocalModelProcess(){if(!PortableRuntime.Installed)throw new IOException("Portable local AI is not installed. Use AI models > Download portable runtime.");try{string root=PortableRuntime.Root,models=Path.Combine(root,"models"),home=Path.Combine(root,"local-home"),temp=Path.Combine(root,"temp");Directory.CreateDirectory(models);Directory.CreateDirectory(home);Directory.CreateDirectory(temp);Directory.CreateDirectory(Path.Combine(home,".ollama"));File.WriteAllText(Path.Combine(home,".ollama","server.json"),"{\"disable_ollama_cloud\":true}");int port;var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();BaseUrl="http://127.0.0.1:"+port.ToString(CultureInfo.InvariantCulture);
                job=CreateJobObject(IntPtr.Zero,null);if(job==IntPtr.Zero)throw new IOException("Could not create the private local runtime job.");var info=new ExtendedLimit();info.BasicLimitInformation.LimitFlags=0x2000;if(!SetInformationJobObject(job,9,ref info,(uint)Marshal.SizeOf(typeof(ExtendedLimit))))throw new IOException("Could not set runtime cleanup protection.");
                var start=new ProcessStartInfo{FileName=PortableRuntime.Executable,Arguments="serve",WorkingDirectory=PortableRuntime.RuntimeFolder,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};start.EnvironmentVariables["OLLAMA_HOST"]="127.0.0.1:"+port;start.EnvironmentVariables["OLLAMA_MODELS"]=models;start.EnvironmentVariables["OLLAMA_NO_CLOUD"]="1";start.EnvironmentVariables["OLLAMA_KEEP_ALIVE"]="1m";start.EnvironmentVariables["OLLAMA_NUM_PARALLEL"]="1";start.EnvironmentVariables["OLLAMA_MAX_LOADED_MODELS"]="1";start.EnvironmentVariables["USERPROFILE"]=home;start.EnvironmentVariables["HOME"]=home;start.EnvironmentVariables["LOCALAPPDATA"]=home;start.EnvironmentVariables["APPDATA"]=home;start.EnvironmentVariables["TEMP"]=temp;start.EnvironmentVariables["TMP"]=temp;start.EnvironmentVariables["PATH"]=PortableRuntime.RuntimeFolder+";"+Environment.GetFolderPath(Environment.SpecialFolder.System);start.EnvironmentVariables.Remove("OLLAMA_API_KEY");proc=Process.Start(start);if(proc==null)throw new IOException("Could not start the bundled runtime.");if(!AssignProcessToJobObject(job,proc.Handle))throw new IOException("Could not isolate the bundled runtime; it will be stopped.");for(int i=0;i<60;i++){if(proc.HasExited)throw new IOException("Portable Ollama exited before it was ready.");try{VisionAI.Request(BaseUrl+"/api/version",null,null,1000);return;}catch{Thread.Sleep(350);}}throw new IOException("Bundled model runtime failed to start.");}catch{Dispose();throw;}}
        public void Dispose(){if(disposed)return;disposed=true;if(proc!=null){try{if(!proc.HasExited)proc.Kill();}catch{}proc.Dispose();}if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}}
    }
    static class VisionAI {
        const string CloudUrl="https://api.openai.com/v1/responses";
        public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=16*1024*1024,RecursionLimit=48};}
        public static Dictionary<string,object> Dict(object o){var d=o as Dictionary<string,object>;if(d==null)throw new IOException("Expected JSON object.");return d;}
        public static string Str(Dictionary<string,object> d,string k){object o;return d.TryGetValue(k,out o)&&o is string?(string)o:"";}
        public static bool Bool(Dictionary<string,object>d,string k){object o;return d.TryGetValue(k,out o)&&o is bool&&(bool)o;}
        public static int Int(Dictionary<string,object>d,string k){object o;try{return d.TryGetValue(k,out o)?Convert.ToInt32(o,CultureInfo.InvariantCulture):0;}catch{return 0;}}
        static double Num(Dictionary<string,object>d,string k){object o;if(!d.TryGetValue(k,out o)||o==null||o is string||o is bool)throw new IOException("Missing numeric model output: "+k);double v=Convert.ToDouble(o,CultureInfo.InvariantCulture);if(double.IsNaN(v)||double.IsInfinity(v))throw new IOException("Invalid model coordinates.");return v;}
        public static void ValidateModel(string m){if(!System.Text.RegularExpressions.Regex.IsMatch(m??"",@"^[a-zA-Z0-9_.:/-]{1,120}$"))throw new IOException("Enter a valid vision model name.");}
        public static Dictionary<string,object> Request(string url,object payload,string key,int timeout){Uri uri=new Uri(url);if(uri.Scheme!="https"&&!uri.IsLoopback)throw new IOException("Non-local model URLs must use HTTPS.");var req=(HttpWebRequest)WebRequest.Create(uri);req.AllowAutoRedirect=false;req.Method=payload==null?"GET":"POST";req.Timeout=timeout;req.ReadWriteTimeout=timeout;req.UserAgent="SenseIQ-AI/0.5";if(uri.IsLoopback)req.Proxy=null;else ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;if(!string.IsNullOrEmpty(key))req.Headers[HttpRequestHeader.Authorization]="Bearer "+key;
            if(payload!=null){req.ContentType="application/json";byte[] data=Encoding.UTF8.GetBytes(Json().Serialize(payload));req.ContentLength=data.Length;using(var stream=req.GetRequestStream())stream.Write(data,0,data.Length);}
            try{using(var res=(HttpWebResponse)req.GetResponse())using(var input=res.GetResponseStream())using(var memory=new MemoryStream()){byte[] buf=new byte[8192];int n;while((n=input.Read(buf,0,buf.Length))>0){if(memory.Length+n>4*1024*1024)throw new IOException("Model response exceeds the safe limit.");memory.Write(buf,0,n);}return Dict(Json().DeserializeObject(Encoding.UTF8.GetString(memory.ToArray())));}}catch(WebException ex){var res=ex.Response as HttpWebResponse;if(res!=null){using(res){throw new IOException("Model API returned HTTP "+(int)res.StatusCode+" ("+res.StatusDescription+"). Check model, credentials, billing or rate limit.");}}throw new IOException("Could not connect to the model API: "+ex.Status);}}
        public static void CheckCloud(AiSettings settings){ValidateModel(settings.CloudModel);if(string.IsNullOrWhiteSpace(settings.Key))throw new IOException("Enter your own OpenAI API key. No model request was made.");Request("https://api.openai.com/v1/models/"+Uri.EscapeDataString(settings.CloudModel),null,settings.Key,15000);}
        public static void CheckLocal(string baseUrl,string model){ValidateModel(model);if(model.IndexOf(":cloud",StringComparison.OrdinalIgnoreCase)>=0)throw new IOException("Cloud models are not allowed in local mode.");var d=Request(baseUrl+"/api/show",new{model=model},null,20000);object caps;if(d.TryGetValue("capabilities",out caps)){var arr=caps as object[];if(arr!=null){bool vision=false;foreach(var x in arr)if((x as string)=="vision")vision=true;if(!vision)throw new IOException("The installed model does not report vision support.");}}}
        // A private, deliberately non-gameplay image challenge. The expected color
        // is selected locally and never written in the prompt. No cloud calls or
        // fake gameplay observations are involved.
        public static void CheckLocalVision(string baseUrl,string model){
            ValidateModel(model);var uri=new Uri(baseUrl);
            if(!uri.IsLoopback||uri.Scheme!="http"||model.IndexOf(":cloud",StringComparison.OrdinalIgnoreCase)>=0)throw new IOException("A private local model is required for the vision test.");
            string[] names={"red","green","blue","yellow"};
            Color[] colors={Color.Red,Color.Lime,Color.Blue,Color.Yellow};
            byte[] choice=new byte[1];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(choice);
            int i=choice[0]%names.Length;string image;
            using(var bitmap=new Bitmap(224,224))using(var g=Graphics.FromImage(bitmap))using(var memory=new MemoryStream()){
                g.Clear(colors[i]);bitmap.Save(memory,System.Drawing.Imaging.ImageFormat.Png);image=Convert.ToBase64String(memory.ToArray());
            }
            var schema=new {type="object",properties=new {color=new {type="string",@enum=names}},required=new[]{"color"},additionalProperties=false};
            var response=Request(baseUrl+"/api/chat",new{model=model,messages=new[]{new{role="user",content="Look at the supplied image. What is its dominant color? Return a JSON object with color set to exactly one of red, green, blue, yellow.",images=new[]{image}}},stream=false,format=schema,keep_alive=0,options=new{temperature=0,num_ctx=8192,num_predict=128}},null,180000);
            ValidateLocalVisionReply(response,model,names[i]);
        }
        static string CanonicalLocalName(string model){
            int lastSlash=model.LastIndexOf('/');if(model.LastIndexOf(':')<=lastSlash)model+=":latest";
            return model;
        }
        public static void ValidateLocalVisionReply(Dictionary<string,object> response,string model,string expected){
            object msg;if(!Bool(response,"done")||!response.TryGetValue("message",out msg)||msg==null)throw new IOException("Local vision test did not return a completed response.");
            if(!string.Equals(CanonicalLocalName(Str(response,"model")),CanonicalLocalName(model),StringComparison.OrdinalIgnoreCase))throw new IOException("Local vision test returned a different model.");
            string content=Str(Dict(msg),"content");
            if(string.IsNullOrWhiteSpace(content)||content.Length>2048)throw new IOException("Local vision test returned no usable answer.");
            var answer=Dict(Json().DeserializeObject(content));
            if(!string.Equals(Str(answer,"color").Trim(),expected,StringComparison.OrdinalIgnoreCase))throw new IOException("The local model did not correctly identify the test image. Check model vision support and retry.");
        }
        static long ProgressBytes(Dictionary<string,object> d,string field){
            object value;
            if(!d.TryGetValue(field,out value)||value==null||value is string||value is bool)return -1;
            try{decimal v=Convert.ToDecimal(value,CultureInfo.InvariantCulture);return v>=0&&v<=long.MaxValue&&v==decimal.Truncate(v)?(long)v:-1;}catch{return -1;}
        }
        // The pull stream gives a total/completed count for an individual blob,
        // not the total size of all model files. Never present this as whole-model progress.
        public static void ReadPullProgress(TextReader reader,Action<DownloadProgress> progress){
            string line;var json=Json();
            while((line=reader.ReadLine())!=null){
                if(string.IsNullOrWhiteSpace(line))continue;
                if(line.Length>65536)throw new IOException("Unexpected oversized model progress update.");
                var update=Dict(json.DeserializeObject(line));
                string error=Str(update,"error");
                if(!string.IsNullOrWhiteSpace(error))throw new IOException("Model download failed: "+error.Substring(0,Math.Min(300,error.Length)));
                string status=Str(update,"status");
                if(status=="success"){if(progress!=null)progress(new DownloadProgress("Model download complete; checking vision capability..."));return;}
                if(string.IsNullOrEmpty(status))continue;
                string digest=Str(update,"digest");
                long completed=ProgressBytes(update,"completed"),total=ProgressBytes(update,"total");
                if(progress!=null){
                    if(!string.IsNullOrEmpty(digest)&&(completed>=0||total>0)){
                        string phase="Downloading model file (per-file progress)";
                        if(digest.StartsWith("sha256:")&&digest.Length>=15)phase+=" "+digest.Substring(7,8);
                        progress(new DownloadProgress(phase,completed,total));
                    }else{
                        var safe=status.Substring(0,Math.Min(status.Length,110));
                        progress(new DownloadProgress("Model: "+safe));
                    }
                }
            }
            throw new IOException("Model download ended without success. Retry to resume or recheck downloaded files.");
        }
        public static void Pull(string baseUrl,string model,Action<DownloadProgress> progress){
            ValidateModel(model);if(model.IndexOf(":cloud",StringComparison.OrdinalIgnoreCase)>=0)throw new IOException("Local mode cannot use cloud models.");
            Uri uri=new Uri(baseUrl.TrimEnd('/')+"/api/pull");
            if(!uri.IsLoopback||uri.Scheme!="http")throw new IOException("Model downloads must use the private local runtime.");
            var request=(HttpWebRequest)WebRequest.Create(uri);
            request.Proxy=null;request.AllowAutoRedirect=false;request.Method="POST";request.Timeout=60000;request.ReadWriteTimeout=180000;
            request.UserAgent="SenseIQ-AI/0.5";request.ContentType="application/json";
            byte[] data=Encoding.UTF8.GetBytes(Json().Serialize(new{model=model,stream=true}));
            request.ContentLength=data.Length;
            if(progress!=null)progress(new DownloadProgress("Requesting model manifest..."));
            try{
                using(var output=request.GetRequestStream())output.Write(data,0,data.Length);
                using(var response=(HttpWebResponse)request.GetResponse())
                using(var input=response.GetResponseStream())
                using(var reader=new StreamReader(input,Encoding.UTF8))ReadPullProgress(reader,progress);
            }catch(WebException ex){
                var response=ex.Response as HttpWebResponse;
                if(response!=null){using(response){throw new IOException("Model download returned HTTP "+(int)response.StatusCode+" ("+response.StatusDescription+").");}}
                throw new IOException("Model download connection failed: "+ex.Status+". Retry to continue.");
            }
        }
        static object Schema(){var properties=new Dictionary<string,object>{{"status",new{type="string",@enum=new[]{"opponent","friendly","unknown","none","unclear"}}},{"confidence",new{type="string",@enum=new[]{"high","medium","low"}}},{"usable_flick",new{type="boolean"}},{"target_x",new{type="number"}},{"target_y",new{type="number"}},{"reticle_x",new{type="number"}},{"reticle_y",new{type="number"}},{"evidence",new{type="string"}},{"outcome",new{type="string",@enum=new[]{"hit","miss","unknown"}}},{"outcome_confidence",new{type="string",@enum=new[]{"high","medium","low"}}},{"outcome_evidence",new{type="string"}}};return new{type="object",properties=properties,required=new[]{"status","confidence","usable_flick","target_x","target_y","reticle_x","reticle_y","evidence","outcome","outcome_confidence","outcome_evidence"},additionalProperties=false};}
        static string Prompt(Recording r,Sample s){
            return "Review one recorded gameplay shot after the game has finished. Game: "+r.Game+
                ". Image 1 is the captured frame just before the recorded left click; other images are labeled by time. Identify the visible intended opponent only when the image gives evidence. Do not label teammates, HUD or unidentified figures as enemies. "+
                "Classify outcome as hit only with visible evidence of that shot connecting (for example visible damage feedback or hit indicator attributable to this click); miss only when visible evidence shows the shot did not connect, not merely an absent hitmarker. Use unknown if the later frame, target, shot result, or attribution is ambiguous. Never infer hit or miss from the click, reticle alignment alone, or the game name. Describe the actual outcome evidence in outcome_evidence; for unknown explain why it cannot be determined. "+
                "For visible opponent and reticle, supply target_x,target_y,reticle_x,reticle_y on IMAGE 1, normalized 0-1000, or -1 for unknown. usable_flick means these frames support simple horizontal aim correction and stable aim/zoom (not recoil, tracking, target motion, menus or uncertainty). Confidence and outcome_confidence reflect separately the image-supported identity and shot result; choose low when unsure. Evidence must describe concrete visible features. "+
                "Return only JSON using the supplied schema, including status, confidence, usable_flick, target_x, target_y, reticle_x, reticle_y, evidence, outcome, outcome_confidence, outcome_evidence. Click occurred "+(s.Click-s.Frame.T)+" ms after image 1.";
        }
        static byte[] ImageBytes(Recording r,Frame frame){string path=Path.Combine(r.Folder,frame.File);var f=new FileInfo(path);if(!f.Exists||f.Length<=0||f.Length>3*1024*1024)throw new IOException("Saved frame missing or too large for AI analysis.");return File.ReadAllBytes(path);}
        static List<string> ImageInputs(Recording r,Sample s,out string prompt){prompt=Prompt(r,s);var list=new List<string>{Convert.ToBase64String(ImageBytes(r,s.Frame))};if(s.Before!=null){list.Add(Convert.ToBase64String(ImageBytes(r,s.Before)));prompt+=" Image "+list.Count+" is "+(s.Frame.T-s.Before.T)+" ms earlier.";}if(s.After!=null){list.Add(Convert.ToBase64String(ImageBytes(r,s.After)));prompt+=" Image "+list.Count+" is "+(s.After.T-s.Frame.T)+" ms later.";}return list;}
        public static VisionObservation Inspect(AiSettings settings,string localBase,Recording r,Sample s){ValidateModel(settings.Model);string prompt;var images=ImageInputs(r,s,out prompt);Dictionary<string,object> response;string raw,model,id="";int input=0,output=0;if(settings.Cloud){if(string.IsNullOrWhiteSpace(settings.Key))throw new IOException("No cloud API key is configured.");var content=new List<object>{new{type="input_text",text=prompt}};foreach(string img in images)content.Add(new{type="input_image",image_url="data:image/jpeg;base64,"+img,detail="high"});response=Request(CloudUrl,new{model=settings.CloudModel,store=false,input=new[]{new{role="user",content=content.ToArray()}},max_output_tokens=2400,text=new{format=new{type="json_schema",name="aim_observation",strict=true,schema=Schema()}}},settings.Key,180000);if(Str(response,"status")!="completed")throw new IOException("Cloud model did not complete the observation.");model=Str(response,"model");id=Str(response,"id");raw="";object items;if(response.TryGetValue("output",out items)&&items is object[])foreach(var item in (object[])items){var msg=Dict(item);object cc;if(Str(msg,"type")=="message"&&msg.TryGetValue("content",out cc)&&cc is object[])foreach(var part in (object[])cc){var p=Dict(part);if(Str(p,"type")=="output_text")raw+=Str(p,"text");}}object usage;if(response.TryGetValue("usage",out usage)&&usage!=null){var u=Dict(usage);input=Int(u,"input_tokens");output=Int(u,"output_tokens");}}
            else{if(string.IsNullOrEmpty(localBase))throw new IOException("No bundled local model is running.");response=Request(localBase+"/api/chat",new{model=settings.LocalModel,messages=new[]{new{role="user",content=prompt,images=images.ToArray()}},stream=false,format=Schema(),keep_alive="1m",options=new{temperature=0,num_ctx=8192,num_predict=700}},null,180000);object msg;if(!response.TryGetValue("message",out msg)||!Bool(response,"done"))throw new IOException("Local model returned no completed observation.");raw=Str(Dict(msg),"content");model=Str(response,"model");input=Int(response,"prompt_eval_count");output=Int(response,"eval_count");}
            if(string.IsNullOrWhiteSpace(model)||string.IsNullOrWhiteSpace(raw))throw new IOException("The model returned no usable observation.");VisionObservation o;try{o=Parse(raw);}catch(Exception ex){throw new InvalidDataException("Model response could not be used: "+ex.Message);}o.ActualModel=model;o.ResponseId=id;o.Provider=settings.Cloud?"OpenAI cloud":"Portable Ollama";o.InputTokens=input;o.OutputTokens=output;return o;}
        public static VisionObservation Parse(string raw){if(raw==null||raw.Length>12000)throw new IOException("Invalid model output length.");var d=Dict(Json().DeserializeObject(raw));var o=new VisionObservation{Status=Str(d,"status"),Confidence=Str(d,"confidence"),Evidence=Str(d,"evidence"),Outcome=Str(d,"outcome"),OutcomeConfidence=Str(d,"outcome_confidence"),OutcomeEvidence=Str(d,"outcome_evidence"),Usable=Bool(d,"usable_flick"),TargetX=Num(d,"target_x"),TargetY=Num(d,"target_y"),ReticleX=Num(d,"reticle_x"),ReticleY=Num(d,"reticle_y"),Raw=raw};if(Array.IndexOf(new[]{"opponent","friendly","unknown","none","unclear"},o.Status)<0||Array.IndexOf(new[]{"high","medium","low"},o.Confidence)<0||string.IsNullOrWhiteSpace(o.Evidence)||o.Evidence.Length>3000)throw new IOException("Model response is incomplete or invalid.");if(Array.IndexOf(new[]{"hit","miss","unknown"},o.Outcome)<0||Array.IndexOf(new[]{"high","medium","low"},o.OutcomeConfidence)<0||string.IsNullOrWhiteSpace(o.OutcomeEvidence)||o.OutcomeEvidence.Length>3000)throw new IOException("Model did not return a valid shot outcome and evidence.");object usable;if(!d.TryGetValue("usable_flick",out usable)||!(usable is bool))throw new IOException("The model did not return a usable-flick decision.");return o;}
    }
}
