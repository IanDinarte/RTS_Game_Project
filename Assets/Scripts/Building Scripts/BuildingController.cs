using UnityEngine;


public class BuildingController : MonoBehaviour
{
    [SerializeField] private int maxHealth;
    [SerializeField] private int currentHealth;

    [SerializeField] private BuildingType type;
    [SerializeField] private bool isCarriable;

    public BuildingType Type { get => type; }
    public bool IsCarriable { get => isCarriable; }

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    void Start()
    {

    }

    void Update()
    {

    }
}
