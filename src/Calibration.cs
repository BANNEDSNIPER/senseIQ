using System;
using System.Globalization;

namespace SenseIQ {
    static class Calibration {
        // Conventional default hip-fire raw mouse scales. These are community measurements,
        // not game API guarantees; custom multipliers, ADS, or patches can change the result.
        public static bool IsPercent(string game) { return game=="Minecraft Java"||game=="Fortnite"; }
        public static double DegreesPerCount(string game,double sensitivity) {
            if(sensitivity<0||double.IsNaN(sensitivity)||double.IsInfinity(sensitivity))return 0;
            switch(game) {
                case "Minecraft Java": return sensitivity<=200?1.2*Math.Pow(.6*sensitivity/200.0+.2,3):0;
                case "Warzone": return .0066*sensitivity;
                case "Counter-Strike 2": return .022*sensitivity;
                case "Valorant": return .07*sensitivity;
                case "Fortnite": return sensitivity<=100?.005555*sensitivity:0;
                case "Apex Legends": return .022*sensitivity;
                case "Overwatch 2": return .0066*sensitivity;
                default:return 0;
            }
        }
        public static double Distance(string game,double dpi,double sensitivity){double d=DegreesPerCount(game,sensitivity);return d>0&&dpi>0?914.4/(dpi*d):0;}
        public static double Suggested(string game,double sensitivity,double gain){
            double angular=DegreesPerCount(game,sensitivity);if(angular<=0||gain<=0)return double.NaN;
            if(game=="Minecraft Java")return Math.Max(0,Math.Min(200,(Math.Pow(angular*gain/1.2,1.0/3)-.2)/.6*200));
            if(game=="Fortnite")return Math.Min(100,sensitivity*gain);
            return sensitivity*gain;
        }
        public static string Display(string game,double sensitivity,double gain,bool automatic){
            if(!automatic&&game=="Minecraft Java")return "legacy recording; re-record with your in-game percentage";
            double suggestion=Suggested(game,sensitivity,gain);if(double.IsNaN(suggestion))return (gain*100).ToString("0",CultureInfo.InvariantCulture)+"% of current angular gain (no numeric profile)";
            string format=game=="Minecraft Java"?"0":game=="Fortnite"?"0.0":"0.###";
            return suggestion.ToString(format,CultureInfo.InvariantCulture)+(IsPercent(game)?"%":"");
        }
        public static decimal DefaultSensitivity(string game){switch(game){case "Minecraft Java":return 50;case "Valorant":return .35m;case "Counter-Strike 2":return 1.5m;case "Fortnite":return 8;case "Apex Legends":return 1.5m;case "Overwatch 2":return 5;default:return 5.5m;}}
        public static decimal DefaultFov(string game){return game=="Valorant"?103:game=="Counter-Strike 2"?100:game=="Fortnite"?80:100;}
    }
}
