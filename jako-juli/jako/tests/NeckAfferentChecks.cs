using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void NeckClearanceChecks(){
            var solver=new HeadContour.Clearance();
            var shape=new HeadContour.Envelope();
            foreach(var p in new[]{new Point(-1,-1),new Point(-1,1),new Point(1,-1),new Point(1,1)})shape.Add(p);
            var square=new Rect(-2,-2,4,4);
            var a=new Vector(-9,0);var b=new Vector(7,0);
            if(Math.Abs(solver.Peak(shape,square,a,b)-3)>2e-7||
                solver.Peak(shape,square,new Vector(-9,3),new Vector(7,3))!=0||
                solver.Peak(shape,square,new Vector(),new Vector())<2.999999||
                solver.Peak(shape,Rect.Empty,a,b)!=0)
                throw new Exception("Neck clearance at a vertex, tangent or constant offset");
            // Separate is the independent static contact calculation. A
            // distance to a fixed boundary changes at most as fast as the
            // translation. Half a grid step thus bounds any missed maximum.
            int hit=0;var random=new Random(9872);
            Func<Vector> v=()=>new Vector(40*random.NextDouble()-20,40*random.NextDouble()-20);
            for(int i=0;i<512;i++){
                var polygon=new HeadContour.Envelope();
                for(int k=0;k<6;k++)polygon.Add((Point)(.35*v()));
                a=v();b=v();
                var r=new Rect((Point)(v()*.5),new Size(.05+5*random.NextDouble(),.05+5*random.NextDouble()));
                double peak=solver.Peak(polygon,r,a,b),sample=0;
                for(int j=0;j<=256;j++)sample=Math.Max(sample,polygon.Separate(r,a+(b-a)*j/256).Length);
                var mid=a+(b-a)*.37;
                if(!(peak>=sample-2e-7&&peak<=sample+(b-a).Length/512+2e-7)||
                    Math.Abs(peak-solver.Peak(polygon,r,b,a))>1e-8||
                    Math.Abs(peak-Math.Max(solver.Peak(polygon,r,a,mid),solver.Peak(polygon,r,mid,b)))>1e-8)
                    throw new Exception("Clearance peak, reversal or subdivision");
                if(peak>0)hit++;
            }
            Check(hit>0&&hit<512,"Boyun esnemesinin alt sınırı 512 geometride durağan ölçümlerle uyumlu");
        }

        static NeckAfferents NeckHistory(int channel,double[] cadence){
            var eye=new Vector3D(0,0,-10);
            var strain=new[]{new Vector(-.05,0),new Vector(.05,0),new Vector(0,-.05),new Vector(0,.05)}[channel];
            var sense=new NeckAfferents();
            sense.Observe(100,"rail",eye,new Vector(),false);
            int i=0;double t=0;
            foreach(double end in new[]{.05,.4,.7}){
                while(t<end){
                    t=Math.Min(end,t+cadence[i++%cadence.Length]);
                    var value=t<.05?new Vector():strain*Math.Exp(-Math.Max(0,t-.4)/NeckContact.ReleaseTime);
                    for(int copy=0;copy<3;copy++)sense.Observe(100+t,"rail",eye,value,t>=.05&&t<.4);
                }
                if(end==.05&&sense.Read(channel).Sent!=0)throw new Exception("New load backdated");
                if(end==.4&&sense.Read(channel^1).Sent!=0)throw new Exception("Release before reversal");
            }
            return sense;
        }

        static void NeckAfferentChecks(){
            var view=new Vector3D(0,0,-10);
            var load=new Vector(.05,0);var zero=new Vector();
            for(int side=0;side<4;side++){
                var basis=NeckHistory(side,new[]{.001});
                foreach(var cadence in new[]{new[]{.02},new[]{.1},new[]{.0031,.0713,.0124,.0376}}){
                    var s=NeckHistory(side,cadence);
                    if(s.ElapsedMs!=700||(s.Reference-basis.Reference).Length>1e-10)throw new Exception("Neck reference timing");
                    for(int k=0;k<4;k++){
                        var c=s.Read(k);var other=basis.Read(k);
                        if(other.Sent!=c.Sent||other.Received!=c.Received||other.Relayed!=c.Relayed||
                            other.Last!=c.Last||Math.Abs(other.Conductance-c.Conductance)>1e-10||
                            c.Sent!=c.Received||c.Sent!=(k==side?17:k==(side^1)?15:0)||
                            c.Relayed!=(k==side?4:k==(side^1)?2:0))throw new Exception("Neck direction, delay or cadence");
                    }
                }
            }
            var sense=new NeckAfferents();
            sense.Observe(0,"one",view,zero,false);
            sense.Observe(.05,"one",view,-load,true);
            sense.Observe(.05,"one",view,load,true);
            sense.Observe(.052,"one",view,load,true);
            if(sense.Read(1).Sent!=1||sense.Read(1).Received!=0)throw new Exception("First pulse");
            sense.Observe(.054,"one",view,load,true);
            if(sense.Read(1).Received!=0)throw new Exception("Premature pulse");
            sense.Observe(.055,"one",view,load,true);
            if(sense.Read(1).Received!=1||sense.Read(0).Sent!=0||CareReading.NeckLine(sense,.055)=="")
                throw new Exception("Delay or same-time revision");
            sense.Observe(.056,"two",view,load,true);
            if(sense.Read(1).Sent!=0||sense.ElapsedMs!=0||sense.Reference!=load)throw new Exception("Session transfer");
            sense.Observe(.06,"two",view,zero,false);
            sense.Observe(.2,"two",view,zero,false);
            if(sense.ElapsedMs!=0||sense.Read(0).Sent!=0)throw new Exception("Stale measurement");
            sense.Observe(.21,"two",-view,load,true);
            if(sense.ElapsedMs!=0)throw new Exception("Changed view");
            sense.Observe(.19,"two",-view,zero,false);
            if(sense.ElapsedMs!=0)throw new Exception("Reversed clock");
            sense.Observe(.2,"two",-view,new Vector(double.NaN,0),false);
            if(sense.Current(.2)||CareReading.NeckLine(sense,.2)!="")throw new Exception("Invalid neck position");
            var start=1e7;
            sense.Observe(start,"hold",view,load,true);
            sense.Observe(start+.125,"hold",view,load,true);
            if(sense.ElapsedMs!=125||sense.Read(1).Sent!=0)throw new Exception("Unknown onset or long clock");
            sense.Observe(start+.126,"hold",view,zero,false);
            sense.Observe(start+.128,"hold",view,zero,false);
            if(sense.Read(0).Sent==0||sense.Read(0).Received!=0)throw new Exception("No pending neck pulse");
            sense.Clear();
            sense.Observe(start+.129,"hold",view,zero,false);
            sense.Observe(start+.15,"hold",view,zero,false);
            Check(sense.Read(0).Received==0&&sense.Read(0).Conductance==0,
                "Boyun girdisi dört yönde aynı zamanlamayla iletiliyor. Eksik veri sinyal üretmiyor");
        }
    }
}
