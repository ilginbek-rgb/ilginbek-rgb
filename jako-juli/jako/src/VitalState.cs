using System;
using System.Xml.Serialization;

namespace Tunek
{
    public enum Failure { None, Dehydration, Starvation }

    public sealed class VitalState
    {
        // These are simulated burdens. Energy and water remain in their own metabolic compartments.
        public double Strain, Illness, FluidDamage, EnergyDamage;
        public double DiedAt=-1;
        public Failure Cause;
        [XmlIgnore] public bool Alive {get{return Cause==Failure.None;}}
        [XmlIgnore] public bool Unwell {get{return Illness>=.22;}}

        internal void Tick(Bird b,bool resting)
        {
            double dry=Life.Unit((7-b.Water)/7);
            double depleted=Life.Unit((15-b.Energy)/15)*Life.Unit((35-b.Reserve)/35);
            double imbalance=Life.Unit((.50-b.Feeding.RecentShare[0])/.50);
            double sustained=Life.Unit((b.Stress-.55)/.45);
            Strain+=(sustained-Strain)/10800;
            double burden=Math.Max(.72*Strain,Math.Max(.64*imbalance,Math.Max(dry,depleted)));
            Illness+=(burden-Illness)/(burden>Illness?43200:resting?43200:86400);
            double vulnerability=1+.8*Illness+.35*Strain;
            FluidDamage=Life.Unit(FluidDamage+vulnerability*dry*dry/43200-(1-dry)*FluidDamage/25200);
            EnergyDamage=Life.Unit(EnergyDamage+vulnerability*depleted*depleted/86400-(1-depleted)*EnergyDamage/57600);
            if(FluidDamage+EnergyDamage<1)return;
            Cause=FluidDamage>=EnergyDamage?Failure.Dehydration:Failure.Starvation;
            DiedAt=b.Time;b.Action=Act.YasamiSonaErdi;b.Elapsed=0;b.Duration=1;b.Mind.Acting=false;
            Life.Log(b,EndMessage(b.Name));
        }
        internal string EndMessage(string name)
        {
            return name+(Cause==Failure.Dehydration?" uzun süreli sıvı kaybının ardından":" enerji depolarının uzun süre tükenmiş kalmasının ardından")+" yaşamını yitirdi.";
        }
        public bool Valid(Bird b)
        {
            if(!(Strain>=0&&Strain<=1&&Illness>=0&&Illness<=1&&FluidDamage>=0&&FluidDamage<=1&&EnergyDamage>=0&&EnergyDamage<=1))return false;
            if(Alive)return DiedAt==-1&&b.Action!=Act.YasamiSonaErdi&&FluidDamage+EnergyDamage<1;
            return (Cause==Failure.Starvation||Cause==Failure.Dehydration)&&DiedAt==b.Time&&DiedAt>=0&&
                b.Action==Act.YasamiSonaErdi&&FluidDamage+EnergyDamage>=1;
        }
    }
}
