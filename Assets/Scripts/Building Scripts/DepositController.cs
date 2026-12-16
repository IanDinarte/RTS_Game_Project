using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DepositController : MonoBehaviour
{
    [SerializeField] private int maxCapacity; //in general
    [SerializeField] private List<ResourceAmount> resourcesStored;
    public IReadOnlyList<ResourceAmount> ResourcesStored => resourcesStored;

    private bool isPortal; //se os recursos colocados nesse deposito vao direto para a base
    public bool IsPortal { get => isPortal; }

    private void Start()
    {
        GameRTSController.Instance.depositBuildings.Add(this);
    }

    public int AddResource(ResourceAmount resource)
    {
        if (!ValidResource(resource)) return resource.Amount;

        int accepted = Mathf.Min(resource.Amount, FreeSpace());
        if (accepted <= 0) return resource.Amount;

        int index = resourcesStored.FindIndex(r => r.Type == resource.Type);
        if (index < 0)
        {
            resourcesStored.Add(new ResourceAmount { Type = resource.Type, Amount = accepted });
        }
        else
        {
            ResourceAmount stored = resourcesStored[index];
            stored.Amount += accepted;
            resourcesStored[index] = stored;
        }

        return resource.Amount - accepted;
    }

    public void RemoveResource()
    {

    }

    private bool ValidResource(ResourceAmount resource)
    {
        return resource.Type != ResourceType.NONE && resource.Amount > 0;
    }

    public bool HasSpace()
    {
        int total = resourcesStored.Sum(resource => resource.Amount);

        return total < maxCapacity;
    }

    private int FreeSpace()
    {
        int total = 0;
        foreach (ResourceAmount r in resourcesStored) total += r.Amount;
        return Mathf.Max(0, maxCapacity - total);
    }
}