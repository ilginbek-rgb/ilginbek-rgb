using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PartialRecallChecks(){
            var original=BandTest(1);var partial=new float[VisualEngram.Count];
            int measured=0,wrong=0;double error;
            for(int mask=0;mask<65536;mask++){
                int count=0;
                for(int bit=0;bit<16;bit++){
                    bool visible=(mask&(1<<bit))!=0;
                    if(visible)count++;
                    for(int k=bit*8;k<bit*8+8;k++)partial[k]=visible?.37f*original[k]:0;
                }
                bool ok=VisualRecall.CompareVisible(original,partial,out error);
                if(ok)measured++;
                if(ok!=(count>=6)||ok&&!Near(error,0))wrong++;
            }
            Check(wrong==0&&measured==58651,"65.536 örtüde aynı görünür yönler değişen sinyal gücüyle hata üretmiyor");
            var left=(float[])original.Clone();var right=(float[])original.Clone();
            Array.Clear(left,64,64);Array.Clear(right,0,64);
            Check(!VisualRecall.CompareVisible(left,right,out error)&&!VisualRecall.CompareVisible(right,left,out error)&&
                !VisualRecall.CompareVisible(null,original,out error),
                "İki ayrı yarım görüntü ortak hücre olmadan başarı veya hata sayılmıyor");
            int tested=0,unscored=0;
            foreach(int n in new[]{16,12,8,6,5,0})foreach(bool changed in new[]{false,true}){
                var b=Fresh();var p=SpeakerOwner(b);b.Attention.Speaker.Enabled=false;
                var memory=b.Mind.Language;var token=Symbol('k');var scene=new double[LanguageMemory.Dimensions];
                At(b,100);memory.Learn(b,new[]{token},scene,100,"a",p);
                At(b,140);memory.Learn(b,new[]{token},scene,140,"b",p);
                b.VisiblePerson=null;b.PersonSeen=false;
                var recall=b.Attention.Recall;recall.Clear();At(b,150);recall.Cue(b,150,150,memory.Lookup(token.Key).Voice.Number);
                var view=BandTest(changed?0:1);Array.Clear(view,n*8,128-n*8);
                if(n>0)FaceModel.Normalize(view);
                int seed=b.Seed;var action=b.Action;var identity=p.Vector.ToArray();
                At(b,151);recall.See(b,p,p.Vector,view,151);
                var link=p.SoundLinks.Single();int expected=n>=6?1:0;
                if(p.Engram.Tests!=expected||link.Probes!=expected||!Near(p.Engram.Error,link.PredictionError)||
                    (changed&&expected==1?p.Engram.Error<.55:!Near(p.Engram.Error,0))||
                    !identity.SequenceEqual(p.Vector)||b.Seed!=seed||b.Action!=action)
                    throw new Exception("Görsel ve işitsel karşılaştırma uyuşmuyor · "+n+" · "+changed);
                if(link.Probes==0)unscored++;else tested++;
            }
            Check(tested==8&&unscored==4,"Gecikmeli 12 karşılaşmada görünür çelişki korunuyor, eksik bölge sözcük bağlantısını cezalandırmıyor");
        }
    }
}
