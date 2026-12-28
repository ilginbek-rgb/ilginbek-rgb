using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void SomaticDriftChecks(){
            var history=new SomaticDrift();
            for(int i=0;i<5;i++){
                history.Observe(1,.003);
                for(int j=0;j<200;j++)history.Observe(0,-.04);
                if(history.Estimate!=0)throw new Exception("Eksik zaman kanıtı");
            }
            history.Observe(1,.003);
            Check(Near(history.Estimate,.003),"Beş adım ve bin ara ölçüm altıncı bağımsız beden adımının yerini tutmuyor");
            int robust=0;
            foreach(int sign in new[]{-1,1})for(int spike=0;spike<9;spike++){
                var rate=new SomaticDrift();var jump=new SomaticDrift();
                for(int i=0;i<9;i++){
                    double offset=i==spike?-.025*sign:0;
                    rate.Observe(1,.002*sign+offset);jump.Observe(1,offset);
                }
                if(Near(rate.Estimate,.002*sign)&&jump.Estimate==0)robust++;
            }
            Check(robust==18,"Tek yük değişimi süreğen eğim sayılmıyor, aynı anda var olan düzenli eğim kalıyor");
            for(int i=0;i<8;i++)history.Observe(1,i%2==0?.003:-.003);
            Check(history.Estimate==0,"Birbirini tutmayan ardışık tahminler beden yüküne eklenmiyor");
            for(int i=0;i<7;i++)history.Observe(1,-.002);
            double reversed=history.Estimate;
            history.Observe(2,.003);
            Check(Near(reversed,-.002)&&history.Estimate==0,"Süregelen yön değişimi öğreniliyor ve eksik beden adımı geçmişi kesiyor");
            for(int i=0;i<9;i++)history.Observe(1,.1);
            double peak=history.Estimate;
            history.Observe(1,double.NaN);
            Check(peak>0&&peak<=.005&&history.Estimate==0,"Yük tahmini sınırlı kalıyor ve geçersiz ölçüm taşınmıyor");

            int neutral=0,distinct=0,equal=0;
            foreach(bool visual in new[]{false,true})foreach(int hz in new[]{8,20,45,79})
            foreach(double start in new[]{13.05,13.43,13.91})
            foreach(double origin in new[]{120.0,2209032000.0})
            foreach(double rate in new[]{-.003,0,.002})foreach(double change in new[]{-.009,0,.006}){
                double one=DriftEncounter(origin,visual,hz,start,rate,change,false);
                double many=DriftEncounter(origin,visual,hz,start,rate,change,true);
                if(one==many)equal++;
                if(Near(one,Math.Tanh(-36*change))){
                    if(change==0)neutral++;else distinct++;
                }
            }
            Check(neutral==144,"144 yüz ve dokunuşta önceden başlayan beden değişimi yeni duyuma yazılmıyor");
            Check(distinct==288,"288 ayrı yük değişimi işaretini ve büyüklüğünü koruyor, geç kamera onayı sonucu kaydırmıyor");
            Check(equal==432,"Aynı gövde ölçümü tekrar iletilse de sonuç ve öğrenilen deneyim sayısı aynı");
            Check(CareBeforeContact(true)&&CareBeforeContact(false),
                "Önceki su veya yem tazelemesinin tek seferlik etkisi sonraki dokunuşa taşınmıyor");
            CareAttributionChecks();
        }

        static void CareAttributionChecks(){
            int ambiguous=0,separate=0;
            foreach(bool visual in new[]{false,true})foreach(bool water in new[]{false,true})
            foreach(bool limited in new[]{false,true})foreach(int offset in new[]{-1,0,1}){
                var b=Fresh();var p=new Person();b.People.Add(p);b.Feeding.HandOver();
                if(limited)b.LastBond=99;
                double peak=0;
                int site=visual?ContactLearning.Face:HeadCue;
                // A new face at 9.0, or a stroke ending at 9.75. Both
                // deadlines fall on an observed frame. Camera confirmation
                // is delayed past the last eligible face load.
                int deadline=visual?260:220;
                for(int i=0;i<=276;i++){
                    At(b,100+i*.05);
                    if(i==deadline+offset){
                        if(water)Life.FillWater(b);else Life.Fill(b,Food.Pelet);
                    }
                    bool on=!visual&&i>=180&&i<=195;
                    b.PersonSeen=!visual||i>=180;b.VisiblePerson=b.PersonSeen?p:null;b.FaceArea=.05;
                    b.Attention.Touch.Sample(new Point(i*2,0),100,on?0:1,on?ContactSite.Head:ContactSite.None,b.ObservationTime);
                    double frame=visual&&i>=255&&i<=266?12.75:i*.05;
                    var view=new FaceObservation(600+frame,b.PersonSeen?1:0,visual&&i>=180?2:1);
                    b.Attention.BodySense.Sample(b,b.ObservationTime,true,true,view);
                    if(i>=180)peak=Math.Max(peak,b.Attention.BodySense.Activation(b.ObservationTime));
                }
                var m=b.Mind.Senses.Contact;
                if(!(peak>0)||m.Episodes[site]!=p.Contact.Episodes[site]||!m.Valid()||!p.Contact.Valid()||
                    (b.LastBond==99)!=limited||b.Action!=Act.Bakiniyor||b.Seed!=77||b.VocalMotif!=0)
                    throw new Exception("Bakım çakışması duyu veya eylemi bozdu");
                if(!limited&&offset<=0){
                    if(m.Episodes[site]==0)ambiguous++;
                }else if(m.Episodes[site]==1&&m.Transfer[site].Mean==0)separate++;
            }
            Check(ambiguous==8,"Bakım ve duyum aynı yük ölçümünü paylaşınca tek başına yüze veya dokunuşa değer verilmiyor");
            Check(separate==16,"Yükü değiştirmeyen veya zamanında ölçülen sonucun ardından gelen bakım bağımsız deneyimi koruyor");
        }

        static double DriftEncounter(double origin,bool visual,int hz,double start,double rate,double change,bool repeat){
            var b=Fresh();var person=new Person();b.People.Add(person);
            int site=visual?ContactLearning.Face:HeadCue;
            var sense=b.Attention.BodySense;
            for(int i=0;i<=19*hz;i++){
                double t=i/(double)hz;
                At(b,origin+t);
                bool active=t>=start;
                b.PersonSeen=!visual||active;b.VisiblePerson=b.PersonSeen?person:null;b.FaceArea=.06;
                double load=rate*(b.Time-origin)+(t>=11?.026:0)+(t>=start+1?change:0);
                if(visual&&i>Math.Ceiling(start*hz)+4*hz)load+=.053;
                b.Stress=.4+load/1.4;
                bool on=!visual&&active&&t<start+.44;
                b.Attention.Touch.Sample(new Point(17*t,0),100,on?0:1,on?ContactSite.Head:ContactSite.None,b.ObservationTime);
                double clock=visual&&t>=start+3.67&&t<=start+4.20?start+3.67:t;
                var view=new FaceObservation(600+clock,b.PersonSeen?1:0,visual&&active?2:1);
                sense.Sample(b,b.ObservationTime,true,true,view);
                if(repeat){b.Stress=.19;sense.Sample(b,b.ObservationTime,true,true,view);}
            }
            var m=b.Mind.Senses.Contact;
            if(m.Episodes[site]!=1||person.Contact.Episodes[site]!=1||!m.Valid()||!person.Contact.Valid()||
                !m.Weights.SequenceEqual(person.Contact.Weights)||!m.Support.SequenceEqual(person.Contact.Support)||
                b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0)
                throw new Exception("Duyumun kişisi, tekilliği veya eylem durumu değişti");
            return m.Transfer[site].Mean;
        }

        static bool CareBeforeContact(bool water){
            var b=Fresh();b.Feeding.HandOver();
            for(int i=0;i<=90;i++){
                At(b,200+i*.1);
                if(i==63){
                    if(water)Life.FillWater(b);else Life.Fill(b,Food.Pelet);
                }
                bool on=i>=68&&i<=72;
                b.Attention.Touch.Sample(new Point(i*2,0),100,on?0:1,on?ContactSite.Head:ContactSite.None,b.ObservationTime);
                b.Attention.BodySense.Sample(b,b.ObservationTime,true);
            }
            var m=b.Mind.Senses.Contact;
            return b.LastBond==206&&m.Episodes.Sum()==1&&m.Episodes[HeadCue]==1&&m.Transfer[HeadCue].Mean==0;
        }
    }
}
