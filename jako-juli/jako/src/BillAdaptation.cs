using System;

namespace Tunek
{
    // Dimensionless response to a sampled intersection. A and the time
    // constant are model choices. No pressure or firing rate is inferred.
    internal struct BillContrast
    {
        internal readonly bool On,Changed;
        internal readonly double Low,High;
        internal BillContrast(bool on){
            // A can be anywhere in [0,1] at the start of an observation.
            On=on;Changed=false;Low=on?0:-1;High=on?1:0;
        }
        internal BillContrast(BillContrast previous,bool on,double q){
            On=on;Changed=previous.Changed||on!=previous.On;
            // Keep R = contact - A directly. During a hold, R decays by q.
            // One switch adds its sign times the remaining decay in [q,1].
            // Taking either endpoint gives the extrema over switch time.
            if(on==previous.On){
                Low=q*previous.Low;High=q*previous.High;
            }else if(on){
                Low=q*(previous.Low+1);High=1+q*previous.High;
            }else{
                Low=q*previous.Low-1;High=q*(previous.High-1);
            }
        }
    }

    // One trace per mesh group. Piece identity, food type, number of
    // triangles and the amount transferred to the crop never enter it.
    internal struct BillAdaptation
    {
        const double ExampleSeconds=.040;
        internal readonly BillContrast Fixed,Flexible;
        BillAdaptation(BillAdaptation? prior,double dt,bool a,bool b){
            if(prior.HasValue){
                double q=Math.Exp(-dt/ExampleSeconds);
                Fixed=new BillContrast(prior.Value.Fixed,a,q);
                Flexible=new BillContrast(prior.Value.Flexible,b,q);
            }else{
                Fixed=new BillContrast(a);
                Flexible=new BillContrast(b);
            }
        }
        internal static BillAdaptation? Next(BillAdaptation? prior,double dt,bool? overlap,BillContact? detail){
            var c=detail.GetValueOrDefault();
            // An empty frame can show a release. A positive frame without
            // regional evidence cannot place it on either mesh group.
            if(!overlap.HasValue||overlap.Value!=c.Any)return null;
            bool a=c.FixedPieces>0||(c.Bed&BillParts.Fixed)!=0;
            bool b=c.FlexiblePieces>0||(c.Bed&BillParts.Flexible)!=0;
            return new BillAdaptation(prior,dt,a,b);
        }
    }
}
