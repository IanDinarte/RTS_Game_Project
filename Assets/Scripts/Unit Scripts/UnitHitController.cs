using UnityEngine;
using UnityEngine.AI;

/**
 *  
 */
public class UnitHitController : MonoBehaviour
{
    private UnitAttackController unitAttackController;
    private UnitController unitController;
    public HealthBar healthBar;
    private NavMeshAgent agent;
    private NavMeshObstacle obstacle;
    private Animator animator;
    [SerializeField] private int maxHealth;
    [SerializeField] private int currentHealth;
    [SerializeField] private int armor;
    // public int MaxHealth { get => maxHealth; set => maxHealth = value; }
    // public int CurrentHealth { get => currentHealth; set => currentHealth = value; }
    private bool isDead;
    private int corpseLayer = 8;

    private void Awake()
    {
        unitAttackController = GetComponent<UnitAttackController>();
        unitController = GetComponent<UnitController>();
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();
        obstacle = GetComponent<NavMeshObstacle>();
        healthBar = GetComponentInChildren<HealthBar>();
        healthBar.SetVisible(false);

        isDead = false;
    }

    private void Update()
    {
        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }

        if (currentHealth <= 0 && !isDead)
        {
            currentHealth = 0;
            Die();
        }
    }

    public void TakeDamage(int damage)
    {
        float mitigation = 1f;

        if (armor > 100)
        {
            int diference = armor - 100;

            mitigation = (float)((armor - diference) * 0.6f) / 100;

            mitigation += (float)(diference * 0.3f) / 100;
        }
        else
        {
            mitigation = (float)(armor * 0.6f) / 100;
        }

        if (mitigation > 0.9f)
        {
            mitigation = 0.9f;
        }

        damage -= (int)(damage * mitigation);

        currentHealth -= damage;
        healthBar.UpdateHealthBar(currentHealth, maxHealth);
        healthBar.SetVisible(true);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        currentHealth += amount;

        healthBar.UpdateHealthBar(currentHealth, maxHealth);

        if (currentHealth >= maxHealth)
        {
            currentHealth = maxHealth;
            healthBar.SetVisible(false);
        }
    }

    public async void Die()
    {
        gameObject.tag = "Dead";
        gameObject.layer = corpseLayer;
        animator.SetBool("Dead", true);
        isDead = true;

        if (unitController != null)
        {
            unitController.CurrentBehaviour = UnitController.UnitBehaviour.PASSIVE;
            // unitController.enabled = false;
            if (GameRTSController.Instance != null)
            {
                GameRTSController.Instance.DeselectUnit(unitController);
            }
        }

        agent.enabled = false;
        obstacle.enabled = false;
        healthBar.SetVisible(false);
        unitAttackController.InterruptAttack();
        unitAttackController.CurrentTarget = null;
        unitAttackController.CurrentTargetHitController = null;

        if (currentHealth > 0)
        {
            currentHealth = 0;
        }

    }

    public void Revive()
    {
        gameObject.tag = "Player";
        animator.SetBool("Dead", false);
        isDead = false;

        currentHealth = maxHealth;

        agent.enabled = true;
    }
}