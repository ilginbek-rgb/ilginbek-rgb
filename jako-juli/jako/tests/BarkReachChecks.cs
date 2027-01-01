using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Inspect both rigid claw pieces on all four toes. Sample the full
        // geometry, before any view-dependent hiding of individual rings.
        static double ClawDepth(LegRig leg,FootPose foot,Point3D hip,double yaw,Vector3D shift,ref bool beyond){
            leg.Update(foot,hip,yaw,new Vector3D());
            double deepest=0;
            for(int d=0;d<4;d++)for(int k=3;k<5;k++){
                var part=(GeometryModel3D)leg.FullShape.Children[2+5*d+k];
                foreach(Point3D vertex in ((MeshGeometry3D)part.Geometry).Positions){
                    var point=part.Transform.Transform(vertex)+shift;
                    if(!SensoryTrace.Finite(point.X+point.Y+point.Z))throw new Exception("Invalid claw vertex");
                    // There is no radial surface beyond a cut end. Do not
                    // extend the analytic curve through empty space.
                    if(Math.Abs(point.X)>PerchSurface.HalfLength){beyond=true;continue;}
                    deepest=Math.Max(deepest,-PerchSurface.RadialError(point));
                }
            }
            return deepest;
        }

        static void BarkReachChecks(){
            var origin=new Point3D();
            Check(BarkReach.Fits(new Point3D(0,BarkReach.Span,0),origin,10)&&
                !BarkReach.Fits(new Point3D(0,BarkReach.Span+1e-8,0),origin,10)&&
                !BarkReach.Fits(new Point3D(0,-.1,0),origin,10),
                "İki eklem parçasının toplam erişimi aşılırsa çizimdeki esneme destek sayılmıyor");
            var invalid=new FootPose{Grip=1,Load=.5};
            if(BarkReach.OnBark(invalid,PerchSurface.HalfLength+.001)!=null||
                BarkReach.OnBark(invalid,double.NaN)!=null)throw new Exception("No branch");
            invalid.RemoteWeight=1;
            if(BarkReach.OnBark(invalid,0)!=null)throw new Exception("Foreign branch");
            invalid.RemoteWeight=0;invalid.Lift=.1;
            if(BarkReach.OnBark(invalid,0)!=null)throw new Exception("Raised palm");

            // Different angles and offsets from the incoming-wing replay.
            // This grid samples the modelled branch directly, with no peer.
            int cases=0,single=0,paired=0,oldDeep=0,remaining=0,lessDepth=0,cut=0,initiallyInside=0;
            double maximum=0,maximumFit=0;
            var leg=new LegRig();
            var rig=new Plumage();int applied=0;
            foreach(Place station in Enum.GetValues(typeof(Place)))foreach(int elevation in new[]{9,17,25,33,41})
            foreach(int pixels in new[]{31,49,69,93,121})foreach(double sign in new[]{-1.0,1.0}){
                var b=Fresh();b.Action=Act.Dinleniyor;b.Station=b.Target=station;At(b,100);
                var pose=new BirdMotion();pose.Sample(b,b.ObservationTime,station==Place.Yemlik);
                var body=FeedingPose.BodyTransform(pose);
                double dx=sign*pixels*.01,angle=elevation*Math.PI/180;
                var up=new Vector3D(0,Math.Cos(angle),-Math.Sin(angle));
                var motion=PerchSurface.Surface(pose.X+dx,0)-PerchSurface.Surface(pose.X,0);
                var shift=new Vector3D(dx,0,0)+up*(Math.Round(100*Vector3D.DotProduct(motion,up))*.01);
                var first=pose.Feet[0].Palm;var second=pose.Feet[1].Palm;
                var initial=pose.Feet[0].Toe(0,FootPose.LastJoint);
                var sampled=BarkReach.Estimate(pose,shift).Value;
                int expected=0;
                bool beyond=false;
                double before=0,after=0;
                for(int i=0;i<2;i++){
                    var f=pose.Feet[i];var hip=body.Transform(FootPose.Hip(i));
                    var fit=BarkReach.OnBark(f,dx);
                    // Independent reach bound at the top of the log, before
                    // the drawing rig has a chance to stretch either link.
                    var gap=PerchSurface.Surface(f.X+dx,0,.020)-(hip+shift);
                    if(gap.Y>=0||gap.LengthSquared>4*FootPose.LegLink*FootPose.LegLink)continue;
                    expected++;
                    if(sampled.Reachable!=2)continue;
                    before=Math.Max(before,ClawDepth(leg,f,hip,pose.Yaw,shift,ref beyond));
                    after=Math.Max(after,ClawDepth(leg,fit,hip+shift,pose.Yaw,new Vector3D(),ref beyond));
                }
                // Compare the installed bones with the independent span
                // bound and the cut ends measured on the full nail meshes.
                rig.Pose(b,pose,new Vector3D(0,Math.Sin(angle),Math.Cos(angle)));
                rig.Root.Transform=new TranslateTransform3D(shift);
                var projection=LegProjection.Create(pose,new Rect[0],new Point(),new Vector3D(.01,0,0),.01*up);
                bool fitted=rig.FitBark(pose,shift,projection);
                if(fitted!=(expected==2&&!beyond))throw new Exception("Unreachable grip or cut end");
                if(fitted){
                    if(StandingClawDepth(rig.Root)!=0)throw new Exception("Installed claw inside wood");
                    applied++;
                }
                if(expected!=sampled.Reachable||sampled.Opposed!=expected||pose.Feet[0].Palm!=first||
                    pose.Feet[1].Palm!=second||pose.Feet[0].Toe(0,FootPose.LastJoint)!=initial||
                    !BarkReach.Estimate(pose,shift).Value.Equals(sampled)||
                    b.Attention.Soles.Current(b.ObservationTime))throw new Exception("Changed or overstated support");
                cases++;
                if(expected==1)single++;
                if(expected!=2)continue;
                paired++;
                if(beyond)cut++;
                maximum=Math.Max(maximum,before);maximumFit=Math.Max(maximumFit,after);
                if(before>0)initiallyInside++;
                if(before>FootPose.TipPad)oldDeep++;
                if(after>0)remaining++;
                if(after<before)lessDepth++;
            }
            Console.WriteLine("    Palm spans {0} + {1} · claw depth {2:R} to {3:R} · deep {4} · residual {5} · improved {6}",
                paired,single,maximum,maximumFit,oldDeep,remaining,lessDepth);
            Check(cases==250&&paired==239&&single==11&&cut==5,
                "Beş konumda 250 geometri · yalnız tek bacağın eriştiği örnekler çift ayak desteğinden ayrılıyor");
            Check(applied==234,"234 duruşta iki bacak birlikte dala uyuyor. Erişimin yetmediği 11 ve dal ucunu aşan 5 duruş korunuyor");
            // Cases with zero intrusion at both placements cannot improve.
            Check(lessDepth==initiallyInside&&oldDeep>0&&maximumFit==0&&remaining==0,
                "İki ayağın eriştiği örneklerde yerel kabuğa uyan tırnak köşeleri yüzeyin dışında kalıyor");
        }
    }
}
