using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        static void BandQuadrature(bool driven=false,bool rollingPad=false){
            int turns=0;
            int cases=0,mixed=0;
            double error=0,skin=0;
            int count=rollingPad?65536:16384;
            double dt=1.0/count;
            double charge=1-Math.Exp(-.1);
            var rng=new Random(38194);
            for(int i=0;i<96;i++){
                double e=new[]{0,.25,1.0}[i%3];
                double tangent=(i%2==0?1:-1)*(.04+.25*rng.NextDouble());
                double rim=.3*(rng.NextDouble()-.5);
                if(rollingPad)tangent=rim+Math.Sign(tangent)*(.02+.3*Math.Abs(tangent));
                double spin=rollingPad?(i%4==0?-.16:.18)*Math.Sign(tangent-rim):0;
                var m=new Impact(.26,-.1,1,e,.01025,tangent,.15,.4,.25,2,2,rim,rollingPad?1:0,spin);
                double pitch=.00017+.001*rng.NextDouble(),width=i%7==0?0:pitch*.45;
                double phase=rng.NextDouble();
                double drive=(i%2==0?1:-1)*(3+i%17);
                var path=driven?new Impact.DrivenSlip(m,drive,rollingPad?
                    (Impact.DrivenSlip.DriveLimit)(i%3):Impact.DrivenSlip.DriveLimit.Separation):null;
                var bands=new Shear.Bands(m,40,pitch,width,phase,.7,driven:path);
                double start=new[]{0,m.Normal.Compression,m.Stop??.005,m.Normal.Duration}[i%4]-.001*rng.NextDouble();
                if(driven&&i%3!=0)start=path.End(Math.Max(0,path.Count-2))-.00025;
                if(rollingPad){
                    double? turn=m.FootprintTurn();
                    if(driven){
                        var track=new Impact.DrivenSlip.FootprintPath(path);
                        turn=track.Count>1?(double?)track.End(0):null;
                    }
                    if(turn.HasValue){
                        turns++;
                        if(i%2==1)start=turn.Value-.0005;
                    }
                }
                double x=.2*(rng.NextDouble()-.5);
                var a=new ShearState{Skin=x};var b=a;
                // Direct spatial sampling. No boundary search, segments
                // or force integrals from the implementation under test.
                for(int j=0;j<count;j++){
                    double t=start+(j+.5)*dt*.001,u=0;
                    if(t>0&&t<m.Normal.Duration){
                        var motion=m.At(t);
                        double pos=driven?path.SlipAt(t):motion.SlipM-motion.PadTravelM;
                        if(driven&&rollingPad){
                            // Equal masses, wood factor 2, pad factor 1.
                            // The pad accounts for one fifth of the slip
                            // speed removed by friction.
                            double active=Math.Min(path.DriveSeconds,t);
                            double removed=(tangent-rim+spin)*t-drive*active*(t-.5*active)-pos;
                            pos-=spin*t-removed/5;
                        }
                        double force=m.Normal.At(t).ForcePerKg;
                        double left=0,right=0;
                        for(int k=0;k<8;k++){
                            double s=phase+(pos+width*(k-3.5)/8)/pitch;
                            double f=force*(s-Math.Floor(s)<.5?.85:.15);
                            left+=f/8;right+=(force-f)/8;
                        }
                        if(!NearToe(left+right,force))throw new Exception("Normal load changed");
                        u=(left-right)/40;
                    }
                    a=a.Add(a.Add(a.Slope(u,true),dt/2).Slope(u,true),dt);
                    b=b.Add(b.Add(b.Slope(u,false),dt/2).Slope(u,false),dt);
                }
                foreach(bool rate in new[]{true,false}){
                    var numeric=rate?a:b;
                    double p,n,end=bands.Drive(x,start,rate,out p,out n);
                    skin=Math.Max(skin,Math.Abs(numeric.Skin-end));
                    error=Math.Max(error,Math.Max(Math.Abs(numeric.Plus/charge-p),Math.Abs(numeric.Minus/charge-n)));
                    if(p>1e-6&&n>1e-6)mixed++;
                    cases++;
                }
            }
            Console.WriteLine("    Bands numeric {0} mixed {1} strain {2:E6} drive {3:E6}",cases,mixed,skin,error);
            if(driven&&rollingPad)Check(cases==192&&turns>0&&mixed>0&&skin<1e-6&&error<1e-5,
                "İvmelenen dal ve dönen parmakta her iki basınç yönü doğrudan uzamsal örneklemeyle uyuşuyor");
            else if(rollingPad)Check(cases==192&&turns>=48&&mixed>0&&skin<1e-6&&error<1e-5,
                "Parmak dönerken basınç yönleri doğrudan uzamsal örneklemeyle uyuşuyor");
            else if(driven)Check(cases==192&&mixed>0&&skin<1e-6&&error<1e-5,
                "İvmelenen dalda basınç farkının iki yönü doğrudan uzamsal örneklemeyle uyuşuyor");
            else Check(cases==192&&mixed==24&&skin<1e-6&&error<1e-5,
                "İki bölgenin toplam yükü korunuyor. Şerit geçişleri doğrudan uzamsal örneklemeyle uyuşuyor");
        }

        static void BandLimits(){
            var m=new Impact(.25,0,1,.5,.01,.13,0,.4,.25,2,2,-.13);
            var r=new Impact(.25,0,1,.5,.01,-.13,0,.4,.25,2,2,.13);
            var flat=new Shear.Bands(m,40,.001,.001,.1,1);
            var quiet=new Shear.Bands(m,40,.001,.00025,.1,0);
            var a=new Shear.Bands(m,40,.001,.00025,.125,.6);
            var b=new Shear.Bands(r,40,.001,.00025,.875,.6);
            var shortWave=new Impact(.25,0,1,0,.01,.13,0,.4,.25,2,2,-.13);
            var other=new Shear.Bands(shortWave,40,.001,.00025,.125,.6);
            // Pure rolling moves the rim but keeps the same material
            // under the foot. Contrast follows the whole normal pulse.
            var rolling=new Impact(.25,0,1,.5,.01,.13,0,.4,.25,2,2,.13);
            var held=new Shear.Bands(rolling,40,.001,.00025,.25,.6);
            var reference=new Shear.Wave(new Impact(.25,0,1,.5,.01,.4,0,.6,.25,2),40);
            for(int i=-1;i<17;i++){
                double start=(i-.375)*.001;
                double time=Math.Max(0,start);
                if(m.SlipAt(time)!=m.At(time).SlipM||r.SlipAt(time)!=r.At(time).SlipM)
                    throw new Exception("Displacement differs from full sample");
                foreach(bool rate in new[]{true,false}){
                    double p,n,u,v;
                    double y=a.Drive(.04,start,rate,out p,out n);
                    double z=b.Drive(-.04,start,rate,out u,out v);
                    if(!NearToe(y,-z)||!NearToe(p,v)||!NearToe(n,u))
                        throw new Exception("Mirrored texture changed the response");
                    double h1,h2,j1,j2;
                    double h=held.Drive(.04,start,rate,out h1,out h2);
                    double j=reference.Drive(.04,start,rate,out j1,out j2);
                    if(!NearToe(h,j)||!NearToe(h1,j1)||!NearToe(h2,j2))
                        throw new Exception("Rim motion mistaken for slip");
                    if(i<10){
                        z=other.Drive(.04,start,rate,out u,out v);
                        if(!NearToe(y,z)||!NearToe(p,u)||!NearToe(n,v))
                            throw new Exception("Future rebound used");
                    }
                    foreach(var uniform in new[]{flat,quiet}){
                        if(uniform.Drive(0,start,rate,out u,out v)!=0||u!=0||v!=0)
                            throw new Exception("Uniform pressure produced contrast");
                    }
                }
            }
            int bad=0;
            foreach(double q in new[]{-1,double.NaN,double.PositiveInfinity}){
                try{new Shear.Bands(m,40,q,0,0,.7);}catch(ArgumentOutOfRangeException){bad++;}
                try{new Shear.Bands(m,40,.001,q,0,.7);}catch(ArgumentOutOfRangeException){bad++;}
                try{new Shear.Bands(m,40,.001,0,q,.7);}catch(ArgumentOutOfRangeException){bad++;}
                try{new Shear.Bands(m,40,.001,0,0,q);}catch(ArgumentOutOfRangeException){bad++;}
            }
            try{new Shear.Bands(m,40,0,0,0,1);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Shear.Bands(m,40,.001,.002,0,1);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Shear.Bands(m,40,.001,0,1,1);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Shear.Bands(m,40,.001,0,0,2);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Shear.Bands(m,40,1e-12,0,0,1);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Shear.Bands(m,.5,.001,0,0,1);}catch(ArgumentOutOfRangeException){bad++;}
            var trace=new Shear(true,24);
            try{trace.ObserveBands(a,double.NaN);}catch(ArgumentOutOfRangeException){bad++;}
            try{trace.ObserveBands(null,0);}catch(ArgumentNullException){bad++;}
            try{m.SlipAt(-.001);}catch(ArgumentOutOfRangeException){bad++;}
            Check(bad==21&&trace.Ticks==0,
                "Ayna simetrisi ve önceki yük korunuyor. Düz yüzeyde ve bir tam dönem boyunca fark sıfır");
        }
    }
}
