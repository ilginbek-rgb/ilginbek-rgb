using System;
using System.Linq;

namespace Tunek
{
    // Per-session observation only. No scene images, save data or shared
    // habitat messages. Neither sensory processing nor the motor reads this.
    internal sealed class NestObservation
    {
        internal DateTime Image,Branch,Target,Release,Landing;
        bool pending;
        internal void Observe(SpatialFrame f){
            if(f==null||f.Eyes.Closure>=.97||f.Pixels[15]==0||f.At<Image)return;
            Image=f.At;
            if(f.Supports.Any(x=>x.Surface.Hollow))Branch=f.At;
        }
        internal void Begin(bool nest,DateTime now){
            pending=nest;
            if(nest)Target=now;
        }
        internal void Airborne(){
            if(!pending)return;
            Release=DateTime.UtcNow;
            pending=false;
        }
        internal void End(bool confirmed){
            if(confirmed)Landing=DateTime.UtcNow;
            pending=false;
        }
        static string Stamp(DateTime t){
            return t==DateTime.MinValue?"—":t.ToLocalTime().ToString("HH:mm:ss");
        }
        internal string Read(SpatialFrame f,RoomTravel room,DateTime now){
            string eye=f.Eyes.Closure>=.97?"gözler kapalı":f.Pixels[15]==0?"bu karede yok":
                f.Supports.Any(x=>x.Surface.Hollow)?"giriş dalı seçiliyor":"görüntüde, dal seçilemiyor";
            bool edge=room.Nest!=null&&room.Nest.Hollow&&room.Sights.Any(x=>x.Matches(room.Nest,now));
            return "Yuva   ·   "+eye+"    |    Ekran taramasında dal "+(edge?"var":"yok")+
                "\nBu oturumda son    ·    Görüntü "+Stamp(Image)+"    ·    Dal "+Stamp(Branch)+
                "    ·    Hedef "+Stamp(Target)+"    ·    Kalkış "+Stamp(Release)+"    ·    İniş "+Stamp(Landing);
        }
    }
}
