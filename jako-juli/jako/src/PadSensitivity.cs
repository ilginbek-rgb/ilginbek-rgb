using System;

namespace Tunek
{
    // Alternative readout for the isolated pad relay. The terminal spends
    // transmitter even when its receptors are temporarily less responsive.
    // Time constants in ms and fractional losses are modelling choices.
    internal struct PadSensitivity
    {
        readonly double supplyLeft,receptorLeft,loss;
        internal PadSensitivity(double supplyMs,double receptorMs,double receptorLoss=PlantarAfferents.Use){
            if(!(receptorLoss>=0&&receptorLoss<=1))throw new ArgumentOutOfRangeException("receptorLoss");
            loss=receptorLoss;
            supplyLeft=Residual(supplyMs);
            receptorLeft=Residual(receptorMs);
        }
        static double Residual(double ms){
            if(!(ms>0)||!SensoryTrace.Finite(ms))throw new ArgumentOutOfRangeException("ms");
            double left=Math.Exp(-1/ms);
            if(!(left>0&&left<1))throw new ArgumentOutOfRangeException("ms");
            return left;
        }
        internal bool Enabled {get{return supplyLeft>0;}}

        // Each ending has its own receptor state. Recovery precedes an
        // arrival. Loss of sensitivity affects subsequent arrivals alone.
        internal struct Receptors {
            double unavailable,drive;
            internal double Advance(PadSensitivity rates,ref PlantarAfferents.Synapse terminal,
                                    bool sent,out double release,out double response){
                if(!rates.Enabled)throw new InvalidOperationException("Missing recovery times");
                release=terminal.AdvanceWithRecovery(sent,rates.supplyLeft);
                unavailable*=rates.receptorLeft;
                response=release*(1-unavailable);
                unavailable+=rates.loss*response;
                drive=drive*PlantarAfferents.Retain+response;
                return drive;
            }
        }
    }
}
