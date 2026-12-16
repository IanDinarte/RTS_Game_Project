using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;


/**
 * Manter formação quando andarem em formação
 * 
 * depois de ter as mecanicas basicas:
 * -buildingController
 * -levelProgressionController (perks, levels, unlocks de magia, skill tree)
 * -gameJourneyController (eventos de jogo, quests, reputacao, etc)
 * -hud
*/
public class GameRTSController : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;
    public static GameRTSController Instance { get; private set; }

    private SelectionController selectionController;
    public SelectionController SelectionController { get => selectionController; }
    private OrderController orderController;
    public OrderController OrderController { get => orderController; }

    public UnitController MainUnit { get; private set; }
    public void RegisterMainUnit(UnitController unit) => MainUnit = unit;
    [SerializeField] public List<UnitWorkController> workerUnitList; //list of worker units (workcontroller?)
    [SerializeField] public List<DepositController> depositBuildings; //buildingController.IsDeposit

    [Header("NavMeshAgent Settings")]
    [SerializeField] private float AvoidancePredictionTime = 2;
    [SerializeField] private int PathfindingIterationsPerFrame = 100;

    //DEBUG:
    // 

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        selectionController = GetComponent<SelectionController>();
        orderController = GetComponent<OrderController>();

        NavMesh.avoidancePredictionTime = AvoidancePredictionTime;
        NavMesh.pathfindingIterationsPerFrame = PathfindingIterationsPerFrame;
    }

    private void Update()
    {
        if (Keyboard.current != null)
        {
            HotkeysManager();
            NumbersManager();
        }

        if (Mouse.current != null)
        {
            selectionController.LeftClickManager();
            orderController.RightClickManager();
        }
    }

    private void NumbersManager()
    {
        if (Keyboard.current.digit1Key.wasPressedThisFrame) Debug.Log("magia 1");
        if (Keyboard.current.digit2Key.wasPressedThisFrame) Debug.Log("magia 2");
        if (Keyboard.current.digit3Key.wasPressedThisFrame) Debug.Log("magia 3");
        if (Keyboard.current.digit4Key.wasPressedThisFrame) Debug.Log("magia 4");
        if (Keyboard.current.digit5Key.wasPressedThisFrame) Debug.Log("magia 5");
        if (Keyboard.current.digit6Key.wasPressedThisFrame) Debug.Log("magia 6");
        if (Keyboard.current.digit7Key.wasPressedThisFrame) Debug.Log("magia 7");
        if (Keyboard.current.digit8Key.wasPressedThisFrame) Debug.Log("magia 8");
        if (Keyboard.current.digit9Key.wasPressedThisFrame) Debug.Log("magia 9");
        if (Keyboard.current.digit0Key.wasPressedThisFrame) Debug.Log("magia 0");
    }

    private void HotkeysManager()
    {
        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            if (selectionController.SelectedUnitList.Count > 0)
            {
                foreach (UnitController unit in selectionController.SelectedUnitList)
                {
                    unit.InterruptAction();
                }
            }
        }

        if (Keyboard.current.deleteKey.wasPressedThisFrame || Keyboard.current.numpadPeriodKey.wasPressedThisFrame)
        {
            if (selectionController.SelectedUnitList.Count > 0)
            {
                UnitController unitToDestroy = selectionController.SelectedUnitList.First();
                if (unitToDestroy != null)
                {
                    UnitHitController hitController = unitToDestroy.GetComponent<UnitHitController>();
                    if (hitController != null)
                    {
                        hitController.Die();
                    }
                }
            }
        }

        //DEBUG KEY "q"
        if (Keyboard.current.qKey.wasPressedThisFrame)
        {
            Debug.Log("Debug key pressed.");
            if (selectionController.SelectedUnitList.Count > 0)
            {
                foreach (UnitController unit in selectionController.SelectedUnitList)
                {
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}