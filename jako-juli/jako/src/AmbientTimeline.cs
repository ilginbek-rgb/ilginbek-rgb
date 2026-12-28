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

        static List<PeerCall> Copy(List<PeerCall> source){
            return source.ConvertAll(call=>call.Snapshot());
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
                PeerCall.RecordAmbient(prior,item.Shape,item.End);
            }
            if(count>0)tail.RemoveRange(0,count);
        }
        internal void Observe(List<PeerCall> sounds,byte[] shape,double start,double end){
            if(!(start>=0&&start<end&&end<=1e12)||shape==null||shape.Length!=PeerCall.Bands*PeerCall.Phases)return;
            if(current!=null&&current!=sounds)Clear();
            Advance(end);
            if(!CameraTimeline.WithinGap(latest,end,8))return;
            if(current==null){current=sounds;prior=Copy(sounds);}
            var item=new Item{Start=start,End=end};
            int at=tail.BinarySearch(item);
            if(at>=0)return;
            item.Shape=(byte[])shape.Clone();
            at=~at;
            tail.Insert(at,item);
            if(at==tail.Count-1){
                PeerCall.RecordAmbient(current,item.Shape,end);
                return;
            }
            var revised=Copy(prior);
            foreach(var part in tail)PeerCall.RecordAmbient(revised,part.Shape,part.End);
            current.Clear();
            current.AddRange(revised);
        }
    }
}
