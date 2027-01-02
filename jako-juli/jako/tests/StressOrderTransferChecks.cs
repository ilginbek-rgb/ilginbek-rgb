using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent, individual-row calculation. Orthogonalize the
        // design columns within each gap using their original observations.
        // The last row is the unscored query. It has zero fitting weight.
        static double? TransferOrderBatch(List<OrderRow> history,OrderRow query,double width,out double residual){
            residual=0;
            var groups=new Dictionary<int,List<int>>();
            double a=0,b=0,c=0,d=0;
            double[] age=new double[history.Count];
            for(int i=0;i<history.Count;i++){
                var r=history[i];
                double w=r.Weight*Math.Pow(.97,(history.Count-1-i)/10.0);
                age[i]=w;
                if(r.Gap==query.Gap){
                    if(r.Same){a+=w;b+=w*w;}else{c+=w;d+=w*w;}
                    continue;
                }
                if(!groups.ContainsKey(r.Gap))groups.Add(r.Gap,new List<int>());
                groups[r.Gap].Add(i);
            }
            if(a>=1&&c>=1&&a*a>=6*b&&c*c>=6*d)return null;
            if(a+c>=1&&(a+c)*(a+c)>=6*(b+d)&&2*(a+c)*Math.Min(a,c)<b+d)return null;
            a=b=c=d=0;
            double power=0,cross=0,departure=0;
            foreach(var pair in groups){
                double near=1-Math.Abs(Math.Log(pair.Key)-Math.Log(query.Gap))/(width*Math.Log(2));
                if(near<=1e-14)continue;
                int n=pair.Value.Count;
                var m=new double[n+1,7];var w=new double[n+1];double total=0;
                for(int i=0;i<=n;i++){
                    var row=i==n?query:history[pair.Value[i]];
                    var columns=row.Design;
                    for(int j=0;j<6;j++)m[i,j]=columns[j];
                    m[i,6]=row.Same?1:0;
                    if(i<n){w[i]=age[pair.Value[i]];total+=w[i];}
                }
                bool supported=true;
                for(int j=0;j<6;j++){
                    double norm=0;
                    for(int i=0;i<n;i++)norm+=w[i]*m[i,j]*m[i,j];
                    if(norm<1e-16*total){
                        if(Math.Abs(m[n,j])>1e-7)supported=false;
                        continue;
                    }
                    for(int k=j+1;k<7;k++){
                        double dot=0;
                        for(int i=0;i<n;i++)dot+=w[i]*m[i,j]*m[i,k];
                        for(int i=0;i<=n;i++)m[i,k]-=dot/norm*m[i,j];
                    }
                }
                if(!supported||Math.Abs(m[n,6])>1+1e-10)continue;
                double variance=0;
                for(int i=0;i<n;i++)variance+=w[i]*m[i,6]*m[i,6];
                if(variance<=1e-10*total)continue;
                for(int i=0;i<n;i++){
                    var row=history[pair.Value[i]];
                    double portion=w[i]*near*4*variance/total;
                    if(row.Same){a+=portion;b+=portion*portion;}else{c+=portion;d+=portion*portion;}
                    double z=m[i,6];
                    power+=portion*z*z;departure+=portion*z*z*m[n,6];
                    cross+=portion*z*row.Error;
                }
            }
            if(a<1||c<1||a*a<6*b||c*c<6*d)return null;
            residual=departure/power;
            return residual*cross/(1+power);
        }

        static void TransferOrderContinuity(){
            var m=new StressCourse();var rng=new Random(668772);
            int t=0;
            for(int i=0;i<320;i++)
                SignalSequence(m,t+=8,.27+.22*rng.NextDouble(),.823,rng.Next(2)==0,rng.Next(2)==1,.8);
            // Twice the interval has zero proximity. Only a completed
            // neighbour should support the next query at nine seconds.
            SignalSequence(m,t+=16,.3,.823,true,false,.8);
            var first=m.Trend.Value.Peak.Value.Detail.Value;
            if(first.Order.HasValue||first.Borrowed.HasValue)throw new Exception("Distant neighbour");
            for(int i=0;i<3;i++){
                t+=9;
                m.Open(SoundCue,t+.1,.8);
                double second=SignalStep(.3,.823);
                m.Sample(t+1,.3);m.Sample(t+2,second,.003*(.823-.65)*.7,.823);
                var frozen=m.PendingPeak.Value.Detail.Value;
                if(frozen.Borrowed.HasValue!=(i!=1)||frozen.Order.HasValue)
                    throw new Exception("Wrong transfer across interruption");
                for(int j=0;j<20;j++)m.Sample(t+2,second,.003*(.823-.65)*.7,.823);
                m.Sample(t+3,.31);m.Sample(t+4,.3);m.Sample(t+5,.3+.0001*i);
                if(!frozen.Equals(m.PendingPeak.Value.Detail.Value))
                    throw new Exception("Transfer changed after repeat or outcome");
                if(i==0){m.Cancel();continue;}
                m.Close(SoundCue,t+5.25);
                if(!frozen.Equals(m.Trend.Value.Peak.Value.Detail.Value))
                    throw new Exception("Revision during confirmation");
            }
            // Only a single order has occurred at this new interval.
            // Once it is well represented, outside gaps must not rescue it.
            for(int i=0;i<12;i++)
                SignalSequence(m,t+=9,.3,.823,false,false,.8);
            var last=m.Trend.Value.Peak.Value.Detail.Value;
            if(last.Borrowed.HasValue||last.Order.HasValue)throw new Exception("Known one-sided gap");
            m.Clear();
            SignalSequence(m,t+=8,.3,.823,false,false,.8);
            Check(!m.Trend.Value.Peak.HasValue,"Tekrarlanan ölçüm, kesinti ve tek yönlü geçmiş yeni bir zaman karşılaştırması oluşturmuyor");
        }

        static void TransferOrderReference(){
            var m=new StressCourse();var rng=new Random(145692);
            var events=new[]{new List<OrderRow>(),new List<OrderRow>()};
            var scores=new[]{new List<TrendEvent>(),new List<TrendEvent>()};
            var recent=new[]{new List<TransferRow>(),new List<TransferRow>()};
            double revisionError=0;int revised=0,paired=0;
            int t=0,lastInput=0,found=0,compared=0,exact=0,absent=0,different=0;
            double prior=0,weight=0,worst=0;
            for(int i=0;i<960;i++){
                int gap=i%6==0?13:rng.Next(8,33),input=rng.Next(2);
                t+=gap;
                double w=.45+.55*rng.NextDouble(),peak=.82+.001*rng.Next(6);
                bool same=lastInput==input;
                SignalSequence(m,t,.31+.1*rng.NextDouble(),peak,input==1,
                    rng.NextDouble()<(same==(gap<21)?.8:.2),w);
                var outcome=m.Trend.Value;
                var f=outcome.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                if(f.Blend.HasValue&&f.Blend.Value.Comparable){
                    double start=f.Blend.Value.Adaptive;
                    var row=new OrderRow{Gap=gap,Same=same,Weight=w*weight,Peak=peak,OldPeak=prior,
                        Error=outcome.LastChange-start};
                    var history=events[input];var log=scores[input];
                    double departure,ignored;
                    var wide=TransferOrderBatch(history,row,1,out departure);
                    var close=TransferOrderBatch(history,row,.5,out ignored);
                    var observation=new TransferRow{Same=same,Weight=row.Weight,Observed=outcome.LastChange,
                        Prior=f.Borrowed,Revision=f.Revision,Departure=departure};
                    revisionError=Math.Max(revisionError,RevisionBatch(recent[input],observation));
                    recent[input].Add(observation);
                    if(f.Revision.HasValue)revised++;
                    if(f.Revision.GetValueOrDefault().Comparable)paired++;
                    if(wide.HasValue!=f.Borrowed.HasValue||f.Order.HasValue&&wide.HasValue)
                        throw new Exception("Wrong transfer coverage at "+i+" / "+gap);
                    if(f.Order.HasValue)exact++;
                    if(wide.HasValue){
                        var p=f.Borrowed.Value;
                        revisionError=Math.Max(revisionError,Math.Abs(p.OrderDeparture-departure));
                        if(p.Level!=start||f.OrderGap!=gap||f.PreviousWord!=(lastInput==1)||
                            f.CurrentWord!=(input==1))throw new Exception("Wrong borrowed reference");
                        worst=Math.Max(worst,Math.Abs(p.Common-start-wide.Value));
                        worst=Math.Max(worst,Math.Abs(p.Local-start-(close??wide.Value)));
                        if(!close.HasValue)absent++;
                        if(p.Common!=p.Local)different++;
                        if(p.Comparable){
                            TrendOptimum(log,0,p);compared++;
                            if(!CareReading.CourseReport(m,t+5.25).Contains("benzer sürelerden tahmin"))
                                throw new Exception("Unlabelled transfer");
                        }
                        found++;
                    }
                    history.Add(row);
                    log.Add(new TrendEvent{Before=f.Borrowed,Weight=row.Weight,Last=outcome.LastChange});
                }
                weight=w;prior=peak;lastInput=input;
            }
            Console.WriteLine("    Across reference {0} scored {1} different {2} narrow missing {3} exact {4} max {5:E6}",
                found,compared,different,absent,exact,worst);
            Console.WriteLine("    Revision reference {0} paired {1} max {2:E6}",revised,paired,revisionError);
            Check(revised>100&&paired>50&&revisionError<1e-9,
                "Yakın geçmiş ve karışım katsayıları önceki gözlemlerden bağımsız olarak yeniden hesaplanabiliyor");
            Check(found>350&&compared>300&&different>200&&absent>0&&exact>60&&worst<1e-10,
                "Farklı sürelerden gelen sıra tahminleri ayrı hesapla uyuşuyor. Aynı gözlem iki kez sayılmıyor");
        }
    }
}
