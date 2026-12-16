using UnityEngine;

public class Resource : MonoBehaviour
{
    [SerializeField] private ResourceType type;
    [SerializeField] private int maxQuantity;
    [SerializeField] private int regenAmount; // > 0 regen, < 0 decay
    [SerializeField] private float regenInterval = 1f;
    [SerializeField] private float regenDelay = 5f;

    private int currentQuantity;
    private float nextRegenTime;

    public ResourceType Type { get => type; set => type = value; }
    public int CurrentQuantity { get => currentQuantity; set => currentQuantity = value; }
    public bool IsDepleted => CurrentQuantity <= 0;

    private void Start()
    {
        currentQuantity = maxQuantity;
    }

    private void Update()
    {
        if (regenAmount == 0) return;
        if (regenAmount > 0 && CurrentQuantity >= maxQuantity) return;
        if (regenAmount < 0 && CurrentQuantity <= 0) return;
        if (Time.time < nextRegenTime) return;

        CurrentQuantity = Mathf.Min(maxQuantity, CurrentQuantity + regenAmount);
        nextRegenTime = Time.time + regenInterval;
    }

    public int Take(int amount)
    {
        int taken = Mathf.Clamp(amount, 0, CurrentQuantity);
        CurrentQuantity -= taken;
        nextRegenTime = Time.time + regenDelay;
        return taken;
    }
}
