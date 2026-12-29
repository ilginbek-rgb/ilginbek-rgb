using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Nine windows. Each third has equally strong bands, except for
        // the optional one-code change in a single third of the query.
        static byte[] BalanceShape(int[] widths,int rotation,int family=0,int change=0){
            var spectrum=new byte[9*WordVoice.Width];
            for(int f=0;f<9;f++){
                int phase=f/3,n=widths[phase];
                int first=family>0?1:0;
                for(int b=first;b<first+n-(family<0?1:0);b++){
                    int band=2+(rotation+phase*3+b)%10;
                    bool lower=Math.Abs(change)==phase+1&&b==(change<0?n-1:0);
                    spectrum[f*WordVoice.Width+1+4*band]=(byte)(lower?179:180);
                }
            }
            return PeerCall.FromSpectrum(spectrum);
        }

        // For uniform distributions the shared fraction is the number of
        // common bands divided by the greater of the two band counts.
        static double[][] CallBalanceSweep(){
            var rows=new List<double[]>();
            for(int a=1;a<=10;a++)
            for(int b=1;b<=10;b++)
            for(int shift=0;shift<10;shift++){
                var left=BalanceShape(new[]{a,a,a},0);
                var right=BalanceShape(new[]{b,b,b},shift);
                int shared=Enumerable.Range(0,b).Count(i=>(i+shift)%10<a);
                double expected=1-shared/(double)Math.Max(a,b);
                rows.Add(new double[]{a,b,shift,expected,new PeerCall{Shape=left}.Distance(right),
                    new PeerCall{Shape=right}.Distance(left)});
            }
            return rows.ToArray();
        }

        // A uses 0..n-2, B uses 1..n and the query uses 0..n-1.
        // Each stored family shares n-1 bands with the unmodified query.
        static double[][] CallChoiceSweep(){
            var rows=new List<double[]>();
            for(int first=3;first<=5;first++)
            for(int middle=3;middle<=5;middle++)
            for(int last=3;last<=5;last++)
            for(int rotation=0;rotation<10;rotation++){
                var widths=new[]{first,middle,last};
                var a=BalanceShape(widths,rotation,-1);
                var b=BalanceShape(widths,rotation,1);
                for(int change=-3;change<=3;change++){
                    var query=BalanceShape(widths,rotation,0,change);
                    foreach(bool ambient in new[]{false,true})
                    foreach(bool reverse in new[]{false,true}){
                        var calls=new List<PeerCall>();
                        Action<byte[],double> hear=(shape,t)=>{
                            if(ambient)PeerCall.RecordAmbient(calls,shape,t,true);
                            else PeerCall.Record(calls,shape,t);
                        };
                        hear(reverse?b:a,45);hear(reverse?a:b,90);
                        if(calls.Count!=2)throw new Exception("Expected two independent families");
                        int ia=reverse?1:0,ib=1-ia;
                        double da=calls[ia].Distance(query),db=calls[ib].Distance(query);
                        hear(query,180);hear(query,180);
                        if(calls.Count!=2||!PeerCall.Valid(calls,ambient))
                            throw new Exception("Unexpected family or invalid memory");
                        rows.Add(new double[]{first,middle,last,rotation,ambient?1:0,reverse?1:0,change,
                            da,db,calls[ia].Votes-1,calls[ib].Votes-1});
                    }
                }
            }
            return rows.ToArray();
        }
    }
}
