using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UnitWorkController : MonoBehaviour
{
    private Animator animator;
    [SerializeField] private UnitController unitController;
    [SerializeField] private ResourceController currentTargetResource;
    [SerializeField] private GameObject depositTarget;

    [SerializeField] private int bagCapacity;
    [SerializeField] private int carrying;
    [SerializeField] private ResourceType resourceType;
    [SerializeField] private int gatherQuantity;
    [SerializeField] private float gatherRange;
    [SerializeField] private float gatherCooldown;

    [SerializeField] public bool isForcedAction;

    [SerializeField] private float searchRange = 5f;
    [SerializeField] private bool shouldSearch;
    [SerializeField] private LayerMask resourceLayer;
    private ContactFilter2D resourceFilter;
    private readonly Collider2D[] hitBuffer = new Collider2D[4];

    private float lastGatherTime;
    private bool isGathering;
    private bool inRange;
    private bool isDepositing;

    private void Awake()
    {
        unitController = GetComponent<UnitController>();
        animator = GetComponentInChildren<Animator>();
        isGathering = false;

        resourceFilter = new ContactFilter2D();
        resourceFilter.SetLayerMask(resourceLayer);
        resourceFilter.useTriggers = true;
    }

    private void Start()
    {
        GameRTSController.Instance.workerUnitList.Add(this);
    }

    private void Update()
    {
        if (currentTargetResource != null)
        {
            if (depositTarget == null)
            {
                if (Vector2.Distance(currentTargetResource.transform.position, transform.position) <= gatherRange)
                {
                    if (!inRange)
                    {
                        inRange = true;
                        unitController.Stop();
                    }

                    bool hasSpace = carrying < bagCapacity;

                    if (currentTargetResource.HasResources())
                    {
                        bool sameType = currentTargetResource.NextResourceType() == resourceType;
                        bool canGather = carrying == 0 || (sameType ? hasSpace : isForcedAction); //aqui o forcedtarget

                        if (canGather)
                        {
                            bool busy = isGathering || Time.time < lastGatherTime + gatherCooldown;
                            if (!busy)
                            {
                                Gather();
                            }
                        }
                        else SetTargetDeposit(GetClosestDeposit());
                    }
                    else if (hasSpace) SetTargetResource(SearchResource());
                    else SetTargetDeposit(GetClosestDeposit());
                }
                else
                {
                    inRange = false;
                    unitController.SetDestination(currentTargetResource.transform.position);
                }
            }
            else
            {
                if (Vector2.Distance(depositTarget.transform.position, transform.position) <= gatherRange)
                {
                    if (!inRange)
                    {
                        inRange = true;
                        unitController.Stop();
                    }

                    Deposit();
                }
                else
                {
                    inRange = false;
                    unitController.SetDestination(depositTarget.transform.position);
                }
            }
        }
        else
        {
            if (isGathering)
            {
                unitController.Stop();
                InterruptGather();
            }
        }
    }

    private void SetTargetDeposit(GameObject deposit)
    {
        // isDepositing = true;
        depositTarget = deposit;
    }

    private void Deposit()
    {
        if (depositTarget == GameRTSController.Instance.MainUnit.gameObject
        || depositTarget.TryGetComponent(out DepositController depositController) && depositController.IsPortal)
        {
            GameResourceController.Instance.AddResource(new ResourceAmount { Type = resourceType, Amount = carrying });
        }
        else if (depositController.HasSpace())
        {
            depositController.AddResource(new ResourceAmount { Type = resourceType, Amount = carrying });
        }

        carrying = 0;
        depositTarget = null;
        inRange = false;
    }

    public void SetTargetResource(ResourceController resource)
    {
        if (isGathering)
        {
            InterruptGather();
        }

        depositTarget = null;
        currentTargetResource = resource;

        if (resource != null)
        {
            shouldSearch = true;
            unitController.isManualMove = false;
        }
        else
        {
            shouldSearch = false;
        }
    }

    private async void StopGather()
    {
        inRange = false;
        await unitController.ToggleObstacle(false);
    }

    private void Gather()
    {
        isGathering = true;
        isForcedAction = false;
        animator.SetInteger("Gather", 1);
    }

    private void InterruptGather()
    {
        isGathering = false;
        resourceType = ResourceType.NONE;
        animator.SetInteger("Gather", 0);
        animator.Play("Idle");
        currentTargetResource = null;
        depositTarget = null;
    }

    public void TakeResource()
    {
        if (currentTargetResource != null)
        {
            int quantityToGather = Mathf.Min(gatherQuantity, bagCapacity - carrying);
            ResourceAmount gathered = currentTargetResource.Gather(quantityToGather);
            if (gathered.Type != resourceType)
            {
                carrying = 0;
                resourceType = gathered.Type;
            }
            carrying += gathered.Amount;
        }
    }

    public void OnGatherEnd()
    {
        animator.SetInteger("Gather", 0);
        isGathering = false;
        lastGatherTime = Time.time;
    }

    private GameObject GetClosestDeposit()
    {
        GameObject deposit = GameRTSController.Instance.MainUnit.gameObject;

        float distance = ((Vector2)deposit.transform.position - (Vector2)transform.position).sqrMagnitude;
        foreach (DepositController newDeposit in GameRTSController.Instance.depositBuildings)
        {
            if (!newDeposit.HasSpace()) continue;

            float newDistance = ((Vector2)newDeposit.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (newDistance < distance)
            {
                distance = newDistance;
                deposit = newDeposit.gameObject;
            }
        }
        return deposit;
    }

    private ResourceController SearchResource()
    {
        int count = Physics2D.OverlapCircle(transform.position, searchRange, resourceFilter, hitBuffer);
        ResourceController resourceController = null;
        float distance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            ResourceController newResourceController = hitBuffer[i].GetComponent<ResourceController>();
            if (newResourceController == null || !newResourceController.HasResources()
            && !newResourceController.HasResourceType(resourceType)) continue;

            float newDistance = ((Vector2)hitBuffer[i].transform.position - (Vector2)transform.position).sqrMagnitude;
            if (newDistance < distance)
            {
                distance = newDistance;
                resourceController = newResourceController;
            }
        }
        // Debug.Log("Resource found: " + resourceController);
        if (resourceController == null)
        {
            unitController.SetDestination(GetClosestDeposit().transform.position);
        }

        return resourceController;
    }
}