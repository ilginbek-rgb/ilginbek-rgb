using System;

namespace Tunek
{
    // One foot, one observation stream. Only the rising relay bits enter.
    // These predictions never drive a pose, attention or motor command.
    internal sealed class ToeSequence
    {
        internal const int QuietMs=250,HorizonMs=125;
        // Age evidence by one matching completed event, never by frame.
        static readonly double Retain=Math.Pow(.5,1.0/4);
        struct Evidence
        {
            internal long Trials,Hits;
            internal double Weight,Positive;
            internal double Probability {get{return (1.0+Hits)/(2.0+Trials);}}
            internal double Recent {get{return (1+Positive)/(2+Weight);}}
            internal void Add(bool hit){
                Trials++;
                if(hit)Hits++;
                Weight=Weight*Retain+1;
                Positive=Positive*Retain+(hit?1:0);
            }
        }
        internal struct Loss
        {
            internal double Pooled,ByLead,Recent;
            internal void Include(Loss value,long count){
                Pooled+=(value.Pooled-Pooled)/count;
                ByLead+=(value.ByLead-ByLead)/count;
                Recent+=(value.Recent-Recent)/count;
            }
        }
        // Row 0 counts all events in which this digit was eligible.
        // Rows 1..14 group leaders known from the same pressure observation.
        readonly Evidence[] evidence=new Evidence[15*4];
        readonly double[] pooled=new double[4],byLead=new double[4],recent=new double[4];
        int quiet,remaining,lead,followed,opening;
        bool score;
        Loss average;
        internal long Completed {get;private set;}
        internal long Scored {get;private set;}
        internal Loss? Last {get;private set;}
        internal int LastLead {get;private set;}
        internal int LastFollowers {get;private set;}
        internal Loss? Mean {get{return Scored==0?(Loss?)null:average;}}
        internal void Interrupt(){
            // A gap supplies neither a positive nor a negative example.
            quiet=remaining=lead=followed=opening=0;
            LastLead=LastFollowers=0;
            Last=null;
        }
        // Interpolated ticks up to a pressure sample share its endpoint.
        // Freeze at its last grid tick. No part of that same sample can
        // supply an outcome, even when it contains several distinct rises.
        internal void Tick(int rising,bool endOfSample=true){
            if(rising<0||rising>15)throw new ArgumentOutOfRangeException("rising");
            bool ready=quiet==QuietMs;
            quiet=rising==0?Math.Min(QuietMs,quiet+1):0;
            if(remaining>0){
                followed|=rising;
                if(--remaining==0)Complete();
                return;
            }
            if(opening==0&&!ready)return;
            opening|=rising;
            if(opening==0||!endOfSample)return;
            lead=opening;opening=0;
            if(lead==15)return;
            followed=0;remaining=HorizonMs;
            score=true;
            for(int d=0;d<4;d++){
                if((lead&(1<<d))!=0)continue;
                Evidence local=evidence[lead*4+d];
                if(local.Trials==0)score=false;
                pooled[d]=evidence[d].Probability;
                byLead[d]=local.Probability;
                recent[d]=local.Recent;
            }
        }
        static double Square(double x){return x*x;}
        void Complete(){
            // Repeated spikes on one digit count once. Leaders are never targets.
            LastLead=lead;
            LastFollowers=followed&~lead;
            int n=0;
            var loss=new Loss();
            for(int d=0;d<4;d++){
                if((lead&(1<<d))!=0)continue;
                double y=(followed&(1<<d))!=0?1:0;
                loss.Pooled+=Square(pooled[d]-y);
                loss.ByLead+=Square(byLead[d]-y);
                loss.Recent+=Square(recent[d]-y);
                n++;
            }
            Last=null;
            if(score){
                loss.Pooled/=n;loss.ByLead/=n;loss.Recent/=n;
                Last=loss;
                average.Include(loss,++Scored);
            }
            for(int d=0;d<4;d++){
                if((lead&(1<<d))!=0)continue;
                bool hit=(followed&(1<<d))!=0;
                evidence[d].Add(hit);
                evidence[lead*4+d].Add(hit);
            }
            Completed++;
        }
    }
}
