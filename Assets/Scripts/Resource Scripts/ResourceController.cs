using System;
using System.Linq;
using UnityEngine;

public struct ResourceAmount
{
    public ResourceType Type;
    public int Amount;
}

public class ResourceController : MonoBehaviour
{
    [SerializeField] private Resource[] resources;

    public ResourceAmount Gather(int quantity)
    {
        foreach (Resource r in resources)
        {
            if (r.IsDepleted) continue;
            return new ResourceAmount { Type = r.Type, Amount = r.Take(quantity) };
        }
        return default;
    }

    public ResourceType NextResourceType()
    {
        if (HasResources())
        {
            foreach (Resource r in resources)
            {
                if (!r.IsDepleted) return r.Type;
            }
        }
        return ResourceType.NONE;
    }

    public bool HasResourceType(ResourceType type)
    {
        if (HasResources())
        {
            foreach (Resource r in resources)
            {
                if (r.Type == type) return true;
            }
        }
        return false;
    }

    public bool HasResources()
    {
        foreach (Resource r in resources)
        {
            if (!r.IsDepleted) return true;
        }

        return false;
    }
}
