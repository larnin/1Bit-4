using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

[Serializable]
public class OneBuildingUpgradeData
{
    public BuildingType type;
    public StatType stat;
    public float value;
}

[Serializable]
public class OneCategoryUpgradeData
{
    public UpgradeCategory category;
    public StatType stat;
    public float value;
}

[Serializable]
public class OneUpgradeLevelData
{
    public List<OneBuildingUpgradeData> buildings;
    public List<OneCategoryUpgradeData> category;

    public float baseDuration;
    public ResourceCost costPerSec;
}

[Serializable]
public class OneUpgradeDatas
{
    public string name;
    public List<OneUpgradeLevelData> levels = new List<OneUpgradeLevelData>();
}

[Serializable]
public class UpgradeDatas
{
    public List<OneUpgradeDatas> upgradeList = new List<OneUpgradeDatas>();
}
