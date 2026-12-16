using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/**
 * fazer cenas de influencia
 * */
public class GameResourceController : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;
    public static GameResourceController Instance { get; private set; }

    [Header("Resources")]
    [SerializeField] private List<ResourceAmount> resourcesStored;
    public IReadOnlyList<ResourceAmount> ResourcesStored => resourcesStored;

    [Header("Influence")]
    [SerializeField] private int maxInfluence = 10; //max population de minions
    [SerializeField] private int currentInfluence = 0; //aumenta quanto mais minions tem
    [SerializeField] private float influenceRange = 10f; //range de controle dos minions

    public int CurrentInfluence { get => currentInfluence; set => currentInfluence = value; }
    public float InfluenceRange { get => influenceRange; set => influenceRange = value; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        resourcesStored = new List<ResourceAmount>();
    }

    private void Start()
    {
        SyncResourceTypes(resourcesStored);
    }

    private void SyncResourceTypes(List<ResourceAmount> resourceList)
    {
        List<ResourceType> validTypes = Enum.GetValues(typeof(ResourceType))
            .Cast<ResourceType>()
            .Where(t => t != ResourceType.NONE)
            .ToList();


        resourceList.RemoveAll(r => !validTypes.Contains(r.Type));

        foreach (var type in validTypes)
        {
            if (!resourceList.Any(r => r.Type == type))
            {
                resourceList.Add(new ResourceAmount { Type = type, Amount = 0 });
            }
        }
    }

    public void AddResource(ResourceAmount resource)
    {
        if (ValidResource(resource))
        {
            int index = resourcesStored.FindIndex(r => r.Type == resource.Type);

            ResourceAmount newValue = resourcesStored[index];
            newValue.Amount += resource.Amount;
            resourcesStored[index] = newValue;
        }
    }

    public void RemoveResource(ResourceAmount resource)
    {
        if (ValidResource(resource))
        {
            int index = resourcesStored.FindIndex(r => r.Type == resource.Type);

            if (resourcesStored[index].Amount >= resource.Amount)
            {
                ResourceAmount newValue = resourcesStored[index];
                newValue.Amount -= resource.Amount;
                resourcesStored[index] = newValue;
            }
        }
    }

    private bool ValidResource(ResourceAmount resource)
    {
        return resource.Type != ResourceType.NONE && resource.Amount > 0;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}