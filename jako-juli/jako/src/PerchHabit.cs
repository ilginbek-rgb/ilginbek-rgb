using System;
using System.Linq;

namespace Tunek
{
    public sealed class PerchHabit
    {
        public double[] Ease=new double[5];
        public int Destination=-1;
        public bool Valid(){return Ease!=null&&Ease.Length==5&&Ease.All(n=>n>=0&&n<=16)&&Destination>=-1&&Destination<5;}
        static double Interval(Bird s){
            // A variable time scale for this simulation, with earlier release when the cloaca fills.
            return 1320+(1-s.Boldness)*240+105*Math.Sin(.83*s.DropCount+.9*s.Traits.Retention);
        }
        public static double Urgency(Bird s){
            double solids=s.Feces+s.Urate;if(solids<=.006)return 0;
            double age=Math.Max(0,s.Time-s.LastDrop);
            double contents=solids+.48*s.Liquid;
            double clock=age/Interval(s);
            return Math.Max(clock*Math.Min(1,contents/.12),Math.Min(1,age/450)*contents/1.65);
        }
        internal void Relieved(Bird s){
            if(s.Moving||s.Action==Act.Uyuyor)return;
            for(int i=0;i<Ease.Length;i++)Ease[i]*=.93;
            Ease[(int)s.Station]+=(1-.80*s.Stress)*(.70+.30*(1-s.Fatigue));
        }
        internal void Choose(Bird s){
            Destination=-1;
            var intent=s.Mind.Intention;
            if((intent!=Intent.Rest&&intent!=Intent.Look)||s.Moving)return;
            double urge=Urgency(s);
            if(urge<=0||!Ease.Any(e=>e>0))return;
            var pool=new MotorPool(Ease.Length+1);pool.Open(s.Time);
            pool.Enable(Ease.Length);pool.Project(Ease.Length,s.Stress+Math.Max(s.Hunger,s.Thirst));
            for(int i=0;i<Ease.Length;i++){
                if(Ease[i]<=0)continue;
                pool.Enable(i);pool.Project(i,urge,Ease[i]/(1+Ease[i]));
                pool.Project(i,Math.Abs(Life.X((Place)i)-Life.X(s.Station)),-1);
            }
            int fired=pool.Recruit(s);if(fired<Ease.Length)Destination=fired;
        }
        internal Place For(Place usual){return Destination<0?usual:(Place)Destination;}
    }
}
