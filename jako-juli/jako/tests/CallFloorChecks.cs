using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void CallFloorChecks(){
            var rows=CallFloorSweep();
            Check(rows.Length==920&&rows.All(r=>r[2]==0&&r[4]==1&&r[6]==2),
                "920 seyrek spektrumda sıfır kodlu kanallar ölçülmemiş bantlara enerji eklemiyor");
            Check(rows.All(r=>Near(r[3],2.0/3)&&r[5]==2),
                "İki zayıf bölüm yer değiştirince 920 örneğin tamamında çağrı izleri ayrılıyor");

            // Independent calculation for two measured bins. At the lower
            // boundary code 1 must still count, including at a gap of 75.
            int cases=0;
            for(int peak=30;peak<=90;peak++)
                for(int level=0;level<=peak;level++){
                    var spectrum=new byte[9*WordVoice.Width];
                    for(int i=0;i<9;i++){
                        int start=i*WordVoice.Width+1;
                        spectrum[start+12]=(byte)(i<6?85:peak);
                        if(i>=6)spectrum[start+28]=(byte)level;
                    }
                    var shape=PeerCall.FromSpectrum(spectrum);
                    int at=2*PeerCall.Bands;
                    double w=level>0&&peak-level<=75?Math.Pow(10,(level-peak)*84.0/(255*20)):0;
                    if(shape[at+3]!=Math.Round(255/(1+w))||shape[at+7]!=Math.Round(255*w/(1+w))||
                        shape.Skip(at).Count(n=>n>0)!=(w>0?2:1))
                        throw new Exception("Ölçülmüş zayıf bant veya taban uyuşmuyor");
                    cases++;
                }
            Check(cases==3721,"3.721 ikili ölçümde taban, ilk pozitif kod ve bağıl kesim ayrı kalıyor");

            var gain=CallGainSweep();
            Check(gain.Length==216&&gain.All(r=>r[4]<.01&&r[5]==1),
                "216 yapay dalga biçiminde genlik dört katına çıktığında uzaklık 0,01 altında kalıyor");
            Check(gain.All(r=>r[6]>.90&&r[7]==2),
                "Aynı genlik deseni taşıyan 3.000 Hz aralıklı kontroller ayrı kalıyor");
        }
    }
}
