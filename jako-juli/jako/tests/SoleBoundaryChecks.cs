using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void SoleBoundaryChecks(){
            for(int foot=0;foot<2;foot++){
                foreach(bool agree in new[]{false,true})foreach(int sign in new[]{-1,1}){
                    var a=SoleBoundary(foot,agree,false,-1,sign);
                    var b=SoleBoundary(foot,agree,false,1,sign);
                    var mid=SoleBoundary(foot,agree,false,0,sign);
                    var swapped=SoleBoundary(foot,agree,true,0,sign);
                    var low=SoleBoundary(foot,agree,true,-.0001,sign);
                    var high=SoleBoundary(foot,agree,false,.0001,sign);
                    Check(mid.SequenceEqual(swapped)&&Near(mid[1],(a[1]+b[1])/2)&&
                        Near(mid[0],.5)&&mid[2]==16&&mid[3]==16&&mid[4]==32&&mid[5]==32&&
                        (agree?sign*(mid[1]-.5)>.1:Math.Abs(mid[1]-.5)<.03),
                        "İkinci ayakta eşit yakınlıkta iki tahmin birleşiyor, iki iz de değişmiyor · "+foot+" / "+agree+" / "+sign);
                    Check(Math.Abs(low[1]-high[1])<.001&&low[2]==17&&high[2]==16&&
                        low[3]==17&&high[3]==16&&low[4]==33&&high[4]==33&&low[5]==33&&high[5]==33&&
                        sign*(b[1]-.5)>.1&&sign*(a[1]-.5)*(agree?1:-1)>.1,
                        "Küçük basınç farkı tahmini sıçratmıyor, belirgin temaslar ayrılıyor · "+foot+" / "+agree+" / "+sign);
                }

                // Repeated reads cannot move an ambiguous boundary. A
                // subsequent unique cue still updates one history exactly once.
                var rig=new SoleProbe(foot);rig.Train(false);
                var map=rig.Map;var p=map.Pressure;
                bool stable=true;
                for(int n=0;n<12;n++){
                    map.Fields.Reverse();p.Patterns.Reverse();
                    rig.Open(0,1,5);
                    rig.Settle(.61);
                    stable&=rig.FirstError.HasValue&&rig.RevisedError.HasValue&&
                        Near(rig.RevisedError.Value,.5*Math.Abs(rig.Prediction-.61))&&
                        map.Contacts==32&&map.Closures==32&&p.Closures==32&&
                        map.Fields.All(f=>f.Update.Pairs==15)&&p.Patterns.All(f=>f.Samples==16);
                }
                rig.Open(1,1,4);rig.Settle(.67);
                Check(stable&&map.Contacts==33&&map.Closures==33&&p.Closures==33&&
                    map.Fields.Sum(f=>f.Update.Pairs)==31&&map.Valid(),
                    "Belirsiz inişin hatası ölçülüyor, sonraki açık temas bir kez öğreniliyor · "+foot);

                // Independently tie the closing pressures while leaving one
                // unambiguous initial contact available to the first model.
                rig=new SoleProbe(foot);rig.Train(false);
                map=rig.Map;p=map.Pressure;
                foreach(var pattern in p.Patterns)
                    for(int d=0;d<4;d++)pattern.Cue[d]=.5+SoleProbe.Step;
                rig.Open(1,1);rig.Settle(.6);
                Check(map.Contacts==33&&p.Closures==32&&p.Patterns.All(f=>f.Samples==16)&&map.Valid(),
                    "İlk temas açık olsa da eşit yakınlıktaki kapanışlardan birine puan yazılmıyor · "+foot);

                // The learner is scored on its own estimate, even when a
                // competing field contributed to the reported prediction.
                var alone=new SoleProbe(foot);alone.Train(false);
                var both=new SoleProbe(foot);both.Train(false);
                var other=alone.Map.Fields[0];
                other.Update=null;
                alone.Open(.02,1);both.Open(.02,1);
                alone.Settle(.62);both.Settle(.62);
                var u=alone.Map.Fields[1].Update;var v=both.Map.Fields[1].Update;
                Check(Math.Abs(alone.Prediction-both.Prediction)>.03&&u.Pairs==16&&v.Pairs==16&&
                    Near(u.UpdatedLoss,v.UpdatedLoss)&&u.Links.SequenceEqual(v.Links)&&
                    u.Confidence.UpdatedLoss.SequenceEqual(v.Confidence.UpdatedLoss)&&both.Map.Fields[0].Update.Pairs==15,
                    "İkinci ayak yerel hatası rakip tahminden ayrı, öğrenme tek kayda ait · "+foot);

                var replaced=new SoleProbe(foot);replaced.Train(false);
                replaced.Open(1,1);
                var target=replaced.Map.Fields[1];
                target.Update=null;
                replaced.Map.Pressure=null;
                replaced.Settle(.6);
                Check(target.Update==null&&replaced.Map.Pressure==null&&replaced.Map.Valid(),
                    "Temas sırasında değişen iki bellek, eski tahminlerin puanını devralmıyor · "+foot);
            }
        }
    }
}
