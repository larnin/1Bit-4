using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;

public enum TurretTargetNavigationType
{
    All,
    Ground,
    Air,
}

public abstract class BuildingTurretBase : BuildingBase
{
    static readonly ProfilerMarker ms_profilerMarker = new ProfilerMarker(ProfilerCategory.Scripts, "BuildingTurretBase.OnUpdate");
    const float updateTargetDelay = 0.1f;

    [HideIf("@(this.IsContinuousWeapon())")]
    [SerializeField] float m_fireRate = 1;
    [SerializeField] float m_range = 5;
    [SerializeField] float m_recoilDistance = 0.5f;
    [SerializeField] float m_recoilDuration = 0.5f;
    [SerializeField] Transform m_recoilTarget;
    [SerializeField] ParticleSystem m_fireParticles;
    [SerializeField] TurretTargetNavigationType m_targetNavigationType = TurretTargetNavigationType.All;

    TurretBehaviour m_turret;

    GameObject m_target;
    float m_updateTargetTimer = 0;

    List<Transform> m_firePoints = new List<Transform>();

    float m_fireTimer;
    int m_fireIndex;
    bool m_firing;

    float m_recoilTimer;
    Vector3 m_recoilInitialPosition;

    SubscriberList m_subscriberList = new SubscriberList();

    public override void Awake()
    {
        base.Awake();

        m_subscriberList.Add(new Event<DeathEvent>.LocalSubscriber(OnDeath, gameObject));
        m_subscriberList.Add(new Event<GetTurretTargetNavigationTypeEvent>.LocalSubscriber(GetTargetType, gameObject));
        m_subscriberList.Subscribe();
    }

    public override void Start()
    {
        base.Start();

        m_turret = GetComponent<TurretBehaviour>(); 
        GetFirePoints(transform);

        m_recoilTimer = -1;

        if (m_recoilTarget != null)
            m_recoilInitialPosition = m_recoilTarget.localPosition;
    }

    public override void OnDestroy()
    {
        base.OnDestroy();

        m_subscriberList.Unsubscribe();
    }

    void GetFirePoints(Transform transform)
    {
        int nbChild = transform.childCount;
        for (int i = 0; i < nbChild; i++)
        {
            var child = transform.GetChild(i);
            if (child.name.Contains("FirePoint"))
                m_firePoints.Add(child);

            GetFirePoints(child);
        }
    }

    protected override void OnUpdate()
    {
        using (ms_profilerMarker.Auto())
        {
            ProcessRecoil();

            if (EntityList.instance == null || BuildingList.instance == null)
                m_target = null;
            else
            {
                m_updateTargetTimer -= Time.deltaTime;
                if (m_updateTargetTimer <= 0)
                {
                    m_updateTargetTimer = updateTargetDelay;

                    m_target = GetTarget(GetGroundCenter(), m_range, TeamEx.GetOppositeTeam(GetTeam()), m_targetNavigationType);
                }
            }

            if (m_target != null)
            {
                float dist = (GetGroundCenter() - m_target.transform.position).sqrMagnitude;
                if (dist > m_range * m_range)
                    m_target = null;
            }

            if (m_turret != null)
            {
                if (m_target == null)
                    m_turret.SetNoTarget();
                else
                {
                    Vector3 target = TurretBehaviour.GetTargetCenter(m_target);
                    Vector3 predicted = target;
                    var firepoint = GetCurrentFirepoint();
                    if (firepoint != null)
                        predicted = TurretBehaviour.GetTargetCenter(m_target, firepoint.position, TurretBehaviour.GetProjectileSpeed(GetProjectileType()));
                    m_turret.SetTarget(target, predicted);
                }
            }

            if (IsContinuousWeapon())
                UpdateContinuousTurret();
            else UpdateBulletTurret();
        }
    }

    public static GameObject GetTarget(Vector3 center, float radius, Team team, TurretTargetNavigationType targetType)
    {
        var entity = EntityList.instance.GetNearestEntity(center, radius, team, AliveType.Alive);
        BuildingBase building = null;
        if(targetType != TurretTargetNavigationType.Air)
            building = BuildingList.instance.GetNearestBuildingInRadius(center, radius, team, AliveType.Alive);

        if (entity == null && building == null)
            return null;
        if (entity == null)
            return building.gameObject;
        if (building == null)
            return entity.gameObject;

        float distEntity = (entity.transform.position - center).sqrMagnitude;
        float distBuilding = (building.GetGroundCenter() - center).sqrMagnitude;
        if (distBuilding < distEntity)
           return building.gameObject;
        return entity.gameObject;
    }

    void UpdateBulletTurret()
    {
        float rateTimer = 1 / m_fireRate;
        m_fireTimer += Time.deltaTime;
        if (m_target != null && (m_turret == null || m_turret.CanFire()))
        {
            while (m_fireTimer >= rateTimer)
            {
                m_fireTimer -= rateTimer;
                TryFire();
            }
        }
        else if (m_fireTimer > rateTimer)
            m_fireTimer = rateTimer;
    }

    void TryFire()
    {
        if (m_fireIndex < 0 || m_fireIndex >= m_firePoints.Count)
            m_fireIndex = 0;

        if (!CanFire())
            return;

        if(m_fireParticles != null)
        {
            var firePoint = GetCurrentFirepoint();
            if (firePoint != null)
                m_fireParticles.transform.position = firePoint.position;
            m_fireParticles.Play();
        }

        Fire();
        StartRecoil();

        m_fireIndex++;
        if (m_fireIndex < 0 || m_fireIndex >= m_firePoints.Count)
            m_fireIndex = 0;
    }

    void UpdateContinuousTurret()
    {
        bool nextFiring = true;

        if (m_target == null || m_turret == null || !m_turret.CanFire())
            nextFiring = false;

        if (nextFiring && !CanFire())
            nextFiring = false;


        if(nextFiring != m_firing)
        {
            m_firing = nextFiring;

            if (m_firing)
            {
                StartFire();
                StartRecoil();
                if (m_fireParticles != null)
                {
                    var firePoint = GetCurrentFirepoint();
                    if (firePoint != null)
                        m_fireParticles.transform.position = firePoint.position;
                    m_fireParticles.Play();
                }
            }
            else
            {
                EndFire();
                if (m_fireParticles != null)
                    m_fireParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    protected void StartRecoil()
    {
        m_recoilTimer = 0;
    }

    void ProcessRecoil()
    {
        if (m_recoilTimer < 0)
            return;

        m_recoilTimer += Time.deltaTime;

        float normDuration = 1 - (m_recoilTimer / m_recoilDuration);
        if (normDuration < 0)
        {
            normDuration = 0;
            m_recoilTimer = -1;
        }

        float dist = -normDuration * m_recoilDistance;
        Vector3 pos = m_recoilInitialPosition + new Vector3(0, 0, dist);

        if (m_recoilTarget != null)
            m_recoilTarget.localPosition = pos;
    }

    protected Transform GetCurrentFirepoint()
    {
        if (m_fireIndex >= m_firePoints.Count)
            return null;

        return m_firePoints[m_fireIndex];
    }

    protected GameObject GetTarget()
    {
        return m_target;
    }

    void OnDeath(DeathEvent e)
    {
        if (IsContinuousWeapon() && m_firing)
        {
            EndFire();
            m_firing = false;
        }
    }

    public bool IsTargetVisible(Vector3 firePos)
    {
        if (m_target == null)
            return false;

        Vector3 targetPos = TurretBehaviour.GetTargetCenter(m_target);

        var dir = targetPos - firePos;
        var dist = dir.magnitude;
        dir /= dist;

        var hits = Physics.RaycastAll(firePos, dir, dist);

        foreach(var h in hits)
        {
            if (h.collider.gameObject == gameObject)
                continue;
            if (h.collider.gameObject == m_target)
                continue;

            var type = GameSystem.GetEntityType(h.collider.gameObject);

            if (type == EntityType.None)
                return false;
        }

        return true;
    }

    protected virtual string GetProjectileType()
    {
        return "";
    }

    protected abstract bool IsContinuousWeapon();
    protected abstract bool CanFire();
    protected virtual void StartFire() { }
    protected virtual void EndFire() { }
    protected virtual void Fire() { }

    protected override void SaveImpl(JsonObject obj)
    {
        obj.AddElement("fireTimer", m_fireTimer);
        obj.AddElement("fireIndex", m_fireIndex);
        obj.AddElement("firing", m_firing);
        obj.AddElement("recoilTimer", m_recoilTimer);
    }

    protected override void LoadImpl(JsonObject obj)
    {
        var jsonFireTimer = obj.GetElement("fireTimer");
        if (jsonFireTimer != null && jsonFireTimer.IsJsonNumber())
            m_fireTimer = jsonFireTimer.Float();

        var jsonFireIndex = obj.GetElement("fireIndex");
        if (jsonFireIndex != null && jsonFireIndex.IsJsonNumber())
            m_fireIndex = jsonFireIndex.Int();

        var jsonFiring = obj.GetElement("firing");
        if (jsonFiring != null && jsonFiring.IsJsonNumber())
            m_firing = jsonFiring.Bool();

        var jsonRecoilTimer = obj.GetElement("recoilTimer");
        if (jsonRecoilTimer != null && jsonRecoilTimer.IsJsonNumber())
            m_recoilTimer = jsonRecoilTimer.Float();
    }

    void GetTargetType(GetTurretTargetNavigationTypeEvent e)
    {
        e.targetType = m_targetNavigationType;
    }
}
