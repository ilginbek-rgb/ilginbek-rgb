using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class SiteSeries {
            internal int Total,Early,EarlyOpposite,Positive,Negative,Missing,Lost,Added;
            internal int FromAxon,AxonOpposite,FromRelease,ReleaseOpposite,Changed;
            internal double Cost;
            internal void Score(Impact contact,double start,double centre,double pitch,double spread,
                HeatWaterBalance.FootBalance quiet,double gain=1){
                double d=.000125/pitch;
                var a=SiteRecord(contact,start,centre-d,pitch,null,spread,gain);
                var b=SiteRecord(contact,start,centre+d,pitch,null,spread,gain);
                var order=new Shear.RelayOrder(a,b,.003);
                order.Advance((int)Math.Ceiling(start+1000*contact.Normal.Duration)-1);
                int early=OrderSign(order.Contrast);
                if(early>0)Early++;if(early<0)EarlyOpposite++;
                order.Advance(250);
                // All emitted spikes have arrived by the end of these
                // particular windows. A common delay preserves their order.
                if(!NearToe(order.Emitted,order.Arrived))throw new Exception("Unfinished conduction");
                int first=OrderSign(order.Emitted),syn=OrderSign(order.Released),last=OrderSign(order.Contrast);
                if(first>0)FromAxon++;if(first<0)AxonOpposite++;
                if(syn>0)FromRelease++;if(syn<0)ReleaseOpposite++;
                if(syn!=first)Changed++;
                if(last>0)Positive++;if(last<0)Negative++;
                if(last==0&&syn!=0)Lost++;
                if(last!=0&&syn==0)Added++;
                if(last==0&&(!Active(a)||!Active(b)))Missing++;
                Total++;
                if(quiet!=null)Cost+=PairCost(a,b,quiet);
            }
            static bool Active(Shear site){
                for(int t=1;t<=site.Ticks;t++)
                    if(site.Read(t,true).RelayPulses+site.Read(t,false).RelayPulses!=0)return true;
                return false;
            }
            internal void Show(double pitch,bool rolling,double spread){
                Console.WriteLine("    Population {0} roll {1} spread {2} n {3} before {4}/{5} axon {6}/{7} release {8}/{9} relay {10}/{11} missing {12} lost {13} added {14} changed {15} mJ/kg {16}",
                    pitch*1000,rolling,spread,Total,Early,EarlyOpposite,FromAxon,AxonOpposite,FromRelease,
                    ReleaseOpposite,Positive,Negative,Missing,Lost,Added,Changed,Cost==0?"n/a":(1000*Cost/Total).ToString("F8"));
            }
        }

        static void SiteSensitivity(double pitch,bool rolling,bool budget){
            var spreads=new[]{0,.25,.5};
            var scores=new[]{new SiteSeries(),new SiteSeries(),new SiteSeries()};
            var idle=new Shear(true,24);
            for(int i=0;i<250;i++)idle.Observe(0);
            var quiet=budget?ShearBudget(idle,0):null;
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})
            foreach(double e in new[]{.25,.5,1.0})foreach(double mu in new[]{.2,.4,.6})
            foreach(int change in new[]{0,-400,400}){
                var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                double start=32+entry[0];
                var contact=new Impact(entry[1]*.001,-.15,1,e,.01025,.13,-.05,mu,.25,2,rolling?2:0,rolling ? .13 : 0);
                if(rolling!=(contact.At(.03).SlipM==0))throw new Exception("Invalid surface motion");
                for(int phase=0;phase<8;phase++){
                    double centre=(phase+.5)/8;
                    for(int i=0;i<scores.Length;i++)
                        scores[i].Score(contact,start,centre,pitch,spreads[i],quiet);
                }
            }
            for(int i=0;i<scores.Length;i++)scores[i].Show(pitch,rolling,spreads[i]);
            var same=scores[0];var medium=scores[1];var wide=scores[2];
            if(pitch==.001){
                if(!(same.Cost>medium.Cost&&medium.Cost>wide.Cost))throw new Exception("Unexpected input cost");
                if(rolling)Check(same.Positive+same.Negative==5712&&medium.Positive+medium.Negative==3024&&
                    wide.Positive+wide.Negative==432&&wide.Missing==6912,
                    "Eşit toplam duyarlılıkta bazı kaymasız temaslar, bir bölge sessiz kaldığı için ayırt edilemiyor");
                else Check(same.Positive==7216&&medium.Positive==5780&&wide.Positive==2492&&
                    wide.FromRelease==7344&&wide.Lost==4676&&wide.Missing==4624,
                    "Geniş duyarlılık dağılımında sinir uçlarında bulunan sıra, ortak aktarımda kaybolabiliyor");
            }else if(!rolling)Check(wide.FromAxon==7310&&wide.FromRelease==7344&&wide.Positive==3386,
                "Yeni doku aralığında akson, yerel salım ve aktarım ölçüleri farklı kalıyor");
            else Check(wide.FromAxon+wide.AxonOpposite==1512&&wide.Positive+wide.Negative==0,
                "Kaymasız ikinci dokuda aksonlardaki zaman farkı aktarımda görünmüyor");
        }

        static void SiteDiversityChecks(){
            PopulationCells();PopulationOrder();PopulationGainLimits();GainTransfer();
            foreach(bool rolling in new[]{false,true}){
                SiteSensitivity(.001,rolling,true);
                SiteSensitivity(.00135,rolling,false);
            }
        }
    }
}
