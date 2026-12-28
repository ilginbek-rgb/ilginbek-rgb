using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static WordExperience MixedWord(Bird b,char key){return b.Mind.Language.Lookup(Symbol(key).Key);}
        static void MixedSample(Bird b,double time,bool present,params char[] keys){
            At(b,time);var scene=new double[LanguageMemory.Dimensions];scene[TrendCue]=present?1:0;
            b.Mind.Language.Learn(b,keys.Select(Symbol).ToArray(),scene,time,"mix",null,null,null,ReceptiveMemory.Camera);
        }
        static ReceptiveSynapse MixedLink(ReceptiveNeuron unit){return unit.Links.Single(l=>l.Cue==TrendCue);}
        static void MixedWindowChecks(string dir){
            int count=0;double gain=0;
            foreach(int delay in new[]{3,10,11})foreach(string mode in new[]{"none","hit","miss","all"})
            foreach(bool reversed in new[]{false,true}){
                var b=Fresh();var m=b.Mind.Language;var pool=m.ReceptivePool;
                for(int i=0;i<64;i++){
                    double t=100+i*30;int k=i/2;bool a=i%2==0,hit=a?k%4!=3:k%2==0;
                    MixedSample(b,t,k%2==0,'z');
                    bool repeat=a&&(mode=="all"||mode=="hit"&&hit&&k!=0||mode=="miss"&&!hit);
                    if(!repeat)MixedSample(b,t+delay,hit,a?'x':'y');
                    else if(reversed)MixedSample(b,t+delay,hit,'z','x','x');
                    else MixedSample(b,t+delay,hit,'x','z','z');
                }
                var x=MixedWord(b,'x').Receptive;var y=MixedWord(b,'y').Receptive;var z=MixedWord(b,'z').Receptive;
                var link=MixedLink(x);if(count==0)gain=link.Advantage;
                int omitted=delay>=10?0:mode=="hit"?23:mode=="miss"?8:mode=="all"?32:0;
                int positives=delay>=10?0:mode=="hit"?23:mode=="all"?24:0;
                if(pool.Windows[2]!=128||pool.Present[TrendCue]!=72||link.Hits!=24||link.Probes!=31||x.Trials[2]!=32||
                    !Near(link.Weight(pool,x),3.0/14)||!Near(MixedLink(y).Weight(pool,y),-1.0/14)||
                    !Near(link.Advantage,gain)||z.Windows(pool,2)!=128-omitted||z.Present(pool,TrendCue)!=72-positives||
                    (delay<10&&z.Trials[2]!=64)||!m.Valid(b.Time))throw new Exception("Karışık ifade "+mode+" "+delay);
                count++;
            }
            Check(count==24,"24 dizide eşlik eden tekrarın zamanı ve sırası X ile Y’nin bağını değiştirmiyor");
            MixedPersistence(dir);MixedDeliveryChecks();
        }
        static void MixedPersistence(string dir){
            var b=Fresh();var store=new Store(Path.Combine(dir,"karisik"));
            MixedSample(b,100,false,'z');MixedSample(b,103,true,'x','z','z');
            MixedSample(b,120,false,'y');store.Save(b);
            var first=Store.Read(store.FileName);var unit=MixedWord(first,'z').Receptive;
            Check(unit.Links.Count==0&&unit.Excluded.Count(TrendCue)==1&&unit.Excluded.Windows.SequenceEqual(new long[]{1,0,1}),
                "Bağ kurulmadan önceki tekrar kayıttan sonra da yokluk sayılmıyor");
            foreach(var bird in new[]{b,first}){
                MixedSample(bird,140,true,'z');MixedSample(bird,160,false,'y');
                MixedSample(bird,180,true,'z');
            }
            var pool=first.Mind.Language.ReceptivePool;var link=MixedLink(unit);
            var direct=MixedWord(b,'z').Receptive;
            Check(link.Hits==2&&link.Probes==1&&unit.Trials[2]==3&&unit.Windows(pool,2)==5&&unit.Present(pool,TrendCue)==2&&
                Near(link.Weight(pool,unit),2.0/13)&&Near(link.Forecast(pool,unit),6.0/13)&&
                Near(link.Advantage,MixedLink(direct).Advantage),"Yeni bağ yalnız uygun geçmişle puanlanıyor, kayıt dönüşünde tahmin korunuyor");
            store.Save(first);
            var copy=Store.Read(store.FileName);
            var skip=MixedWord(copy,'z').Receptive.Excluded;
            skip.Present.Add(skip.Present[0]);bool duplicate=!copy.Mind.Language.Valid(copy.Time);
            skip.Present.RemoveAt(1);skip.Present[0].Hits=2;bool tooMany=!copy.Mind.Language.Valid(copy.Time);
            skip.Present[0].Hits=1;skip.Windows[2]=0;
            Check(duplicate&&tooMany&&!copy.Mind.Language.Valid(copy.Time),"Yinelenen ve ölçümü aşan dışlama sayaçları reddediliyor");
            var legacy=Fresh();MixedSample(legacy,100,true,'z');var m=legacy.Mind.Language;
            MixedWord(legacy,'z').Receptive=new ReceptiveNeuron();m.ReceptivePool=new ReceptiveMemory();
            MixedSample(legacy,103,true,'x','z');var oldStore=new Store(Path.Combine(dir,"eski-alici"));oldStore.Save(legacy);
            var restored=MixedWord(Store.Read(oldStore.FileName),'z').Receptive;
            Check(restored.Trials.Sum()==0&&restored.Excluded.Count(TrendCue)==1,"Önceden alıcı kaydı olmayan izde ilk dışlama saklanıyor, yapay deneme eklenmiyor");
        }
        static void MixedDeliveryChecks(){
            int n=0;
            foreach(bool slow in new[]{false,true})foreach(bool available in new[]{false,true})foreach(bool present in new[]{false,true}){
                var b=Fresh();var scenes=b.Attention.Language;
                MixedSample(b,CoverageOrigin-3,false,'z');
                CoverageFrame(b,0);var item=scenes.Begin(b,"m",false,true);
                var tokens=new List<HeardWord>{Symbol('z'),Symbol('x'),Symbol('z')};
                if(!slow)scenes.Recognized(b,item,tokens);
                if(available){CoverageFrame(b,2);CoverageFrame(b,4,present);}
                At(b,CoverageOrigin+7);scenes.Tick(b);
                if(available)CoverageFrame(b,7.25,present,1.5);
                At(b,CoverageOrigin+10);if(slow)scenes.Recognized(b,item,tokens);
                scenes.Tick(b);scenes.Tick(b);
                var x=MixedWord(b,'x').Receptive;var z=MixedWord(b,'z').Receptive;var pool=b.Mind.Language.ReceptivePool;
                if(!x.Trials.SequenceEqual(new long[]{1,1,available?1:0})||!z.Excluded.Windows.SequenceEqual(x.Trials)||
                    z.Windows(pool,2)!=1||z.Present(pool,TrendCue)!=0||z.Trials[2]!=1||
                    z.Excluded.Count(TrendCue)!=(available&&present?1:0)||x.Links.Any(l=>l.Cue==TrendCue)!=(available&&present)||
                    available&&present&&(MixedLink(x).Company.Measured!=1||MixedLink(x).Company.MinimumOmissions()!=0)||
                    !b.Mind.Language.Valid(b.Time))throw new Exception("Kamera dışlaması "+slow+" "+available+" "+present);
                n++;
            }
            Check(n==8,"Sekiz gecikme ve kamera koşulunda tekrarlanan sözcük aynı pencereden ikinci kanıt almıyor");
        }
    }
}
