using System;
using System.Collections.Generic;

namespace Tunek
{
    // Disjoint outcomes. These are local diagnostics, never inputs to the
    // learning rule, the action selector or the persistent bird state.
    internal enum VoiceResult {
        Duration,MissingProfile,MissingFrames,UncertainFace,StillFace,NoHistory,
        CommonMotion,WeakTiming,QueueFull,Abandoned,Expired,NoVector,ShortVector,
        NoSpeech,OtherCall,Repeat,UnknownVoice,Recalled,Inconclusive,Reviewed,
        Mismatch,Provisional,Spacing,Unchanged,Learned,Failed,
        Restarted,Deferred,VerifiedMismatch,InsufficientTiming
    }

    // A comparison is a subset of the completed tickets. A missing or
    // interrupted trial never reached the acoustic comparison at all.
    internal enum VoiceComparison { Unavailable, Ambiguous, Compatible, Conflicting }

    // Only the UI thread opens and closes tickets. The worker returns its
    // result to that thread and never accesses this ledger. A pending ticket
    // contains only a deadline, no reference to the clip or the person.
    internal sealed class SpeakerFlow
    {
        internal sealed class Ticket {internal double Until;}
        readonly List<Ticket> waiting=new List<Ticket>();
        readonly long[] totals=new long[Enum.GetValues(typeof(VoiceResult)).Length];
        internal long Started {get;private set;}
        internal int Waiting {get{return waiting.Count;}}
        internal long this[VoiceResult result]{get{return totals[(int)result];}}
        internal long Compatible {get;private set;}
        internal long Conflicting {get;private set;}
        internal long Ambiguous {get;private set;}
        internal void Compared(VoiceComparison comparison){
            switch(comparison){
                case VoiceComparison.Compatible:Compatible++;break;
                case VoiceComparison.Conflicting:Conflicting++;break;
                case VoiceComparison.Ambiguous:Ambiguous++;break;
            }
        }
        internal void Clear(){
            waiting.Clear();Array.Clear(totals,0,totals.Length);Started=0;
            Compatible=Conflicting=Ambiguous=0;
        }
        internal void Skip(VoiceResult result){Started++;totals[(int)result]++;}
        internal Ticket Open(double at){
            var ticket=new Ticket{Until=at+3};waiting.Add(ticket);Started++;return ticket;
        }
        internal bool Pending(Ticket ticket){return waiting.Contains(ticket);}
        internal void End(Ticket ticket,VoiceResult result){
            if(waiting.Remove(ticket))totals[(int)result]++;
        }
        internal void AbandonPending(){
            totals[(int)VoiceResult.Abandoned]+=waiting.Count;
            waiting.Clear();
        }
        internal void Expire(double now){
            for(int i=waiting.Count-1;i>=0;i--)if(now>waiting[i].Until){
                waiting.RemoveAt(i);totals[(int)VoiceResult.Expired]++;
            }
        }
    }
}
