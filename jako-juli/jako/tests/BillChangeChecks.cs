using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void BillChangeChecks(){
            // At a surface replacement the unobserved input can remain
            // high or low for the whole interval whatever the endpoints.
            // Exhaust both initial references and all held-input extremes.
            int matched=0;
            for(int code=0;code<64;code++){
                var signal=new BillContrast((code&1)!=0);
                double low=1,high=-1;
                for(int i=1;i<=5;i++)
                    signal=new BillContrast(signal,((code>>i)&1)!=0,Math.Exp(-i*.25),true);
                for(int mask=0;mask<64;mask++){
                    double a=mask&1;
                    for(int i=1;i<=5;i++){
                        double held=(mask>>i)&1;
                        a=held+(a-held)*Math.Exp(-i*.25);
                    }
                    double value=(code>>5)-a;
                    low=Math.Min(low,value);high=Math.Max(high,value);
                }
                if(Math.Abs(low-signal.Low)<1e-12&&Math.Abs(high-signal.High)<1e-12)matched++;
            }
            Check(matched==64,"Değişen yüzeyde 4.096 olası girişin uç değerleri sinyal sınırlarıyla uyuşuyor");

            var b=Fresh();var scene=new PerchFurniture();var motion=new BirdMotion();
            b.Bowl=new double[]{20,0,0,0};scene.Update(b,motion);
            var fixedOnly=new BillContact();fixedOnly.Include(0,BillParts.Fixed);
            var sense=b.Attention.Bill;
            Action<double,bool> sample=(t,on)=>sense.Observe(t,new Point3D(),scene,0,on,null,
                on?fixedOnly:new BillContact());
            // Clear for 160 ms, then overlapping for another 160 ms.
            for(int i=0;i<=33;i++)sample(i*.01,i>=17);
            var prior=sense.Adaptation.Value;
            b.Bowl[0]=19.9;scene.Update(b,motion);sample(.34,true);
            var changed=sense.Adaptation.Value;
            double q=Math.Exp(-.25);
            Check(Near(changed.Fixed.High,q*prior.Fixed.High+1-q)&&
                Near(changed.Fixed.Low,q*prior.Fixed.Low)&&changed.Fixed.High<.24&&
                Near(changed.Flexible.Low,q*prior.Flexible.Low-1+q)&&!changed.Flexible.Changed&&
                !sense.PatchStartBy.HasValue&&sense.SampleSpan==0&&sense.Pauses.Count==0,
                "Yeni yem yüzeyi eski taneyi bırakıyor, iki bölgenin duyusal geçmişi belirsizlikle korunuyor");
            sample(.34,false);sample(.34,true);
            Check(sense.Adaptation.Value.Fixed.High==changed.Fixed.High&&sense.Pauses.Count==0,
                "Aynı andaki düzeltme yüzey değişikliğinin etkisini iki kez eklemiyor");
            sample(.35,false);sample(.38,false);sample(.39,true);
            var one=sense.Pauses;
            sample(.39,false);
            Check(one.Count==1&&Near(one.Low,.03)&&Near(one.High,.05)&&sense.Pauses.Count==0,
                "İlk aranın iki ucu ayrı sınırlanıyor ve aynı anın düzeltilmesi arayı geri alıyor");
            sample(.39,true);sample(.41,false);sample(.50,false);sample(.52,true);
            var two=sense.Pauses;
            At(b,.52);var utc=DateTime.UtcNow;
            var panel=CareReading.Read(b,utc,new CareSignals(),true,false,utc,0,false,false,utc,0);
            Check(two.Count==2&&Near(two.Low,.09)&&Near(two.High,.13)&&Near(two.MinimumSpread,.04)&&
                panel.BillDetail.Contains("2 tam ara")&&b.Eaten==0&&b.Bowl[0]==19.9,
                "Gözlenen iki ayrılma arasındaki farkın alt sınırı panelde, yeme miktarı değişmiyor");
            sample(.54,false);b.Bowl[0]=19;scene.Update(b,motion);sample(.55,false);sample(.57,true);
            bool cut=sense.Pauses.Count==2;
            sample(.58,false);sample(.59,true);
            bool back=sense.Pauses.Count==3&&Near(sense.Pauses.Low,0);
            sense.Observe(.6,new Point3D(),scene,0,null);
            Check(cut&&back&&sense.Pauses.Count==0,
                "Dolum eksik arayı iptal ediyor, tek boş örneğin alt sınırı sıfır, eksik veri diziyi kesiyor");
            double clock=1e8;
            foreach(double edge in new[]{.0,.03,.06,.09,.12,.15,.18,.21})
                sample(clock+edge,edge==0||edge==.09||edge==.21);
            Check(sense.Pauses.Count==2&&sense.Pauses.MinimumSpread==0,
                "Uzun saatlerde örtüşen aralar yuvarlama nedeniyle farklı sayılmıyor");
            sample(clock+.35,true);sample(clock+.36,false);
            Check(sense.Pauses.Count==0,"Ölçüm kesilince eski gaga araları yeni diziye taşınmıyor");
        }
    }
}
