using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace SenseIQ {
    sealed class StoragePreferences {
        public int LimitGB=5;
        public bool AutoClear;
        public long LimitBytes{get{return LimitGB*1000000000L;}}
        static string PathName{get{return Path.Combine(PortableRuntime.Root,"storage-settings.json");}}
        public StoragePreferences Copy(){return new StoragePreferences{LimitGB=LimitGB,AutoClear=AutoClear};}
        public static StoragePreferences Load(){
            var s=new StoragePreferences();
            try{if(File.Exists(PathName)){var d=VisionAI.Dict(VisionAI.Json().DeserializeObject(File.ReadAllText(PathName)));int gb=VisionAI.Int(d,"limit_gb");if(gb>=1&&gb<=1000){s.LimitGB=gb;s.AutoClear=VisionAI.Bool(d,"auto_clear");}}}catch{}
            return s;
        }
        public void Save(){Directory.CreateDirectory(PortableRuntime.Root);File.WriteAllText(PathName,VisionAI.Json().Serialize(new{limit_gb=LimitGB,auto_clear=AutoClear}));}
    }

    // One capture owns its budget. Scan the library only once, then account for
    // new JPEGs and conservative index space incrementally. Never delete the
    // active folder, recovery checkpoints, unrecognized files, or linked paths.
    sealed class RecordingBudget {
        sealed class Entry {public string Folder;public DateTime Date;public long Bytes;public bool Completed;}
        readonly string root,current;readonly StoragePreferences settings;
        readonly List<Entry> older=new List<Entry>();
        long otherBytes;
        public int ClearedCount{get;private set;}
        public const long DiskReserve=512L*1024*1024;
        public long LimitBytes{get{return settings.LimitBytes;}}
        public RecordingBudget(string rootFolder,string currentFolder,StoragePreferences options){
            root=Normalize(rootFolder);current=Normalize(currentFolder);settings=options.Copy();
            if(!Inside(current,root)||!Same(Path.GetDirectoryName(current),root))throw new IOException("Recording folder is outside the local library.");
            if(IsLink(root)||IsLink(current))throw new IOException("Linked recording folders are not supported for storage management.");
            foreach(string dir in Directory.EnumerateDirectories(root)){
                if(Same(dir,current))continue;
                var e=Inspect(dir);if(e==null)continue;otherBytes=checked(otherBytes+e.Bytes);
                if(e.Completed)older.Add(e);
            }
            older.Sort((a,b)=>a.Date.CompareTo(b.Date));
        }
        static string Normalize(string path){return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
        static bool Same(string a,string b){return string.Equals(Normalize(a),Normalize(b),StringComparison.OrdinalIgnoreCase);}
        static bool Inside(string path,string parent){return Normalize(path).StartsWith(Normalize(parent)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);}
        static bool IsLink(string path){return (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;}
        static readonly Regex FramePattern=new Regex(@"^frame[0-9]{6,10}\.jpg$",RegexOptions.CultureInvariant);
        static readonly Regex TempPattern=new Regex(@"^(frames|clicks|mouse|session)\.tsv\.[0-9a-f]{32}\.tmp$|^ai-observations-v[12]\.json\.(tmp|backup)-[0-9a-f]{32}$",RegexOptions.CultureInvariant);
        static bool KnownFile(string name){
            return FramePattern.IsMatch(name)||TempPattern.IsMatch(name)||name=="session.tsv"||name=="frames.tsv"||name=="clicks.tsv"||name=="mouse.tsv"||name=="ai-observations-v1.json"||name=="ai-observations-v2.json"||name=="sensitivity-ai-report.txt";
        }
        Entry Inspect(string folder){
            string path=Normalize(folder);
            if(!Inside(path,root)||!Same(Path.GetDirectoryName(path),root)||Same(path,current)||IsLink(path))return null;
            DateTime date;bool named=DateTime.TryParseExact(Path.GetFileName(path),"yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture,DateTimeStyles.None,out date);
            var e=new Entry{Folder=path,Date=date};bool known=named;
            foreach(string file in Directory.EnumerateFileSystemEntries(path)){
                var attrs=File.GetAttributes(file);
                if((attrs&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0){known=false;continue;}
                e.Bytes=checked(e.Bytes+new FileInfo(file).Length);
                if(!KnownFile(Path.GetFileName(file)))known=false;
            }
            string meta=Path.Combine(path,"session.tsv");
            if(known&&File.Exists(meta)&&File.Exists(Path.Combine(path,"frames.tsv"))&&File.Exists(Path.Combine(path,"clicks.tsv"))&&File.Exists(Path.Combine(path,"mouse.tsv"))){
                // Session marker is written last. A recovery checkpoint is
                // deliberately protected, even if older than completed matches.
                using(var reader=new StreamReader(meta)){
                    string format=reader.ReadLine(),game=reader.ReadLine(),window=reader.ReadLine(),calibration=reader.ReadLine(),note=reader.ReadLine();
                    e.Completed=(format=="SenseIQ2"||format=="SenseIQ3")&&!string.IsNullOrWhiteSpace(game)&&window!=null&&calibration!=null&&calibration.Split('\t').Length==7&&!string.IsNullOrWhiteSpace(note)&&!note.StartsWith("Recovered recording checkpoint",StringComparison.Ordinal);
                }
            }
            return e;
        }
        public static long IndexReserve(int frames,int shots,int moves){
            // Worst-case decimal fields, CRLF, names and session header.
            return 8192L+96L*frames+64L*shots+128L*moves;
        }
        public long EstimateUsage(long mediaBytes,long indexReserve){return checked(otherBytes+mediaBytes+indexReserve);}
        public static string FormatSize(long bytes){return bytes>=1000000000L?(bytes/1000000000.0).ToString("0.00")+" GB":(bytes/1000000.0).ToString("0.0")+" MB";}
        public bool Allow(long mediaBytes,long indexReserve,out string reason){
            reason=null;
            while(EstimateUsage(mediaBytes,indexReserve)>settings.LimitBytes&&settings.AutoClear&&older.Count>0){
                var e=older[0];older.RemoveAt(0);
                try{
                    // Recheck ownership, flat known contents, and completion
                    // immediately before deleting. Never traverse reparse points.
                    if(!Directory.Exists(e.Folder)){otherBytes=Math.Max(0,otherBytes-e.Bytes);continue;}
                    var fresh=Inspect(e.Folder);
                    if(fresh==null||!fresh.Completed)continue;
                    otherBytes=checked(otherBytes-e.Bytes+fresh.Bytes);
                    foreach(string f in Directory.EnumerateFiles(fresh.Folder)){if(IsLink(f)||!KnownFile(Path.GetFileName(f)))throw new IOException("Recording contents changed during cleanup.");File.Delete(f);} Directory.Delete(fresh.Folder,false);
                    otherBytes=Math.Max(0,otherBytes-fresh.Bytes);ClearedCount++;
                }catch(Exception ex){reason="Could not auto-clear an older recording: "+ex.Message;return false;}
            }
            if(EstimateUsage(mediaBytes,indexReserve)>settings.LimitBytes){
                reason=settings.AutoClear?"Storage limit reached. No more eligible completed recordings can be cleared; current match preserved.":"Storage limit reached. Enable auto-clear or increase the storage limit to record longer.";
                return false;
            }
            return true;
        }
    }
}
