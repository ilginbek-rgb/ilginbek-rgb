using System;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Shear=Tunek.HeatWaterBalance.ShearTrace;

namespace Tunek
{
    public static partial class Checks
    {
        static void HoldWaveLimits(){
            var m=new Impact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2);
            var path=new Motion(m,4);
            var early=new Motion(m,4,Motion.DriveLimit.HoldStart);
            var late=new Motion(m,4,Motion.DriveLimit.HoldEnd);
            if(!NearToe(late.HoldShear,-1)||early.HoldShear!=0||
                !NearToe(late.DriveSeconds-early.DriveSeconds,path.Stuck)||
                !NearToe(late.Impulse-early.Impulse,-path.Stuck)||
                !NearToe(late.LossJ,early.LossJ)||late.Distance!=early.Distance)
                throw new Exception("Different slip or tangential impulse");
            foreach(var p in new[]{early,late,path}){
                var wave=new Shear.Wave(m,40,p);
                foreach(bool rate in new[]{true,false}){
                    double a,b,c,d;
                    double x=wave.Drive(.04,.01,rate,out a,out b);
                    double y=Shear.Integrate(.04,p==early?0:-.025,rate,out c,out d);
                    if(!NearToe(x,y)||!NearToe(a,c)||!NearToe(b,d))
                        throw new Exception("Wrong constant traction");
                }
            }
            // No initial shear sign. A later movement of the support
            // still loads the toe and must obey the amplitude limit.
            var zero=new Impact(.25,0,1,1,.01,0,0,.4,.25,2);
            var onset=new Motion(zero,4);
            double plus,minus;
            var driven=new Shear.Wave(zero,40,onset);
            if(driven.Drive(0,0,true,out plus,out minus)>=0||minus<=0)
                throw new Exception("Lost drive from rest");
            int bad=0;
            try{new Motion(m,1,(Motion.DriveLimit)8);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Shear.Wave(m,40,onset);}catch(ArgumentException){bad++;}
            try{new Shear.Wave(zero,1,onset);}catch(ArgumentOutOfRangeException){bad++;}
            Check(bad==3,"Kayma durduğunda çekme kuvveti sürebiliyor. Net kayma ile sürtünme kaybı iki durumda da aynı");
        }

        // Recover mean force from momentum over each substep, without
        // using the waveform, force limit, hold force or sliding sign.
        static ShearState HoldNumeric(Motion p,double drive,double factor,double start,double initial,bool rate){
            var s=new ShearState{Skin=initial};
            double end=start+.001,left=start;
            for(int i=-1;i<=p.Count;i++){
                double right=i<0?Math.Min(end,0):i==p.Count?end:Math.Min(end,p.End(i));
                if(right<=left)continue;
                int count=(int)Math.Ceiling(4096000*(right-left));
                double dt=(right-left)/count;
                double lastSpeed=p.SpeedAt(Math.Max(0,left));
                for(int j=1;j<=count;j++){
                    double t=left+j*dt,speed=p.SpeedAt(Math.Max(0,t));
                    double elapsed=Math.Min(p.DriveSeconds,Math.Max(0,t))-
                        Math.Min(p.DriveSeconds,Math.Max(0,t-dt));
                    double u=(lastSpeed-speed-drive*elapsed)/(40*factor*dt);
                    double ms=1000*dt;
                    s=s.Add(s.Add(s.Slope(u,rate),ms*.5).Slope(u,rate),ms);
                    lastSpeed=speed;
                }
                left=right;
                if(left>=end)break;
            }
            return s;
        }

        static void HoldWaveReference(){
            var rng=new Random(275830);
            int n=0,mixed=0,held=0;
            double skin=0,current=0,free=0;
            for(int i=0;i<384;i++){
                double spin=i%7==0?0:3*rng.NextDouble();
                double rim=spin==0?0:.15*(rng.NextDouble()-.5);
                double v=i%11==0?0:.28*(rng.NextDouble()-.5);
                double ratio=.4+2*rng.NextDouble(),e=new[]{0,.25,.5,1.0}[i%4];
                double mu=.15+.50*rng.NextDouble(),drive=(rng.NextDouble()-.5)*36;
                double rise=i%5==0?.00025:.01025;
                var m=new Impact(rise*(9+25*rng.NextDouble()),0,ratio,e,rise,v+rim,.12,mu,.25,2,spin,rim);
                var p=new Motion(m,drive,(Motion.DriveLimit)(i%3));
                var wave=new Shear.Wave(m,40,p);
                double t=p.End(rng.Next(p.Count))-.001*rng.NextDouble(),x=.24*(rng.NextDouble()-.5);
                if(p.Stuck>0)held++;
                foreach(bool rate in new[]{true,false}){
                    double a,b,c,d;
                    double end=wave.Drive(x,t,rate,out a,out b);
                    var y=HoldNumeric(p,drive,1+(1+spin)/ratio,t,x,rate);
                    double norm=1-Math.Exp(-.1);
                    skin=Math.Max(skin,Math.Abs(end-y.Skin));
                    current=Math.Max(current,Math.Max(Math.Abs(a-y.Plus/norm),Math.Abs(b-y.Minus/norm)));
                    if(a>1e-8&&b>1e-8)mixed++;
                    var direct=new Shear.Wave(m,40);
                    var basePath=new Shear.Wave(m,40,new Motion(m,0));
                    double r=direct.Drive(x,t,rate,out a,out b);
                    double q=basePath.Drive(x,t,rate,out c,out d);
                    free=Math.Max(free,Math.Max(Math.Abs(r-q),Math.Max(Math.Abs(a-c),Math.Abs(b-d))));
                    n++;
                }
            }
            Console.WriteLine("    Hold reference {0} mixed {1} held {2} skin {3:E6} charge {4:E6} free {5:E6}",
                n,mixed,held,skin,current,free);
            Check(n==768&&held>0&&mixed>0&&free<1e-10&&skin<1e-7&&current<1e-6,
                "Hız değişiminden hesaplanan kuvvet, basınç altındaki doku ve iki yöndeki sinir akımıyla uyuşuyor");
        }
    }
}
