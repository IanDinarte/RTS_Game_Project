using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;


/**
 * Manter formação quando andarem em formação
 * 
 * depois de ter as mecanicas basicas:
 * -recursos
 * -buildingController
 * -levelProgressionController (perks, levels, unlocks de magia, skill tree)
 * -gameJourneyController (eventos de jogo, quests, reputacao, etc)
 * -hud
*/
public class GameRTSController : MonoBehaviour
{
    public static GameRTSController Instance { get; private set; }

    public UnitController MainUnit { get; private set; }
    public void RegisterMainUnit(UnitController unit) => MainUnit = unit;

    private Vector2 startCursorPosition;
    private Vector2 endCursorPosition;

    [SerializeField] private Transform selectionAreaTransform; //Selection Area Box
    [SerializeField] private int unitsPerRow; //Max units per row on formation (army)
    [SerializeField] public List<UnitController> selectedUnitList; //list of currently selected units
    [SerializeField] private float spacing; //gap between units in formation
    [SerializeField] public List<UnitController> workerUnitList; //list of worker units (workcontroller?)
    [SerializeField] private List<GameObject> depositPoints; //buildingController.IsDeposit

    //keys
    private bool isShiftHeld;
    private bool isCtrlHeld;

    //DEBUG:
    public Vector3 jump;
    public bool isDisplacing;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        unitsPerRow = 3;
        spacing = 0.5f;
        selectedUnitList = new List<UnitController>();
        selectionAreaTransform.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }
        else
        {
            HotkeysManager();
            NumbersManager();
        }

        if (Mouse.current == null)
        {
            return;
        }
        else
        {
            LeftClickManager();
            RightClickManager();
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
        isShiftHeld = Keyboard.current.shiftKey.isPressed;
        isCtrlHeld = Keyboard.current.ctrlKey.isPressed;

        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            if (selectedUnitList.Count > 0)
            {
                foreach (UnitController unit in selectedUnitList)
                {
                    // unit.SetAttackTarget(null);
                    unit.InterruptAction();
                }
            }
        }

        if (Keyboard.current.deleteKey.wasPressedThisFrame || Keyboard.current.numpadPeriodKey.wasPressedThisFrame)
        {
            if (selectedUnitList.Count > 0)
            {
                UnitController unitToDestroy = selectedUnitList.First();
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
            if (selectedUnitList.Count > 0 && !isDisplacing)
            {
                // isDisplacing = true;
                foreach (UnitController unit in selectedUnitList)
                {
                    // unit.agent.Move(jump);
                    // DisplaceAgent(unit.agent, jump);
                }
            }
        }
    }

    private void LeftClickManager()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            selectionAreaTransform.gameObject.SetActive(true);
            startCursorPosition = Utils.GetWorldMousePosition();

            selectionAreaTransform.position = startCursorPosition;
        }

        if (Mouse.current.leftButton.isPressed)
        {
            Vector3 currentMousePos = Utils.GetWorldMousePosition();

            Vector3 lowerLeft = new Vector3(
                Mathf.Min(startCursorPosition.x, currentMousePos.x),
                Mathf.Min(startCursorPosition.y, currentMousePos.y)
            );

            Vector3 upperRight = new Vector3(
                Mathf.Max(startCursorPosition.x, currentMousePos.x),
                Mathf.Max(startCursorPosition.y, currentMousePos.y)
            );

            selectionAreaTransform.position = lowerLeft;
            selectionAreaTransform.localScale = (upperRight - lowerLeft) * 100;
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            if (!isShiftHeld && !isCtrlHeld)
            {
                foreach (UnitController unitController in selectedUnitList)
                {
                    unitController.SetSelectedVisible(false);
                }
                selectedUnitList.Clear();
            }

            selectionAreaTransform.gameObject.SetActive(false);
            endCursorPosition = Utils.GetWorldMousePosition();

            float dragDistance = Vector2.Distance(startCursorPosition, endCursorPosition);

            if (dragDistance < 0.15f)
            {
                Collider2D[] collider2DArray = Physics2D.OverlapPointAll(endCursorPosition);

                GameObject front = GetFrontTarget(collider2DArray, "Player");
                
                if (front != null && front.TryGetComponent(out UnitController targetUnit))
                {
                    targetUnit.SetSelectedVisible(true);
                    selectedUnitList.Add(targetUnit);
                }
            }
            else
            {
                Collider2D[] collider2DArray = Physics2D.OverlapAreaAll(startCursorPosition, endCursorPosition);

                foreach (Collider2D collider2D in collider2DArray)
                {
                    UnitController unitController = collider2D.GetComponent<UnitController>();
                    if (unitController != null && collider2D.gameObject.CompareTag("Player"))
                    {
                        if (!selectedUnitList.Contains(unitController))
                        {
                            unitController.SetSelectedVisible(true);
                            selectedUnitList.Add(unitController);
                        }
                    }
                }
            }
        }
    }

    private void RightClickManager()
    {
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            Vector2 targetLocation = Utils.GetWorldMousePosition();

            Collider2D[] collider2DArray = Physics2D.OverlapPointAll(targetLocation);

            GameObject target = GetFrontTarget(collider2DArray, "Enemy");

            if (selectedUnitList.Count > 0)
            {
                // List<Vector2> targetPositionList = GetPositionListRectangle(target, selectedUnitList.Count, unitPerRow);
                List<Vector2> targetPositionList = GetOrientedFormationPositions(targetLocation);
                int targetPositionListIndex = 0;

                foreach (UnitController unit in selectedUnitList)
                {
                    if (target != null)
                    {
                        if (target.TryGetComponent(out UnitController targetUnit)) // ataca
                        {
                            unit.SetAttackTarget(targetUnit);
                            continue;
                        }
                        else if (target.TryGetComponent(out ResourceController targetResource))// coleta
                        {
                            if (unit.Type == UnitType.WORKER && targetResource.HasResources())
                            {
                                Debug.Log("going to gather");
                                unit.OrderGather(targetResource);
                                continue;
                            }
                        }
                    }

                    unit.OrderMove(targetPositionList[targetPositionListIndex]);

                    targetPositionListIndex++;
                }
            }
        }
    }

    private GameObject GetFrontTarget(Collider2D[] collider2DArray, string targetTag)
    {
        GameObject frontTarget = null;
        float lowestY = float.MaxValue;

        foreach (Collider2D collider2D in collider2DArray)
        {
            GameObject target = collider2D.gameObject;

            if (target.CompareTag("Scenery") || target.CompareTag("Untagged")) continue;

            if (target.CompareTag("Resource") && selectedUnitList.Any(u => u.Type == UnitType.WORKER))
            {
                if (target.GetComponent<ResourceController>() != null)
                {
                    if (target.transform.position.y < lowestY)
                    {
                        lowestY = target.transform.position.y;
                        frontTarget = target;
                    }
                }
            }
            else
            {
                if (target.GetComponent<UnitController>() != null && target.CompareTag(targetTag))
                {
                    if (target.transform.position.y < lowestY)
                    {
                        lowestY = target.transform.position.y;
                        frontTarget = target;
                    }
                }
            }

            // UnitController unitController = collider2D.GetComponent<UnitController>();

            // if (unitController != null && collider2D.gameObject.CompareTag(targetTag))
            // {
            //     if (unitController.transform.position.y < lowestY)
            //     {
            //         lowestY = unitController.transform.position.y;
            //         frontTarget = unitController;
            //     }
            // }
        }
        return frontTarget;
    }

    private List<Vector2> GetPositionListRectangle(Vector2 targetPosition, int unitCount, int unitPerRow)
    {
        List<Vector2> positionList = new List<Vector2>();
        int rowCount = DefineRowCount(unitCount, unitPerRow);

        float totalHeight = (rowCount - 1) * spacing;

        for (int i = 0; i < rowCount; i++)
        {
            int unitsInThisRow = Mathf.Min(unitPerRow, unitCount - (i * unitPerRow));
            float rowWidth = (unitsInThisRow - 1) * spacing;

            for (int j = 0; j < unitsInThisRow; j++)
            {
                float xOffset = (spacing * j) - (rowWidth / 2f);
                float yOffset = (spacing * i) - (totalHeight / 2f);

                positionList.Add(targetPosition + new Vector2(xOffset, yOffset));
            }
        }

        return positionList;
    }

    private List<Vector2> GetOrientedFormationPositions(Vector2 targetPosition)
    {
        List<Vector2> positionList = new List<Vector2>();
        int totalUnits = selectedUnitList.Count();

        if (totalUnits == 0) return positionList;

        Vector2 groupCenter = Vector2.zero;
        foreach (UnitController unit in selectedUnitList)
        {
            groupCenter += (Vector2)unit.transform.position;
        }
        groupCenter /= totalUnits;

        Vector2 direction = targetPosition - groupCenter;
        Vector2 forward = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
        Vector2 right = new Vector2(forward.y, -forward.x);

        int totalRows = DefineRowCount(totalUnits, unitsPerRow);

        for (int i = 0; i < totalUnits; i++)
        {
            int row = i / unitsPerRow;
            int col = i % unitsPerRow;

            int unitsInCurrentRow = Mathf.Min(unitsPerRow, totalUnits - (row * unitsPerRow));

            float rowOffset = (row - (totalRows - 1) * 0.5f) * spacing;
            float colOffset = (col - (unitsInCurrentRow - 1) * 0.5f) * spacing;

            Vector2 finalPos = targetPosition + (right * colOffset) - (forward * rowOffset);
            positionList.Add(finalPos);
        }

        return positionList;
    }

    private int DefineRowCount(int unitCount, int unitPerRow)
    {
        int rowCount = (int)Math.Ceiling((double)unitCount / unitPerRow);

        return rowCount;
    }

    public void DeselectUnit(UnitController unit)
    {
        if (unit != null && selectedUnitList.Contains(unit))
        {
            unit.SetSelectedVisible(false);
            selectedUnitList.Remove(unit);
        }
    }
}
