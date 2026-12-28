using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static RoomItem MaskCue(RoomItem item,int mask){
            if((mask&1)!=0)Array.Clear(item.Attributes,0,Appearance.Hues);
            if((mask&2)!=0)item.Contour=null;
            return item;
        }
        static void PartialCueChecks(){
            // None of these three classes was seen during word learning.
            // The first rival shares the colour, the second the contour.
            int resolved=0,ambiguous=0,unchanged=0;
            foreach(bool reversed in new[]{false,true}){
                var b=MixedLearning(reversed,false);var mem=b.Mind.Language;
                string colour=reversed?"k":"i";
                int seed=b.Seed;var intent=b.Mind.Intention;var action=b.Action;
                var links=mem.Entries.SelectMany(w=>w.Concepts.Support).ToArray();
                double mass=mem.ContextFrequency.Mass;
                foreach(bool swap in new[]{false,true})
                for(int target=0;target<4;target++)
                for(int first=0;first<4;first++)
                for(int second=0;second<4;second++){
                    var scene=new[]{MaskCue(Cutout(61,0,0,74),target),MaskCue(Cutout(62,0,1,86),first),
                        MaskCue(Cutout(63,1,0,70),second)};
                    if(swap)Array.Reverse(scene);
                    PresentField(b,scene,b.ObservationTime+35);
                    bool certain=target==0&&(first&2)==0&&(second&1)==0;
                    int expected=certain?61:-1;
                    if(FieldProbe(b,colour+"s")!=expected||FieldProbe(b,colour)!=-1||FieldProbe(b,"s")!=-1)
                        throw new Exception("Eksik özelliklerin olası tamamlamaları ayrışmadı");
                    if(certain)resolved++;else ambiguous++;
                    int visits=mem.VisualCodes.Colours.Sum(c=>c.Visits)+mem.VisualCodes.Contours.Sum(c=>c.Visits);
                    CameraView(b,scene);CameraView(b,scene);
                    if(FieldProbe(b,"s"+colour+"s"+colour)==expected&&
                        visits==mem.VisualCodes.Colours.Sum(c=>c.Visits)+mem.VisualCodes.Contours.Sum(c=>c.Visits))unchanged++;
                    At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);
                }
                if(seed!=b.Seed||intent!=b.Mind.Intention||action!=b.Action||mass!=mem.ContextFrequency.Mass||
                    !links.SequenceEqual(mem.Entries.SelectMany(w=>w.Concepts.Support)))
                    throw new Exception("Gönderge çıkarımı öğrenme veya eylem seçimine karıştı");
            }
            Check(resolved==16&&ambiguous==240,
                "256 görünümde iki öğrenilen ipucu yalnız tüm olası tamamlamalarda aynı yeni nesneye uyuyorsa birleşiyor");
            Check(unchanged==256,"Aynı kare, ters sözcük sırası ve yinelenen sesler yeni kanıt veya farklı gönderge üretmiyor");
            PartialCueMarginChecks();
        }
        static void PartialCueMarginChecks(){
            int cases=0;
            // Legacy and current cues can coexist after loading an older
            // memory. The rival lacks a colour and has graded aspect evidence.
            for(int prior=0;prior<4;prior++){
                var b=AttributeStudy(4,false);
                if((prior&1)!=0)Learned(b,'x').Attributes.Concepts=new VisualLinks();
                if((prior&2)!=0)Learned(b,'p').Attributes.Concepts=new VisualLinks();
                foreach(bool swap in new[]{false,true})
                foreach(double amount in new[]{.02,.35,.98,1.0}){
                    var rival=Stimulus(62,1,-1);
                    Array.Clear(rival.Attributes,0,Appearance.Hues);
                    rival.Attributes[Appearance.Hues]=amount;
                    rival.Attributes[Appearance.Hues+1]=1-amount;
                    var scene=new[]{rival,Stimulus(61,0,-1),Stimulus(63,0,1)};
                    if(swap)Array.Reverse(scene);
                    PresentField(b,scene,b.ObservationTime+35);
                    if(FieldProbe(b,"xp")!=(amount<.5?61:-1)||FieldProbe(b,"x")!=-1)
                        throw new Exception("Rakibin okunamayan rengi, ölçülen oranın sınırını değiştirdi");
                    At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);cases++;
                }
            }
            Check(cases==32,"32 eski, yeni ve karma bellekte kısmi oran kanıtı korunuyor, yakın rakip belirsiz kalıyor");
        }
    }
}
