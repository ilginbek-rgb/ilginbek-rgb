using System;

namespace Tunek
{
    public static partial class Checks
    {
        static HeatWaterBalance.FootSeries TransmissionSeries(PlantarAfferents pads,FootTransmission path){
            var total=new HeatWaterBalance.SensoryReserve(65536*ReserveUnit,2000*ReserveUnit,.75);
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return new HeatWaterBalance.FootSeries(pads,flux,.5,4,.5,
                ReserveUnit,2*ReserveUnit,12*ReserveUnit,total,.5,true,null,
                new HeatWaterBalance.RespiratoryLag(.1875,40),true,path,4*ReserveUnit);
        }

        // Independent reduction of the original, two-path observation log.
        // The two models can differ in release and relay, never in the
        // number of sensory emissions or delayed arrivals.
        static double AuditTransmission(PlantarAfferents pads,HeatWaterBalance.FootBalance value,bool active){
            int sent=0,arrived=0,relayed=0;
            double weight=0;
            for(int t=1;t<=pads.ElapsedMs;t++)for(int foot=0;foot<2;foot++)for(int c=0;c<5;c++){
                var w=pads.ReleaseTick(t,foot,c);
                sent+=w.Emitted;arrived+=w.Arrivals;
                relayed+=active?w.ActivityPulses:w.RelayPulses;
                weight+=active?w.ActivitySum:w.Sum;
            }
            var s=value.Signals;
            if(sent!=s.Emissions||arrived!=s.Arrivals||relayed!=s.Relays||!NearToe(weight,s.ReleaseWeight))
                throw new Exception("Mixed transmission paths");
            double units=sent+2*arrived+4*weight+12*relayed;
            double paid=value.Body.MetabolicJ.Value-2*pads.ElapsedMs*.001;
            if(!NearToe(units*ReserveUnit,.75*paid+value.LeftDebtJ+value.RightDebtJ))
                throw new Exception("Unbalanced local reserve");
            return units;
        }

        static void TransmissionTailChecks(){
            int cases=0,afterWrap=0;
            foreach(var path in new[]{FootTransmission.FixedRecovery,FootTransmission.ActivityRecovery})
            foreach(bool coupled in new[]{false,true})foreach(int foot in new[]{0,1})
            foreach(int cut in new[]{57,281})foreach(int change in new[]{1,17})foreach(bool release in new[]{true,false}){
                var pads=new PlantarAfferents(coupled);
                var stream=TransmissionSeries(pads,path);
                var load=new double[PlantarAfferents.Pads];
                SetDigitLoad(load,foot,1,1);
                pads.Observe(0,load);
                for(int t=90;t<cut;t+=90){pads.Observe(t*.001,load);stream.Read(t*.001);}
                double at=cut*.001;
                pads.Observe(at,load);
                var opening=stream.Read(at);
                var target=new double[load.Length];
                if(!release)SetDigitLoad(target,1-foot,2,.92);
                var projected=release?stream.ProjectRelease(at,75,change):stream.ProjectPressure(at,75,change,target);
                var quiet=stream.ProjectQuiet(at,3);
                var control=stream.ProjectQuiet(at,3,false);
                if(control.Signals.ReleaseWeight!=opening.Signals.ReleaseWeight||
                    control.Signals.Relays!=opening.Signals.Relays||
                    quiet.Signals.Arrivals!=opening.Signals.Arrivals+pads.DueFromQueue(foot,3,true)||
                    quiet.Signals.Emissions!=opening.Signals.Emissions||stream.Read(at)!=opening||pads.ElapsedMs!=cut)
                    throw new Exception("Continuation leaked or charged the wrong terminal");
                if(cut==57&&!(quiet.Signals.ReleaseWeight>opening.Signals.ReleaseWeight))
                    throw new Exception("Lost delayed release");
                // Cross-check the suppression forecast with a separate
                // per-channel pulse-mask simulator and no new emissions.
                var due=new PlantarAfferents.ReleaseWindow();
                for(int c=0;c<5;c++){
                    var copy=new PlantarAfferents.TerminalCopy(pads,c);
                    for(int i=0;i<3;i++)due.Include(copy.Advance(0));
                }
                bool active=path==FootTransmission.ActivityRecovery;
                if(!NearToe(quiet.Signals.ReleaseWeight-opening.Signals.ReleaseWeight,active?due.ActivitySum:due.Sum)||
                    quiet.Signals.Relays-opening.Signals.Relays!=(active?due.ActivityPulses:due.RelayPulses))
                    throw new Exception("Wrong residual drive or pending arrival");
                pads.Observe((cut+change)*.001,target);
                double end=(cut+75)*.001;
                pads.Observe(end,target);
                var actual=stream.Read(end);
                AgreeFootBudget(projected,actual);
                if(!NearToe(actual.Signals.ReleaseWeight,projected.Signals.ReleaseWeight))
                    throw new Exception("Recovery memory lost at forecast boundary");
                if(cut==57)AuditTransmission(pads,actual,path==FootTransmission.ActivityRecovery);
                else afterWrap++;
                cases++;
            }
            Check(cases==64&&afterWrap==32,
                "İki sinaps modelinde öngörü ve ölçüm aynı · 64 yük değişimi, 32’si kayıt penceresi aşıldıktan sonra");
        }

        struct TransmissionChange {
            internal double Units,Weight;
            internal long Relays;
        }
        static TransmissionChange TransmissionImpact(double[] entry,double e,bool preload,bool control=false){
            var impact=new HeatWaterBalance.YieldingContact(entry[1]*.001,-.15,1,e,.01025,.25,2);
            var pads=new PlantarAfferents(true);
            var a=TransmissionSeries(pads,FootTransmission.FixedRecovery);
            var b=TransmissionSeries(pads,FootTransmission.ActivityRecovery);
            var sparse=TransmissionSeries(pads,FootTransmission.ActivityRecovery);
            var input=new double[PlantarAfferents.Pads];var bin=new[]{input};
            pads.Observe(0,input);
            for(int t=0;t<144;t++){
                double begin=(t-48-entry[0])*.001;
                double level=preload&&t>=4&&t<24?.83:control?0:impact.SampleLoad(begin,begin+.001)/40;
                SetDigitLoad(input,0,0,level);
                if(!pads.ObserveBins(pads.Generation,t,1,bin))throw new Exception("Missing pressure interval");
                if(t%11==0)b.Read((t+1)*.001);
            }
            double at=pads.ElapsedMs*PlantarAfferents.Step;
            var x=a.Read(at);var y=b.Read(at);var z=sparse.Read(at);
            AgreeFootBudget(y,z);
            if(y.Signals.ReleaseWeight!=z.Signals.ReleaseWeight||
                x.RightMinimumJ!=0||y.RightMinimumJ!=0)throw new Exception("Readout frequency or side");
            double first=AuditTransmission(pads,x,false),second=AuditTransmission(pads,y,true);
            var ca=a.Outstanding(at,2).Value;var cb=b.Outstanding(at,2).Value;
            double delta=second-first,inputJ=delta*ReserveUnit/.75;
            if(!NearToe(y.Body.MetabolicJ.Value-x.Body.MetabolicJ.Value+cb.InputJ-ca.InputJ,inputJ)||
                !NearToe(y.Body.StoredJ.Value-x.Body.StoredJ.Value+cb.HeatJ-ca.HeatJ,.625*inputJ)||
                !NearToe(y.Body.WaterChangeMg.Value-x.Body.WaterChangeMg.Value+cb.WaterMg-ca.WaterMg,-.0625*inputJ))
                throw new Exception("Release, relay and respiration do not balance");
            if(a.ProjectRelease(at,10,1)!=null||b.ProjectPressure(at,10,1,input)!=null||
                a.ProjectQuiet(at,3)==null)throw new Exception("Mistook an interval mean for a measured endpoint");
            return new TransmissionChange{Units=delta,Weight=y.Signals.ReleaseWeight-x.Signals.ReleaseWeight,
                Relays=y.Signals.Relays-x.Signals.Relays};
        }

        static void FootTransmissionChecks(){
            TransmissionTailChecks();
            int cases=0,more=0,fewer=0,equal=0,stronger=0,changed=0;
            int higher=0,lower=0,extra=0,less=0;
            double low=double.PositiveInfinity,high=double.NegativeInfinity;
            // Keep the 20 ms preload as a separate control. Its own
            // relay pulses must not be attributed to the later contact.
            var prior=TransmissionImpact(new[]{0.0,200.0},.5,true,true);
            // New synthetic entry speeds, switch amplitudes, delays and
            // restitution values. No pose, action or peer data are involved.
            for(int speed=175;speed<=325;speed+=25)foreach(double nominal in new[]{4.5,6.5})
            foreach(double e in new[]{.35,.65,.95}){
                var reference=new double[2];
                foreach(int change in new[]{0,-350,350}){
                    var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                    if(entry[0]<0)throw new Exception("Missing entry");
                    var alone=TransmissionImpact(entry,e,false);
                    var both=TransmissionImpact(entry,e,true);
                    double interaction=both.Units-prior.Units-alone.Units;
                    if(interaction>1e-10)higher++;
                    if(interaction< -1e-10)lower++;
                    if(both.Relays>prior.Relays+alone.Relays)extra++;
                    if(both.Relays<prior.Relays+alone.Relays)less++;
                    low=Math.Min(low,interaction);high=Math.Max(high,interaction);
                    for(int i=0;i<2;i++){
                        var delta=i==0?alone:both;
                        if(delta.Weight>1e-10)stronger++;
                        if(delta.Relays>0)more++;
                        else if(delta.Relays<0)fewer++;
                        else equal++;
                        if(change==0)reference[i]=delta.Units;
                        else if(!NearToe(reference[i],delta.Units))changed++;
                        cases++;
                    }
                }
            }
            Console.WriteLine("    Terminal {0} · stronger {1} · relay +/=/- {2}/{3}/{4} · changed {5}",
                cases,stronger,more,equal,fewer,changed);
            Console.WriteLine("    Preload alone {0:R} ({1}) · interaction +/- {2}/{3} · relay +/- {4}/{5} · {6:R} to {7:R}",
                prior.Units,prior.Relays,higher,lower,extra,less,low,high);
            Check(cases==252&&stronger==252&&more==126&&equal==126&&fewer==0&&changed==14,
                "Aynı gelişlerin iki ayrı iletim hesabında salım, ara nöron, enerji, ısı ve su birlikte izleniyor");
            Check(prior.Relays==1&&higher==126&&lower==0&&extra==84&&less==0&&
                NearToe(low,5.49971023490157)&&NearToe(high,35.32592486849552),
                "Ön yükün kendi etkisi ayrılınca 126 temasın 84’ünde ek ara nöron atımı kalıyor");
        }
    }
}
