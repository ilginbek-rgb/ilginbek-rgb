using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void HearingAt(Bird b,double t,string session="a"){
            At(b,t);var x=Symbol('x');
            b.Mind.Language.Learn(b,new[]{x,x},new double[LanguageMemory.Dimensions],t,session,null);
        }
        static Bird HearingSchedule(int duration,int step,double jitter=0,bool switchSessions=false){
            var b=Fresh();
            for(int i=0;i*step<=duration;i++)
                HearingAt(b,100+i*step-(i%2)*jitter,switchSessions?i.ToString():"a");
            return b;
        }
        static double HearingAccess(Bird b,double delay){
            var w=b.Mind.Language.Entries.Single();
            return w.Access(b,w.LastEvidence+delay);
        }
        static double CountBasedAccess(Bird b,int count,double strength,double age){
            double support=1+strength+.25*Math.Log(count);
            double relative=age/(14400*b.Traits.Retention*support*support);
            return 1/Math.Sqrt(1+relative*relative);
        }
        static void HearingCoverageChecks(string dir){
            var a=HearingSchedule(1800,10);var z=HearingSchedule(1800,10,.000001);
            var x=MixedWord(a,'x');var y=MixedWord(z,'x');
            Check(x.Voice.Heard==181&&y.Voice.Heard==91&&x.Receptive.Trials[0]==181&&y.Receptive.Trials[0]==91&&
                x.LastEvidence==y.LastEvidence&&Near(x.Exposure(),31)&&Near(y.Exposure(),31)&&
                Math.Abs(HearingAccess(a,86400)-HearingAccess(z,86400))<.0003&&
                Math.Abs(HearingAccess(a,604800)-HearingAccess(z,604800))<.0001,
                "Bir mikrosaniye kaymayla 181 ve 91 ayrı duyum aynı süreyi kapsıyor, alıcı sayıları korunuyor");
            var grid=new[]{10,11,12,15,20,30,60}.Select(i=>HearingSchedule(660,i)).ToArray();
            Check(grid.All(b=>Near(MixedWord(b,'x').Exposure(),12))&&
                grid.Max(b=>HearingAccess(b,86400))-grid.Min(b=>HearingAccess(b,86400))<.0006,
                "Aynı 11 dakikada yedi örnekleme hızında erişim farkı 0,0006 altında");
            var sessions=HearingSchedule(1800,10,0,true);
            var w=MixedWord(sessions,'x');var previous=w.HearingOverlapSeconds;
            HearingAt(sessions,1900,"again");HearingAt(sessions,1909.99,"new");
            for(int i=0;i<200;i++)HearingAccess(sessions,i*4000);
            Check(w.Voice.Sessions==181&&w.HearingOverlapSeconds==previous&&previous==9000&&
                w.Consolidation==x.Consolidation&&HearingAccess(sessions,86400)==HearingAccess(a,86400),
                "Oturum adı, kopya, erken tekrar ve belleği yoklamak ek pekişme sağlamıyor");
            int sparse=0;
            foreach(int gap in new[]{60,61,90,300,1800,3600,86400,2592000}){
                var b=HearingSchedule(gap*5,gap);var word=MixedWord(b,'x');double old=0;
                for(int i=1;i<=5;i++)old+=(1-Math.Exp(-gap/1800.0))*.91*(.3+.7*CountBasedAccess(b,i,old,gap))*b.Traits.LearningRate/(1+old);
                if(word.HearingOverlapSeconds==0&&word.Consolidation==old&&HearingAccess(b,86400)==CountBasedAccess(b,6,old,86400))sparse++;
            }
            Check(sparse==8,"Bir dakika ile otuz gün aralığındaki seyrek tekrarların önceki pekişmesi ve erişimi aynı");
            HearingIntervals();HearingStorage(dir,a);
        }
        static void HearingIntervals(){
            // Independent reference: mark quarter-second cells in the union
            // of accepted intervals, including partial overlaps and gaps.
            var rng=new Random(838271);int n=0;
            for(int k=0;k<64;k++){
                var b=Fresh();int t=0,last=-1000,accepted=0,total=0;
                var cells=new bool[80*400+240];
                for(int i=0;i<80;i++){
                    t+=rng.Next(400);HearingAt(b,100+t*.25);
                    if(t-last>=40){
                        last=t;accepted++;
                        for(int j=t;j<t+240;j++)if(!cells[j]){cells[j]=true;total++;}
                    }
                    var w=MixedWord(b,'x');
                    if(w.Voice.Heard!=accepted||!Near(w.Exposure(),total/240.0)||!b.Mind.Language.Valid(b.ObservationTime))
                        throw new Exception("Duyum kapsaması "+k+" "+i);
                    n++;
                }
            }
            Check(n==5120,"5.120 düzensiz adımda kapsanan süre bağımsız çeyrek saniye sayımıyla eşleşiyor");
        }
        static void HearingStorage(string dir,Bird original){
            var store=new Store(Path.Combine(dir,"ortusen-duyum"));store.Save(original);
            var copy=Store.Read(store.FileName);var cw=MixedWord(copy,'x');
            Check(cw.HearingOverlapSeconds==9000&&HearingAccess(copy,86400)==HearingAccess(original,86400),
                "Örtüşen süre ve erişim kayıt dönüşünde aynı");
            var xml=XDocument.Load(store.FileName);xml.Descendants("HearingOverlapSeconds").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName);var lw=MixedWord(legacy,'x');
            bool preserved=lw.HearingOverlapSeconds==0&&HearingAccess(legacy,86400)==CountBasedAccess(legacy,181,lw.Consolidation,86400);
            foreach(var b in new[]{original,copy,legacy})HearingAt(b,1915,"second");
            Check(preserved&&lw.Voice.Heard==182&&lw.Exposure()==181.25&&cw.Exposure()==31.25&&
                HearingAccess(copy,604800)==HearingAccess(original,604800),
                "Eski sayımlar geriye dönük azaltılmıyor, yalnızca yeni aralığın örtüşmesi kaydediliyor");
            var valid=cw.HearingOverlapSeconds;int rejected=0;
            foreach(double invalid in new[]{-1.0,double.NaN,double.PositiveInfinity,181*50+.01}){
                cw.HearingOverlapSeconds=invalid;
                if(!copy.Mind.Language.Valid(copy.ObservationTime))rejected++;
            }
            cw.HearingOverlapSeconds=valid;
            Check(rejected==4&&copy.Mind.Language.Valid(copy.ObservationTime),"Geçersiz veya olanaksız örtüşme süresi reddediliyor");
        }
    }
}
