namespace Tunek
{
    // Transient evidence for one uninterrupted patch. A colour or contour
    // unit names a sensory prototype, never an object, word or action.
    internal struct GlanceEvidence
    {
        struct Band
        {
            int reference,alternative;
            double seen,from,confirmed;

            internal bool Disputed { get { return alternative!=0; } }

            internal void Observe(double[] code,int first,int end,double before,double at,double lifetime){
                int unit=0;
                if(code!=null)for(int i=first;i<end;i++)if(code[i]>0){unit=i;break;}
                // Missing data breaks a run. It cannot confirm either value
                // and does not refresh the lifetime of the old measurement.
                if(unit==0){alternative=0;return;}
                if(reference!=0&&unit!=reference){
                    if(unit!=alternative){
                        // Compare the onset of the new measurement with the
                        // last support for the old one, not its delivery time.
                        if(VisualClock.By(before,seen+lifetime)){
                            alternative=unit;from=before;confirmed=at;
                            return;
                        }
                    }else if(before<=confirmed||!VisualClock.By(from+3*RoomVision.SamplePeriod,at)){
                        // Adjacent encodings share a capture. Require a
                        // disjoint pair and the span of four ordinary samples.
                        // A higher frame rate cannot shorten that span.
                        return;
                    }
                }
                reference=unit;seen=at;alternative=0;
            }
        }

        Band colour,outline;
        internal void Observe(double[] code,double before,double at,double lifetime){
            colour.Observe(code,VisualMap.Hue,VisualMap.Shape,before,at,lifetime);
            outline.Observe(code,VisualMap.Shape,VisualMap.Width,before,at,lifetime);
        }

        internal bool Disputed { get { return colour.Disputed||outline.Disputed; } }
        // The frozen field and a live read of the same patch must agree.
        // A conflict in one band does not erase the other measurements.
        internal bool Disputes(int band){
            return band==2?colour.Disputed:band==3&&outline.Disputed;
        }
        internal double[] ForWords(double[] code){
            if(!Disputed)return code;
            var result=(double[])code.Clone();
            if(Disputes(2))System.Array.Clear(result,VisualMap.Hue,VisualMap.Shape-VisualMap.Hue);
            if(Disputes(3))System.Array.Clear(result,VisualMap.Shape,VisualMap.Width-VisualMap.Shape);
            return result;
        }
    }
}
