using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace SenseIQ {
    sealed class RecordingEntry {
        public string Folder, Game; public DateTime Recorded, Saved;
        public override string ToString(){return Game+"  |  "+Recorded.ToString("MMM d, h:mm tt",CultureInfo.CurrentCulture);}
    }
    static class RecordingLibrary {
        public static string Root{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SenseIQ","Recordings");}}
        public static List<RecordingEntry> List(string root){var result=new List<RecordingEntry>();if(!Directory.Exists(root))return result;
            foreach(string dir in Directory.GetDirectories(root)){try{string meta=Path.Combine(dir,"session.tsv");if(!File.Exists(meta)||!File.Exists(Path.Combine(dir,"frames.tsv"))||!File.Exists(Path.Combine(dir,"clicks.tsv"))||!File.Exists(Path.Combine(dir,"mouse.tsv")))continue;
                    string format,game;using(var reader=new StreamReader(meta)){format=reader.ReadLine();game=reader.ReadLine();}
                    if((format!="SenseIQ2"&&format!="SenseIQ3")||string.IsNullOrWhiteSpace(game))continue;
                    DateTime recorded;DateTime saved=File.GetLastWriteTime(meta);if(!DateTime.TryParseExact(Path.GetFileName(dir),"yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture,DateTimeStyles.None,out recorded))recorded=saved;
                    result.Add(new RecordingEntry{Folder=dir,Game=game,Recorded=recorded,Saved=saved});
                }catch(IOException){}catch(UnauthorizedAccessException){}}
            result.Sort((a,b)=>b.Saved.CompareTo(a.Saved));return result;
        }
        public static Recording RestoreLatest(List<RecordingEntry> entries){foreach(var item in entries){try{var recording=Recording.Load(item.Folder);if(recording.Frames.Count>0)return recording;}catch(Exception){/* A damaged session should never hide a different intact one. */}}return null;}
    }
}
