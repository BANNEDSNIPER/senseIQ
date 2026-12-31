using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace SenseIQ {
    static class UninstallChecks {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateSymbolicLink(string link,string target,uint flags);
        static void Write(string path,string text){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,text);}
        static void Require(bool ok,string check){if(!ok)throw new IOException(check);}
        static string Fixture(string root,string name,out string data,out string dep){
            string folder=Path.Combine(root,name,"app"),target=Path.Combine(folder,"SenseIQ.exe");
            Directory.CreateDirectory(folder);File.Copy(Application.ExecutablePath,target);
            data=Path.Combine(root,name,"SenseIQ");dep=Path.Combine(folder,"dependencies");
            Write(Path.Combine(dep,"ollama-0.40.18","ollama.exe"),"synthetic runtime marker");
            Write(Path.Combine(dep,"models","blobs","sha256-test"),"synthetic model");
            Write(Path.Combine(dep,"models","manifests","model"),"synthetic manifest");
            Write(Path.Combine(dep,"local-home",".ollama","server.json"),"{\"disable_ollama_cloud\":true}");
            Write(Path.Combine(dep,"temp","model-temp"),"synthetic temp");
            Write(Path.Combine(dep,"live-settings.json"),"{}");
            Write(Path.Combine(data,"Recordings","session.txt"),"synthetic recording fixture");
            Write(Path.Combine(data,"Updater","stage.txt"),"synthetic updater metadata");
            return target;
        }
        public static bool Run(){
            string root=Path.Combine(Path.GetTempPath(),"SenseIQ-uninstall-qa-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try{
                Console.WriteLine("QA: creating preserve fixture");string data,dep,target=Fixture(root,"preserve",out data,out dep),folder=Path.GetDirectoryName(target);
                Write(Path.Combine(folder,"keep.txt"),"unrelated");
                Write(Path.Combine(dep,"keep.txt"),"unrelated dependency");
                Write(Path.Combine(dep,"models","keep.txt"),"unrecognized model store entry");
                string outside=Path.Combine(root,"outside");Write(Path.Combine(outside,"safe.txt"),"do not delete");
                // Optional real reparse-point test; creating symlinks may be
                // unavailable without Developer Mode or the needed privilege.
                string link=Path.Combine(dep,"models","blobs","link");
                bool linked=false; // Device-specific symlink creation is tested separately from default fixtures.
                List<string> errors,kept;
                Console.WriteLine("QA: removing known files while preserving recordings");Require(Uninstaller.RemoveOwned(target,data,false,out errors,out kept),"preserve-mode uninstall failed");
                Require(!File.Exists(target)&&!File.Exists(Path.Combine(dep,"models","blobs","sha256-test"))&&!Directory.Exists(Path.Combine(dep,"ollama-0.40.18"))&&!File.Exists(Path.Combine(dep,"live-settings.json"))&&!Directory.Exists(Path.Combine(dep,"local-home"))&&!Directory.Exists(Path.Combine(dep,"temp")),"known dependencies retained");
                Require(File.Exists(Path.Combine(data,"Recordings","session.txt"))&&!Directory.Exists(Path.Combine(data,"Updater")),"recording selection not preserved");
                Require(File.Exists(Path.Combine(folder,"keep.txt"))&&File.Exists(Path.Combine(dep,"keep.txt"))&&File.Exists(Path.Combine(dep,"models","keep.txt"))&&File.Exists(Path.Combine(outside,"safe.txt")),"unrelated file was removed");
                if(linked)Require(Directory.Exists(link),"linked path should remain untouched");

                Console.WriteLine("QA: complete removal fixture");string data2,dep2,target2=Fixture(root,"full",out data2,out dep2);
                Require(Uninstaller.RemoveOwned(target2,data2,true,out errors,out kept),"full uninstall failed");
                Require(!File.Exists(target2)&&!Directory.Exists(dep2)&&!Directory.Exists(data2),"full uninstall left owned files");

                Console.WriteLine("QA: locked-file fixture");string data3,dep3,target3=Fixture(root,"retry",out data3,out dep3);
                string locked=Path.Combine(dep3,"models","blobs","sha256-test");
                using(var stream=File.Open(locked,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                    Require(!Uninstaller.RemoveOwned(target3,data3,true,out errors,out kept)&&File.Exists(target3)&&errors.Count>0,"locked-file failure did not retain app");
                    Require(File.Exists(Path.Combine(dep3,"senseiq-uninstall-state.txt")),"partial cleanup lost retry ownership");
                }
                Console.WriteLine("QA: unlocked retry");Require(Uninstaller.RemoveOwned(target3,data3,true,out errors,out kept)&&!File.Exists(target3)&&!Directory.Exists(dep3),"retry did not finish after file unlock");
                return true;
            }catch(Exception ex){Console.WriteLine("UNINSTALL QA FAILURE: "+ex.Message);return false;}
            finally{Console.WriteLine("QA: cleaning isolated fixtures");try{CleanFixture(root,root);}catch{}}
        }
        // Test fixtures only. Do not follow links created for the isolation test.
        static void CleanFixture(string p,string root){
            p=Path.GetFullPath(p);root=Path.GetFullPath(root);
            if(!p.Equals(root,StringComparison.OrdinalIgnoreCase)&&!p.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("Invalid fixture cleanup path");
            if(!Directory.Exists(p))return;
            if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0){Directory.Delete(p,false);return;}
            foreach(string child in Directory.GetFileSystemEntries(p)){
                if(Directory.Exists(child))CleanFixture(child,root);
                else File.Delete(child);
            }
            Directory.Delete(p,false);
        }
    }
}
