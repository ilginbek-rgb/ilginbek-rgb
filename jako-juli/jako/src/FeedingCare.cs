using System;
using System.Linq;

namespace Tunek
{
    public sealed class FeedingCare
    {
        public double FreshAt=-1, WaterAt=-1;
        public bool FoodService=true, WaterService=true;
        public bool Manual;
        public double VegetableAt=-1,FruitAt=-1,NutAt=-1,PelletAt=-1;
        internal void HandOver(){
            if(!Manual){VegetableAt=FruitAt=FreshAt;}
            Manual=true;FoodService=WaterService=false;
        }
        public double[] RecentShare={.75,.20,.05};
        static readonly double[] Share={.75,.20,.05};
        const double Portion=20;

        internal bool Stock(Bird bird)
        {
            if(Manual)return false;
            bool fresh=FoodService&&(FreshAt<0||bird.Time-FreshAt>=7200);
            bool dry=FoodService&&bird.Bowl[0]<2;
            if(fresh){
                // Discard uneaten produce. Retain the dry stock and respect the dish capacity.
                double portion=Math.Min(Portion,Math.Max(0,40-bird.Bowl[0]-bird.Nuts)/(Share[1]+Share[2]));
                bird.Bowl[1]=portion*Share[1];bird.Bowl[2]=portion*Share[2];
                FreshAt=bird.Time;
            }
            if(dry){
                double room=40-bird.Bowl[1]-bird.Bowl[2]-bird.Nuts;
                if(room<2){bird.Bowl[1]=Portion*Share[1];bird.Bowl[2]=Portion*Share[2];FreshAt=bird.Time;}
                bird.Bowl[0]=Math.Max(0,Math.Min(Portion*Share[0],40-bird.Bowl[1]-bird.Bowl[2]-bird.Nuts));
            }
            if(WaterService&&(WaterAt<0||bird.WaterBowl<5||bird.Time-WaterAt>=86400)){
                bird.WaterBowl=40;WaterAt=bird.Time;
            }
            return dry||fresh;
        }

        // RecentShare also holds the initial menu assumed by the health model.
        // Its unobserved part decays by exp(-swallowed grams / 8) and supplies
        // no sensory evidence to the food-choice circuit.
        internal double SwallowedTrace(int food,double grams){
            double prior=food<Share.Length?Share[food]:0;
            return Math.Max(0,RecentShare[food]-prior*Math.Exp(-grams/8));
        }
        internal int SelectFood(Bird bird)
        {
            var pool=new MotorPool(bird.Bowl.Length);
            pool.Open(bird.Time);
            double contents=bird.Bowl.Sum();
            for(int i=0;i<bird.Bowl.Length;i++){
                if(bird.Bowl[i]<=0)continue;
                pool.Enable(i);
                double exposure=bird.Bowl[i]/contents;
                pool.Project(i,exposure);
                pool.Project(i,exposure,bird.Taste[i]);
                pool.Project(i,SwallowedTrace(i,bird.Eaten),-1);
            }
            return pool.Recruit(bird);
        }
        internal void Swallowed(int food,double grams)
        {
            double fraction=1-Math.Exp(-grams/8);
            for(int i=0;i<RecentShare.Length;i++)
                RecentShare[i]+=fraction*((i==food?1:0)-RecentShare[i]);
        }
        public bool Valid(double now)
        {
            return new[]{FreshAt,WaterAt,VegetableAt,FruitAt,NutAt,PelletAt}.All(t=>t>=-1&&t<=now)&&
                RecentShare!=null&&(RecentShare.Length==3||RecentShare.Length==4)&&
                RecentShare.All(x=>x>=0&&x<=1)&&Math.Abs(RecentShare.Sum()-1)<.00001;
        }
    }

    internal enum CareTask { Pellets, Vegetables, Fruit, Walnut, Mix, Water, Clean }

    // These operations touch the environment only. No rewards, social
    // signals, action requests, language labels or simulated bites.
    internal static class DishCare
    {
        static readonly double[] Servings={5,4,1,.5};
        internal static double Portion(Bird b,CareTask task){
            int i=(int)task;
            double space=40-b.Bowl.Sum()+(task==CareTask.Pellets?0:b.Bowl.ElementAtOrDefault(i));
            return Math.Max(0,Math.Min(Servings[i],space));
        }
        internal static bool Available(Bird b,CareTask task){
            if(!b.Vitals.Alive||!b.Feeding.Manual)return false;
            if(task==CareTask.Clean)return b.Dirt>0||b.Traces.Count>0;
            if(task==CareTask.Mix||task==CareTask.Water)return true;
            if(task<CareTask.Pellets||task>CareTask.Walnut)return false;
            return Portion(b,task)>.001;
        }
        internal static bool Apply(Bird b,CareTask task){
            if(!Available(b,task))return false;
            var f=b.Feeding;
            if(task==CareTask.Clean){b.Traces.Clear();b.Dirt=0;return true;}
            if(task==CareTask.Water){b.WaterBowl=40;f.WaterAt=b.Time;return true;}
            if(task==CareTask.Mix){
                b.Bowl[0]=15;b.Bowl[1]=4;b.Bowl[2]=1;
                if(b.Bowl.Length==4)b.Bowl[3]=0;
                f.PelletAt=f.FreshAt=f.FruitAt=f.VegetableAt=b.Time;f.NutAt=-1;
                return true;
            }
            // Preserve legacy saves and the original three food compartments
            // until there is actually a fourth food in this individual's dish.
            if(task==CareTask.Walnut&&b.Bowl.Length==3){
                Array.Resize(ref b.Bowl,4);Array.Resize(ref b.Crop,4);
                Array.Resize(ref b.Stomach,4);Array.Resize(ref b.Intestine,4);
                Array.Resize(ref b.Taste,4);b.Taste[3]=.5;
                Array.Resize(ref f.RecentShare,4);
            }
            int i=(int)task;
            double serving=Portion(b,task);
            switch(task){
                case CareTask.Pellets:b.Bowl[0]+=serving;f.PelletAt=b.Time;break;
                case CareTask.Vegetables:b.Bowl[i]=serving;f.VegetableAt=b.Time;break;
                case CareTask.Fruit:b.Bowl[i]=serving;f.FruitAt=b.Time;break;
                case CareTask.Walnut:b.Bowl[i]=serving;f.NutAt=b.Time;break;
            }
            return true;
        }
    }
}
