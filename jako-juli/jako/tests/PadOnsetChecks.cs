using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static PadOnset PadStep(bool mirror,bool coarse){
            var touch=new PadOnset();
            var input=new double[PlantarAfferents.Pads];
            var control=new StretchChannel();
            int first=mirror?12:0,second=mirror?8:20;
            for(int i=0;i<=54;i++){
                if(i==2)input[first]=.4;
                if(i==14)input[second]=.4;
                if(i>0){
                    // Closed form for a held step through the 12 and
                    // 60 ms filters, independent of the tissue recurrence.
                    double age=Math.Max(0,i-2);
                    control.Advance(12*.4*1.25*(Math.Exp(-age/60)-Math.Exp(-age/12)),i);
                }
                if(coarse&&i!=0&&i!=2&&i!=14&&i!=36&&i!=54)continue;
                int bearing=(i>=36?(mirror?2:1):0)+(i>=54?(mirror?1:2):0);
                double now=i*.001;
                // Retract a provisional contact at the same timestamp.
                touch.Observe(now,input,3);
                for(int copy=0;copy<3;copy++)touch.Observe(now,input,bearing);
                var c=touch.Read(first);
                if(c.Sent!=control.Sent||c.Received!=control.Received||c.Relayed!=control.Relayed||
                    c.Last!=control.Last||Math.Abs(c.Conductance-control.Conductance)>1e-10||
                    touch.Read(first+1).Sent!=0||touch.Latest.HasValue!=(i==54))
                    throw new Exception("Skin drive, frame revision or pad isolation");
            }
            return touch;
        }
        static void PadOnsetChecks(){
            SkinBalanceChecks();
            UnweighedChecks();
            ResidualClockChecks();
            ResidualBranchChecks();
            ResidualVariationChecks();
            AccommodationChecks();
            ConductionChecks();
            SensitivityChecks();
            ExposureChecks();
            PadDoseChecks();
            int residue=0;
            for(int k=0;k<3;k++){
                double r=k==0?.024:k==1?.020:.017;
                for(int i=-20;i<=20;i++)for(int j=-20;j<=20;j++){
                    var p=PerchSurface.Surface(i*.14,j*.15,r);
                    if(PerchSurface.RadialError(p)<r)residue++;
                    if(PadOnset.Depth(p,k)!=0||PadOnset.Depth(PerchSurface.Surface(i*.14,j*.15,r*(1-1e-12)),k)<=0)
                        throw new Exception("Tangent rounding or missing displacement");
                }
                foreach(int side in new[]{-1,1}){
                    double edge=side*PerchSurface.HalfLength;
                    var p=PerchSurface.Surface(edge,.55,.3*r);
                    p.X+=side*.4*r;
                    if(Math.Abs(PadOnset.Depth(p,k)-.5)>1e-10)throw new Exception("Finite cut face");
                    p.X+=side*r;
                    if(PadOnset.Depth(p,k)!=0)throw new Exception("Extended bark");
                }
            }
            Console.WriteLine("    Rounded tangents · {0} / 5043",residue);
            Check(residue>0,"5.043 teğet noktası basıdan ayrılıyor ve yarıçapın trilyonda biri kadar örtüşme korunuyor");
            foreach(bool mirror in new[]{false,true})foreach(bool coarse in new[]{false,true}){
                var touch=PadStep(mirror,coarse);
                var p=touch.Latest.Value;
                var a=mirror?p.Right:p.Left;var b=mirror?p.Left:p.Right;
                if(a.Mask!=1||b.Mask!=256||a.Emissions!=11||a.Arrivals!=10||a.Relays!=2||
                    b.Emissions!=12||b.Arrivals!=12||b.Relays!=3||
                    !CareReading.PadOnsetLine(touch,.06).Contains(mirror?"önce sağ":"önce sol")||
                    CareReading.PadOnsetLine(touch,31)!="")throw new Exception("Wrong side or delayed work");
            }
            Check(true,"Dört parmağın üçer yastığında kesik dal ucu, gecikme, ters sıra ve aynı karedeki düzeltme ayrı işleniyor");
            var s=new PadOnset();var x=new double[24];
            x[0]=x[12]=.5;s.Observe(0,x,3);s.Observe(.1,x,3);
            if(s.Latest.HasValue||s.Read(0).Sent!=0)throw new Exception("Invented onset at startup");
            Array.Clear(x,0,x.Length);s.Observe(.2,x,0);
            x[0]=x[12]=.5;s.Observe(.225,x,3);
            if(!CareReading.PadOnsetLine(s,.225).Contains("sıra belirsiz")||
                !CareReading.PadOnsetLine(s,.225).Contains("arası bilinmiyor")||s.Latest.Value.Left.Emissions!=0)
                throw new Exception("Tied observations ordered");
            s.Observe(.225,x,0);
            if(s.Latest.HasValue)throw new Exception("Revised load");
            s.Observe(.4,x,3);
            if(s.Latest.HasValue||s.Read(12).Received!=0)throw new Exception("Filled a missing interval");
            Array.Clear(x,0,x.Length);s.Observe(.45,x,0);
            x[2]=.5;s.Observe(.46,x,0);
            x[2]=0;x[13]=.5;s.Observe(.47,x,2);
            x[2]=.5;s.Observe(.48,x,3);
            if(s.Latest.HasValue)throw new Exception("Merged two separate touches");
            x[1]=double.NaN;s.Observe(.49,x,3);
            if(s.Latest.HasValue||s.Read(2).Sent!=0)throw new Exception("Invalid depth");
            Check(true,"İlk anda yük varsa, iki örtüşme aynı aralıktaysa veya arada veri eksikse temas sırası uydurulmuyor");
        }
        static void UnweighedChecks(){
            var x=new double[24];var known=new PadOnset();var mixed=new PadOnset();
            for(int i=0;i<=300;i++){
                double now=i*.001;
                x[0]=i>=20?.4:0;x[12]=i>=25?.3:0;
                int bearing=i>=60?3:0;
                known.Observe(now,x,bearing);
                mixed.Observe(now,x,bearing);
                if(i==32||i>=80){
                    mixed.Observe(now,x,null);mixed.Observe(now,x,null);
                    if(mixed.UnweighedAt(now)!=4097||mixed.Latest.HasValue||
                        mixed.RecentSignals(now).HasValue!=(i>=250))throw new Exception("Invented load or incomplete skin clock");
                }
                if(i==60&&(!known.Latest.HasValue||mixed.Latest.HasValue))
                    throw new Exception("Joined a load across an unknown interval");
                if(i==100&&!CareReading.PadOnsetLine(mixed,now).Contains("sol 1/12, sağ 1/12"))
                    throw new Exception("Geometry without load missing from panel");
                for(int pad=0;pad<x.Length;pad++){
                    var a=known.Read(pad);var b=mixed.Read(pad);
                    if(a.Sent!=b.Sent||a.Received!=b.Received||a.Relayed!=b.Relayed||
                        a.Last!=b.Last||a.Conductance!=b.Conductance)
                        throw new Exception("Loss of pressure reset skin timing");
                }
            }
            SameSkinAccount(SkinBill(known,.3),SkinBill(mixed,.3));
            if(mixed.UnweighedAt(.426).HasValue||CareReading.PadOnsetLine(mixed,.426)!="")
                throw new Exception("Stale skin reading");
            Array.Clear(x,0,x.Length);mixed.Observe(.31,x,null);
            if(mixed.UnweighedAt(.31)!=0)throw new Exception("Missing empty mask");
            x[0]=x[12]=.4;mixed.Observe(.32,x,3);
            if(mixed.Latest.HasValue||mixed.UnweighedAt(.32).HasValue)
                throw new Exception("Unknown pressure armed the next onset");
            Array.Clear(x,0,x.Length);mixed.Observe(.33,x,0);
            x[0]=x[12]=.4;mixed.Observe(.34,x,null);mixed.Observe(.34,x,3);
            if(!mixed.Latest.HasValue||mixed.Latest.Value.At!=.34||mixed.UnweighedAt(.34).HasValue)
                throw new Exception("Same-time correction to a measured load");
            mixed.Observe(.5,x,null);
            Check(mixed.ElapsedMs==0&&mixed.Read(0).Sent==0&&!mixed.Latest.HasValue,
                "Yük bilinmediğinde deri sinyalleri korunuyor, basınç dönüşü uydurulmuyor. Geometri de kesilirse iz sıfırlanıyor");
        }
        static readonly int[] PadStrides={1,25,100};
        static void PadRoute(Bird b,PadOnset.Pair installed,PadTotals[] totals){
            var pose=new BirdMotion();var raw=new double[24];var depth=new double[24];
            var traces=new[]{new PadOnset(),new PadOnset(),new PadOnset()};
            var integrated=PadOnset.Integrated();
            // Same landing path sampled at 1 ms. The two coarser observers
            // take subsets. No extra updates of the scene or the bird's senses.
            for(int i=1400;i<=1800;i++){
                PoseAt(b,i/2000.0);pose.Sample(b,b.ObservationTime,false);
                int bearing=0;
                for(int side=0;side<2;side++){
                    var foot=pose.Feet[side];
                    PlantarSense.ReadPads(foot,raw,12*side);
                    for(int d=0;d<4;d++){
                        int j=side*12+3*d;
                        if(raw[j]+raw[j+1]+raw[j+2]>1e-8)bearing|=1<<side;
                        var a=foot.Palm;
                        for(int k=0;k<3;k++){
                            var z=foot.Toe(d,k==0?FootPose.FirstJoint:k==1?FootPose.SecondJoint:FootPose.LastJoint);
                            depth[j+k]=PadOnset.Depth(a+.5*(z-a),k);a=z;
                        }
                    }
                }
                for(int k=0;k<PadStrides.Length;k++)if(i%PadStrides[k]==0){
                    if(k==1)integrated.Observe(.001*i,depth,bearing);
                    traces[k].Observe(.001*i,depth,bearing);
                    totals[k].Landing.Observe(.001*i,depth,bearing);
                }
            }
            var fine=traces[0].Latest.Value;
            for(int k=0;k<3;k++){
                var p=traces[k].Latest.Value;
                totals[k].Add(p);
                if(fine.Left.ObservedAt<=p.Left.ClearAt||fine.Left.ObservedAt>p.Left.ObservedAt||
                    fine.Right.ObservedAt<=p.Right.ClearAt||fine.Right.ObservedAt>p.Right.ObservedAt)
                    throw new Exception("Coarse bounds missed a finer sample");
            }
            var active=integrated.Latest.Value;
            if(!MatchPad(active.Left,installed.Left)||!MatchPad(active.Right,installed.Right))
                throw new Exception("Final leg geometry disagrees with independently sampled midpoints");
        }
        static bool MatchPad(PadOnset.Onset planned,PadOnset.Onset installed){
            return planned.Mask==installed.Mask&&planned.Emissions==installed.Emissions&&
                planned.Arrivals==installed.Arrivals&&planned.Relays==installed.Relays&&
                planned.Ticks==installed.Ticks&&planned.ClearArrivals==installed.ClearArrivals&&
                planned.ClearRelays==installed.ClearRelays&&planned.Coincident==installed.Coincident&&
                planned.FirstRelay==installed.FirstRelay&&planned.FirstClearRelay==installed.FirstClearRelay&&
                Math.Abs((planned.LoadedAt.Value-planned.ObservedAt)-
                         (installed.LoadedAt.Value-installed.ObservedAt))<1e-9;
        }
        sealed class PadTotals {
            internal readonly RelayLanding Landing=new RelayLanding();
            internal int ClearOrder,BothEarly,BothArrived,BothRelayed,Residual;
            internal double Min=double.PositiveInfinity,Max=double.NegativeInfinity;
            internal void Add(PadOnset.Pair p){
                Landing.Add(p);
                double delta=1000*(p.Right.ObservedAt-p.Left.ObservedAt);
                Min=Math.Min(Min,delta);Max=Math.Max(Max,delta);
                if(p.Earliest>=0||p.Latest<=0)ClearOrder++;
                if(p.Left.ObservedAt<p.Left.LoadedAt&&p.Right.ObservedAt<p.Right.LoadedAt)BothEarly++;
                if(p.Left.Arrivals>0&&p.Right.Arrivals>0)BothArrived++;
                if(p.Left.Relays>0&&p.Right.Relays>0)BothRelayed++;
                if(p.Left.ClearArrivals+p.Right.ClearArrivals+p.Left.ClearRelays+p.Right.ClearRelays>0)Residual++;
            }
        }
    }
}
