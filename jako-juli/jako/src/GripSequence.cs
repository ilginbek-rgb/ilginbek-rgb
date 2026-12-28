using System;
using System.Collections.Generic;

namespace Tunek
{
    // Two consecutive pressure patterns can distinguish passages for which
    // the supporting foot alone feels the same. No route or position input.
    public sealed class GripSequence
    {
        const int Pads=GripMemory.Pads;
        const double Merge=Pads*.0075*.0075,Range=4*Merge;
        public long Samples,Compared;
        public double[] Previous=new double[Pads],Support=new double[Pads],Result=new double[Pads];
        public double ReferenceLoss,SequenceLoss;
        public GripContext Context;

        double Distance(double[] previous,double[] support){
            double distance=0;
            for(int i=0;i<Pads;i++){
                double a=previous[i]-Previous[i],b=support[i]-Support[i];
                distance+=a*a+b*b;
            }
            return distance;
        }

        internal static bool Predict(List<GripSequence> groups,double[] previous,double[] support,
                                     double[] estimate,out double influence){
            GripSequence nearest;
            return Predict(groups,previous,support,estimate,out influence,out nearest);
        }
        internal static bool Predict(List<GripSequence> groups,double[] previous,double[] support,
                                     double[] estimate,out double influence,out GripSequence nearest){
            double votes=0,correction=0,best=Range;
            nearest=null;
            influence=0;
            Array.Clear(estimate,0,Pads);
            foreach(var group in groups){
                double distance=group.Distance(previous,support);
                if(distance>=Range)continue;
                if(distance<best){
                    best=distance;
                    if(distance<Merge)nearest=group;
                }
                double close=1-distance/Range;
                double weight=close*close*close*Math.Min(8,group.Samples);
                // Mix each field's own correction to the pressure/colour
                // reference. Trust governs both its vote in the mixture and
                // how far its own estimate may move from that reference.
                double gain=Life.Unit((group.ReferenceLoss-group.SequenceLoss)/(group.ReferenceLoss+.000025));
                double taper=Math.Min(1,(Range-distance)/(Range-Merge));
                double trust=gain*Math.Min(1,group.Compared/3.0)*taper;
                double vote=weight*trust,credit=vote*trust;
                votes+=vote;correction+=credit;
                for(int i=0;i<Pads;i++)estimate[i]+=credit*group.Result[i];
            }
            if(best>=Range)return false;
            if(correction>0){
                for(int i=0;i<Pads;i++)estimate[i]=Life.Unit(estimate[i]/correction);
                influence=Life.Unit(correction/votes);
            }
            return true;
        }

        internal static GripSequence Learn(List<GripSequence> groups,double[] previous,double[] support,
                                   double[] reference,double[] individual,double[] actual,GripSequence predicted){
            GripSequence nearest=null;
            double best=Merge;
            foreach(var group in groups){
                double distance=group.Distance(previous,support);
                if(distance<best){nearest=group;best=distance;}
            }
            if(nearest==null){
                nearest=new GripSequence();
                groups.Add(nearest);
            }else if(nearest==predicted){
                double first=0,second=0;
                for(int i=0;i<Pads;i++){
                    double a=reference[i]-actual[i],b=individual[i]-actual[i];
                    first+=a*a;second+=b*b;
                }
                double gain=1.0/(1+Math.Min(7,nearest.Compared));
                nearest.ReferenceLoss+=gain*(first/Pads-nearest.ReferenceLoss);
                nearest.SequenceLoss+=gain*(second/Pads-nearest.SequenceLoss);
                nearest.Compared++;
            }
            // A changed contact should update the expected result sooner
            // than it moves the centre of the familiar sensory pattern.
            double rate=1.0/(1+Math.Min(15,nearest.Samples));
            double response=1.0/(1+Math.Min(3,nearest.Samples));
            for(int i=0;i<Pads;i++){
                nearest.Previous[i]+=rate*(previous[i]-nearest.Previous[i]);
                nearest.Support[i]+=rate*(support[i]-nearest.Support[i]);
                nearest.Result[i]+=response*(actual[i]-nearest.Result[i]);
            }
            nearest.Samples++;
            return nearest;
        }

        internal bool Valid(long remaining){
            return Samples>0&&Samples<=remaining&&Compared>=0&&Compared<Samples&&
                ReferenceLoss>=0&&ReferenceLoss<=1&&SequenceLoss>=0&&SequenceLoss<=1&&
                (Compared>0||ReferenceLoss==0&&SequenceLoss==0)&&
                GripMemory.ValidMean(Previous)&&GripMemory.ValidMean(Support)&&GripMemory.ValidMean(Result)&&
                (Context==null||Context.Valid(Samples));
        }
    }
}
