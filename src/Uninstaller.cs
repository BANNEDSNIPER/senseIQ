using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace SenseIQ {
    // Portable uninstall: only the selected executable, the application's
    // recognized adjacent dependencies, and its dedicated LocalAppData folder.
    // Never uninstall the system's AI runtime or recursively remove the install
    // directory (it could be Downloads, Desktop, or a shared folder).
    static class Uninstaller {
        internal const string HelperName="SenseIQ.UninstallHelper.exe";
        const string StagePrefix="SenseIQ-uninstall-";
        static readonly Regex Tag=new Regex(@"^[0-9a-f]{32}$",RegexOptions.CultureInvariant);
        static readonly Regex RuntimeName=new Regex(@"^ollama-[0-9]+\.[0-9]+\.[0-9]+$",RegexOptions.CultureInvariant);
        static readonly Regex ArchiveName=new Regex(@"^ollama-download-[0-9a-f]{32}\.zip$",RegexOptions.CultureInvariant);
        static readonly Regex ExtractName=new Regex(@"^ollama-extract-[0-9a-f]{32}$",RegexOptions.CultureInvariant);
        static readonly Regex ReceiptTemp=new Regex(@"^local-model-status\.json\.[0-9a-f]{32}\.tmp$",RegexOptions.CultureInvariant);
        static readonly string[] DependencyFiles={"live-settings.json","ai-settings.json","cloud-key.dpapi","local-model-status.json","storage-settings.json"};
        internal static string AppData{get{string p=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);if(string.IsNullOrEmpty(p)||!Path.IsPathRooted(p))throw new IOException("SenseIQ app data path is unavailable.");return Path.Combine(p,"SenseIQ");}}
        static string Full(string p){return Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
        static bool Same(string a,string b){return string.Equals(Full(a),Full(b),StringComparison.OrdinalIgnoreCase);}
        static bool Inside(string p,string root){return Full(p).StartsWith(Full(root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);}
        static bool Link(string p){return (File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0;}
        // Verify every existing ancestor, including the selected install parent.
        // A junction or symlink is not traversed, even if it points inside.
        static bool SafeChain(string path){
            string p=Path.GetFullPath(path);
            while(!string.IsNullOrEmpty(p)){
                if((File.Exists(p)||Directory.Exists(p))&&Link(p))return false;
                string parent=Path.GetDirectoryName(p.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar));
                if(string.IsNullOrEmpty(parent)||String.Equals(parent,p,StringComparison.OrdinalIgnoreCase))break;
                p=parent;
            }
            return true;
        }
        static bool AppFile(string path){
            try{return File.Exists(path)&&SafeChain(path)&&string.Equals(AssemblyName.GetAssemblyName(path).Name,"SenseIQ",StringComparison.OrdinalIgnoreCase);}
            catch{return false;}
        }
        static void ValidateTarget(string target){
            if(!Path.IsPathRooted(target)||!string.Equals(Path.GetExtension(target),".exe",StringComparison.OrdinalIgnoreCase)||!AppFile(target))throw new IOException("The selected file is not a regular SenseIQ executable. No uninstall performed.");
            if(AssemblyName.GetAssemblyName(target).Version!=Updater.Current)throw new IOException("The selected SenseIQ version changed. Reopen the app before uninstalling.");
        }
        static string Hash(string path){using(var s=File.OpenRead(path))using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(s));}
        static string Quote(string p){return "\""+p.Replace("\"","\\\"")+"\"";}
        static string EventName(string id){return @"Local\SenseIQ.Uninstall.Ready."+id;}
        static string StagePath(string id){return Path.Combine(Path.GetTempPath(),StagePrefix+id);}
        internal static void Begin(string target,bool recordings){
            target=Full(target);ValidateTarget(target);
            if(!Same(target,Application.ExecutablePath))throw new IOException("Only this running SenseIQ installation can be removed.");
            string id=Guid.NewGuid().ToString("N"),stage=StagePath(id),helper=Path.Combine(stage,HelperName);
            if(!SafeChain(Path.GetTempPath())||Directory.Exists(stage)||File.Exists(stage))throw new IOException("The uninstall staging location is unsafe.");
            Directory.CreateDirectory(stage);
            Process p=null;
            try{
                File.Copy(target,helper,false);
                using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,EventName(id))){
                    var start=new ProcessStartInfo{FileName=helper,Arguments="--uninstall-helper "+Quote(target)+" "+Process.GetCurrentProcess().Id+" "+id+" "+(recordings?"1":"0"),WorkingDirectory=stage,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
                    p=Process.Start(start);if(p==null)throw new IOException("Could not start the temporary uninstall helper.");
                    if(!ready.WaitOne(10000))throw new IOException("The uninstall helper could not verify this running app. Nothing was removed.");
                }
            }catch{
                if(p!=null)try{if(!p.HasExited)p.Kill();p.WaitForExit(3000);}catch{}
                try{if(File.Exists(helper)&&SafeChain(helper))File.Delete(helper);if(Directory.Exists(stage)&&SafeChain(stage)&&Directory.GetFileSystemEntries(stage).Length==0)Directory.Delete(stage,false);}catch{}
                throw;
            }finally{if(p!=null)p.Dispose();}
        }
        sealed class Removal {
            internal readonly List<string> Errors=new List<string>(), Kept=new List<string>();
            internal int Deleted;
            void Keep(string p){Kept.Add(p);}
            bool Guard(string p,string root){
                if((!Same(p,root)&&!Inside(p,root))||!SafeChain(p)){Keep(p+" (link or out-of-scope path)");return false;}return true;
            }
            internal void FileOnly(string p,string root){
                try{
                    if(!File.Exists(p)&&!Directory.Exists(p))return;
                    if(!Guard(p,root))return;
                    if(Directory.Exists(p)){Keep(p+" (unexpected directory)");return;}
                    if((File.GetAttributes(p)&FileAttributes.ReadOnly)!=0)File.SetAttributes(p,File.GetAttributes(p)&~FileAttributes.ReadOnly);
                    File.Delete(p);Deleted++;
                }catch(Exception ex){Errors.Add(p+" — "+ex.Message);}
            }
            internal void EmptyDirectory(string p,string root){
                try{if(Directory.Exists(p)&&Guard(p,root)&&Directory.GetFileSystemEntries(p).Length==0){Directory.Delete(p,false);Deleted++;}}
                catch(Exception ex){Errors.Add(p+" — "+ex.Message);}
            }
            internal void Tree(string p,string root){
                try{
                    if(!File.Exists(p)&&!Directory.Exists(p))return;
                    if(!Guard(p,root))return;
                    if(File.Exists(p)){FileOnly(p,root);return;}
                    foreach(string item in Directory.GetFileSystemEntries(p)){
                        if(!Guard(item,root))continue;
                        if(Directory.Exists(item))Tree(item,root);else FileOnly(item,root);
                    }
                    EmptyDirectory(p,root);
                }catch(Exception ex){Errors.Add(p+" — "+ex.Message);}
            }
            internal bool RegularFile(string p){try{return File.Exists(p)&&SafeChain(p);}catch{return false;}}
            internal bool RegularDirectory(string p){try{return Directory.Exists(p)&&SafeChain(p);}catch{return false;}}
            bool PrivateHome(string root){
                string marker=Path.Combine(root,"local-home",".ollama","server.json");
                try{return RegularFile(marker)&&new FileInfo(marker).Length<=256&&File.ReadAllText(marker).Trim()=="{\"disable_ollama_cloud\":true}";}catch{return false;}
            }
            internal void Dependencies(string install){
                string root=Path.Combine(install,"dependencies");
                try{
                    if(!Directory.Exists(root))return;if(!Guard(root,root))return;
                    int priorErrors=Errors.Count;
                    string state=Path.Combine(root,"senseiq-uninstall-state.txt");
                    string[] entries=Directory.GetFileSystemEntries(root);
                    var runtimes=new HashSet<string>(StringComparer.Ordinal);
                    foreach(string path in entries)if(RuntimeName.IsMatch(Path.GetFileName(path))&&RegularDirectory(path)&&RegularFile(Path.Combine(path,"ollama.exe")))runtimes.Add(Path.GetFileName(path));
                    bool home=PrivateHome(root);
                    bool modelOwner=runtimes.Count>0||home||RegularFile(Path.Combine(root,"local-model-status.json"));
                    bool ownState=false;
                    // Preserve positively identified ownership for a retry if,
                    // for example, a model blob is locked during cleanup.
                    if(RegularFile(state)&&new FileInfo(state).Length<=8192){
                        string[] old=File.ReadAllLines(state);
                        if(old.Length>=3&&old[0]=="SenseIQ-Uninstall-1"&&(old[1]=="model:0"||old[1]=="model:1")&&(old[2]=="home:0"||old[2]=="home:1")){
                            ownState=true;for(int i=3;i<old.Length;i++)if(!RuntimeName.IsMatch(old[i]))ownState=false;
                            if(ownState){modelOwner|=old[1]=="model:1";home|=old[2]=="home:1";for(int i=3;i<old.Length;i++)runtimes.Add(old[i]);}
                        }
                    }
                    if(modelOwner||home||runtimes.Count>0){
                        if((File.Exists(state)||Directory.Exists(state))&&!ownState){Errors.Add(state+" — Cannot safely reserve uninstall retry state.");return;}
                        var saved=new List<string>{"SenseIQ-Uninstall-1",modelOwner?"model:1":"model:0",home?"home:1":"home:0"};saved.AddRange(runtimes);
                        if(!Guard(state,root))return;
                        File.WriteAllLines(state,saved.ToArray());ownState=true;
                    }
                    foreach(string path in entries){
                        string name=Path.GetFileName(path);
                        if(name=="senseiq-uninstall-state.txt"&&ownState)continue;
                        if(Array.IndexOf(DependencyFiles,name)>=0||ArchiveName.IsMatch(name)||ReceiptTemp.IsMatch(name)){FileOnly(path,root);continue;}
                        if(ExtractName.IsMatch(name)&&Directory.Exists(path)){Tree(path,root);continue;}
                        if(runtimes.Contains(name)&&RegularDirectory(path)){Tree(path,root);continue;}
                        if(name=="models"&&modelOwner&&RegularDirectory(path)){
                            // Only standard Ollama model-store subdirectories;
                            // arbitrary neighboring files are not app data.
                            foreach(string known in new[]{"blobs","manifests"})if(Directory.Exists(Path.Combine(path,known)))Tree(Path.Combine(path,known),root);
                            EmptyDirectory(path,root);if(Directory.Exists(path))Keep(path+" (unrecognized model-store entries)");continue;
                        }
                        if((name=="local-home"||name=="temp")&&home&&RegularDirectory(path)){Tree(path,root);continue;}
                        if(name=="README.txt"&&RegularFile(path)&&new FileInfo(path).Length<4096&&File.ReadAllText(path).StartsWith("Runtime dependencies must remain beside the shipped SenseIQ.exe.",StringComparison.Ordinal)){FileOnly(path,root);continue;}
                        Keep(path+" (unrecognized or not positively app-owned)");
                    }
                    if(ownState&&Errors.Count==priorErrors)FileOnly(state,root);
                    EmptyDirectory(root,root);
                }catch(Exception ex){Errors.Add(root+" — "+ex.Message);}
            }
            internal void Data(string root,bool recordings){
                try{
                    if(!Directory.Exists(root))return;
                    if(!string.Equals(Path.GetFileName(Full(root)),"SenseIQ",StringComparison.OrdinalIgnoreCase)||!Guard(root,root)){Keep(root);return;}
                    foreach(string child in Directory.GetFileSystemEntries(root)){
                        if(!recordings&&string.Equals(Path.GetFileName(child),"Recordings",StringComparison.OrdinalIgnoreCase)){Keep(child+" (recordings retained)");continue;}
                        Tree(child,root);
                    }
                    EmptyDirectory(root,root);
                }catch(Exception ex){Errors.Add(root+" — "+ex.Message);}
            }
            internal void OtherAppFiles(string target){
                string parent=Path.GetDirectoryName(target),name=Path.GetFileName(target);
                try{
                    foreach(string p in Directory.EnumerateFiles(parent)){
                        string n=Path.GetFileName(p);
                        string backup=name+".previous-",temp=name+".update-";
                        bool candidate=n.StartsWith(backup,StringComparison.OrdinalIgnoreCase)&&Tag.IsMatch(n.Substring(backup.Length));
                        if(n.StartsWith(temp,StringComparison.OrdinalIgnoreCase)&&n.EndsWith(".tmp",StringComparison.OrdinalIgnoreCase))candidate|=Tag.IsMatch(n.Substring(temp.Length,n.Length-temp.Length-4));
                        if(candidate&&AppFile(p))FileOnly(p,parent);
                    }
                }catch(Exception ex){Errors.Add(parent+" — "+ex.Message);}
            }
        }
        // Isolated QA can call this with a copied executable and a fixture data
        // directory. Production calls it only after parent-exit verification.
        internal static bool RemoveOwned(string target,string appData,bool recordings,out List<string> errors,out List<string> kept){
            ValidateTarget(target);
            var removal=new Removal();string parent=Path.GetDirectoryName(Full(target));
            removal.Dependencies(parent);removal.Data(appData,recordings);removal.OtherAppFiles(target);
            // Keep the executable available for retry if any known app files
            // were locked or removal failed. Intentional exclusions are not errors.
            if(removal.Errors.Count==0)removal.FileOnly(target,parent);
            errors=removal.Errors;kept=removal.Kept;
            return !File.Exists(target)&&errors.Count==0;
        }
        static string Summary(List<string> items){
            var b=new StringBuilder();for(int i=0;i<Math.Min(4,items.Count);i++)b.AppendLine(items[i]);if(items.Count>4)b.AppendLine("... and "+(items.Count-4)+" more.");return b.ToString();
        }
        public static int Apply(string[] args){
            string stage=null,helper=null;bool validated=false;
            try{
                if(args.Length!=5||!Tag.IsMatch(args[3])||(args[4]!="0"&&args[4]!="1"))throw new IOException("Invalid uninstall request.");
                string target=Full(args[1]),id=args[3];int pid;
                if(!int.TryParse(args[2],out pid)||pid<=0)throw new IOException("Invalid uninstall parent.");
                stage=StagePath(id);helper=Path.Combine(stage,HelperName);
                if(!Same(helper,Application.ExecutablePath)||!SafeChain(helper)||!AppFile(helper))throw new IOException("Uninstall helper location is invalid.");
                ValidateTarget(target);string expected=Hash(helper);if(Hash(target)!=expected)throw new IOException("The executable does not match the uninstall helper.");
                using(var parent=Process.GetProcessById(pid)){
                    if(parent.HasExited||!Same(parent.MainModule.FileName,target))throw new IOException("Uninstall parent is not the selected running app.");
                    using(var ready=EventWaitHandle.OpenExisting(EventName(id)))ready.Set();
                    validated=true;
                    if(!parent.WaitForExit(30000))throw new IOException("SenseIQ did not close. No files were removed.");
                }
                using(var mutex=new Mutex(false,SingleInstance.Name)){
                    if(!SingleInstance.Take(mutex,10000))throw new IOException("Another SenseIQ session is active. Close it before uninstalling.");
                    try{
                        ValidateTarget(target);if(Hash(target)!=expected)throw new IOException("The executable changed before uninstalling.");
                        List<string> failures,retained;bool removed=RemoveOwned(target,AppData,args[4]=="1",out failures,out retained);
                        if(!removed){MessageBox.Show("Some app files could not be removed. The SenseIQ executable is retained for retry.\n\n"+Summary(failures),"SenseIQ uninstall",MessageBoxButtons.OK,MessageBoxIcon.Warning);return 1;}
                        if(retained.Count>0)MessageBox.Show("SenseIQ was removed. These unrelated, linked or explicitly retained files were left in place:\n\n"+Summary(retained),"SenseIQ uninstall",MessageBoxButtons.OK,MessageBoxIcon.Information);
                        else MessageBox.Show("SenseIQ and its local AI, settings and selected app data were removed.","SenseIQ uninstall",MessageBoxButtons.OK,MessageBoxIcon.Information);
                        return 0;
                    }finally{mutex.ReleaseMutex();}
                }
            }catch(Exception ex){MessageBox.Show("Uninstall could not finish: "+ex.Message,"SenseIQ uninstall",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
            finally{if(validated&&stage!=null&&helper!=null)ScheduleHelperRemoval(stage,helper);}
        }
        // The helper's own image is locked until exit. A standard Windows
        // PowerShell process waits only for our helper and then deletes its one
        // exact staged executable and empty exact directory. No recursive shell
        // deletion, scripts on disk, or admin privileges.
        static void ScheduleHelperRemoval(string stage,string helper){
            try{
                if(!SafeChain(stage)||!SafeChain(helper)||!Same(Path.GetDirectoryName(helper),stage)||!Same(helper,Application.ExecutablePath))return;
                string s=Convert.ToBase64String(Encoding.UTF8.GetBytes(stage)),h=Convert.ToBase64String(Encoding.UTF8.GetBytes(helper));string expected;using(var f=File.OpenRead(helper))using(var sha=SHA256.Create())expected=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
                string ps="$stage=[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('"+s+"'));"+
                    "$helper=[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('"+h+"'));"+
                    "$p=Get-Process -Id "+Process.GetCurrentProcess().Id+" -ErrorAction SilentlyContinue;if($p){$p.WaitForExit(20000)|Out-Null};"+
                    "if([IO.Path]::GetFileName($helper) -ne 'SenseIQ.UninstallHelper.exe' -or [IO.Path]::GetDirectoryName($helper) -ne $stage -or [IO.Path]::GetFileName($stage) -notmatch '^SenseIQ-uninstall-[0-9a-f]{32}$'){exit};"+
                    "for($i=0;$i -lt 20;$i++){if(!(Test-Path -LiteralPath $stage)){exit};"+
                    "$q=$stage;while($q){$item=Get-Item -LiteralPath $q -Force -ErrorAction SilentlyContinue;if($item -and (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0)){exit};$next=[IO.Path]::GetDirectoryName($q.TrimEnd([IO.Path]::DirectorySeparatorChar));if(!$next -or $next -eq $q){break};$q=$next};"+
                    "if(((Get-Item -LiteralPath $stage -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){exit};"+
                    "if(Test-Path -LiteralPath $helper){if(((Get-Item -LiteralPath $helper -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){exit};if((Get-FileHash -LiteralPath $helper -Algorithm SHA256 -ErrorAction SilentlyContinue).Hash -ne '"+expected+"'){exit};Remove-Item -LiteralPath $helper -Force -ErrorAction SilentlyContinue};"+
                    "if(!(Test-Path -LiteralPath $helper)){if(@(Get-ChildItem -LiteralPath $stage -Force).Count -eq 0){Remove-Item -LiteralPath $stage -Force -ErrorAction SilentlyContinue};exit};Start-Sleep -Milliseconds 250}";
                string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"WindowsPowerShell","v1.0","powershell.exe");
                using(var p=Process.Start(new ProcessStartInfo{FileName=exe,Arguments="-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(ps)),UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden})){}
            }catch{/* Temporary helper can be removed manually if the OS blocks cleanup. */}
        }
    }
}
