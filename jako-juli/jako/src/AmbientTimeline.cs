using System;
using System.Collections.Generic;

namespace Tunek
{
    // Temporary part of the receiver. Only the current aggregate belongs
    // to PeerMemory. A late descriptor can change which trace its neighbours
    // match, so restore the whole ambient set before replaying the short tail.
    internal sealed class AmbientTimeline
    {
        sealed class Item : IComparable<Item>
        {
            internal double Start,End;
            internal byte[] Shape;
            public int CompareTo(Item other){
                int order=End.CompareTo(other.End);
                return order!=0?order:Start.CompareTo(other.Start);
            }
        }
        readonly List<Item> tail=new List<Item>();
        List<PeerCall> current,prior;
        double latest=-1;
        internal int Pending {get{return tail.Count;}}

        // Current, prior and replay lists share unchanged descriptors.
        // Detach the matched shape and coverage before any of the three writes.
        static void Apply(List<PeerCall> target,Item item){
            PeerCall.RecordAmbient(target,item.Shape,item.End,copyOnWrite:true);
        }
        public void Clear(){
            current=prior=null;
            tail.Clear();
            latest=-1;
        }
        internal void Advance(double now){
            if(!(now>latest&&now<=1e12))return;
            latest=now;
            if(tail.Count==0)return;
            if(!CameraTimeline.WithinGap(now,tail[tail.Count-1].End,8)){
                // The visible aggregate already includes every expired item.
                current=prior=null;
                tail.Clear();
                return;
            }
            int count=0;
            while(count<tail.Count&&!CameraTimeline.WithinGap(now,tail[count].End,8)){
                var item=tail[count++];
                Apply(prior,item);
            }
            if(count>0)tail.RemoveRange(0,count);
        }
        internal void Observe(List<PeerCall> sounds,byte[] shape,double start,double end){
            if(!(start>=0&&start<end&&end<=1e12)||shape==null||shape.Length!=PeerCall.Bands*PeerCall.Phases)return;
            if(current!=null&&current!=sounds)Clear();
            Advance(end);
            if(!CameraTimeline.WithinGap(latest,end,8))return;
            if(current==null){current=sounds;prior=new List<PeerCall>(sounds);}
            var item=new Item{Start=start,End=end};
            int at=tail.BinarySearch(item);
            if(at>=0)return;
            item.Shape=(byte[])shape.Clone();
            at=~at;
            tail.Insert(at,item);
            if(at==tail.Count-1){
                Apply(current,item);
                return;
            }
            var revised=new List<PeerCall>(prior);
            foreach(var part in tail)Apply(revised,part);
            current.Clear();
            current.AddRange(revised);
        }
    }
}
