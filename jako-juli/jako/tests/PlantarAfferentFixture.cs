using System;
using System.Collections.Generic;

namespace Tunek
{
    // One digit has a piecewise linear load. Preserve the corners and
    // the reporting times at every cadence. No pose or animal is needed.
    public static partial class Checks
    {
        static double PlantarRamp(double t){
            return .72*Math.Max(0,Math.Min(1,Math.Min(4*t-1,5-4*t)));
        }
        static double[][] PlantarSweep(){
            var rows=new List<double[]>();
            foreach(int hz in new[]{15,24,30,60,90,120,144,0})
            foreach(int side in new[]{0,1}){
                var circuit=new PlantarAfferents();
                var input=new double[PlantarAfferents.Pads];
                double origin=123456.3786;
                circuit.Observe(origin,input);
                for(int window=1;window<=7;window++){
                    double start=(window-1)*.25;
                    int i=0;
                    double t=start;
                    while(t<window*.25){
                        i++;
                        double next=hz==0?t+(.001+((i*37+window*11)%93)*.001):start+i/(double)hz;
                        t=Math.Min(window*.25,next);
                        for(int pad=0;pad<3;pad++)input[side*12+pad]=PlantarRamp(t);
                        circuit.Observe(origin+t,input);
                    }
                    int k=side*12;
                    if(!circuit.Ready(origin+t)||circuit.ElapsedMs!=250*window)
                        throw new Exception("Lost a fractional interval");
                    rows.Add(new double[]{hz,side,window,PlantarRamp(t),circuit.Strain(k),
                        circuit.Pulses(side,0),circuit.Pulses(side,1),circuit.Pulses(side,2),
                        circuit.Pulses(1-side,0)+circuit.Pulses(1-side,1)+circuit.Pulses(1-side,2),
                        circuit.Transmission(k,0),circuit.Transmission(k,1),circuit.Transmission(k,2)});
                }
            }
            return rows.ToArray();
        }
    }
}
