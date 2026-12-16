using UnityEngine;

public class BuildingController : MonoBehaviour
{
    private HealthBar healthBar;

    [SerializeField] private int maxHealth;
    [SerializeField] private int currentHealth;
    [SerializeField] private int armor;


    [SerializeField] private BuildingType type;
    [SerializeField] private bool isCarriable;

    [SerializeField] private ResourceAmount cost;

    public BuildingType Type { get => type; }
    public bool IsCarriable { get => isCarriable; }

    private bool isDestroyed;

    private void Awake()
    {
        healthBar = GetComponentInChildren<HealthBar>();
        healthBar.SetVisible(false);

        currentHealth = maxHealth;

        isDestroyed = false;
    }

    void Start()
    {

    }

    void Update()
    {

    }

    private void TakeDamage(int damage)
    {
        currentHealth -= Utils.MitigateDamage(damage, armor);
        healthBar.UpdateHealthBar(currentHealth, maxHealth);
        healthBar.SetVisible(true);

        if (currentHealth <= 0)
        {
            Demolish();
        }
    }

    private void Demolish()
    {
        isDestroyed = true;

        healthBar.SetVisible(false);

        if (currentHealth > 0)
        {
            currentHealth = 0;
        }
    }
}
