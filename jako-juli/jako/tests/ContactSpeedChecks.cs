using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] ContactState(ContactLearning m){
            var x=m.Overlap;
            return m.Weights.Concat(m.Support).Concat(m.Episodes.Select(i=>(double)i))
                .Concat(x.Ends).Concat(x.Middle).Concat(x.Support).Concat(x.Power).Concat(x.Error).ToArray();
        }

        static void ContactSpeedChecks(string dir){
            ContactErrorChecks(Path.Combine(dir,"hata"));
            ContactTransferChecks(Path.Combine(dir,"aktarim"));
            ContactDetailChecks(Path.Combine(dir,"yerel"));
            PathShapeChecks(Path.Combine(dir,"yol"));
            int cases=0;
            for(int site=0;site<ContactLearning.Count;site++)foreach(int sign in new[]{-1,1}){
                var general=new ContactLearning();var local=new ContactLearning();
                for(int n=0;n<10;n++){
                    general.Learn(site,.5,sign*.6,1);
                    local.Learn(site,.5,sign*.6,1);
                }
                double middle=general.Expected(site,.5);
                if(middle*sign<.40||middle*sign>.6||general.Expected(site,0)!=0||general.Expected(site,1)!=0||
                    general.Expected((site+1)%ContactLearning.Count,.5)!=0||general.Episodes.Sum()!=10||
                    !Near(middle,general.Expected(site,.5,local)))throw new Exception("Ortak hız deneyimi başka kanala yayıldı");
                for(int n=0;n<4;n++)general.Learn(site,.5,-sign*.6,1);
                if(!general.Valid()||general.Expected(site,.5)*sign>=0||general.Expected(site,.5,local)*sign<.35)
                    throw new Exception("Değişen sonuç veya bağımsız kişisel deneyim kayboldu");
                cases++;
            }
            Check(cases==16,"Yedi dokunma bölgesi ve yüz hareketinde orta hız iki uca taşmıyor, karşıt deneyim beklentiyi tersine çevirebiliyor");

            var common=new ContactLearning();var personal=new ContactLearning();
            for(int i=0;i<60;i++){
                common.Learn(HeadCue,0,-.7,1);common.Learn(HeadCue,1,-.7,1);
                common.Learn(HeadCue,.5,.7,1);
                personal.Learn(HeadCue,.5,-.7,1);
            }
            Check(common.Expected(HeadCue,0)<-.69&&common.Expected(HeadCue,1)<-.69&&common.Expected(HeadCue,.5)>.68&&
                common.Expected(HeadCue,.5,personal)<-.67&&common.Expected(HeadCue,0,personal)==common.Expected(HeadCue,0)&&
                common.Expected(HeadCue,1,personal)==common.Expected(HeadCue,1),
                "Bir bölgenin orta hızı iki ucundan farklı öğreniliyor, kişisel iz yalnız gözlenen hız aralığını etkiliyor");
            var frozen=ContactState(common);
            double previous=common.Expected(HeadCue,0);
            for(int j=1;j<=1000;j++){
                double x=j/1000.0,now=common.Expected(HeadCue,x);
                if(Math.Abs(previous-now)>.00401||Math.Abs(now)>1||!Near(now,common.Expected(HeadCue,1-x)))
                    throw new Exception("Hız boyunca süreksiz beklenti");
                previous=now;
            }
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity}){
                common.Learn(HeadCue,bad,.6,1);common.Learn(HeadCue,.5,bad,1);common.Learn(HeadCue,.5,.6,bad);
            }
            common.Learn(HeadCue,.5,.6,0);
            Check(frozen.SequenceEqual(ContactState(common)),"Bin hız okuması ve geçersiz ölçümler bağlantıları veya deneyim sayısını değiştirmiyor");

            var alternating=new ContactLearning();var consistent=new ContactLearning();
            for(int j=0;j<90;j++){
                alternating.Learn(HeadCue,.5,j%2==0?.6:-.6,1);
                consistent.Learn(HeadCue,.5,.6,1);
            }
            Check(alternating.Overlap.Agreement(HeadCue)==0&&consistent.Overlap.Agreement(HeadCue)>.99&&
                Math.Abs(alternating.Expected(HeadCue,.5))<.04&&consistent.Expected(HeadCue,.5)>.59,
                "Karşıt sonuçlar aynı sayıda tutarlı deneyimin kazandığı ek öğrenme hızını almıyor");

            var reference=CursorTrial(20,100,1.2,0,false,"plain").Mind.Senses.Contact;
            var baseline=ContactState(reference);
            var comparison=TransferState(reference.Transfer[HeadCue]);
            var previousErrors=ContactErrorState(reference.Errors[HeadCue]);
            var detail=ContactDetailState(reference.Detail[HeadCue]);
            foreach(int hz in new[]{10,20,40,80,120})foreach(bool repeat in new[]{false,true}){
                var measured=CursorTrial(hz,100,1.2,0,false,"plain",0,false,repeat).Mind.Senses.Contact;
                if(measured.Episodes.Sum()!=1||ContactState(measured).Zip(baseline,(x,y)=>Math.Abs(x-y)).Max()>1e-8||
                    ContactErrorState(measured.Errors[HeadCue]).Zip(previousErrors,(x,y)=>Math.Abs(x-y)).Max()>1e-8||
                    ContactDetailState(measured.Detail[HeadCue]).Zip(detail,(x,y)=>Math.Abs(x-y)).Max()>1e-8||
                    TransferState(measured.Transfer[HeadCue]).Zip(comparison,(x,y)=>Math.Abs(x-y)).Max()>1e-8)
                    throw new Exception("Kare hızına göre değişen ara hız izi "+hz);
            }
            var lost=CursorTrial(40,100,1.2,0,false,"break").Mind.Senses.Contact;
            Check(lost.Overlap==null&&lost.Transfer==null&&lost.Errors==null&&lost.Detail==null&&lost.Episodes.Sum()==0&&reference.Overlap.Agreement(HeadCue)==0,
                "Beş örnekleme hızında tekrarlı tek okşama kendini doğrulamıyor, kesilen okşama iz bırakmıyor");

            ContactSpeedStore(dir,common,personal);
        }

        static void ContactSpeedStore(string dir,ContactLearning common,ContactLearning personal){
            var store=new Store(dir);var b=Fresh();var p=new Person();b.People.Add(p);
            b.Mind.Senses.Contact=common;p.Contact=personal;
            store.Save(b);var copy=Store.Read(store.FileName);
            Check(ContactState(copy.Mind.Senses.Contact).SequenceEqual(ContactState(common))&&
                ContactState(copy.People[0].Contact).SequenceEqual(ContactState(personal)),
                "Orta hız sonuçları ve hataları genel ve kişisel kayıtta ayrı korunuyor");

            // A legacy record can carry evidence at either endpoint, but no
            // unique decomposition of that evidence into intermediate speeds.
            b=Fresh();var old=b.Mind.Senses.Contact;old.Weights[0]=.8;old.Support[0]=.75;
            old.Weights[1]=-.5;old.Support[1]=.4;old.Episodes[0]=9;
            store.Save(b);var read=Store.Read(store.FileName).Mind.Senses.Contact;
            bool original=read.Overlap==null&&Near(read.Expected(0,.25),.4)&&Near(read.Expected(0,.5),.2);
            read.Learn(HeadCue,.5,.6,1);
            Check(original&&read.Valid()&&read.Episodes[0]==9&&Near(read.Expected(0,.25),.4)&&
                read.Overlap.Support[0]==0&&Near(read.Expected(0,0),.6)&&Near(read.Expected(0,1),-.2),
                "Önceki iki kanallı kaydın beklentileri korunuyor, geçmiş için orta hız kanıtı uydurulmuyor");
            var overlap=read.Overlap;
            overlap.Error[HeadCue]=2*overlap.Power[HeadCue]+.01;
            bool invalid=!read.Valid();overlap.Error[HeadCue]=0;
            overlap.Ends[0]=.9;invalid&=!read.Valid();overlap.Ends[0]=.75;
            overlap.Middle[0]=double.NaN;invalid&=!read.Valid();overlap.Middle[0]=0;
            overlap.Support=null;
            Check(invalid&&!read.Valid(),"Eksik veya sayısal olarak tutarsız hız belleği doğrulamadan geçmiyor");
        }
    }
}
