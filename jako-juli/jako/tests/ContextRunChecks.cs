using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        enum RunHistory { Stable, Quiet, Reversed, Noisy, Independent, Equal, UnrelatedLater, SplitAgain }

        static void ContextRunChecks(){
            foreach(RunHistory mode in Enum.GetValues(typeof(RunHistory))){
                int sequences=0,starts=0,count=0;
                double first=0,loss=0,early=0,context=0;
                foreach(double rate in new[]{.7,1,1.25})foreach(int width in new[]{8,16,32,64})
                for(int seed=0;seed<8;seed++){
                    var net=new SensoryCircuit();var rng=new Random(1949+seed);
                    for(int i=0;i<768;i++){
                        bool face=((i/width)%2==0)^(seed%2==1);
                        int prior=face?FaceCue:SoundCue;
                        bool head=face;
                        if(mode==RunHistory.Reversed&&i>=384)head=!face;
                        if(mode==RunHistory.Noisy&&rng.NextDouble()<.2)head=!face;
                        if(mode==RunHistory.Independent||mode==RunHistory.UnrelatedLater&&i>=384)head=rng.NextDouble()<.5;
                        if((mode==RunHistory.Equal||mode==RunHistory.SplitAgain)&&i>=384)head=true;
                        if(mode==RunHistory.SplitAgain&&i>=576)head=!face;
                        int target=head?HeadCue:mode==RunHistory.Quiet?-1:BeakCue;
                        // Evaluate before learning. With head vs silence the
                        // unassigned mass is the forecast of a quiet interval.
                        if(i>=384){
                            double probability=target<0?1-PredictCue(net,prior,NearCue,HeadCue):
                                PredictCue(net,prior,NearCue,target);
                            double error=(1-probability)*(1-probability);
                            if(i<416)early+=error/32;
                            if(i>=576){
                                if(i%width==0){
                                    first+=probability;starts++;
                                    context+=net.Find(prior,NearCue).Influence;
                                }
                                loss+=error;count++;
                            }
                        }
                        net.Update(prior,NearCue,new SensoryPulse(target,.45),rate);
                    }
                    if(!net.Valid()||net.Find(-1,NearCue).Trials!=768||
                        net.Find(FaceCue,NearCue).Trials!=384||net.Find(SoundCue,NearCue).Trials!=384)
                        throw new Exception("Bağlam geçmişi veya deneme sayısı bozuk");
                    sequences++;
                }
                first/=starts;loss/=count;context/=starts;early/=sequences;
                Console.WriteLine("    {0} · ilk tahmin {1:F4}, son hata {2:F5}, geçiş hatası {3:F5}, bağlam güveni {4:F4}",
                    mode,first,loss,early,context);
                bool ok;
                switch(mode){
                    case RunHistory.Quiet:case RunHistory.Stable:ok=first>.97&&loss<.001;break;
                    case RunHistory.Reversed:ok=first>.94&&loss<.005&&early<.12;break;
                    case RunHistory.Noisy:ok=loss<.215&&context<.45;break;
                    case RunHistory.Independent:ok=Math.Abs(first-.5)<.04&&context<.04&&loss<.28;break;
                    case RunHistory.UnrelatedLater:ok=Math.Abs(first-.5)<.04&&context<.10&&loss<.28;break;
                    case RunHistory.Equal:ok=first>.99&&loss<.001;break;
                    default:ok=first>.70&&loss<.04;break;
                }
                if(!ok||sequences!=96)throw new Exception("Bağlama bağlı duyusal beklenti "+mode);
            }
            Check(true,"768 dizide uzun tekrarlar, değişim, sessizlik ve bağımsız sonuçlar ayrı sınanıyor");
            ContextRunEvidence();
        }

        static void ContextRunEvidence(){
            // Equal predictions cannot distinguish the predictors. Their
            // weights must still change when an unexpected event arrives.
            var c=CueHistory(20,false,false);
            var pair=c.Find(FaceCue,NearCue);var direct=c.Find(-1,NearCue);
            Array.Copy(pair.Weights,direct.Weights,pair.Weights.Length);
            double before=pair.Advantage,square=pair.MeanSquare,power=pair.SamplePower,head=pair.Weights[HeadCue];
            c.Update(FaceCue,NearCue,new SensoryPulse(BeakCue,.5),1);
            Check(before>0&&pair.Advantage==before&&pair.MeanSquare==square&&pair.SamplePower==power&&
                pair.Weights[HeadCue]<head&&pair.Weights.SequenceEqual(direct.Weights),
                "Aynı tahminde karşılaştırma ortalamaları korunuyor, iki bağlantı da yeni sonucu öğreniyor");

            // Exercise actual onset and expiry paths. Stop short of the full
            // horizon on the final pass and verify it does not count as quiet.
            var net=new SensoryCircuit();
            for(int i=0;i<512;i++){
                bool face=i/32%2==0;
                CueTrial(net,face?FaceCue:SoundCue,face?HeadCue:-1,10,face?2:6.5,true);
            }
            var quiet=net.Find(SoundCue,NearCue);
            double prior=quiet.Advantage;
            CueTrial(net,SoundCue,-1,10,6,true);
            Check(net.Valid()&&net.Find(-1,NearCue).Trials==512&&quiet.Trials==256&&quiet.Advantage==prior&&
                PredictCue(net,FaceCue,NearCue,HeadCue)>.97&&PredictCue(net,SoundCue,NearCue,HeadCue)<.03,
                "Yapay duyusal dizide tam sessizlik öğreniliyor, eksik aralık ve yinelenen kare ek kanıt vermiyor");
        }
    }
}
