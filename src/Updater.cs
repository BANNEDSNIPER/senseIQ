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

[assembly: AssemblyVersion("0.5.4.0")]
[assembly: AssemblyFileVersion("0.5.4.0")]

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
    static class Updater {
        public static readonly Version Current=Assembly.GetExecutingAssembly().GetName().Version;
        public const long MaxPackage=50L*1024*1024;
        public static string DefaultFeed{get{return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath),"..","SenseIQ-update-feed"));}}
        public const string PublicKey="<RSAKeyValue><Modulus>x8HAmMGvTLegEdWMgeCG7rLHTa/aVHxERxiiXdKCtZWaP0/qQBkHl5cUmhXUQ8rHpg5UgOdPJEM8hTsUXTspujsqmYosKLBtrYfC90PuqLaBXHuiGRSjc/aFHrdmHNDHzFjjYlBtswsI1rcKhC6ybKx+coUKWcH+ZaAEKZlcI49QMhvsA+n8+k7X4J9iHiEf8FCfz0JIiqtrZhDlh8sZ1kzPrfPjyYqyPgwjeSUkyDTh/QcJQQouNydFROngOOQLfTCaIzlgp2xvQJ9TBlu0xU2DNfvfUcWufBr2gg0xNvZrQ6MzFNLkZemHVPkCQwBKHgiRRvscCvLEm+DXMcz8W08d935bpAHtQkWTDf26Pyu9c+OTuNBnKYy1q/CEZiFfGY63q+uu8dM+zGenPtoVNAxmRbRYV40OMdEWP3C1FzVgXg+ZoOxGPRTwHcMCpmx3FoAwh1F3Ki2AxqLTDzEeMItZh7OuYNYEXaaOrEttol3wxCeKtz4QnmO0TfLL/BsR</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
        static string AppData {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SenseIQ");}}
        static string SourceFile{get{return Path.Combine(AppData,"update-source.txt");}}
        static string StageRoot{get{return Path.Combine(AppData,"Updater");}}
        public static string GetFeed(){try{if(File.Exists(SourceFile)){var s=File.ReadAllText(SourceFile).Trim();if(s.Length>0&&s.Length<2048)return s;}}catch{}return DefaultFeed;}
        public static string ValidateFeed(string s){s=(s??"").Trim();if(s.Length==0||s.Length>2048)throw new IOException("Enter an update folder or HTTPS feed URL.");if(s.IndexOf("://",StringComparison.Ordinal)>=0){Uri u;if(!Uri.TryCreate(s,UriKind.Absolute,out u)||u.Scheme!="https"||u.UserInfo!=""||u.Query!=""||u.Fragment!="")throw new IOException("Only HTTPS feeds without credentials, query strings or fragments are supported.");return u.AbsoluteUri.TrimEnd('/')+"/";}if(!Path.IsPathRooted(s))throw new IOException("Use an absolute folder path.");return Path.GetFullPath(s);}
        public static void SaveFeed(string s){s=ValidateFeed(s);Directory.CreateDirectory(AppData);File.WriteAllText(SourceFile,s,Encoding.UTF8);}
        static bool IsRemote(string s){return s.StartsWith("https://",StringComparison.OrdinalIgnoreCase);}
        static void Fetch(string source,string name,Stream destination,long max){source=ValidateFeed(source);if(IsRemote(source)){var uri=new Uri(new Uri(source),name);var req=(HttpWebRequest)WebRequest.Create(uri);req.AllowAutoRedirect=false;req.Timeout=10000;req.ReadWriteTimeout=10000;req.UserAgent="SenseIQ-Updater/"+Current.ToString(3);ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;using(var res=(HttpWebResponse)req.GetResponse()){if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>max)throw new IOException("Update server returned invalid data.");using(var input=res.GetResponseStream())CopyBounded(input,destination,max);}}else{using(var input=File.OpenRead(Path.Combine(source,name))){if(input.Length>max)throw new IOException("Update file exceeds its allowed size.");CopyBounded(input,destination,max);}}}
        static void CopyBounded(Stream input,Stream output,long max){byte[] b=new byte[32768];long n=0;int k;while((k=input.Read(b,0,b.Length))>0){n+=k;if(n>max)throw new IOException("Update transfer exceeds its allowed size.");output.Write(b,0,k);}}
        public static ReleaseManifest Check(string source){using(var mem=new MemoryStream()){Fetch(source,"manifest.txt",mem,8192);return ReleaseManifest.Parse(Encoding.UTF8.GetString(mem.ToArray()).TrimStart('\ufeff'));}}
        public static string Stage(string source,ReleaseManifest m){if(m.Version<=Current)throw new IOException("The available release is not newer.");m.VerifySignature();Directory.CreateDirectory(StageRoot);string stage=Path.Combine(StageRoot,"stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);string payload=Path.Combine(stage,m.FileName);using(var outFile=new FileStream(payload,FileMode.CreateNew,FileAccess.Write,FileShare.None))Fetch(source,m.FileName,outFile,m.Size);m.VerifyFile(payload);File.WriteAllText(Path.Combine(stage,"manifest.txt"),m.Text(),new UTF8Encoding(false));return stage;}
        public static void BeginInstall(string stage,string target){string helper=Path.Combine(stage,"SenseIQ.UpdateHelper.exe");File.Copy(target,helper,false);var p=new ProcessStartInfo{FileName=helper,Arguments="--apply-update "+Quote(target)+" "+Quote(stage)+" "+Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture),UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};Process.Start(p);}
        static string Quote(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
        static string Normalize(string path){return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
        static void CheckTarget(string target){if(!Path.GetFileName(target).Equals("SenseIQ.exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(target))throw new IOException("The installed app must be named SenseIQ.exe.");}
        public static void ReplaceVerified(string target,string payload,ReleaseManifest m){CheckTarget(target);m.VerifyFile(payload);Version existing=AssemblyName.GetAssemblyName(target).Version;if(m.Version<=existing)throw new IOException("Cannot install a release older than or equal to the installed version.");string dir=Path.GetDirectoryName(target),tag=Guid.NewGuid().ToString("N");string tmp=Path.Combine(dir,"SenseIQ.exe.update-"+tag+".tmp"),backup=Path.Combine(dir,"SenseIQ.exe.previous-"+tag);bool swapped=false;try{File.Copy(payload,tmp,false);m.VerifyFile(tmp);File.Replace(tmp,target,backup,true);swapped=true;m.VerifyFile(target);}catch{if(swapped&&File.Exists(backup))File.Replace(backup,target,null,true);throw;}finally{if(File.Exists(tmp))File.Delete(tmp);}}
        public static int Apply(string[] args){string target=null;try{if(args.Length!=4)throw new IOException("Invalid updater request.");target=Normalize(args[1]);CheckTarget(target);string stage=Normalize(args[2]);string root=Normalize(StageRoot)+Path.DirectorySeparatorChar;if(!stage.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(stage).StartsWith("stage-",StringComparison.Ordinal)||!Normalize(Path.GetDirectoryName(Application.ExecutablePath)).Equals(stage,StringComparison.OrdinalIgnoreCase))throw new IOException("Invalid local updater staging folder.");int parent=int.Parse(args[3],CultureInfo.InvariantCulture);if(parent<=0)throw new IOException("Invalid parent process.");var m=Check(stage);string payload=Path.Combine(stage,m.FileName);m.VerifyFile(payload);try{using(var p=Process.GetProcessById(parent)){if(!p.HasExited&&!Normalize(p.MainModule.FileName).Equals(target,StringComparison.OrdinalIgnoreCase))throw new IOException("Updater parent does not match the installed app.");if(!p.HasExited&&!p.WaitForExit(30000))throw new IOException("SenseIQ did not exit; no update installed.");}}catch(ArgumentException){}using(var mutex=new Mutex(false,SingleInstance.Name)){if(!SingleInstance.Take(mutex,30000))throw new IOException("Another SenseIQ window is running; no update installed.");try{ReplaceVerified(target,payload,m);}finally{mutex.ReleaseMutex();}}Log("Installed signed SenseIQ "+m.Version.ToString(3));Process.Start(new ProcessStartInfo{FileName=target,UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(target)});return 0;}catch(Exception ex){Log("Update failed: "+ex.Message);MessageBox.Show("Update failed: "+ex.Message+"\nYour existing app was not intentionally removed. An earlier version may also be in its installation folder.","SenseIQ updater",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}}
        static void Log(string text){try{Directory.CreateDirectory(AppData);File.AppendAllText(Path.Combine(AppData,"update-log.txt"),DateTime.Now.ToString("s")+" "+text+Environment.NewLine);}catch{}}
    }
}
