using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void CueRangeChecks(){
            foreach(int changed in new[]{108,275}){
                int stable=changed==108?275:108;
                var local=new MatchHistory();var joint=new MatchHistory();var duplicate=new MatchHistory();
                var frequent=new MatchHistory();
                for(int i=0;i<48;i++){
                    frequent.Review(frequent.Probe(i%4!=3?changed:stable,i%8<4?.34:.06),i%8<4?.8:0);
                    int frames=i%2==0?changed:stable;
                    bool far=i%4<2;
                    foreach(var h in new[]{local,joint,duplicate})
                        h.Review(h.Probe(frames,far?.34:.06),far?.8:0);
                }
                double start=local.Probe(changed,.34).At;
                var frozen=local.Probe(stable,.34);
                int preserved=0,learned=0;
                for(int i=0;i<40;i++){
                    bool region=i%2==0,far=i%4<2;
                    int frames=region?changed:stable;
                    double gap=far?.32:.08,result=(far^region)?.8:0;
                    var now=local.Probe(frames,gap);
                    var replay=duplicate.Probe(frames,gap);
                    if(now.Match.Since!=replay.Match.Since||now.Match.Supported!=replay.Match.Supported||
                        !Near(now.Match.Weight,replay.Match.Weight))throw new Exception("Tekrar güveni değiştirdi");
                    if(!region&&now.Match.Since==0&&now.Match.Supported&&now.Match.Weight==frozen.Match.Weight&&
                        Math.Abs(result-local.Memory.Estimate(now,local.Prior))<.12)preserved++;
                    if(region&&i>=30&&Math.Abs(result-local.Memory.Estimate(now,local.Prior))<.12)learned++;
                    local.Review(now,result);
                    frequent.Review(frequent.Probe(frames,gap),result);
                    var trial=new TrialError();
                    for(int k=0;k<8;k++)duplicate.Review(replay,result,trial);
                    joint.Review(joint.Probe(frames,gap),far?0:.8);
                    if(i==0)Check(local.Probe(changed,gap).Match.Weight<frozen.Match.Weight&&
                        local.Probe(changed,gap).Match.Since==0&&local.Probe(stable,gap).Match.Weight==frozen.Match.Weight,
                        "Tek ses çelişkisi yalnız benzer sürelerin güvenini geçici azaltıyor · "+changed);
                    if(i==2)Check(joint.Probe(changed,gap).Match.Since==start&&joint.Probe(stable,gap).Match.Since==start&&
                        local.Probe(stable,gap).Match.Since==0,
                        "İki sürenin de çeliştiği bağımsız örnekler ortak değişimi destekliyor · "+changed);
                    // In a balanced history the conditional mean can adapt
                    // before a reset. A stronger initial contrast also tests
                    // actual retirement, separate from temporary uncertainty.
                    if(i==6)Check(frequent.Probe(changed,gap).Match.Since==start&&
                        frequent.Probe(stable,gap).Match.Since==0&&local.Probe(changed,gap).Match.Weight<.2&&
                        local.Probe(stable,gap).Match.Since==0,
                        "Tek süre aralığındaki kalıcı değişim öteki aralığın geçmişini kesmiyor · "+changed);
                }
                Check(preserved==20&&learned==5&&duplicate.Checks==local.Checks&&duplicate.Memory.Count==24&&
                    Near(local.Estimate(changed,.32),duplicate.Estimate(changed,.32)),
                    "Sekiz tekrarla da aynı sonuç alınıyor, güvenilir süre korunurken diğeri yeniden öğreniliyor · "+changed);
            }
        }
    }
}
