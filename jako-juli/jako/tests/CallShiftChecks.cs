using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent calculation from complete triples. Move every old
        // ending to the query's middle band. If the destination is out of
        // range, distribute that vote according to the whole prior.
        static double[] ShiftReplay(List<double[][]> history,double[] a,double[] b,double[] prior,bool conditional){
            var result=new double[36];
            for(int p=0;p<36;p+=12)for(int j=0;j<12;j++)for(int i=0;i<(conditional?12:1);i++){
                double query=b[p+j]*(conditional?a[p+i]:1);
                if(query==0)continue;
                double total=1;
                var row=prior.Skip(p).Take(12).ToArray();
                for(int n=0;n<history.Count;n++){
                    var h=history[n];double weight=Math.Pow(.95,history.Count-1-n);
                    for(int m=0;m<12;m++){
                        int old=m-j+i;
                        if(conditional&&(old<0||old>=12))continue;
                        double w=weight*h[1][p+m]*(conditional?h[0][p+old]:1);
                        if(w==0)continue;
                        total+=w;
                        for(int k=0;k<12;k++){
                            double v=w*h[2][p+k];
                            if(v==0)continue;
                            int dest=k+j-m;
                            if(dest>=0&&dest<12)row[dest]+=v;
                            else for(int q=0;q<12;q++)row[q]+=v*prior[p+q];
                        }
                    }
                }
                for(int k=0;k<12;k++)result[p+k]+=query*row[k]/total;
            }
            return result;
        }

        // Re-evaluate the residuals of the actual forecasts issued
        // earlier. Do not refit those forecasts with today's weights.
        static double ShiftShare(List<double[]> history){
            double xx=.0001,xy=0;
            for(int i=0;i<history.Count;i++){
                double w=Math.Pow(.95,history.Count-1-i);
                xx+=w*history[i][0];xy+=w*history[i][1];
            }
            return Math.Max(0,Math.Min(1,xy/xx));
        }
        static double[] ShiftMix(List<double[]> past,double[] baseline,double[] alternative,double[] end){
            double share=ShiftShare(past);
            double[] row=new double[2],result=new double[36];
            for(int i=0;i<36;i++){
                double d=alternative[i]-baseline[i];
                row[0]+=d*d;row[1]+=d*(end[i]-baseline[i]);
                result[i]=(1-share)*baseline[i]+share*alternative[i];
            }
            past.Add(row);
            return result;
        }
        static void CallShiftReference(){
            var reader=new CallShift();
            var history=new List<double[][]>();
            var context=new List<double[]>();var timing=new List<double[]>();
            var rng=new Random(402215);
            Func<double[]> shape=()=>{
                var code=new byte[36];
                for(int p=0;p<36;p+=12)for(int i=0;i<5;i++)code[p+rng.Next(12)]=(byte)rng.Next(1,256);
                return SequenceVector(code,false);
            };
            double worst=0;
            for(int n=0;n<40;n++){
                var a=shape();var b=shape();var z=shape();var flat=shape();var ordered=shape();
                double mix=rng.NextDouble();
                var baseline=flat.Zip(ordered,(x,y)=>x*(1-mix)+y*mix).ToArray();
                var key=(double[])a.Clone();
                reader.Issue(key,b,flat,ordered,mix);
                Array.Clear(key,0,36);Array.Clear(flat,0,36);Array.Clear(ordered,0,36);
                var scored=reader.Complete(b,z);
                if(reader.Complete(b,z).HasValue||reader.Triples!=n+1||scored.HasValue!=(n>0))
                    throw new Exception("Repeated or premature triple");
                if(n>0){
                    var t=scored.Value;
                    var pool=ShiftReplay(history,a,b,baseline,false);
                    var rel=ShiftReplay(history,a,b,pool,true);
                    double w1=ShiftShare(context),w2=ShiftShare(timing);
                    var combined=ShiftMix(timing,baseline,ShiftMix(context,pool,rel,z),z);
                    Func<double[],double> loss=v=>v.Zip(z,(q,y)=>Math.Abs(q-y)).Sum()/6;
                    worst=new[]{worst,Math.Abs(w1-t.ContextShare),Math.Abs(w2-t.OffsetShare),
                        Math.Abs(t.PooledError-loss(pool)),Math.Abs(t.RelativeError-loss(rel)),
                        Math.Abs(t.Error-loss(combined))}.Max();
                    if(t.Prior!=n)throw new Exception("Future triple counted");
                }
                history.Add(new[]{a,b,z});
            }
            Check(worst<1e-10,"Çok bantlı 39 tahminde iki ağırlık ve üç hata tam geçmişten hesapla uyuşuyor · fark "+worst);
        }

        static void CallShiftEdges(){
            int passed=0;
            foreach(int direction in new[]{-1,1}){
                var model=new CallTransition();
                // Vary only the first third. Two tonal thirds keep
                // the lowest measured band eligible for the encoder.
                Func<int,byte[]> tone=i=>SequenceShape(i,5,6);
                for(int n=0;n<32;n++)ShiftTriple(model,n,tone(6-direction),tone(6),tone(6+direction));
                int last=direction==1?11:0;
                var score=ShiftTriple(model,32,tone(last-direction),tone(last),tone(6+direction));
                var t=score.Shift.Value;
                if(!NearToe(t.RelativeError,score.Error)||!NearToe(t.PooledError,score.Error)||
                    !NearToe(t.Error,score.Error))throw new Exception("Offset crossed the frequency boundary");
                passed++;
            }
            Check(passed==2,"Alt ve üst sınırı aşan bant kayması, karşı uca veya kenara yığılmadan önceki tahmine dönüyor");
        }

        static void CallShiftClock(){
            var a=SequenceShape(2,3,4);var b=SequenceShape(3,4,5);var c=SequenceShape(4,5,6);
            int edges=0;
            foreach(double origin in new[]{120.125,3000000.25})
            foreach(int link in new[]{0,1})foreach(double delay in new[]{-SampleTime,0,SampleTime}){
                var model=new CallTransition();
                for(int n=0;n<3;n++){
                    double end=origin+.75*n;
                    int reads=0;
                    model.Observe(SequenceClip(n+1,end),n==0?a:n==1?b:c,n+1.1,
                        ()=>n==link&&++reads==2?end+.5+delay:end+.1);
                }
                if(model.Triples!=(delay>0?0:1))throw new Exception("Late context entered the forecast");
                edges++;
            }
            Check(edges==12,"İki geçişin her biri aygıt saatinde ayrı denetlendi. Bir örnek geciken tahmin üçlüye girmiyor");
            var m=new CallTransition();
            for(int i=0;i<6;i++)ShiftTriple(m,i,a,b,c);
            long prior=m.Triples;
            m.Interrupt();
            m.Observe(SequenceClip(20),a,20.1);
            m.Observe(SequenceClip(21),b,21.1);
            m.Observe(SequenceClip(21),a,21.1);
            m.Observe(SequenceClip(19),c,21.2);
            m.Observe(SequenceClip(22),c,22.1);
            if(m.Triples!=prior+1||m.Latest.Value.Shift.Value.Prior!=prior)
                throw new Exception("Duplicate displaced a valid context");
            m.Observe(SequenceClip(30.25+SampleTime),a,30.4);
            m.Observe(SequenceClip(31),b,31.1);
            if(m.Latest.Value.Shift.HasValue)throw new Exception("Old triple shown beyond the gap");
            m.Observe(SequenceClip(32),new byte[36],32.1);
            m.Observe(SequenceClip(33),b,33.1);
            m.Observe(SequenceClip(34,90),c,34.1,()=>90.1);
            m.Observe(SequenceClip(35),a,35.1);
            m.Observe(SequenceClip(35.1),b,35.2);
            m.Observe(SequenceClip(36),c,36.1);
            if(m.Triples!=prior+1||m.Latest.Value.Shift.HasValue)throw new Exception("False continuity");
            m.Clear();
            if(m.Triples!=0||m.Latest.HasValue||ShiftTriple(m,0,a,b,c).Shift.HasValue)
                throw new Exception("Session retained a triple");
            Check(m.Triples==1,"Tekrar ve eski sesler atlanıyor. Uzun ara, geçersiz tayf, saat değişimi ve örtüşme bağlamı kesiyor");
        }

        static void CallShiftChecks(){
            CallShiftReference();
            CallShiftEdges();
            CallShiftClock();
            CallShiftStudy();
        }
    }
}
