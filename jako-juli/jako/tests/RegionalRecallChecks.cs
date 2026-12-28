using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Frozen comparison for paired measurements on identical inputs.
        static bool GlobalOrientationComparison(float[] expected,float[] observed,out double mismatch){
            mismatch=0;int shared=0;double first=0,second=0,dot=0;
            for(int k=0;k<expected.Length;k+=VisualEngram.Bins){
                double a=0,b=0,c=0;
                for(int i=k;i<k+VisualEngram.Bins;i++){
                    double x=expected[i],y=observed[i];a+=x*x;b+=y*y;c+=x*y;
                }
                if(a==0||b==0)continue;
                shared++;first+=a;second+=b;dot+=c;
            }
            if(shared<VisualEngram.MinimumCells)return false;
            mismatch=Life.Unit(.5*(1-dot/Math.Sqrt(first*second)));return true;
        }
        static void RegionalRecallChecks(){
            var x=BandTest(1);var y=BandTest(0);
            int falseOld=0,clear=0,empty=0;
            foreach(double residue in new[]{0,1e-12,1e-8,1e-6,1e-4})
            for(int rot=0;rot<16;rot++)for(int common=0;common<=8;common++)
            foreach(bool change in new[]{false,true}){
                var a=new float[128];var b=new float[128];
                for(int i=0;i<128;i++){
                    int k=(i/8+rot)%16;
                    a[i]=k<8?x[i]:0;
                    b[i]=(float)((change?y[i]:x[i])*(k>=8||k<common?1:residue));
                }
                FaceModel.Normalize(a);FaceModel.Normalize(b);
                double old,err,reverse;
                if(GlobalOrientationComparison(a,b,out old)&&common<6)falseOld++;
                bool ok=VisualRecall.CompareVisible(a,b,out err);
                if(ok!=(common>=6)||ok!=VisualRecall.CompareVisible(b,a,out reverse)||!Near(err,reverse)||
                    ok&&!Near(err,change?4.0/7:0))throw new Exception("Ortak bölge gücü "+common+" / "+residue);
                if(ok)clear++;else empty++;
            }
            Check(falseOld==768&&empty==960&&clear==480,
                "768 artık sinyal ölçüm sayılmıyor, yeterli ortak yön bulunan 480 karşılaştırma korunuyor");
            int faults=0;
            foreach(float bad in new[]{float.NaN,float.NegativeInfinity,float.PositiveInfinity}){
                var a=VisibleBands(x,255);var b=VisibleBands(y,255);b[127]=bad;
                double error;
                if(VisualRecall.CompareVisible(a,b,out error)||VisualRecall.CompareVisible(b,a,out error))
                    throw new Exception("Geçersiz bölge karşılaştırmaya katıldı");
                faults++;
            }
            Check(faults==3,"Örtü dışında bile bozuk sayı içeren yönler güvenilir gözlem sayılmıyor");
            WeakStripeChecks(x,y);
            LocalLightingChecks(x,y);
            ResidualSpeakerChecks(x,y);
        }

        static void WeakStripeChecks(float[] x,float[] y){
            var matching=VisibleBands(y,65280);var changed=VisibleBands(x,65280);
            int previous=0,kept=0,oldHigh=0;double biggest=0;
            foreach(double amplitude in new[]{8.2,8.25,8.3,8.35,8.4,8.5,8.75,9,9.5,10,11,13,17,25,70})
            for(int j=0;j<64;j++){
                var view=VisualEngram.Encode(TextureSample(Texture.Stripe,amplitude,new Random(j),Math.PI*2*j/64));
                if(view==null)continue;
                double old,err,opposite;
                if(!GlobalOrientationComparison(matching,view,out old))continue;
                previous++;if(old>.10)oldHigh++;
                int visible;VisibleStripeMask(view,out visible);
                bool comparable=VisualRecall.CompareVisible(matching,view,out err);
                if(comparable!=(visible>=6))throw new Exception("Zayıf çizginin karşılaştırması görünür alan sayısıyla uyuşmadı");
                if(!comparable)continue;
                if(!VisualRecall.CompareVisible(changed,view,out opposite)||!Near(opposite,4.0/7))
                    throw new Exception("Zayıf çizgilerde karşıt yön kayboldu");
                biggest=Math.Max(biggest,err);kept++;
            }
            Console.WriteLine("    Zayıf çizgi · önce {0}, sonra {1}, eski hata > 0,10 olan {2}, yeni en yüksek {3:F8}",
                previous,kept,oldHigh,biggest);
            Check(kept>=792&&kept<previous&&oldHigh>0&&biggest<1e-6,
                "Yeterli sayıda görünen zayıf çizgiler karşılaştırılıyor, yerel kontrast yön değişimi sayılmıyor");
        }

        static void LocalLightingChecks(float[] x,float[] y){
            var rng=new Random(783712);double oldSum=0,newSum=0;
            int n=0;
            for(int run=0;run<4096;run++){
                int count=rng.Next(6,17),rot=rng.Next(16),changed=rng.Next(count+1);
                var a=new float[128];var b=new float[128];
                for(int k=0;k<count;k++){
                    double p=Math.Exp(3*rng.NextDouble()-1.5),q=Math.Exp(3*rng.NextDouble()-1.5);
                    if(run%2==0)p=q=k==0?7:1;
                    int start=8*((k+rot)%16);
                    for(int j=start;j<start+8;j++){
                        a[j]=(float)(p*x[j]);b[j]=(float)(q*(k<changed?y[j]:x[j]));
                    }
                }
                FaceModel.Normalize(a);FaceModel.Normalize(b);
                double target=4.0/7*changed/count,old,err;
                if(!GlobalOrientationComparison(a,b,out old)||!VisualRecall.CompareVisible(a,b,out err))
                    throw new Exception("Yerel kontrastla karşılaştırma kayboldu");
                oldSum+=Math.Abs(old-target);newSum+=Math.Abs(err-target);n++;
            }
            Console.WriteLine("    Karışık yön · {0} dizide ortalama mutlak sapma {1:F6} → {2:F6}",n,oldSum/n,newSum/n);
            Check(newSum<oldSum*.25,"Tek parlak bölge ve bağımsız ışık değişimleri kısmi yön çelişkisini örtmüyor");
        }

        static void ResidualSpeakerChecks(float[] x,float[] y){
            int n=0;
            foreach(double offset in new[]{0,11000})
            foreach(bool changed in new[]{false,true})
            foreach(bool later in new[]{false,true})
            foreach(int common in new[]{0,1,3,5}){
                var b=Fresh();var p=SpeakerOwner(b);var r=b.Attention.Recall;var s=b.Attention.Speaker;
                int seed=b.Seed;var action=b.Action;var vector=p.Vector.ToArray();
                p.Engram.Pattern=VisibleBands(x,255);
                foreach(int time in new[]{45,80,115})p.Speaker.Learn(SpeechAxis(0),time,1);
                var original=p.Speaker.ProtectedMean;
                s.Receive(b,SpeechWindow(b,null,200,sensorOffset:offset),SpeechAxis(0),true);
                var track=new object();var weak=(changed?x:y).ToArray();
                for(int k=8*common;k<64;k++)weak[k]*=1e-6f;
                FaceModel.Normalize(weak);
                for(int j=1;j<=11;j++){
                    double t=200+j*.25;At(b,t+.12);
                    if(j==6)r.See(b,p,p.Vector,weak,offset+t,track);
                    if(j==9&&later)r.See(b,p,p.Vector,changed?y:x,offset+t,track);
                    s.ViewAt(offset+t,j>=6,j>=6?p:null,.18,.2);
                }
                var clip=TimedVoice(b,p,206,sensorOffset:offset);s.Receive(b,clip,SpeechAxis(0),true);
                if(p.Speaker.Checks!=(later?1:0)||p.Engram.Tests!=p.Speaker.Checks||
                    !Near(p.Speaker.Error,later&&changed?.2*4/7:0)||p.Speaker.Encounters!=3||
                    p.Speaker.Recalls!=1||p.Speaker.ProtectedMean!=original||p.Engram.Encounters!=2||
                    seed!=b.Seed||action!=b.Action||!vector.SequenceEqual(p.Vector))
                    throw new Exception("Artık yön ses tahminini etkiledi "+common+" / "+later+" / "+changed);
                n++;
            }
            Check(n==32,"32 ses–yüz dizisinde yalnız sonraki yeterli görünüm karşılaştırılıyor, ses şablonu ve seçim korunuyor");
        }
    }
}
