using System;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void PeerClockChecks(){
            int cases=0;
            foreach(double tail in new[]{.28,.301,1.02})
            foreach(double origin in new[]{100.13,1999.9,3000000.25})
            foreach(int queued in new[]{0,640,4480})foreach(double dt in new[]{0,.016,.08})
            foreach(double late in new[]{-.10,-SampleTime,0,SampleTime,.10,.25,.50})
            foreach(bool visible in new[]{false,true}){
                var b=Fresh();var f=b.Attention.Flock;
                var seen=visible?new[]{new PeerTrack{Id=10,Sight=Grey(230,100)}}:new PeerTrack[0];
                At(b,origin+late);f.Attend(b,seen);
                At(b,origin+late+.5);f.Attend(b,seen);
                // Audio callbacks run before the simulation advances by dt.
                double delivered=origin+1+tail+queued*SampleTime;
                At(b,delivered-dt);
                int seed=b.Seed,focus=f.Focus;var action=b.Action;
                var clock=new WordClock(delivered,queued,tail,1);
                var exposure=f.Listening(b,clock);
                if((exposure!=null)!=(late<=0)||f.PeerDuring(b,clock)!=visible||
                    exposure!=null&&(!Near(exposure.Start,origin)||!Near(exposure.At,origin+1))||
                    seed!=b.Seed||action!=b.Action||focus!=f.Focus)
                    throw new Exception("Görüntü ve ses aralığı "+late+" / "+tail+" / "+queued);
                cases++;
            }
            Check(cases==1134,"1134 yapay kesitte sesin başlangıcı, bitişi ve eşlik kararı teslim kuyruğundan bağımsız");
            PeerPresenceEdges();
            BufferedRoomSources();
            RoomCaptureEdges();
            AmbientCoverageChecks();
            AmbientOrderChecks();
            CallPhaseChecks();
            PeerClockBreaks();
            PeerReplayIntervals();
            CurrentPeerVoice();
            MotionAndCallTiming();
            GradualCallMotion();
            VisibleCallMotion();
            PartialMotionGaps();
            MatchingPlumageCells();
            MotionSourceBreaks();
            CallPairDeliveryOrder();
            MotionCaptureOrder();
            RoomMotionContinuity();
            WholePoseContinuity();
            ClosedMotionBreaks();
            PendingCallBreaks();
            CallSourceContinuity();
            PassiveActivityTiming();
            PassiveSoundOrder();
            PassiveSoundBreaks();
            UnattendedSightIntervals();
            PeerMemoryCaptureTimes();
            SocialOutcomeTiming();
            SocialReplayLearning();
            ApproachCaptureTiming();
            CallWindowTiming();
            PeerObservationBacklog();
            FractionalPeerChecks();
        }
        static void SocialOutcomeTiming(){
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            int cases=0;
            foreach(bool mesh in new[]{false,true})foreach(double lag in new[]{0.0,.375,1.5})
            foreach(double onset in new[]{100.0,3000000.25})
            foreach(double motionAt in new[]{-1.25,-1,-.25,0,.125,1.25,double.NaN}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                var peer=new PlumageMemory{Colors=track.Sight.Colors,Background=.1};
                b.Mind.Peers.Known.Add(peer);var visible=new[]{track};track.Sight.MeshSample=mesh;
                var circuit=b.Mind.Peers.Circuit;
                Action<double,double,double> view=(frame,source,motion)=>{
                    double delay=frame<0?0:lag;
                    At(b,onset+frame+delay);track.Motion=motion;
                    track.Sight.CapturedUtc=double.IsNaN(source)?DateTime.MinValue:origin.AddSeconds(source);
                    f.Attend(b,visible,1,null,delay,origin.AddSeconds(frame));
                };
                view(-1,-1,0);At(b,onset);b.Action=Act.Sesleniyor;f.BeginAction(b,SocialCircuit.Call);
                var weights=circuit.Sensory.ToArray();var recurrent=circuit.Recurrent.ToArray();
                int observations=circuit.Observations;
                view(1,motionAt,.9);
                bool fresh=motionAt > -1&&motionAt<=1;
                if(!fresh&&(!weights.SequenceEqual(circuit.Sensory)||
                    !recurrent.SequenceEqual(circuit.Recurrent)||observations!=circuit.Observations))
                    throw new Exception("Yinelenen, geç veya gelecekteki görüntü sosyal sinapsları değiştirdi");
                view(5,4.875,0);view(5.25,4.875,0);
                if(peer.Trials!=0||circuit.Experience[SocialCircuit.Call]!=0)
                    throw new Exception("Beş saniyelik gözlem yalnız teslim saatiyle doldu");
                view(5.5,5,0);
                double expected=motionAt>0&&motionAt<=1?.9:0;
                if(peer.Trials!=1||circuit.Experience[SocialCircuit.Call]!=1||!Near(peer.Following,expected))
                    throw new Exception("Seslenmeden önceki hareket veya gecikmiş görüntü karşılık ölçümünü değiştirdi");
                cases++;
            }
            Check(cases==84,"84 dizide yalnız seslenme sonrası yeni hareket sayılıyor, gözlem süresi görüntünün kendi saatinden ölçülüyor");
        }
        static void SocialReplayLearning(){
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            int paths=0;
            foreach(bool stamped in new[]{false,true})foreach(bool mesh in new[]{false,true})
            foreach(double first in new[]{0.0,.9}){
                SocialCircuit reference=null;
                foreach(int repeats in new[]{0,1,8,56}){
                    var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                    var visible=new[]{track};track.Sight.MeshSample=mesh;
                    var peer=new PlumageMemory{Colors=track.Sight.Colors};
                    b.Mind.Peers.Known.Add(peer);
                    Action<double,double,double> view=(when,source,motion)=>{
                        At(b,100+when);track.Motion=motion;
                        track.Sight.CapturedUtc=stamped?origin.AddSeconds(source):DateTime.MinValue;
                        f.Attend(b,visible,1,null,0,stamped?origin.AddSeconds(when):DateTime.MinValue);
                    };
                    view(0,0,first);
                    for(int i=1;i<=repeats;i++)view(stamped?.01*i:0,0,first);
                    view(1,1,.15);
                    var circuit=b.Mind.Peers.Circuit;
                    if(reference==null){reference=circuit;continue;}
                    if(circuit.Observations!=2||!reference.Sensory.SequenceEqual(circuit.Sensory)||
                        !reference.Recurrent.SequenceEqual(circuit.Recurrent))
                        throw new Exception("Tekrar edilen kare sonraki gözlemde sosyal öğrenmeyi değiştirdi · "+repeats);
                    paths++;
                }
            }
            Check(paths==24,"24 karşılaştırmada aynı poz 1, 8 veya 56 kez çizildiğinde sonraki ölçüm aynı sinapsları aynı miktarda değiştiriyor");
        }
        static void CallWindowTiming(){
            int cases=0;
            foreach(bool delayed in new[]{false,true})foreach(double onset in new[]{100.0,3000000.25})
            foreach(double shift in new[]{-.25,-SampleTime,0,SampleTime,.25}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                var visible=new[]{track};var call=SyntheticCallBand(4);
                var peer=new PlumageMemory{Colors=track.Sight.Colors};
                b.Mind.Peers.Known.Add(peer);
                for(int visit=1;visit<=3;visit++)PeerCall.Record(peer.Calls,call,visit);
                At(b,onset-1);f.Attend(b,visible);
                At(b,onset);b.Action=Act.Sesleniyor;f.BeginAction(b,SocialCircuit.Call);
                At(b,onset+1);if(!delayed)f.Attend(b,visible);
                var clip=f.Listening(b,new WordClock(onset+1,0,.5,.5-shift));
                if(clip==null)throw new Exception("Duyulan çağrının zaman aralığı kurulamadı");
                f.Heard(b,clip,call);
                At(b,onset+5);f.Attend(b,visible);
                if(peer.Trials!=1||!Near(peer.Following,shift<0?0:1))
                    throw new Exception("Önceden başlamış ses çağrıya karşılık sayıldı · "+shift+" / "+delayed);
                cases++;
            }
            Check(cases==20,"20 dizide seslenmeden bir örnek önce başlamış ses karşılık sayılmıyor, sonrasındaki tam ses korunuyor");
        }
        static void ApproachCaptureTiming(){
            int cases=0;
            var stamp=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            foreach(bool mesh in new[]{false,true})foreach(int direction in new[]{-1,1})
            foreach(bool movedBefore in new[]{false,true})foreach(bool peerMoves in new[]{false,true}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                var visible=new[]{track};int x=direction*200;
                b.Mind.Peers.Known.Add(new PlumageMemory{Colors=track.Sight.Colors});
                var start=new System.Drawing.PointF(0,110);var next=new System.Drawing.PointF(42*direction,110);
                Action<double,double,int> view=(frame,source,position)=>{
                    At(b,100+frame);track.Sight=Grey(position,60);
                    track.Sight.MeshSample=mesh;track.Sight.CapturedUtc=stamp.AddSeconds(source);
                    f.Attend(b,visible,1,frame==0?start:next,0,stamp.AddSeconds(frame));
                };
                view(0,0,x);b.Action=Act.Ucuyor;f.BeginAction(b,SocialCircuit.Approach);
                // Between the peer capture and the composite frame, the
                // observer may already have crossed the movement threshold.
                for(int i=0;i<=4;i++)f.SelfMotion.Record(stamp.AddSeconds(i*.25),
                    i>=(movedBefore?1:3)?next:start,start,next);
                view(1,.5,x);view(1.25,1.25,x);
                int response=peerMoves?x-direction*60:x;
                view(6,5.5,response);
                var circuit=b.Mind.Peers.Circuit;
                if(circuit.Experience[SocialCircuit.Approach]!=(movedBefore?1:0))
                    throw new Exception("İki farklı andaki gövde konumları bir yaklaşma kanıtı oluşturdu");
                view(6.5,6.25,response);
                if(circuit.Experience[SocialCircuit.Approach]!=1||(circuit.Valence>0)!=peerMoves)
                    throw new Exception("Karşılık aynı anda ölçülen beden konumlarından ayrıştırılamadı");
                cases++;
            }
            Check(cases==16,"16 dizide yaklaşmanın başlangıcı iki gövdenin aynı anda ölçülen konumlarından alınıyor");
        }
        static void PeerMemoryCaptureTimes(){
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            int cases=0;
            foreach(bool mesh in new[]{false,true})foreach(bool known in new[]{false,true})
            foreach(double age in new[]{0.0,2.0,6.0})foreach(int invalid in new[]{0,1,2,3}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                for(int i=1;i<=3;i++)track.Sample(Grey(150,60),i);
                track.Sight.MeshSample=mesh;var visible=new[]{track};
                var peer=new PlumageMemory{Colors=(double[])track.Sight.Colors.Clone()};
                if(known)b.Mind.Peers.Known.Add(peer);
                double life=invalid==3?1:110;
                At(b,life+age);
                track.Sight.CapturedUtc=invalid==0?origin.AddDays(1):invalid==1?origin.AddSeconds(-(8.25-age)):
                    invalid==2?DateTime.MinValue:origin.AddSeconds(-1.25);
                f.Attend(b,visible,1,null,age,origin);
                if(peer.Encounters!=0||b.Mind.Peers.Known.Count!=(known?1:0))
                    throw new Exception("Geçersiz edinim zamanı eşin belleğine yazıldı");
                At(b,life+age+2);
                track.Sight.CapturedUtc=origin.AddSeconds(1.75);
                f.Attend(b,visible,1,null,age,origin.AddSeconds(2));
                var learned=b.Mind.Peers.Known.Single();
                if(!Near(learned.LastSeen,life+1.75)||learned.Encounters!=1||learned.MotionSamples!=1)
                    throw new Exception("İlk geçerli görüntü edinildiği yaşam anında öğrenilmedi");
                At(b,life+age+2.25);f.Attend(b,visible,1,null,age,origin.AddSeconds(2.25));
                if(!Near(learned.LastSeen,life+1.75)||learned.MotionSamples!=1)
                    throw new Exception("Yeniden gösterilen görüntü ziyaret zamanını ileri aldı");
                cases++;
            }
            Check(cases==48,"48 dizide kaynak saati doğrulanıyor, ilk geçerli görüntü gerçek yaşam anında yalnız bir kez belleğe giriyor");
        }
        static void UnattendedSightIntervals(){
            int steady=0,broken=0,oriented=0;
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            foreach(bool interrupt in new[]{false,true})for(int seed=1;seed<=192;seed++){
                var b=SocialSubject();b.Seed=seed*7789;b.Social=.02;
                var f=b.Attention.Flock;var track=TrainingPartner();track.Motion=0;
                var memory=new PlumageMemory{Colors=track.Sight.Colors,Background=.8,Encounters=4,VisitStart=70,LastSeen=99};
                b.Mind.Peers.Known.Add(memory);var visible=new[]{track};
                At(b,100);track.Sight.CapturedUtc=origin;
                bool selected=f.Attend(b,visible,1,null,0,origin)!=null;
                if(selected)oriented++;else if(interrupt)broken++;else steady++;
                if(!selected&&(f.Focus>=0||f.ApproachValue!=0||f.CallValue!=0))
                    throw new Exception("Yönelim oluşmadan etkin sosyal hedef kaldı");
                At(b,100.5);
                if(interrupt)f.Attend(b,new PeerTrack[0],0,null,0,origin.AddSeconds(.5));
                else f.Attend(b,visible,1,null,0,origin.AddSeconds(.5));
                if(!Near(memory.Background,.8))throw new Exception("Boş veya tekrarlanan kare ölçüm sayıldı");
                At(b,101);track.Sight.CapturedUtc=origin.AddSeconds(1);
                f.Attend(b,visible,1,null,0,origin.AddSeconds(1));
                double expected=interrupt?.8:.8*Math.Pow(.93,1/1.8);
                if(!Near(memory.Background,expected)||b.Action!=Act.Bakiniyor||memory.Trials!=0)
                    throw new Exception("Pasif ölçüm görsel süreklilikten ayrıldı veya sosyal sonuç yazıldı");
            }
            Check(steady>0&&broken>0&&oriented>0,"384 dizide sıradan hareketin öğrenilmesi görsel süreyi izliyor, yönelmemek kare kaybı sayılmıyor");
        }
        static void PeerObservationBacklog(){
            int paths=0;
            foreach(double queued in new[]{.375,1,1.375,4.75,9.25})foreach(double age in new[]{0.0,.625,1.25})
            foreach(int count in new[]{0,1,2})foreach(bool early in new[]{false,true}){
                var b=SocialSubject();var f=b.Attention.Flock;b.Time=100;b.Fraction=queued;
                var seen=count==1?new[]{TrainingPartner()}:new PeerTrack[0];
                f.Attend(b,seen,count,null,age);
                double capture=100+(queued<1?queued:0)-age;
                double end=capture+(early?-SampleTime:.25);
                var clock=new WordClock(end+.28,0,.28,.25);
                At(b,101);
                if(f.PeerDuring(b,clock)!=(count>0&&!early)||(f.Listening(b,clock)!=null)!=(count<2&&!early))
                    throw new Exception("İşlenmemiş yaşam süresi ses ve eşlik eden görüntüyü ayırdı · "+queued+"/"+age+"/"+count+"/"+early);
                paths++;
            }
            Check(paths==90,"90 dizide görsel eşlik ve işitilen ses aynı gözlem saatine dayanıyor, bir örnek erken biten ses ayrı tutuluyor");
            foreach(double queued in new[]{0.0,.375,1.375,4.75,9.25})foreach(double elapsed in new[]{4.875,5.0,5.125}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();var seen=new[]{track};
                At(b,99.5);f.Attend(b,seen);b.Time=100;b.Fraction=queued;
                b.Action=Act.Sesleniyor;f.BeginAction(b,SocialCircuit.Call);
                At(b,100+(queued<1?queued:0)+elapsed);track.Motion=.8;f.Attend(b,seen);
                if(b.Mind.Peers.Circuit.Experience[SocialCircuit.Call]!=(elapsed>=5?1:0))
                    throw new Exception("İşlenmemiş süre kendi sesinin ölçülen zamanını kaydırdı · "+queued+"/"+elapsed);
            }
            Check(true,"15 dizide seslenmenin ardından geçen süre, işlenmeyi bekleyen yaşam adımlarından bağımsız ölçülüyor");
        }

        static void PassiveActivityTiming(){
            int cases=0;
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            foreach(bool stamped in new[]{false,true})foreach(bool mesh in new[]{false,true})
            foreach(int rate in new[]{1,2,5,20})foreach(int repeats in new[]{0,7}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                var peer=new PlumageMemory{Colors=track.Sight.Colors,Background=.2};
                b.Mind.Peers.Known.Add(peer);var visible=new[]{track};track.Motion=.8;
                Action<double,double> view=(when,source)=>{
                    At(b,100+when);
                    track.Sight.CapturedUtc=stamped?origin.AddSeconds(source):DateTime.MinValue;
                    f.Attend(b,visible,1,null,0,stamped?origin.AddSeconds(when):DateTime.MinValue);
                };
                track.Sight.MeshSample=mesh;
                for(int i=0;i<=12*rate;i++){
                    double time=i/(double)rate;view(time,time);
                    for(int j=0;j<repeats;j++)view(time,time);
                }
                double expected=.8+(.2-.8)*Math.Pow(.93,12/1.8);
                if(!Near(peer.Background,expected))throw new Exception("Olağan hareket örnekleme sıklığına bağlı "+rate+" / "+repeats);
                if(stamped){track.Motion=0;view(13,12);view(14,11);view(15,18);}
                if(!Near(peer.Background,expected))throw new Exception("Eski veya ilerideki görüntü olağan hareketi değiştirdi");
                view(21,21); // more than eight seconds since the last acquired sample
                At(b,121.5);f.Attend(b,new PeerTrack[0]);view(22,22);
                track.Sight.MeshSample=!mesh;view(23,23);
                f.BeginAction(b,SocialCircuit.Call);view(25,25);view(29,29);
                if(!Near(peer.Background,expected))throw new Exception("Görüş kesintisi, kaynak geçişi veya karşılık beklenen süre olağan hareketi değiştirdi");
                track.Motion=.5;view(30,30);
                if(!Near(peer.Background,.5+(expected-.5)*Math.Pow(.93,1/1.8)))throw new Exception("Yeni pasif aralık ölçülmedi");
                cases++;
            }
            foreach(int step in new[]{1,2,4,8})foreach(double onset in new[]{1.125,3.5,6.25}){
                var peer=new PlumageMemory{Background=.2};
                var activity=new PassiveActivity();var sample=TrainingPartner();sample.Motion=.2;
                sample.ReadSampleTime(DateTime.MinValue,0,0);activity.Observe(sample,peer,0);
                activity.Hear(sample,peer,new PeerListening{Start=onset-.1,At=onset},.9);
                for(int i=step;i<=8;i+=step){
                    sample.ReadSampleTime(DateTime.MinValue,i,0);activity.Advance(i);activity.Observe(sample,peer,step);
                }
                double duration=Math.Min(8,onset+4)-onset;
                double expected=.2+.7*(1-Math.Pow(.93,duration/1.8))*Math.Pow(.93,Math.Max(0,8-onset-4)/1.8);
                if(!Near(peer.Background,expected))throw new Exception("Çağrı yalnız kendi aralığında sayılmadı");
                cases++;
            }
            foreach(bool sparse in new[]{false,true}){
                var b=SocialSubject();b.PersonSeen=true;var f=b.Attention.Flock;var track=TrainingPartner();
                var peer=new PlumageMemory{Colors=track.Sight.Colors,Background=.2};track.Motion=.2;
                var call=SyntheticCallBand(4);var visible=new[]{track};b.Mind.Peers.Known.Add(peer);
                for(int visit=0;visit<3;visit++)PeerCall.Record(peer.Calls,call,visit);
                double evidence=b.Mind.Peers.VoiceEvidence(peer,call);
                At(b,98);f.Attend(b,visible);At(b,100);f.Attend(b,visible);
                f.Heard(b,f.Listening(b,new WordClock(100,0,0,.25)),call);
                for(int t=101;t<=111;t++)if(!sparse||t==103||t==111){At(b,t);f.Attend(b,visible);}
                double expected=.2+(evidence-.2)*(1-Math.Pow(.93,4/1.8))*Math.Pow(.93,7/1.8);
                if(evidence<.6||!Near(peer.Background,expected))throw new Exception("Dinlenmiş sesin kapladığı süre tarama aralığıyla değişti");
                cases++;
            }
            foreach(double ends in new[]{104.5,105,105.5,106}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();track.Motion=0;
                var peer=new PlumageMemory{Colors=track.Sight.Colors};b.Mind.Peers.Known.Add(peer);
                var shape=SyntheticCallBand(4);var visible=new[]{track};
                for(int visit=0;visit<3;visit++)PeerCall.Record(peer.Calls,shape,visit);
                At(b,100);f.Attend(b,visible);f.BeginAction(b,SocialCircuit.Call);
                At(b,105);f.Attend(b,visible);
                At(b,106);f.Heard(b,f.Listening(b,new WordClock(106,0,106-ends,.75)),shape);
                At(b,108);f.Attend(b,visible);
                bool newCall=ends-.75>=105;
                if((peer.Background>.001)!=newCall||peer.Trials!=1)throw new Exception("Karşılık zamanını kesen ses olağan etkinlikte yeniden sayıldı");
                cases++;
            }
            Check(cases==50,"50 dizide olağan hareket ve ses düzeyi gözlem süresini izliyor, bir karşılık olağan ses olarak tekrar sayılmıyor");
        }

        static void PassiveSoundOrder(){
            int paths=0;
            foreach(double origin in new[]{100.0,3000000.25})foreach(int hz in new[]{1,5,20,50})
            foreach(bool stamped in new[]{true,false})foreach(bool shared in new[]{true,false})
            foreach(bool strongFirst in new[]{true,false})foreach(int delivery in new[]{0,1,2,3}){
                var b=SocialSubject();b.PersonSeen=shared;
                var f=b.Attention.Flock;var track=TrainingPartner();var visible=new[]{track};
                var peer=new PlumageMemory{Colors=track.Sight.Colors,Background=.35,Encounters=5,VisitStart=70,LastSeen=origin-2};
                b.Mind.Peers.Known.Add(peer);
                var a=SyntheticCallBand(2);var z=SyntheticCallBand(7);
                for(int visit=68;visit<=70;visit++){
                    if(strongFirst||visit>68)PeerCall.Record(peer.Calls,a,visit);
                    if(!strongFirst||visit>68)PeerCall.Record(peer.Calls,z,visit);
                }
                PeerListening first=null,second=null;
                Action<PeerListening,byte[]> hear=(clip,sound)=>{
                    if(clip==null)throw new Exception("Eksik ses aralığı");
                    f.Heard(b,clip,sound);f.Heard(b,clip,sound);
                };
                for(int n=-hz;n<=10*hz;n++){
                    double time=n/(double)hz;
                    At(b,origin+time);
                    track.Motion=time<=3?.2:time<=5?.9:.1;
                    if(stamped)track.Sight.CapturedUtc=CameraEpoch.AddTicks((long)Math.Round(time*TimeSpan.TicksPerSecond));
                    f.Attend(b,visible,1,null,0,track.Sight.CapturedUtc);
                    if(n==hz)first=f.Listening(b,new WordClock(origin+1,0,.75,.25));
                    if(n==3*hz)second=f.Listening(b,new WordClock(origin+3,0,.25,.25));
                    if(n==hz&&delivery==0)hear(first,a);
                    if(n==3*hz&&delivery<=1)hear(second,z);
                    if(n==8*hz){
                        if(delivery==3)hear(second,z);
                        if(delivery!=0)hear(first,a);
                        if(delivery==2)hear(second,z);
                    }
                }
                // Independent integral in quarter-second bins. Each occupied
                // bin contributes its strongest signal, even with reverse delivery.
                double expected=.35;
                for(int i=-4;i<40;i++){
                    double level=i<12?.2:i<20?.9:.1;
                    if(i>=1&&i<17)level=Math.Max(level,strongFirst?1:2.0/3);
                    if(i>=11&&i<27)level=Math.Max(level,strongFirst?2.0/3:1);
                    expected=level+(expected-level)*Math.Pow(.93,.25/1.8);
                }
                if(Math.Abs(peer.Background-expected)>1e-8||peer.Calls.Sum(c=>c.Votes)!=5||peer.Trials!=0)
                    throw new Exception("Ses aralıkları karıştı · "+hz+" / "+delivery+" / "+peer.Background+" / "+expected);
                paths++;
            }
            Check(paths==256,"256 dizide örtüşen iki tanıdık çağrı hareketle aynı saatten ölçülüyor, gecikme ve tekrar olağan etkinliği değiştirmiyor");
        }

        static void PassiveSoundBreaks(){
            int paths=0;
            foreach(bool mesh in new[]{true,false})foreach(int repeats in new[]{0,5})
            foreach(string cause in new[]{"new","switch","miss","late","weak","known"}){
                var b=SocialSubject();b.PersonSeen=cause=="weak";
                var f=b.Attention.Flock;var track=TrainingPartner();var visible=new[]{track};
                track.Sight.MeshSample=mesh;track.Motion=.1;
                var peer=new PlumageMemory{Colors=track.Sight.Colors,Background=.1,Encounters=5,VisitStart=70,LastSeen=98};
                b.Mind.Peers.Known.Add(peer);
                var sound=SyntheticCallBand(5);
                int votes=cause=="new"?0:cause=="weak"?1:3;
                for(int i=0;i<votes;i++)PeerCall.Record(peer.Calls,sound,71-votes+i);
                Action<int> view=t=>{
                    At(b,t);track.Sight.CapturedUtc=CameraEpoch.AddSeconds(t);
                    for(int i=0;i<=repeats;i++)f.Attend(b,visible,1,null,0,track.Sight.CapturedUtc);
                };
                view(99);view(100);
                var clip=f.Listening(b,new WordClock(100,0,0,.25));
                if(cause!="late")f.Heard(b,clip,sound);
                if(cause=="miss")f.Attend(b,new PeerTrack[0],0,null,0,track.Sight.CapturedUtc);
                if(cause=="switch")track.Sight.MeshSample=!mesh;
                for(int t=101;t<=109;t++)view(t);
                if(cause=="late")f.Heard(b,clip,sound);
                double expected=.1;
                if(cause=="known")expected+=.9*(1-Math.Pow(.93,4/1.8))*Math.Pow(.93,5/1.8);
                if(!Near(peer.Background,expected)||peer.Calls.Sum(c=>c.Votes)!=Math.Max(1,votes))
                    throw new Exception("Bağımsız ses kanıtı veya kaynak sınırı bozuldu · "+cause);
                paths++;
            }
            Check(paths==24,"24 dizide ilk duyum kendini doğrulamıyor, kaynak değişimi ve kayıp görüntü eski çağrıyı taşımıyor");
        }

        static void MotionAndCallTiming(){
            int cases=0;
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            foreach(bool mesh in new[]{false,true})foreach(double delay in new[]{0,.25,1.5})
            foreach(string scenario in new[]{"fresh","held","late","recent","reversed","ambiguous","future","boundary"}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                var known=new PlumageMemory{Colors=track.Sight.Colors,Encounters=3,VisitStart=70,LastSeen=99};
                b.Mind.Peers.Known.Add(known);b.PersonSeen=false;var visible=new[]{track};
                Action<double,double,double,int> view=(frame,sampled,motion,count)=>{
                    At(b,frame+delay);track.Motion=motion;
                    track.Sight.CapturedUtc=origin.AddSeconds(sampled);track.Sight.MeshSample=mesh;
                    f.Attend(b,visible,count,null,delay,origin.AddSeconds(frame));
                };
                view(100,100,0,1);
                view(102,102,.6,1);
                if(scenario=="ambiguous")view(105,105,.6,2);
                double source=106.5;
                if(scenario=="held")source=102;
                if(scenario=="late")source=102.125;
                if(scenario=="boundary")source=102.25;
                if(scenario=="recent")source=103;
                if(scenario=="reversed")source=101;
                if(scenario=="ambiguous")source=105;
                if(scenario=="future")source=109;
                view(106.5,source,.6,1);
                view(108,108,0,1);
                var clip=new WordClock(108,0,.75,.30);
                var heard=f.Listening(b,clip);
                if(heard==null)throw new Exception("Görünür tek kuşun ses aralığı kurulamadı");
                f.Heard(b,heard,SyntheticCallBand(4));
                bool expected=scenario=="fresh"||scenario=="recent"||scenario=="boundary";
                if((known.Calls.Count==1)!=expected)throw new Exception("Ses ve hareketin çekim zamanı: "+scenario+" / "+mesh+" / "+delay);
                cases++;
            }
            Check(cases==48,"48 dizide kuşun hareketiyle sesi kendi ölçüm zamanlarında eşleşiyor, eski görüntünün yeniden çizilmesi ses bağı kurmuyor");
        }

        static void GradualCallMotion(){
            int paths=0;
            foreach(bool mesh in new[]{false,true})foreach(bool delayed in new[]{false,true})
            foreach(double start in new[]{100.125,3000000.25})foreach(int hz in new[]{4,5,8,15,30,60})
            foreach(string shape in new[]{"body","head","still","jitter"}){
                var b=SocialSubject();b.PersonSeen=false;var action=b.Action;var intent=b.Mind.Intention;
                var f=b.Attention.Flock;var tracker=new FlockTracker();
                var peer=new PlumageMemory{Colors=Grey(0,0).Colors,Encounters=3,VisitStart=start-30,LastSeen=start-1};
                b.Mind.Peers.Known.Add(peer);
                var sound=SyntheticCallBand(5);PeerListening clip=null;
                for(int n=0;n<=3*hz;n++){
                    double time=n/(double)hz;
                    var stamp=CameraEpoch.AddTicks((long)Math.Round(time*TimeSpan.TicksPerSecond));
                    At(b,start+time+.125);
                    int u=(int)Math.Round(20*Math.Max(0,time-2));
                    var sight=Grey(100+(shape=="body"?u:shape=="jitter"?n%2:0),40);
                    sight.CapturedUtc=stamp;sight.MeshSample=mesh;
                    sight.Pose=Enumerable.Range(0,54).Select(k=>(byte)(100+(shape=="head"&&k<18?3*u:0))).ToArray();
                    tracker.Update(new[]{sight},start+time);
                    var visible=tracker.Visible;
                    f.Attend(b,visible,1,null,.125,stamp);
                    if(hz>=15&&n>2*hz&&visible.Single().Motion>.05)
                        throw new Exception("Yavaş değişim anlık hareket sinyalini büyüttü");
                    if(n==2*hz)clip=f.Listening(b,new WordClock(start+2,0,0,.25));
                    if(n==(delayed?3:2)*hz){
                        f.Heard(b,clip,sound);f.Heard(b,clip,SyntheticCallBand(7));
                    }
                }
                bool moved=shape=="body"||shape=="head";
                if(clip==null||peer.Calls.Count!=(moved?1:0)||moved&&(peer.Calls[0].Votes!=1||peer.Calls[0].Distance(sound)>0)||
                    b.Action!=action||b.Mind.Intention!=intent||!b.Mind.Peers.Valid())
                    throw new Exception("Yavaş hareket ve çağrı eşlemesi değişti · "+shape+" / "+hz+" / "+delayed);
                paths++;
            }
            Check(paths==192,"192 dizide yavaş baş ve gövde hareketi çağrıyla eşleşiyor, sabit poz ve bir piksellik titreşim eşleşmiyor");
        }

        static SpatialFrame PlumageView(int tick,int source,string mode){
            bool changed=tick>=9;
            var at=CameraEpoch.AddMilliseconds(250*tick);
            var eye=EyeSample(changed?9:0,0,mode=="blink"&&changed?.36:0);eye.EyeDepth=-.80;
            var box=new System.Drawing.Rectangle(-930,-65,60,90);
            var photo=new RetinalField(100,75,RetinalAim.Centre,at);
            var crop=new PeerCrop{Bounds=box,At=at,Width=60,Height=90,Bytes=new byte[60*90*4]};
            var peer=new WireScene{Session="test",At=at,Vertices=new Point3D[24],Indices=new int[36],
                Group=Enumerable.Repeat((byte)1,24).ToArray(),Colours=new int[24]};
            if(source==1)peer.PerchY=19;
            for(int row=0;row<3;row++)for(int col=0;col<2;col++){
                bool swap=changed&&(row==0&&(mode=="head"||mode=="hidden")||row==2&&mode=="tail");
                // A strongly marked head and a lower-contrast body.
                int light=row==0?((col==0)^swap?202:57):((col==0)^swap?114:136);
                int x=box.X+30*col,y=box.Y+30*row,n=4*(2*row+col),z=source==1?10:0;
                for(int j=0;j<4;j++){
                    peer.Vertices[n+j]=new Point3D(x+(j==1||j==2?30:0),y+(j>=2?30:0),z);
                    peer.Colours[n+j]=light*0x010101;
                }
                new[]{n,n+1,n+2,n,n+2,n+3}.CopyTo(peer.Indices,n/4*6);
                if(source==2)for(int i=0;i<30;i++)for(int j=0;j<30;j++){
                    int k=4*((row*30+i)*60+col*30+j);
                    crop.Bytes[k]=crop.Bytes[k+1]=crop.Bytes[k+2]=(byte)light;crop.Bytes[k+3]=255;
                }
            }
            MeshFrame cover=null;
            if(changed&&mode!="still"&&mode!="blink"){
                bool head=mode=="mask"||mode=="hidden";
                double top=head?.27:.045,bottom=head?.06:-.045;
                if(mode=="only"){top=.10;bottom=-.30;}
                cover=new MeshFrame(at);
                cover.Parts.Add(new MeshPart{Kind=3,Colours=Enumerable.Repeat(0x456789,4).ToArray(),Indices=new[]{0,1,2,0,2,3},
                    Points=new[]{new Point3D(-.2,bottom,.4),new Point3D(.2,bottom,.4),new Point3D(.2,top,.4),new Point3D(-.2,top,.4)}});
            }
            var frame=new SpatialRetina(eye,at).Observe(photo,cover,source==2?null:peer,source==2?new[]{crop}:null);
            frame.Body=box;frame.Evidence=EyeEvidence.Read(frame);
            return frame;
        }

        static void VisibleCallMotion(){
            int cases=0;
            for(int source=0;source<3;source++)foreach(bool delayed in new[]{false,true})
            foreach(string mode in new[]{"still","mask","hidden","band","head","tail","blink"}){
                var b=SocialSubject();b.PersonSeen=false;var action=b.Action;var intent=b.Mind.Intention;
                var f=b.Attention.Flock;var tracker=new EyeFlock();
                var peer=new PlumageMemory{Encounters=3,VisitStart=70,LastSeen=99};
                var sound=SyntheticCallBand(5);PeerListening clip=null;double peak=0;
                var initial=PlumageView(0,source,mode);
                peer.Colors=(double[])initial.Evidence.Birds.Single().Colors.Clone();
                b.Mind.Peers.Known.Add(peer);
                for(int n=0;n<13;n++){
                    var frame=n==0?initial:PlumageView(n,source,mode);
                    tracker.Observe(frame);var visible=tracker.Visible;At(b,100+n*.25);
                    f.Attend(b,visible,tracker.Count,null,0,frame.At);
                    if(n==8)clip=f.Listening(b,new WordClock(102,0,0,.25));
                    if(n>=9)peak=Math.Max(peak,visible.Single().Motion);
                    if(n==(delayed?12:8))f.Heard(b,clip,sound);
                }
                bool moved=mode=="head"||mode=="tail";
                if(clip==null||b.Mind.Peers.Known.Count!=1||peer.Calls.Count!=(moved?1:0)||(peak>.05)!=moved||
                    !moved&&tracker.Visible.Single().Movement.Skip(3).Any(x=>x>.001)||
                    b.Action!=action||b.Mind.Intention!=intent||!b.Mind.Peers.Valid())
                    throw new Exception("Örtülen duruş ve ses kanıtı karıştı · "+source+" / "+mode+" / "+delayed);
                cases++;
            }
            Check(cases==42,"42 dizide örtü, göz kırpma ve bakış değişimi sese hareket kanıtı sağlamıyor, görünen bölgenin hareketi eşleşiyor");
        }

        static void MatchingPlumageCells(){
            int paths=0;
            for(int source=0;source<3;source++){
                // Change opponent colour at nearly fixed luminance. Marking a
                // nearer object's surface cannot change feather measurements.
                Func<string,int,ParrotSight> read=(mode,sign)=>{
                    var frame=PlumageView(10,source,mode);
                    for(int k=0;k<frame.Source.Length;k++){
                        int p=4*k,light=frame.Bgr[p];
                        if(frame.Source[k]==3){
                            frame.Bgr[p+2]=(byte)(sign>0?255:0);
                            continue;
                        }
                        if(frame.Source[k]!=(source==2?14:8))continue;
                        frame.Bgr[p+2]=(byte)(light+sign*40);
                        frame.Bgr[p+1]=(byte)(light-sign*20);
                    }
                    return EyeEvidence.Read(frame).Birds.Single();
                };
                var a=read("band",-1);var b=read("band",1);
                var visible=ParrotSight.Change(a,b);
                var missing=ParrotSight.Change(read("mask",1),read("only",-1));
                if(!(visible.Head==0&&visible.Body==0&&visible.Colour>.10&&
                    missing.Head==null&&missing.Body==null&&missing.Colour==null))
                    throw new Exception("Renk ve ortak görünürlük ayrışmadı · "+source);
                paths++;
            }
            Check(paths==3,"Üç izdüşümde eş parlaklıktaki renk değişimi ölçülüyor, ortak yüzey yoksa hareket ölçümü boş kalıyor");
        }

        static void PartialMotionGaps(){
            int paths=0;
            for(int source=0;source<3;source++)foreach(int hz in new[]{10,20,40})
            foreach(string region in new[]{"head","tail"})foreach(bool hidden in new[]{true,false}){
                var tracker=new FlockTracker();
                // One nominal 200 ms interval. A one-pixel shift on return
                // cannot prove that a covered head moved during the gap.
                int last=hz/5;
                for(int n=0;n<=last;n++){
                    string mode=n==last?region:hidden&&n>0?"mask":"still";
                    var item=PlumageView(n==0?0:10,source,mode).Evidence.Birds.Single();
                    var at=CameraEpoch.AddMilliseconds(1000*n/hz);
                    item.CapturedUtc=at;if(n==last)item.Bounds.Offset(1,0);
                    double t=100+n/(double)hz;
                    tracker.Update(new[]{item},t);
                    if(n==0)continue;
                    var track=tracker.Visible.Single();track.ReadSampleTime(at,t,0);
                    if(track.Samples!=(n==last?1:0))throw new Exception("200 ms örnekleme sınırı değişti");
                    if(n!=last)continue;
                    bool moved=region=="tail"||!hidden;
                    if(track.MotionSince(100)!=moved||(track.Movement[region=="tail"?5:4]>.05)!=moved)
                        throw new Exception("Örtülen bölgenin kesintisi yanlış işlendi · "+source+" / "+hz+" / "+region);
                }
                paths++;
            }
            Check(paths==36,"36 kısa aralıkta kesinti yalnız örtülen bölgenin hareket bağını kesiyor, 200 ms sınırında tek ölçüm var");
        }

        static void MotionSourceBreaks(){
            int paths=0;
            foreach(bool mesh in new[]{false,true})foreach(string mode in new[]{"clean","person","middle","switch","miss","renew"}){
                var b=SocialSubject();var f=b.Attention.Flock;var tracker=new FlockTracker();
                var peer=new PlumageMemory{Colors=Grey(0,0).Colors,Encounters=3,VisitStart=70,LastSeen=99};
                b.Mind.Peers.Known.Add(peer);
                for(int n=0;n<=64;n++){
                    double time=100+n*.05;At(b,time);
                    int x=Math.Max(0,Math.Min(3,n-40));
                    if(mode=="renew")x+=Math.Max(0,Math.Min(3,n-52));
                    if(mode=="switch"||mode=="miss")x=n<=40?0:4;
                    var sight=Grey(100+x,40);sight.MeshSample=mode=="switch"&&n>40?!mesh:mesh;
                    sight.CapturedUtc=CameraEpoch.AddMilliseconds(n*50);
                    tracker.Update(mode=="miss"&&n==40?new ParrotSight[0]:new[]{sight},time);
                    b.PersonSeen=(mode=="person"||mode=="renew")&&n==40||mode=="middle"&&n==41;
                    var visible=tracker.Visible;
                    f.Attend(b,visible,visible.Length,null,0,sight.CapturedUtc);
                }
                var clip=f.Listening(b,new WordClock(103.2,0,0,.25));
                f.Heard(b,clip,SyntheticCallBand(6));
                if(clip==null||peer.Calls.Count!=((mode=="clean"||mode=="renew")?1:0))
                    throw new Exception("Kesintili gözlemler tek hareket sayıldı · "+mode);
                paths++;
            }
            Check(paths==12,"12 dizide görüntü kaybı, kaynak değişimi ve insanın eşliği hareket kanıtını kesiyor, yeni hareket öğrenilebiliyor");
        }
        static void MotionCaptureOrder(){
            int paths=0;
            foreach(double life in new[]{100.125,3000000.25})foreach(bool mesh in new[]{false,true})
            foreach(bool scan in new[]{false,true})foreach(bool composite in new[]{false,true})
            foreach(double lag in new[]{0,.21,.6})foreach(double decode in new[]{.31,.66,1.9})
            foreach(double moved in new[]{0,.36,.5-SampleTime,.5,.5+SampleTime,1.2}){
                const double device=8721.23;
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();track.Sight.MeshSample=mesh;
                var peer=new PlumageMemory{Colors=track.Sight.Colors};
                b.Mind.Peers.Known.Add(peer);var shape=SyntheticCallBand(4);var visible=new[]{track};
                PeerListening clip=null;
                double arrival=moved+lag;
                foreach(double t in new[]{-1.6,-1.05,-.65,-.13,0,.28,.5,.65,.9,1.17,decode,arrival}.Distinct().OrderBy(x=>x)){
                    At(b,life+t);
                    if(t==-1.05||t==-.65||t==-.13||t==.5||t==.9){
                        b.PersonSeen=t==.5;f.RoomView(device+t,b.PersonSeen);
                    }
                    // Delay either a whole desktop frame or a single pose in it.
                    // Do not deliver a later pose ahead of the one still queued.
                    if(t==arrival||(t==-1.6||t==0||scan&&t==.65||t==1.17)&&(t<moved||t>arrival)){
                        double pose=t==arrival?moved:t,frame=composite?t:pose;
                        track.Motion=t==arrival?.8:0;
                        track.Sight.CapturedUtc=CameraEpoch.AddTicks((long)Math.Round(pose*TimeSpan.TicksPerSecond));
                        var stamp=CameraEpoch.AddTicks((long)Math.Round(frame*TimeSpan.TicksPerSecond));
                        f.Attend(b,visible,1,null,t-frame,stamp,device+frame);
                    }
                    if(t==.28)clip=f.Listening(b,new WordClock(life+t,0,t,.8),new WordClock(device+t,0,t,.8));
                    if(t==decode){
                        int seed=b.Seed;var action=b.Action;var intent=b.Mind.Intention;
                        f.Heard(b,clip,shape);f.Heard(b,clip,SyntheticCallBand(8));
                        if(seed!=b.Seed||action!=b.Action||intent!=b.Mind.Intention)
                            throw new Exception("Gecikmiş eşleşme yeni karar üretti");
                    }
                }
                bool valid=moved<.5;
                if(clip==null||peer.Calls.Count!=(valid?1:0)||valid&&(peer.Calls[0].Votes!=1||peer.Calls[0].Distance(shape)!=0))
                    throw new Exception("Görüntü gecikmesi kaynak sırasını bozdu · "+moved+" / "+lag+" / "+scan);
                paths++;
            }
            Check(paths==864,"864 dizide geç ulaşan hareket sesle kendi zamanında eşleşiyor, araya giren kişi sonraki hareketi ayırıyor");
        }

        static void RoomMotionContinuity(){
            int paths=0;
            foreach(double device in new[]{75.25,3000000.123})foreach(bool mesh in new[]{false,true})
            foreach(bool scan in new[]{false,true})foreach(double decode in new[]{.33,2.1,7.99})
            foreach(double moved in new[]{-2.5,-1.7,-1.5-SampleTime,-1.5,-1.5+SampleTime,-.75,0,.4}){
                const double life=101.17;
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();track.Sight.MeshSample=mesh;
                var peer=new PlumageMemory{Colors=track.Sight.Colors};
                b.Mind.Peers.Known.Add(peer);var visible=new[]{track};PeerListening clip=null;
                foreach(double t in new[]{-3,-2.5,-2.1,-1.9,-1.5,-.72,-.21,0,.28,.8,4,decode,moved}.Distinct().OrderBy(x=>x)){
                    At(b,life+t);
                    if(t==-2.5||t==-2.1||t==-1.5||t==-.72||t==-.21){
                        b.PersonSeen=t==-2.1;f.RoomView(device+t,b.PersonSeen);
                    }
                    if(t==moved||t==-3||scan&&t==-1.9||t==0||t==.8||t==4){
                        track.Motion=t==moved?.8:0;
                        track.Sight.CapturedUtc=CameraEpoch.AddTicks((long)Math.Round(t*TimeSpan.TicksPerSecond));
                        f.Attend(b,visible,1,null,0,track.Sight.CapturedUtc,device+t);
                    }
                    if(t==.28)clip=f.Listening(b,new WordClock(life+t,0,t,.8),new WordClock(device+t,0,t,.8));
                    if(t==decode)f.Heard(b,clip,SyntheticCallBand(4));
                }
                if(clip==null||peer.Calls.Count!=(moved>=-1.5?1:0))
                    throw new Exception("İlk açık görüntüde hareket kanıtı · "+moved+" / "+scan);
                paths++;
            }
            Check(paths==192,"192 dizide ses öncesi kaynak kesintisi eski hareketi ayırıyor, ilk açık görüntüde yeni kanıt başlayabiliyor");
        }

        static void WholePoseContinuity(){
            int paths=0;
            foreach(double device in new[]{100.125,3000000.17})foreach(bool mesh in new[]{true,false})
            foreach(bool repeated in new[]{false,true})foreach(bool fresh in new[]{false,true})foreach(bool person in new[]{false,true}){
                const double life=200.25;
                var b=SocialSubject();var f=b.Attention.Flock;var tracker=new FlockTracker();
                var peer=new PlumageMemory{Colors=Grey(100,40).Colors};
                b.Mind.Peers.Known.Add(peer);
                foreach(double t in new[]{-4,-3.5,-3,-2.5,-2,-1.85,-1.51,-1.46,-1.20,-.94,-.44,-.13,0}){
                    At(b,life+t);
                    if(t==-1.85||t==-1.51||t==-.94||t==-.44||t==-.13){
                        b.PersonSeen=person&&t==-1.85;f.RoomView(device+t,b.PersonSeen);continue;
                    }
                    if(t==-1.46&&!fresh)continue;
                    var sight=Grey(t>=-1.20?114:100,40);sight.MeshSample=mesh;
                    sight.CapturedUtc=CameraEpoch.AddSeconds(t);
                    tracker.Update(new[]{sight},life+t);
                    for(int i=0;i<=(repeated?3:0);i++)
                        f.Attend(b,tracker.Visible,1,null,0,sight.CapturedUtc,device+t);
                }
                At(b,life+.33);
                var clip=f.Listening(b,new WordClock(life+.33,0,.33,.8),new WordClock(device+.33,0,.33,.8));
                f.Heard(b,clip,SyntheticCallBand(4));
                if(clip==null||peer.Calls.Count!=(!person||fresh?1:0))
                    throw new Exception("İki poz arasındaki kişi kayboldu · "+person+" / "+fresh+" / "+repeated);
                paths++;
            }
            Check(paths==32,"32 izde hareketin iki ucu aynı kesintisiz gözlemde kalıyor, örtüşmeden sonra yeni duruşla bağ kurulabiliyor");
        }

        static void ClosedMotionBreaks(){
            int paths=0;
            foreach(bool mesh in new[]{false,true})foreach(bool replay in new[]{false,true})
            foreach(string cause in new[]{"clear","switch","return","multiple","missing","ambient","unknown","untimed","expired","reset"}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();track.Sight.MeshSample=mesh;
                var first=new PlumageMemory{Colors=track.Sight.Colors};
                var second=new PlumageMemory{Colors=new double[10]};second.Colors[6]=1;
                b.Mind.Peers.Known.Add(first);b.Mind.Peers.Known.Add(second);
                var shape=SyntheticCallBand(4);
                if(cause=="ambient")for(int v=1;v<=3;v++)PeerCall.Record(b.Mind.Peers.Ambient,shape,v);
                Action<double,double> screen=(t,x)=>{
                    At(b,100+t);track.Motion=x;track.Sight.CapturedUtc=CameraEpoch.AddSeconds(t);
                    var visible=cause=="missing"&&t==1.1?new PeerTrack[0]:new[]{track};
                    f.Attend(b,visible,cause=="multiple"&&t==1.1?2:visible.Length,null,0,track.Sight.CapturedUtc,70+t);
                };
                screen(-1.5,0);
                if(cause!="unknown"){f.RoomView(68.9,false);f.RoomView(69.7,false);}
                screen(0,.8);At(b,100.28);
                var clock=new WordClock(100.28,0,.28,.8);
                var clip=cause=="untimed"?f.Listening(b,clock):f.Listening(b,clock,new WordClock(70.28,0,.28,.8));
                b.PersonSeen=true;f.RoomView(70.5,true);screen(.65,0);
                b.PersonSeen=false;f.RoomView(70.9,false);
                if(cause=="switch"||cause=="return")track.Sight.Colors=second.Colors;
                if(cause=="reset")f.Clear();
                screen(1.1,0);
                if(cause=="return")track.Sight.Colors=first.Colors;
                screen(1.6,0);
                if(cause=="expired")At(b,108+SampleTime);
                f.Heard(b,clip,shape);
                if(replay)f.Heard(b,clip,SyntheticCallBand(7));
                if(clip==null||first.Calls.Count!=(cause=="clear"?1:0)||second.Calls.Count!=0||
                    first.Calls.Any(c=>c.Votes!=1||c.Distance(shape)!=0))
                    throw new Exception("Kapanan hareket aralığı yeni kaynağa aktarıldı · "+cause);
                paths++;
            }
            Check(paths==40,"40 dizide önceki ses ve hareket kimlik değişimi, eksik görüş, ortam sesi veya süre sınırını aşamıyor");
        }

        static void CallPairDeliveryOrder(){
            int cases=0;
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            foreach(bool mesh in new[]{false,true})foreach(double start in new[]{100.0,3000000.25})
            foreach(double delivery in new[]{0.0,1.5,4.0,6.0,8.0})
            foreach(double movement in new[]{-5-SampleTime,-5,-.25,1.0,4,4+SampleTime}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                var peer=new PlumageMemory{Colors=track.Sight.Colors};
                b.Mind.Peers.Known.Add(peer);var visible=new[]{track};track.Sight.MeshSample=mesh;
                Action<double,double,double> view=(frame,sample,motion)=>{
                    At(b,start+frame);track.Motion=motion;
                    track.Sight.CapturedUtc=origin.AddTicks((long)Math.Round(sample*TimeSpan.TicksPerSecond));
                    f.Attend(b,visible,1,null,0,origin.AddTicks((long)Math.Round(frame*TimeSpan.TicksPerSecond)));
                };
                view(-6,-6,0);
                if(movement<0)view(movement,movement,.7);
                view(0,0,0);
                var clip=f.Listening(b,new WordClock(start,0,0,.25));
                if(clip==null)throw new Exception("Tek kaynağın ses aralığı kurulamadı");
                var sound=SyntheticCallBand(4);
                foreach(double step in new[]{delivery,movement+.25,5.0,8.0}.Where(t=>t>=0).Distinct().OrderBy(t=>t)){
                    if(movement>0&&step==movement+.25)view(step,movement,.7);
                    // This later motion is outside the matching window. It
                    // must neither supply nor erase support for this sound.
                    if(step==5)view(5,5,.9);
                    if(step==delivery){
                        At(b,start+step);f.Heard(b,clip,sound);Array.Clear(sound,0,sound.Length);
                        f.Heard(b,clip,SyntheticCallBand(7));
                    }
                }
                bool paired=movement>=-5&&movement<=4;
                if(peer.Calls.Count!=(paired?1:0)||paired&&(peer.Calls[0].Votes!=1||peer.Calls[0].Distance(SyntheticCallBand(4))!=0))
                    throw new Exception("Ses bağı çözüm sırasıyla değişti · hareket "+movement+" / teslim "+delivery);
                cases++;
            }
            Check(cases==120,"120 dizide ses ile hareket kendi zamanlarında eşleşiyor, geç çözüm ve sonraki ilgisiz hareket sonucu değiştirmiyor");
        }
        static void PendingCallBreaks(){
            int paths=0;
            foreach(bool mesh in new[]{false,true})
            foreach(string cause in new[]{"person","empty","several","sleep","clear","ambient","identity","replay","still","fresh"}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                var peer=new PlumageMemory{Colors=track.Sight.Colors};
                var visible=new[]{track};b.Mind.Peers.Known.Add(peer);track.Sight.MeshSample=mesh;
                var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
                Action<int> view=second=>{
                    At(b,second);track.Sight.CapturedUtc=origin.AddSeconds(second);
                    f.Attend(b,visible,1,null,0,origin.AddSeconds(second));
                };
                var sound=SyntheticCallBand(4);
                if(cause=="ambient")for(int i=1;i<=3;i++)PeerCall.Record(b.Mind.Peers.Ambient,sound,i);
                view(99);view(100);
                f.Heard(b,f.Listening(b,new WordClock(100,0,0,.25)),sound);
                if(peer.Calls.Count!=0)throw new Exception("Hareketten önce ses bağı oluştu");
                At(b,101);
                switch(cause){
                    case "person":b.PersonSeen=true;view(101);b.PersonSeen=false;break;
                    case "empty":f.Attend(b,new PeerTrack[0]);break;
                    case "several":f.Attend(b,visible,2);break;
                    case "sleep":b.Action=Act.Uyuyor;view(101);b.Action=Act.Bakiniyor;break;
                    case "clear":f.Clear();break;
                    case "identity":
                        var other=new double[10];other[6]=1;
                        b.Mind.Peers.Known.Add(new PlumageMemory{Colors=other});
                        track.Sight.Colors=other;view(101);track.Sight.Colors=peer.Colors;break;
                    case "replay":track.Motion=.8;f.Attend(b,visible,1,null,0,origin.AddSeconds(101));break;
                }
                track.Motion=cause=="still"||cause=="replay"?0:.7;
                view(102);view(103);
                if(b.Mind.Peers.Known.Sum(p=>p.Calls.Count)!=(cause=="fresh"?1:0))
                    throw new Exception("Bekleyen ses başka bir kaynağa aktarıldı · "+cause);
                paths++;
            }
            Check(paths==20,"20 dizide karışan kaynaklar, kopan görüş ve yinelenen poz bekleyen sesi bir bireye bağlamıyor");
        }
        static void CallSourceContinuity(){
            int paths=0;
            foreach(bool mesh in new[]{false,true})foreach(int delay in new[]{0,1,2,3})
            foreach(string cause in new[]{"continuous","change","return","person","shared movement"}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();
                var visible=new[]{track};track.Sight.MeshSample=mesh;
                var other=new double[10];other[6]=1;
                var first=new PlumageMemory{Colors=track.Sight.Colors};
                var second=new PlumageMemory{Colors=other};
                b.Mind.Peers.Known.Add(first);b.Mind.Peers.Known.Add(second);
                Action<int,double> view=(t,motion)=>{
                    At(b,t);track.Motion=motion;track.Sight.CapturedUtc=CameraEpoch.AddSeconds(t);
                    f.Attend(b,visible,1,null,0,CameraEpoch.AddSeconds(t));
                };
                view(99,0);view(100,0);
                var clip=f.Listening(b,new WordClock(100,0,0,.25));var sound=SyntheticCallBand(4);
                if(delay==0)f.Heard(b,clip,sound);
                b.PersonSeen=cause=="person"||cause=="shared movement";
                if(cause=="change"||cause=="return")track.Sight.Colors=other;
                view(101,cause=="shared movement"?.7:0);
                if(delay==1)f.Heard(b,clip,sound);
                b.PersonSeen=false;if(cause=="return")track.Sight.Colors=first.Colors;
                view(102,cause=="shared movement"?0:.7);
                if(delay==2)f.Heard(b,clip,sound);
                view(103,0);
                if(delay==3)f.Heard(b,clip,sound);
                if(first.Calls.Count!=(cause=="continuous"?1:0)||second.Calls.Count!=0)
                    throw new Exception("Eski ses değişmiş görüntüye bağlandı · "+cause+" / "+delay);
                // A new interval after the interruption is independent. A
                // movement from the shared frame cannot confirm it by itself.
                if(cause!="continuous"){
                    var fresh=f.Listening(b,new WordClock(103,0,0,.25));
                    f.Heard(b,fresh,SyntheticCallBand(7));
                    if(cause=="shared movement"&&first.Calls.Count!=0)
                        throw new Exception("Ortak kaynaklı hareket tek başına sonraki sesi doğruladı");
                    view(104,.7);
                    var expected=cause=="change"?second:first;
                    if(first.Calls.Count+second.Calls.Count!=1||expected.Calls.Count!=1||
                        expected.Calls[0].Distance(SyntheticCallBand(7))!=0)
                        throw new Exception("Bağımsız sesle eşleşme yeniden kurulamadı · "+cause+" / "+delay);
                }
                paths++;
            }
            Check(paths==40,"40 dizide aynı takip numarası kaynak değişimini gizlemiyor, geç çözülen ses öteki bireye aktarılmıyor");
        }
        static void CurrentPeerVoice(){
            int cases=0;
            foreach(bool defer in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool shared in new[]{false,true})foreach(double gap in new[]{0,SampleTime,2}){
                var b=Fresh();var f=b.Attention.Flock;var track=TrainingPartner();var visible=new[]{track};
                var known=new PlumageMemory{Colors=track.Sight.Colors,Encounters=4,VisitStart=60,LastSeen=99};
                b.Mind.Peers.Known.Add(known);b.PersonSeen=shared;
                var older=SyntheticCallBand(2);var newer=SyntheticCallBand(7);
                for(int visit=1;visit<=3;visit++){
                    if(visit<3)PeerCall.Record(known.Calls,older,visit);
                    PeerCall.Record(known.Calls,newer,visit);
                }
                At(b,100);f.Attend(b,visible);
                At(b,105);if(!defer)f.Attend(b,visible);
                var clips=new[]{new WordClock(104-gap,0,0,.75),new WordClock(104,0,0,.25)};
                foreach(int i in reverse?new[]{1,0}:new[]{0,1}){
                    var input=(byte[])(i==0?older:newer).Clone();
                    f.Heard(b,f.Listening(b,clips[i]),input);
                    Array.Clear(input,0,input.Length);
                }
                f.Attend(b,visible);
                if(!Near(f.Familiarity,.57))throw new Exception("Güncel işitsel iz teslim sırası veya geçici ses dizisiyle değişti");
                At(b,112);f.Attend(b,visible);
                if(!Near(f.Familiarity,.57))throw new Exception("İşitsel iz son örneğinden önce zaman aşımına uğradı");
                At(b,112+SampleTime);f.Attend(b,visible);
                if(!Near(f.Familiarity,.12))throw new Exception("Süresi geçen işitsel iz tanımaya katıldı");
                cases++;
            }
            Check(cases==24,"24 teslim düzeninde güncel çağrı ve sekiz saniyelik izi kaynak zamanını izliyor");
        }

        static void BufferedRoomSources(){
            // The camera can see a person enter and leave entirely between two
            // desktop scans. Use synthetic camera input, with profiles disabled,
            // and segment a real sequence of PCM blocks without opening a device.
            var view=TimedPortrait(CameraEpoch,5000,null,0);
            var silent=new short[Hearing.Samples];
            var tone=Enumerable.Range(0,Hearing.Samples).Select(i=>(short)(i%2==0?2300:-2300)).ToArray();
            int paths=0;
            foreach(double device in new[]{120.0,3000000.25})foreach(int queued in new[]{0,640,4480})
            foreach(bool mesh in new[]{false,true})
            foreach(string mode in new[]{"clear","before","during","several","leave","end","after","decode","late","pending","known","spill"}){
                var b=SocialSubject();var f=b.Attention.Flock;var track=TrainingPartner();track.Sight.MeshSample=mesh;
                var peer=new PlumageMemory{Colors=track.Sight.Colors};
                var sound=SyntheticCallBand(4);var visible=new[]{track};b.Mind.Peers.Known.Add(peer);
                int prior=mode=="known"?3:0;
                for(int v=1;v<=prior;v++)PeerCall.Record(peer.Calls,sound,v);
                using(var camera=new CameraSense())using(var ear=new Hearing()){
                    const double life=2000003.015;
                    Action<double,int> room=(t,count)=>{
                        view.Room.Input.Acquired=device+t;view.Room.Input.CameraAt=CameraEpoch.AddSeconds(t);view.Count=count;
                        camera.ApplyView(b,view,false,false);b.PersonSeen=camera.Seen;
                    };
                    Action<double,double> screen=(t,x)=>{
                        At(b,life+t);track.Motion=x;track.Sight.CapturedUtc=CameraEpoch.AddSeconds(t);
                        f.Attend(b,visible,1,null,0,track.Sight.CapturedUtc);
                    };
                    screen(-1.75,0);room(-1.5,mode=="before"||mode=="spill"?1:0);
                    if(mode!="spill"){room(-1,0);screen(-.9,mode=="pending"?0:.7);}
                    bool overlap=mode=="during"||mode=="known"||mode=="leave";
                    room(-.6,mode=="several"?2:overlap?1:0);
                    if(mode=="late"||mode=="pending")screen(0,0);
                    else{
                        if(mode=="end")room(0,1);
                        else room(-.2,mode=="leave"?1:0);
                        if(mode=="leave"||mode=="end"){room(.23,0);screen(.24,0);}
                        else{screen(0,mode=="spill"?.7:0);room(.25,mode=="after"?1:0);}
                    }
                    // 17 voiced blocks plus eight quiet ones. The segmenter
                    // includes one quiet block and discounts seven at delivery.
                    PeerListening clip=null;
                    for(int i=1;i<=25;i++){
                        double t=(i-18)*.04+queued*SampleTime;
                        ear.BeginBlock(device+t,life+t,queued);
                        ear.Segment(i<=17?tone:silent,Hearing.Samples,audio=>{
                            double length=audio.Length*SampleTime;
                            At(b,life+t);
                            clip=f.Listening(b,ear.Timing(length),ear.DeviceTiming(length));
                        });
                    }
                    bool shared=overlap||mode=="several"||mode=="end"||mode=="spill";
                    if(clip==null||clip.Shared!=shared||!Near(clip.At,life)||!Near(clip.Start,life-.72))
                        throw new Exception("Kesit ve yüz farklı saatlere bağlandı · "+mode);
                    int seed=b.Seed;var action=b.Action;var intent=b.Mind.Intention;
                    if(mode=="decode")room(.6,1);
                    if(mode=="late"){room(-.2,1);room(.1,0);}
                    At(b,life+.8);f.Heard(b,clip,sound);f.Heard(b,clip,sound);
                    if(mode=="pending"){room(-.2,1);room(.1,0);}
                    if(seed!=b.Seed||action!=b.Action||intent!=b.Mind.Intention||b.People.Count!=0)
                        throw new Exception("Anonim ses aralığı kimlik ya da karar üretti");
                    room(1,0);screen(1,.7);
                    bool single=mode=="clear"||mode=="before"||mode=="after"||mode=="decode";
                    if(peer.Calls.Sum(p=>p.Votes)!=prior+(single?1:0))
                        throw new Exception("Kişi ve kuşun eşliği çözüm anına göre değişti · "+mode);
                    paths++;
                }
            }
            Check(paths==144,"144 dizide iki ekran taraması arasındaki yüz, sesin kendi zamanında ayırt ediliyor, geç gelen kişi eski sesi silmiyor");
        }

        static void RoomCaptureEdges(){
            int paths=0;
            foreach(double device in new[]{13.97,3000000.0,2147483647.01})
            foreach(int queued in new[]{0,4313})foreach(double tail in new[]{.28,1.02})
            foreach(double shift in new[]{-SampleTime,0,SampleTime})
            foreach(string mode in new[]{"arrival","departure","expiry","conflict","clear","gap","short","fresh","unknown","invalid"}){
                var b=SocialSubject();var f=b.Attention.Flock;var visible=new[]{TrainingPartner()};
                Action<double,bool> room=(t,seen)=>f.RoomView(device+t,seen);
                bool shared=false;
                switch(mode){
                    case "arrival":room(shift,true);room(.23,false);shared=shift<=0;break;
                    case "departure":room(-1.25,true);room(-1+shift,false);shared=shift>0;break;
                    case "expiry":room(-2.3+shift,true);shared=shift>=0;break;
                    case "conflict":room(-1,false);room(-1,true);room(-1,false);shared=true;break;
                    case "clear":room(-1,true);f.Clear();break;
                    case "gap":room(-1.5,false);room(.1,true);b.PersonSeen=shared=true;break;
                    case "short":room(-1.1,false);room(.1,true);b.PersonSeen=shared=true;break;
                    case "fresh":room(-1.1,false);room(-.2,false);room(.1,true);b.PersonSeen=true;break;
                    case "unknown":room(.1,true);b.PersonSeen=shared=true;break;
                    case "invalid":room(Double.NaN,true);room(Double.PositiveInfinity,true);room(-1,false);room(-1.1,true);break;
                }
                At(b,98);f.Attend(b,visible);At(b,100);f.Attend(b,visible);
                double lag=tail+queued*SampleTime;At(b,100+lag);
                var clip=f.Listening(b,new WordClock(100+lag,queued,tail,1),new WordClock(device+lag,queued,tail,1));
                if(clip==null||clip.Shared!=shared)throw new Exception("Oda görüntüsü sınırı · "+mode+" / "+shift);
                paths++;
            }
            Check(paths==360,"360 kesitte tek örnek farkı, yinelenen kare ve görüş kesintisi olası ses kaynaklarını ayırıyor");
        }

        static void PeerPresenceEdges(){
            int runs=0;
            foreach(double origin in new[]{100.13,3000000.25,2147483647.5})
            foreach(double shift in new[]{-SampleTime,0,SampleTime,.01,.15,.25,.4,.7})
            foreach(bool earlier in new[]{false,true})foreach(int count in new[]{1,2}){
                var b=Fresh();var f=b.Attention.Flock;var empty=new PeerTrack[0];
                var seen=new[]{new PeerTrack{Id=10,Sight=Grey(230,100)}};
                At(b,origin-.1);f.Attend(b,empty);
                if(earlier){
                    At(b,origin+.15);f.Attend(b,seen,2);
                    At(b,origin+.42);f.Attend(b,empty);
                }
                At(b,origin+1+shift+.05);f.Attend(b,seen,count,null,.05);
                At(b,origin+2.02);
                var clock=new WordClock(b.ObservationTime,0,1.02,1);
                if(f.PeerDuring(b,clock)!=(earlier||shift<=0)||f.Listening(b,clock)!=null)
                    throw new Exception("Daha sonraki kaynak eski sesle eşleşti "+shift+" / "+earlier);
                f.Clear();
                if(f.PeerDuring(b,clock))throw new Exception("Temizlenen görsel aralık geri geldi");
                runs++;
            }
            foreach(double delta in new[]{-SampleTime,0,SampleTime}){
                var b=Fresh();var f=b.Attention.Flock;
                At(b,99.75+delta);f.Attend(b,new PeerTrack[0],2);
                At(b,100);f.Attend(b,new PeerTrack[0]);
                At(b,101.28);
                if(f.PeerDuring(b,new WordClock(101.28,0,.28,1))!=(delta>=0))
                    throw new Exception("Önceki görüntünün çeyrek saniye sınırı");
            }
            Check(runs==96,"96 akışta yalnız ses sonrasında gelen kaynak dışarıda kalıyor, önceki ve belirsiz eşlik korunuyor");
        }

        static byte[] SyntheticCallBand(int band){
            var shape=new byte[PeerCall.Bands*PeerCall.Phases];
            for(int i=0;i<PeerCall.Phases;i++)shape[i*PeerCall.Bands+band]=255;
            return shape;
        }
        static void PeerClockBreaks(){
            var empty=new PeerTrack[0];
            int checks=0;
            foreach(string mode in new[]{"clear","rollback","nan","old","source","multiple","sleep","pause"}){
                var b=Fresh();var f=b.Attention.Flock;At(b,100);f.Attend(b,empty);
                At(b,101.28);
                var clock=new WordClock(101.28,0,.28,.75);
                var clip=f.Listening(b,clock);if(clip==null)throw new Exception("Eksik sınama kesiti");
                f.Heard(b,clip,SyntheticCallBand(0));
                switch(mode){
                    case "clear":f.Clear();break;
                    case "rollback":At(b,99);f.Attend(b,empty);break;
                    case "nan":f.Attend(b,empty,0,null,double.NaN);break;
                    case "old":At(b,110);f.Attend(b,empty);break;
                    case "source":f.Attend(b,new[]{new PeerTrack{Id=3,Sight=Grey(110,90)}});break;
                    case "multiple":f.Attend(b,empty,2);break;
                    case "sleep":b.Action=Act.Uyuyor;f.Attend(b,empty);b.Action=Act.Bakiniyor;break;
                    case "pause":b.Paused=true;f.Attend(b,empty);b.Paused=false;break;
                }
                // Except for the explicit expiry case, verify the break while
                // the old sample would still be young enough to contribute.
                double resume=mode=="old"?111:101.5;
                At(b,resume);f.Attend(b,empty);
                f.Heard(b,clip,SyntheticCallBand(1));
                if(b.Mind.Peers.Ambient.Count!=0)throw new Exception("Kesinti üzerinden ses öğrenildi "+mode);
                double at=resume+1.28;At(b,at);f.Attend(b,empty);
                foreach(var invalid in new[]{default(WordClock),new WordClock(at,-1,.28,.5),
                    new WordClock(double.NaN,0,.28,.5),new WordClock(at,0,double.NaN,.5),
                    new WordClock(at,0,.28,0),new WordClock(at+SampleTime,0,0,.5),
                    new WordClock(at,0,.28,double.PositiveInfinity)})
                    if(f.Listening(b,invalid)!=null||f.PeerDuring(b,invalid))throw new Exception("Geçersiz ses saati");
                f.Heard(b,f.Listening(b,new WordClock(at,0,.28,.5)),SyntheticCallBand(2));
                if(b.Mind.Peers.Ambient.Count!=1)throw new Exception("Kesintiden sonra yeni ses kayboldu");
                checks++;
            }
            Check(checks==8,"Eksik, gelecek ve bozuk saatler ilişki üretmiyor, kesinti sonrası yeni duyum öğreniliyor");
        }

        static void PeerReplayIntervals(){
            int runs=0;
            foreach(int count in new[]{1,2,5,9})foreach(bool repeat in new[]{false,true})
            foreach(bool delayed in new[]{false,true}){
                var b=Fresh();var f=b.Attention.Flock;var empty=new PeerTrack[0];
                At(b,100);f.Attend(b,empty);
                for(int i=0;i<count;i++){
                    double end=100.5+i*.5;At(b,end+.28);if(!delayed)f.Attend(b,empty);
                    var clip=f.Listening(b,new WordClock(end+.28,0,.28,.5));
                    var sound=SyntheticCallBand(i);
                    f.Heard(b,clip,new byte[1]);f.Heard(b,clip,sound);
                    Array.Clear(sound,0,sound.Length);
                    if(i==0&&repeat)for(int j=0;j<6;j++){
                        f.Heard(b,clip,SyntheticCallBand(11));
                        f.Heard(b,f.Listening(b,new WordClock(end+.32,640,.28,.5)),SyntheticCallBand(10));
                    }
                }
                At(b,106);f.Attend(b,empty);
                var calls=b.Mind.Peers.Ambient;
                if(calls.Count!=count||!Enumerable.Range(0,count).All(i=>calls.Any(c=>
                    c.Votes==1&&c.Distance(SyntheticCallBand(i))==0)))
                    throw new Exception("Tekrar bağımsız sesi bastırdı "+count+" / "+repeat+" / "+delayed);
                runs++;
            }
            Check(runs==16,"Aynı kesitin yinelenmesi yeni oy üretmiyor, onay bekleyen dokuz farklı ses de korunuyor");
            // Crossing a wall-clock boundary must not add a whole vote.
            var bird=Fresh();var flock=bird.Attention.Flock;
            At(bird,88);flock.Attend(bird,new PeerTrack[0]);
            foreach(double end in new[]{90-SampleTime,90.5}){
                var clock=new WordClock(end+1.02,0,1.02,.5);
                At(bird,end+1.02);flock.Attend(bird,new PeerTrack[0]);
                flock.Heard(bird,flock.Listening(bird,clock),SyntheticCallBand(5));
            }
            var call=bird.Mind.Peers.Ambient.Single();
            Check(call.Votes==1&&call.LastVote==2&&Near(call.Strength,1+(.5+SampleTime)/45),
                "Sınırı aşan ses yalnızca kesit bitişleri arasındaki süre kadar güçleniyor");
        }
    }
}
