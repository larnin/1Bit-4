using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public enum UpgradeCategory
{
    None,
    Entity,
    Building,
    EnergyGenerator,
    EnergyStorage,
    Pylon,
    Mine,
    Wall,
    Turret,
}

public class QueuedUpgrade
{
    public int upgradeIndex = 0;
    public int upgradeLevel = 0;
}

public class UpgradesSystem : MonoBehaviour, IEnergyContainer
{
    class StatInfo
    {
        public StatType type;
        public float value;
    }

    List<int> m_upgradeQueue = new List<int>();
    float m_upgradeProgress = 0;

    List<int> m_upgradeLevels = new List<int>();

    Dictionary<BuildingType, List<StatInfo>> m_buildingStats = new Dictionary<BuildingType, List<StatInfo>>();
    Dictionary<UpgradeCategory, List<StatInfo>> m_categoryStats = new Dictionary<UpgradeCategory, List<StatInfo>>();

    float m_wantedEnergy = 0;
    float m_energyEfficiency = 1;

    SubscriberList m_subscriberList = new SubscriberList();

    static UpgradesSystem m_instance = null;
    public static UpgradesSystem instance { get { return m_instance; } }

    private void Awake()
    {
        m_instance = this;

        m_subscriberList.Add(new Event<GetEnergyContainerEvent>.Subscriber(GetEnergyContainer));
        m_subscriberList.Subscribe();
    }

    private void OnDestroy()
    {
        if (m_instance == this)
            m_instance = null;

        m_subscriberList.Unsubscribe();
    }

    private void Update()
    {
        m_wantedEnergy = 0;
        if (m_upgradeQueue.Count > 0)
        {
            if(ProcessUpgradeCost(m_upgradeQueue[0]))
            {
                InstantUpgrade(m_upgradeQueue[0]);
                m_upgradeQueue.RemoveAt(0);
                m_upgradeProgress = 0;
            }
        }
    }

    //return true if completed
    bool ProcessUpgradeCost(int upgradeIndex)
    {
        if (upgradeIndex < 0 || upgradeIndex >= Global.instance.upgradeDatas.upgradeList.Count)
            return true;

        if (!CanUpgrade(upgradeIndex))
            return true;

        if (ResourceSystem.instance == null)
            return false;

        if (Time.deltaTime < 0.0001f)
            return false;

        int level = GetUpgradeLevel(upgradeIndex);
        if (level >= Global.instance.upgradeDatas.upgradeList[upgradeIndex].levels.Count)
            return true;

        var data = Global.instance.upgradeDatas.upgradeList[upgradeIndex].levels[level];
        float speed = GetUpgradeSpeed();
        float deltaPercent = 1;
        m_wantedEnergy = 0;
        foreach(var r in data.costPerSec.cost)
        {
            if (r.type == ResourceType.Energy)
            {
                m_wantedEnergy += r.count;
                continue;
            }

            if (!ResourceSystem.instance.HaveResource(r.type))
                return false;

            if (r.count <= 0)
                continue;

            float wantedResources = r.count * Time.deltaTime * speed;
            float stored = ResourceSystem.instance.GetResourceStored(r.type);
            if (wantedResources < stored)
                continue;

            float wantedPercent = stored / wantedResources;
            if (wantedPercent < deltaPercent)
                deltaPercent = wantedPercent;
        }

        m_upgradeProgress += deltaPercent * Time.deltaTime * speed;
        m_wantedEnergy *= deltaPercent;
        if (m_energyEfficiency < deltaPercent)
            deltaPercent = m_energyEfficiency;

        foreach(var r in data.costPerSec.cost)
        {
            if (r.type == ResourceType.Energy)
                continue;

            float value = r.count * deltaPercent * Time.deltaTime * speed;
            ResourceSystem.instance.RemoveResource(r.type, value);
        }

        if (m_upgradeProgress >= data.baseDuration)
            return true;

        return false;
    }

    public bool CanUpgrade(int index)
    {
        int maxLevel = 0;
        if (Global.instance.upgradeDatas.upgradeList.Count > index)
            maxLevel = Global.instance.upgradeDatas.upgradeList[index].levels.Count;

        int current = GetUpgradeLevel(index);

        return current < maxLevel;
    }

    public int GetUpgradeLevel(int index)
    {
        if (index < 0)
            return 0;

        if (index >= m_upgradeLevels.Count)
            return 0;

        return m_upgradeLevels[index];
    }

    public void SetUpgradeLevel(int index, int level)
    {
        if (index < 0)
            return;

        int maxLevel = 0;
        if (Global.instance.upgradeDatas.upgradeList.Count > index)
            maxLevel = Global.instance.upgradeDatas.upgradeList[index].levels.Count;
        level = Mathf.Min(level, maxLevel);

        int current = GetUpgradeLevel(index);
        if (level == current)
            return;

        while (index >= m_upgradeLevels.Count)
            m_upgradeLevels.Add(0);

        m_upgradeLevels[index] = level;

        RefreshStats();
    }

    public int InstantUpgrade(int index)
    {
        int currentLevel = GetUpgradeLevel(index);
        SetUpgradeLevel(index, currentLevel + 1);

        return GetUpgradeLevel(index);
    }

    public float GetStatValue(GameObject obj, StatType stat)
    {
        if (Event<GetTeamEvent>.Broadcast(new GetTeamEvent(), obj).team != Team.Player)
            return 0;

        float statValue = 0;

        UpgradeCategory primaryCategory = UpgradeCategory.None;
        UpgradeCategory secondaryCategory = UpgradeCategory.None;

        var building = obj.GetComponent<BuildingBase>();
        if(building != null)
        {
            List<StatInfo> stats;
            if(m_buildingStats.TryGetValue(building.GetBuildingType(), out stats))
            {
                StatInfo statInfo = stats.Find(x => { return x.type == stat; });
                if (statInfo != null)
                    statValue += statInfo.value;
            }
            primaryCategory = UpgradeCategory.Building;
            secondaryCategory = GetBuildingCategory(building.GetBuildingType());
        }

        if (obj.GetComponent<GameEntity>() != null)
            primaryCategory = UpgradeCategory.Entity;

        statValue += GetCategoryStat(primaryCategory, stat);
        statValue += GetCategoryStat(secondaryCategory, stat);

        return statValue;
    }

    float GetCategoryStat(UpgradeCategory category, StatType stat)
    {
        if (category == UpgradeCategory.None)
            return 0;

        List<StatInfo> stats;
        if (m_categoryStats.TryGetValue(category, out stats))
        {
            StatInfo statInfo = stats.Find(x => { return x.type == stat; });
            if (statInfo != null)
                return statInfo.value;
        }

        return 0;
    }

    UpgradeCategory GetBuildingCategory(BuildingType type)
    {
        switch(type)
        {
            case BuildingType.Pylon:
            case BuildingType.BigPylon:
                return UpgradeCategory.Pylon;
            case BuildingType.SolarPanel:
            case BuildingType.BigSolarPanel:
            case BuildingType.PowerPlant:
            case BuildingType.GeothermalGenerator:
                return UpgradeCategory.EnergyGenerator;
            case BuildingType.Battery:
            case BuildingType.BigBattery:
                return UpgradeCategory.EnergyStorage;
            case BuildingType.CrystalMine:
            case BuildingType.OilPump:
            case BuildingType.TitaniumMine:
            case BuildingType.WaterPump:
                return UpgradeCategory.Mine;
            case BuildingType.Turret1:
            case BuildingType.Turret2:
            case BuildingType.Turret3:
            case BuildingType.Turret4:
            case BuildingType.Turret5:
                return UpgradeCategory.Turret;
            case BuildingType.WallCrystal:
            case BuildingType.WallTitanium:
            case BuildingType.WallGlitch:
                return UpgradeCategory.Wall;
        }

        return UpgradeCategory.None;
    }

    void RefreshStats()
    {
        m_buildingStats.Clear();
        m_categoryStats.Clear();

        int upgradeCount = Global.instance.upgradeDatas.upgradeList.Count;

        for(int i = 0; i < upgradeCount; i++)
        {
            int level = GetUpgradeLevel(i);
            if (level <= 0)
                continue;

            OneUpgradeDatas data = Global.instance.upgradeDatas.upgradeList[i];

            for(int l = 0; l < level; l++)
            {
                if (data.levels.Count <= l)
                    continue;

                foreach (var b in data.levels[l].buildings)
                    AddStat(b.type, b.stat, b.value);

                foreach (var c in data.levels[l].category)
                    AddStat(c.category, c.stat, c.value);
            }
        }
    }

    void AddStat(BuildingType type, StatType stat, float value)
    {
        if (!m_buildingStats.ContainsKey(type))
            m_buildingStats.Add(type, new List<StatInfo>());

        List<StatInfo> stats;
        if (m_buildingStats.TryGetValue(type, out stats))
        {
            StatInfo statInfo = stats.Find(x => { return x.type == stat; });
            if (statInfo == null)
            {
                StatInfo newStat = new StatInfo();
                newStat.type = stat;
                newStat.value = value;
                stats.Add(newStat);
            }
            else statInfo.value += value;
        }
    }

    void AddStat(UpgradeCategory category, StatType stat, float value)
    {
        if (!m_categoryStats.ContainsKey(category))
            m_categoryStats.Add(category, new List<StatInfo>());

        List<StatInfo> stats;
        if (m_categoryStats.TryGetValue(category, out stats))
        {
            StatInfo statInfo = stats.Find(x => { return x.type == stat; });
            if (statInfo == null)
            {
                StatInfo newStat = new StatInfo();
                newStat.type = stat;
                newStat.value = value;
                stats.Add(newStat);
            }
            else statInfo.value += value;
        }
    }

    public void StartUpgrade(int upgradeIndex)
    {
        int maxQueue = GetMaxQueueSize();
        if (m_upgradeQueue.Count >= maxQueue)
            return;

        int nextUpgradeLevel = GetNextUpdateLevel(upgradeIndex);
        if (nextUpgradeLevel < 0)
            return;

        m_upgradeQueue.Add(upgradeIndex);
    }

    public void AbortUpgrade(int queueIndex)
    {
        if(m_upgradeQueue.Count > queueIndex)
        {
            if(queueIndex == 0)
                m_upgradeProgress = 0;
            m_upgradeQueue.RemoveAt(queueIndex);
        }
    }

    public List<QueuedUpgrade> GetQueuedUpgrades()
    {
        List<QueuedUpgrade> queue = new List<QueuedUpgrade>();

        foreach(var q in m_upgradeQueue)
        {
            int level = GetUpgradeLevel(q);
            foreach(var saved in queue)
            {
                if (saved.upgradeIndex == q)
                    level++;
            }

            QueuedUpgrade u = new QueuedUpgrade();
            u.upgradeIndex = q;
            u.upgradeLevel = level;
            queue.Add(u);
        }

        return queue;
    }

    public float GetCurrentUpgradeProgress()
    {
        return m_upgradeProgress;
    }

    int GetNextUpdateLevel(int upgradeIndex)
    {
        int level = GetUpgradeLevel(upgradeIndex) + 1;
        foreach (var q in m_upgradeQueue)
        {
            if (q == upgradeIndex)
                level++;
        }

        int maxLevel = 0;
        if (Global.instance.upgradeDatas.upgradeList.Count > upgradeIndex)
            maxLevel = Global.instance.upgradeDatas.upgradeList[upgradeIndex].levels.Count;

        if (level > maxLevel)
            return -1;

        return level;
    }

    int GetMaxQueueSize()
    {
        //todo connect to tech tree to improve this value
        return 1;
    }

    public float GetUpgradeSpeed()
    {
        //todo connect this value to number of research centers
        return 1;
    }

    public void GetEnergyContainer(GetEnergyContainerEvent e)
    {
        e.energyContainers.Add(this);
    }

    public virtual float EnergyGeneration() { return 0; }
    public virtual float EnergyUptakeWanted() { return m_wantedEnergy; }
    public virtual void EnergyUptake(float value) 
    {
        if (m_wantedEnergy <= 0.0001f)
            m_energyEfficiency = 1;
        else m_energyEfficiency = value / m_wantedEnergy; 
    }
    public virtual EnergyUptakePriority EnergyPriority() { return EnergyUptakePriority.consumption; }
    public virtual float EnergyStorageValue() { return 0; }
    public virtual float EnergyStorageMax() { return 0; }
    public virtual void ConsumeStoredEnergy(float value) { }
}
