using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird GainSequence(string mode,bool late){
            var b=Fresh();var s=b.Attention.Language;
            var words=new List<HeardWord>{Symbol('x'),Symbol('x')};
            for(int i=0;i<64;i++)TrendWord(b,i%2==0?'x':'y',i%2==0,100+20*i);
            var m=b.Mind.Language;var pool=m.ReceptivePool;
            var neuron=MixedWord(b,'x').Receptive;var link=TrendLink(b);
            double lo=0,hi=0;
            for(int i=0;i<32;i++){
                double t=2000+30*i;
                double p=link.Forecast(pool,neuron),q=(double)pool.Present[TrendCue]/pool.Windows[2];
                double zero=q*q-p*p,one=(1-q)*(1-q)-(1-p)*(1-p);
                At(b,t);s.NewCameraSeries(t);CameraView(b,new RoomItem[0],0,TimeSpan.Zero);
                var item=s.Begin(b,"t");
                if(!late)s.Recognized(b,item,words);
                for(int j=1;j<=4;j++){
                    if(mode=="gap"&&(j==2||j==3))continue;
                    var objects=new List<RoomItem>{new RoomItem{Class=42,X=-.2}};
                    if(mode=="split"&&(j==2||j==4)||mode=="tail"&&j==4||mode=="one"&&j==2||
                        (mode=="pair"||mode=="repeat")&&(j==2||j==3))
                        objects.Add(new RoomItem{Class=41,X=.2});
                    double delay=late?2.25:0;
                    At(b,t+1.4*j+delay);
                    CameraView(b,objects.ToArray(),delay,TimeSpan.FromSeconds(mode=="repeat"&&j==3?2:j));
                    s.Tick(b);
                }
                At(b,t+10);if(late)s.Recognized(b,item,words);s.Tick(b);s.Tick(b);
                bool paired=mode=="pair",unknown=mode!="empty"&&!paired;
                var range=link.CameraGain;
                if(mode=="gap"){
                    if(range!=null||pool.Windows[2]!=64||neuron.Trials[2]!=32)throw new Exception("Eksik görüntü puanlandı");
                    continue;
                }
                lo+=unknown?Math.Min(zero,one):paired?one:zero;
                hi+=unknown?Math.Max(zero,one):paired?one:zero;
                if(range.Measured!=i+1||range.Unresolved!=(unknown?i+1:0)||!Near(range.Lower,lo/(i+1))||
                    !Near(range.Upper,hi/(i+1))||pool.Windows[2]!=65+i||pool.Present[TrendCue+1]!=i+1||
                    neuron.Trials[2]!=33+i||link.Hits!=(paired?33+i:32)||link.Probes!=32+i)
                    throw new Exception("Görsel belirsizlik "+mode+" "+i);
            }
            if(!m.Valid(b.Time))throw new Exception("Geçersiz görsel kayıt");
            return b;
        }
        static void CameraGainChecks(string dir){
            CameraGainStudy();
            int openings=0;
            foreach(bool first in new[]{false,true})foreach(bool last in new[]{false,true})
            foreach(double stamp in new[]{-.25,0,.25}){
                var b=CoverageTrial(bird=>{
                    CoverageFrame(bird,.5,last,.5-stamp);
                    CoverageFrame(bird,2);CoverageFrame(bird,4);CoverageFrame(bird,6);
                },false);
                // Without an initial frame only a delayed capture at or before
                // onset can open the trial. Repeat with an existing first hint.
                var s=TrendLink(b).CameraGain;
                if(stamp>0?s!=null:s==null||s.Unresolved!=(last?1:0))throw new Exception("Geciken ilk kare");
                var alt=Fresh();var scenes=alt.Attention.Language;
                for(int i=0;i<40;i++)TrendWord(alt,i%2==0?'x':'y',i%2==0,100+20*i);
                CoverageFrame(alt,-1,first);At(alt,CoverageOrigin);
                var item=scenes.Begin(alt,"t");
                scenes.Recognized(alt,item,new List<HeardWord>{Symbol('x')});
                CoverageFrame(alt,.5,last,.5-stamp);
                CoverageFrame(alt,2);CoverageFrame(alt,4);CoverageFrame(alt,6);
                At(alt,CoverageOrigin+10);scenes.Tick(alt);
                bool uncertain=first!=last&&(last||stamp>0);
                if(TrendLink(alt).CameraGain.Unresolved!=(uncertain?1:0))throw new Exception("Açılışta bekleyen tek kare");
                openings++;
            }
            Check(openings==12,"Geciken son açılış karesi eski tekil işareti güncelliyor, sözden sonra gelen boş kare geçmişi değiştirmiyor");
            var target=GainSequence("one",false);var single=TrendLink(target);
            foreach(bool late in new[]{false,true})foreach(string mode in new[]{"empty","one","tail","split","repeat","pair","gap"}){
                var b=GainSequence(mode,late);var link=TrendLink(b);
                if(mode=="gap")continue;
                var other=MixedWord(b,'x').Receptive.Links.Single(l=>l.Cue==TrendCue+1);
                if(other.Hits!=32||other.CameraGain.Measured!=31||other.CameraGain.Unresolved!=0||
                    mode!="pair"&&(link.Advantage!=single.Advantage||link.Trend.LogOdds!=single.Trend.LogOdds||
                    link.Trend.Rate!=single.Trend.Rate))throw new Exception("İkinci nesne ya da öğrenme etkilenmiş");
            }
            var range=single.CameraGain;
            Check(range.Lower<0&&range.Upper>0&&range.Unresolved==32,
                "Tekil işaretlerin yorumu puanın işaretini değiştirebiliyor, ikinci nesne ve öğrenme aynı kalıyor");
            var storage=new Store(Path.Combine(dir,"gorsel-puan"));storage.Save(target);
            var copy=Store.Read(storage.FileName);var recovered=TrendLink(copy).CameraGain;
            Check(recovered.Measured==32&&recovered.Unresolved==32&&recovered.Lower==range.Lower&&recovered.Upper==range.Upper,
                "Yalnız yeni sınamaların belirsizliği ve iki ortalama uç kayıttan geri geliyor");
            var xml=XDocument.Load(storage.FileName);xml.Descendants("CameraGain").Remove();
            var file=Path.Combine(dir,"araliksiz.xml");xml.Save(file);var legacy=Store.Read(file);
            Check(TrendLink(legacy).CameraGain==null&&TrendLink(legacy).Advantage==single.Advantage,
                "Eski puanlara geriye dönük kamera kanıtı eklenmiyor");
            recovered.Unresolved=33;bool invalid=!copy.Mind.Language.Valid(copy.Time);
            recovered.Unresolved=0;invalid&=!copy.Mind.Language.Valid(copy.Time);
            recovered.Unresolved=32;recovered.Lower=double.NaN;
            Check(invalid&&!copy.Mind.Language.Valid(copy.Time),"Olanaksız belirsizlik sayısı, aralık ve sonlu olmayan puan reddediliyor");
        }
    }
}
