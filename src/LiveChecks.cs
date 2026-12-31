using System;
namespace SenseIQ {
    static class LiveChecks {
        // Synthetic parser/math test only; never part of gameplay inference.
        static VisionObservation Fixture(string outcome,string confidence,double target){
            string raw="{\"status\":\"opponent\",\"confidence\":\"high\",\"usable_flick\":true,\"target_x\":"+target.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"target_y\":500,\"reticle_x\":500,\"reticle_y\":500,\"evidence\":\"synthetic test fixture\",\"outcome\":\""+outcome+"\",\"outcome_confidence\":\""+confidence+"\",\"outcome_evidence\":\"synthetic test fixture\"}";
            return VisionAI.Parse(raw);
        }
        static LiveMoment Moment(int fight){return new LiveMoment{Fight=fight,MoveDeg=10,Consistency=1,Pre=new LiveFrame{T=20},Post=new LiveFrame{T=180}};}
        public static int Run(){
            try{
                // Simulated button-state transitions verify only the input bookkeeping.
                var fire=new FireTracker();
                if(fire.Poll(false,0)||!fire.Poll(true,20)||fire.Raw(true,25)||!fire.Held||fire.Raw(false,30)||fire.Held)return 11;
                if(fire.Poll(false,310)||!fire.Poll(true,330)||fire.Poll(true,350)||fire.Poll(false,370)||fire.Held)return 12;
                fire.Reset();if(fire.Poll(true,500)||!fire.Held||fire.Poll(false,520)||!fire.Poll(true,540))return 13;
                fire.Reset();if(!fire.Raw(true,600)||fire.Poll(false,620)||!fire.Held||fire.Raw(false,650)||fire.Held)return 14;
                var a=new SessionAccumulator();for(int i=0;i<4;i++)a.Add(Moment(i),Fixture("miss","high",550),90);
                if(a.Result().Enough)return 1;
                a.Add(Moment(4),Fixture("hit","high",500),90);var r=a.Result();
                if(!r.Enough||r.Gain<=1||r.Misses!=4||r.Hits!=1||r.Fights!=5||r.Gain>1.08)return 2;
                var b=new SessionAccumulator();for(int i=0;i<5;i++)b.Add(Moment(1),Fixture("miss","high",450),90);
                r=b.Result();if(r.Gain>=1||r.Gain<.92||r.Fights!=1||r.Over!=5)return 3;
                var c=new SessionAccumulator();c.Add(Moment(0),Fixture("miss","low",550),90);c.Add(Moment(0),Fixture("unknown","high",550),90);
                var noPost=Moment(1);noPost.Post=null;c.Add(noPost,Fixture("hit","high",500),90);
                r=c.Result();if(r.Unknown!=3||r.Hits+r.Misses!=0||r.Enough)return 4;
                var mixed=new SessionAccumulator();for(int i=0;i<6;i++)mixed.Add(Moment(i),Fixture("miss","high",i%2==0?550:450),90);
                if(mixed.Result().Gain!=1)return 5;
                bool invalid=false;try{VisionAI.Parse("{}");}catch{invalid=true;}if(!invalid)return 6;
                bool remote=false;try{VisionAI.Request("https://example.invalid",null,null,100);}catch(System.IO.IOException){remote=true;}if(!remote)return 9;
                if(Updater.GetFeed()!="https://raw.githubusercontent.com/BANNEDSNIPER/senseIQ/main/updates/")return 7;
                if(!UninstallChecks.Run())return 10;
                return 0;
            }catch{return 8;}
        }
    }
}
