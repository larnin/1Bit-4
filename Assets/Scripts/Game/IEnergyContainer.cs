using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public interface IEnergyContainer
{
    public abstract float EnergyGeneration();
    public abstract float EnergyUptakeWanted();
    public abstract void EnergyUptake(float value);
    public abstract EnergyUptakePriority EnergyPriority();
    public abstract float EnergyStorageValue();
    public abstract float EnergyStorageMax();
    public abstract void ConsumeStoredEnergy(float value);
}
