using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyVersion("0.5.8.0")]
[assembly: AssemblyFileVersion("0.5.8.0")]

namespace SenseIQ {
    static class SingleInstance {
        internal const string Name=@"Local\SenseIQ.Desktop.Singleton.v1";
        internal static readonly uint ActivateMessage=RegisterWindowMessage("SenseIQ.Activate.ExistingWindow.v1");
        const string WindowTitle="SenseIQ | Gameplay analysis";
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
        [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp);
        public static bool Take(Mutex m,int milliseconds){try{return m.WaitOne(milliseconds);}catch(AbandonedMutexException){return true;}}
        public static void ActivateExisting(){for(int i=0;i<12;i++){IntPtr h=FindWindow(null,WindowTitle);if(h!=IntPtr.Zero){ShowWindowAsync(h,9);SetForegroundWindow(h);PostMessage(h,ActivateMessage,IntPtr.Zero,IntPtr.Zero);return;}Thread.Sleep(60);}PostMessage(new IntPtr(0xffff),ActivateMessage,IntPtr.Zero,IntPtr.Zero);}
    }
    sealed class ReleaseManifest {
        public Version Version; public string FileName,Hash,Signature;public long Size;
        public string Canonical(){return Version.ToString(4)+"\n"+FileName+"\n"+Size.ToString(CultureInfo.InvariantCulture)+"\n"+Hash+"\n";}
        public string Text(){return Canonical()+Signature+"\n";}
        public static ReleaseManifest Parse(string text){string[] lines=text.Replace("\r","").TrimEnd('\n').Split('\n');Version v;long size;if(lines.Length!=5||!Version.TryParse(lines[0],out v)||v.Build<0||v.Revision<0||!long.TryParse(lines[2],NumberStyles.None,CultureInfo.InvariantCulture,out size)||size<=0||size>Updater.MaxPackage)throw new IOException("Invalid update manifest.");var m=new ReleaseManifest{Version=v,FileName=lines[1],Size=size,Hash=lines[3],Signature=lines[4]};if(m.FileName!="SenseIQ-"+v.ToString(4)+".exe"||!System.Text.RegularExpressions.Regex.IsMatch(m.Hash,@"^[0-9a-f]{64}$"))throw new IOException("Unsafe or invalid release metadata.");m.VerifySignature();return m;}
        public void VerifySignature(){try{using(var rsa=new RSACryptoServiceProvider()){rsa.PersistKeyInCsp=false;rsa.FromXmlString(Updater.PublicKey);if(!rsa.VerifyData(Encoding.UTF8.GetBytes(Canonical()),CryptoConfig.MapNameToOID("SHA256"),Convert.FromBase64String(Signature)))throw new IOException("Release signature verification failed.");}}catch(FormatException){throw new IOException("Invalid update signature.");}}
        public void VerifyFile(string path){VerifySignature();var info=new FileInfo(path);if(!info.Exists||info.Length!=Size)throw new IOException("The update file size is wrong.");using(var sha=SHA256.Create())using(var stream=File.OpenRead(path)){string hash=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();if(hash!=Hash)throw new IOException("The update SHA-256 hash did not match.");}if(AssemblyName.GetAssemblyName(path).Version!=Version)throw new IOException("Signed release version does not match the application.");}
    }
    // Windows' own HTTPS client, independent of the legacy managed HTTP/TLS defaults.
    // No third-party runtime, certificate exceptions, registry changes or plaintext fallback.
    static class NativeUpdateTransport {
        const uint AutomaticProxy=4, Secure=0x00800000, Refresh=0x00000100;
        const uint SecureProtocols=84, RedirectPolicy=88, NeverRedirect=0;
        internal const uint Tls12=0x00000800, Tls13=0x00002000;
        const uint QueryNumber=0x20000000, QueryStatus=19, QueryLength=5;
        [DllImport("winhttp.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr WinHttpOpen(string agent,uint access,string proxy,string bypass,uint flags);
        [DllImport("winhttp.dll",SetLastError=true)]static extern bool WinHttpSetTimeouts(IntPtr h,int resolve,int connect,int send,int receive);
        [DllImport("winhttp.dll",SetLastError=true)]static extern bool WinHttpSetOption(IntPtr h,uint option,ref uint value,uint size);
        [DllImport("winhttp.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr WinHttpConnect(IntPtr h,string server,ushort port,uint reserved);
        [DllImport("winhttp.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr WinHttpOpenRequest(IntPtr h,string verb,string path,string version,string referer,IntPtr acceptTypes,uint flags);
        [DllImport("winhttp.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool WinHttpSendRequest(IntPtr h,string headers,uint headerLength,IntPtr optional,uint optionalLength,uint totalLength,UIntPtr context);
        [DllImport("winhttp.dll",SetLastError=true)]static extern bool WinHttpReceiveResponse(IntPtr h,IntPtr reserved);
        [DllImport("winhttp.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool WinHttpQueryHeaders(IntPtr h,uint info,string name,out uint value,ref uint size,IntPtr index);
        [DllImport("winhttp.dll",SetLastError=true)]static extern bool WinHttpReadData(IntPtr h,[Out] byte[] buffer,uint length,out uint read);
        [DllImport("winhttp.dll",SetLastError=true)]static extern bool WinHttpCloseHandle(IntPtr h);
        sealed class TransportFailure:IOException {
            internal readonly int Code;
            internal TransportFailure(int code,string operation):base(Describe(code,operation)){Code=code;}
        }
        static string Describe(int code,string operation){
            string detail;
            switch(code){
                case 12007:detail="GitHub's address could not be resolved. Check your internet connection or DNS.";break;
                case 12002:detail="The HTTPS request timed out. Retry when connected.";break;
                case 12029:case 12030:detail="Could not connect to GitHub. Check your connection or proxy.";break;
                case 12037:case 12038:case 12045:case 12057:case 12157:case 12175:detail="Windows could not establish trusted HTTPS. Check your system date, network or proxy; try Open GitHub.";break;
                default:detail=operation+": "+new System.ComponentModel.Win32Exception(code).Message;break;
            }
            return detail+" (Windows "+code.ToString(CultureInfo.InvariantCulture)+")";
        }
        static TransportFailure Failure(string operation){return new TransportFailure(Marshal.GetLastWin32Error(),operation);}
        static void Ensure(bool ok,string operation){if(!ok)throw Failure(operation);}
        static void Close(IntPtr h){if(h!=IntPtr.Zero)WinHttpCloseHandle(h);}
        public static void Get(Uri uri,Stream destination,long max){
            if(uri==null||!uri.IsAbsoluteUri||uri.Scheme!="https"||uri.UserInfo!=""||uri.Fragment!=""||max<0)throw new IOException("Only validated HTTPS update requests are allowed.");
            // Some older Windows versions do not recognize the TLS 1.3 flag.
            // Retry TLS 1.2 only if the protocol-option setup itself fails; never
            // retry using weaker protocols or ignore a failed certificate.
            try{Download(uri,destination,max,Tls12|Tls13);}
            catch(UnsupportedTlsOption){Download(uri,destination,max,Tls12);}
        }
        sealed class UnsupportedTlsOption:Exception{}
        static void Download(Uri uri,Stream destination,long max,uint protocols){
            IntPtr session=IntPtr.Zero,connection=IntPtr.Zero,request=IntPtr.Zero;
            try{
                session=WinHttpOpen("SenseIQ-Updater/"+Updater.Current.ToString(3),AutomaticProxy,null,null,0);
                if(session==IntPtr.Zero)throw Failure("Opening Windows HTTPS client");
                Ensure(WinHttpSetTimeouts(session,10000,10000,10000,10000),"Setting HTTPS timeouts");
                if(!WinHttpSetOption(session,SecureProtocols,ref protocols,4)){
                    int code=Marshal.GetLastWin32Error();
                    if((protocols&Tls13)!=0&&(code==87||code==12009||code==12011))throw new UnsupportedTlsOption();
                    throw new TransportFailure(code,"Setting secure TLS protocols");
                }
                connection=WinHttpConnect(session,uri.IdnHost,(ushort)uri.Port,0);
                if(connection==IntPtr.Zero)throw Failure("Connecting to GitHub");
                request=WinHttpOpenRequest(connection,"GET",uri.PathAndQuery,null,null,IntPtr.Zero,Secure|Refresh);
                if(request==IntPtr.Zero)throw Failure("Opening HTTPS request");
                uint redirects=NeverRedirect;
                Ensure(WinHttpSetOption(request,RedirectPolicy,ref redirects,4),"Disabling redirects");
                string headers="Cache-Control: no-cache, no-store\r\nPragma: no-cache\r\n";
                Ensure(WinHttpSendRequest(request,headers,(uint)headers.Length,IntPtr.Zero,0,0,UIntPtr.Zero),"Sending HTTPS request");
                Ensure(WinHttpReceiveResponse(request,IntPtr.Zero),"Receiving HTTPS response");
                uint value,bytes=4;
                Ensure(WinHttpQueryHeaders(request,QueryNumber|QueryStatus,null,out value,ref bytes,IntPtr.Zero),"Reading HTTPS status");
                if(value!=200)throw new IOException("GitHub returned HTTP "+value.ToString(CultureInfo.InvariantCulture)+". Try again or Open GitHub.");
                bytes=4;
                if(WinHttpQueryHeaders(request,QueryNumber|QueryLength,null,out value,ref bytes,IntPtr.Zero)){
                    if(value>max)throw new IOException("Update file exceeds its allowed size.");
                }else if(Marshal.GetLastWin32Error()!=12150)throw Failure("Reading HTTPS content length");
                byte[] buffer=new byte[32768];long total=0;uint received;
                do{
                    Ensure(WinHttpReadData(request,buffer,(uint)buffer.Length,out received),"Downloading signed update");
                    if(received>max-total)throw new IOException("Update transfer exceeds its allowed size.");
                    if(received>0){destination.Write(buffer,0,(int)received);total+=received;}
                }while(received>0);
            }finally{Close(request);Close(connection);Close(session);}
        }
    }
    static class Updater {
        public static readonly Version Current=Assembly.GetExecutingAssembly().GetName().Version;
        public const long MaxPackage=50L*1024*1024;
        public const string DefaultFeed="https://raw.githubusercontent.com/BANNEDSNIPER/senseIQ/main/updates/";
        public const string PublicKey="<RSAKeyValue><Modulus>x8HAmMGvTLegEdWMgeCG7rLHTa/aVHxERxiiXdKCtZWaP0/qQBkHl5cUmhXUQ8rHpg5UgOdPJEM8hTsUXTspujsqmYosKLBtrYfC90PuqLaBXHuiGRSjc/aFHrdmHNDHzFjjYlBtswsI1rcKhC6ybKx+coUKWcH+ZaAEKZlcI49QMhvsA+n8+k7X4J9iHiEf8FCfz0JIiqtrZhDlh8sZ1kzPrfPjyYqyPgwjeSUkyDTh/QcJQQouNydFROngOOQLfTCaIzlgp2xvQJ9TBlu0xU2DNfvfUcWufBr2gg0xNvZrQ6MzFNLkZemHVPkCQwBKHgiRRvscCvLEm+DXMcz8W08d935bpAHtQkWTDf26Pyu9c+OTuNBnKYy1q/CEZiFfGY63q+uu8dM+zGenPtoVNAxmRbRYV40OMdEWP3C1FzVgXg+ZoOxGPRTwHcMCpmx3FoAwh1F3Ki2AxqLTDzEeMItZh7OuYNYEXaaOrEttol3wxCeKtz4QnmO0TfLL/BsR</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
        static string AppData {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SenseIQ");}}

        static string StageRoot{get{return Path.Combine(AppData,"Updater");}}
        public static string GetFeed(){return DefaultFeed;}
        public static string ValidateFeed(string s){s=(s??"").Trim();if(s.Length==0||s.Length>2048)throw new IOException("Enter an update folder or HTTPS feed URL.");if(s.IndexOf("://",StringComparison.Ordinal)>=0){Uri u;if(!Uri.TryCreate(s,UriKind.Absolute,out u)||u.Scheme!="https"||u.UserInfo!=""||u.Query!=""||u.Fragment!="")throw new IOException("Only HTTPS feeds without credentials, query strings or fragments are supported.");return u.AbsoluteUri.TrimEnd('/')+"/";}if(!Path.IsPathRooted(s))throw new IOException("Use an absolute folder path.");return Path.GetFullPath(s);}

        static bool IsRemote(string s){return s.StartsWith("https://",StringComparison.OrdinalIgnoreCase);}
        static void Fetch(string source,string name,Stream destination,long max){
            source=ValidateFeed(source);
            if(IsRemote(source)){
                var uri=new Uri(new Uri(source),name);
                if(name=="manifest.txt"){var fresh=new UriBuilder(uri);fresh.Query="check="+DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture);uri=fresh.Uri;}
                NativeUpdateTransport.Get(uri,destination,max);
            }else{using(var input=File.OpenRead(Path.Combine(source,name))){if(input.Length>max)throw new IOException("Update file exceeds its allowed size.");CopyBounded(input,destination,max);}}
        }
        static void CopyBounded(Stream input,Stream output,long max){byte[] b=new byte[32768];long n=0;int k;while((k=input.Read(b,0,b.Length))>0){n+=k;if(n>max)throw new IOException("Update transfer exceeds its allowed size.");output.Write(b,0,k);}}
        public static ReleaseManifest Check(string source){using(var mem=new MemoryStream()){Fetch(source,"manifest.txt",mem,8192);return ReleaseManifest.Parse(Encoding.UTF8.GetString(mem.ToArray()).TrimStart('\ufeff'));}}
        public static string Stage(string source,ReleaseManifest m){if(m.Version<=Current)throw new IOException("The available release is not newer.");m.VerifySignature();Directory.CreateDirectory(StageRoot);string stage=Path.Combine(StageRoot,"stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);string payload=Path.Combine(stage,m.FileName),manifest=Path.Combine(stage,"manifest.txt");try{using(var outFile=new FileStream(payload,FileMode.CreateNew,FileAccess.Write,FileShare.None))Fetch(source,m.FileName,outFile,m.Size);m.VerifyFile(payload);File.WriteAllText(manifest,m.Text(),new UTF8Encoding(false));return stage;}catch{TryRemoveFile(payload);TryRemoveFile(manifest);try{Directory.Delete(stage,false);}catch{}throw;}}
        public static void BeginInstall(string stage,string target){
            CheckTarget(target);
            if(!Normalize(target).Equals(Normalize(Application.ExecutablePath),StringComparison.OrdinalIgnoreCase))throw new IOException("Updates can only replace the currently running SenseIQ app.");
            string helper=Path.Combine(stage,"SenseIQ.UpdateHelper.exe");
            File.Copy(target,helper,false);
            var p=new ProcessStartInfo{FileName=helper,Arguments="--apply-update "+Quote(target)+" "+Quote(stage)+" "+Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture),UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
            using(var process=Process.Start(p)){if(process==null)throw new IOException("Could not launch the temporary update helper.");}
        }
        static string Quote(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
        static string Normalize(string path){return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
        static bool IsLink(string path){return (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;}
        static bool Same(string a,string b){return string.Equals(Normalize(a),Normalize(b),StringComparison.OrdinalIgnoreCase);}
        static void CheckTarget(string target){
            if(!Path.GetExtension(target).Equals(".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(target)||IsLink(target)||!string.Equals(AssemblyName.GetAssemblyName(target).Name,"SenseIQ",StringComparison.OrdinalIgnoreCase))throw new IOException("The update target must be the current SenseIQ executable.");
        }
        public static void ReplaceVerified(string target,string payload,ReleaseManifest m){
            CheckTarget(target);m.VerifyFile(payload);Version existing=AssemblyName.GetAssemblyName(target).Version;
            if(m.Version<=existing)throw new IOException("Cannot install a release older than or equal to the installed version.");
            string dir=Path.GetDirectoryName(target),name=Path.GetFileName(target),tag=Guid.NewGuid().ToString("N");
            string tmp=Path.Combine(dir,name+".update-"+tag+".tmp"),backup=Path.Combine(dir,name+".previous-"+tag);
            bool swapped=false,verified=false;
            try{
                File.Copy(payload,tmp,false);m.VerifyFile(tmp);
                File.Replace(tmp,target,backup,true);swapped=true;m.VerifyFile(target);verified=true;
            }catch{
                if(swapped&&File.Exists(backup)){File.Replace(backup,target,null,true);}
                throw;
            }finally{
                // Only our own temporary files. Keep a rollback copy if final
                // verification failed and restoration could not complete.
                TryRemoveFile(tmp);
                if(verified)TryRemoveFile(backup);
            }
        }
        static bool TryRemoveFile(string path){
            try{if(File.Exists(path)){if(IsLink(path))return false;File.Delete(path);}return !File.Exists(path);}catch{return false;}
        }
        static bool StageName(string name){return System.Text.RegularExpressions.Regex.IsMatch(name,@"^stage-[0-9a-f]{32}$");}
        // Cleanup is invoked only after the original app restarts. Verify the
        // signed manifest, inspect exact app-owned paths, and never recurse into
        // directories containing unrelated/unknown data or links.
        internal static void CleanupCompletedUpdates(string target,string stageRoot){
            try{
                CheckTarget(target);
                string root=Normalize(stageRoot);
                if(!Directory.Exists(root)||IsLink(root))return;
                Version current=AssemblyName.GetAssemblyName(target).Version;
                bool verifiedCurrent=false;
                foreach(string dir in Directory.EnumerateDirectories(root)){
                    if(!StageName(Path.GetFileName(dir))||!Same(Path.GetDirectoryName(dir),root)||IsLink(dir))continue;
                    try{
                        string manifest=Path.Combine(dir,"manifest.txt");
                        if(!File.Exists(manifest)||IsLink(manifest))continue;
                        ReleaseManifest release=Check(dir);
                        if(release.Version>current)continue; // pending future install
                        string payload=Path.Combine(dir,release.FileName),helper=Path.Combine(dir,"SenseIQ.UpdateHelper.exe");
                        bool recognized=true;
                        foreach(string entry in Directory.EnumerateFileSystemEntries(dir)){
                            if(Directory.Exists(entry)||IsLink(entry)||(!Same(entry,manifest)&&!Same(entry,payload)&&!Same(entry,helper))){recognized=false;break;}
                        }
                        if(!recognized)continue;
                        if(release.Version==current){
                            release.VerifyFile(target);verifiedCurrent=true;
                        }
                        // Remove the helper first. If it is still exiting, leave
                        // its stage intact and retry on the next cleanup pass.
                        if(!TryRemoveFile(helper))continue;
                        if(!TryRemoveFile(payload))continue;
                        if(!TryRemoveFile(manifest))continue;
                        Directory.Delete(dir,false);
                    }catch{/* Interrupted cleanup is harmless; leave the stage intact. */}
                }
                // Remove only named backups generated by the previous updater
                // for this exact executable, once its new signed bytes are verified.
                // Other downloaded copies and installations are never removed.
                if(verifiedCurrent){
                    string prefix=Path.GetFileName(target)+".previous-";
                    foreach(string backup in Directory.EnumerateFiles(Path.GetDirectoryName(target),prefix+"*")){
                        string suffix=Path.GetFileName(backup).Substring(prefix.Length);
                        if(!System.Text.RegularExpressions.Regex.IsMatch(suffix,@"^[0-9a-f]{32}$")||IsLink(backup))continue;
                        try{var old=AssemblyName.GetAssemblyName(backup);if(old.Name=="SenseIQ"&&old.Version<current)TryRemoveFile(backup);}catch{}
                    }
                }
            }catch{/* Never prevent app startup because cleanup could not complete. */}
        }
        public static void StartCleanup(){
            string target=Application.ExecutablePath,root=StageRoot;
            if(!Directory.Exists(root))return;
            var t=new Thread(()=>{Thread.Sleep(750);CleanupCompletedUpdates(target,root);Thread.Sleep(1250);CleanupCompletedUpdates(target,root);}){IsBackground=true,Priority=ThreadPriority.BelowNormal};
            t.Start();
        }
        public static int Apply(string[] args){
            string target=null;
            try{
                if(args.Length!=4)throw new IOException("Invalid updater request.");
                target=Normalize(args[1]);CheckTarget(target);
                string stage=Normalize(args[2]),root=Normalize(StageRoot);
                if(!Same(Path.GetDirectoryName(stage),root)||!StageName(Path.GetFileName(stage))||IsLink(stage)||IsLink(root)||!Same(Path.GetDirectoryName(Application.ExecutablePath),stage))throw new IOException("Invalid local updater staging folder.");
                int parent=int.Parse(args[3],CultureInfo.InvariantCulture);if(parent<=0)throw new IOException("Invalid parent process.");
                var m=Check(stage);string payload=Path.Combine(stage,m.FileName);m.VerifyFile(payload);
                try{using(var p=Process.GetProcessById(parent)){if(!p.HasExited&&!Same(p.MainModule.FileName,target))throw new IOException("Updater parent does not match the running app.");if(!p.HasExited&&!p.WaitForExit(30000))throw new IOException("SenseIQ did not exit; no update installed.");}}catch(ArgumentException){}
                using(var mutex=new Mutex(false,SingleInstance.Name)){
                    if(!SingleInstance.Take(mutex,30000))throw new IOException("Another SenseIQ window is running; no update installed.");
                    try{ReplaceVerified(target,payload,m);}finally{mutex.ReleaseMutex();}
                }
                Log("Installed signed SenseIQ "+m.Version.ToString(3)+" in place");
                using(var restarted=Process.Start(new ProcessStartInfo{FileName=target,UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(target)})){if(restarted==null)throw new IOException("Update installed. Reopen your existing SenseIQ executable.");}
                // New instance clears this stage after this helper exits.
                return 0;
            }catch(Exception ex){
                Log("Update failed: "+ex.Message);
                MessageBox.Show("Update could not finish: "+ex.Message+"\nReopen the existing SenseIQ application from its original folder. If replacement failed, the rollback file is preserved.","SenseIQ updater",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;
            }
        }
        static void Log(string text){try{Directory.CreateDirectory(AppData);File.AppendAllText(Path.Combine(AppData,"update-log.txt"),DateTime.Now.ToString("s")+" "+text+Environment.NewLine);}catch{}}
    }
}
