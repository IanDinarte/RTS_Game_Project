using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class OrderController : MonoBehaviour
{
    private GameRTSController rtsController;

    [SerializeField] private int unitsPerRow; //Max units per row on formation (army)
    [SerializeField] private float spacing; //gap between units in formation

    private void Awake()
    {
        unitsPerRow = 3;
        spacing = 0.5f;
    }

    private void Start()
    {
        rtsController = GameRTSController.Instance;
    }

    public void RightClickManager()
    {
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            Vector2 targetLocation = Utils.GetWorldMousePosition();

            Collider2D[] collider2DArray = Physics2D.OverlapPointAll(targetLocation);

            GameObject target = Utils.GetFrontTarget(collider2DArray, "Enemy");

            if (rtsController.SelectionController.SelectedUnitList.Count > 0)
            {
                // List<Vector2> targetPositionList = GetPositionListRectangle(target, selectedUnitList.Count, unitPerRow);
                List<Vector2> targetPositionList = GetOrientedFormationPositions(targetLocation);
                int targetPositionListIndex = 0;

                foreach (UnitController unit in rtsController.SelectionController.SelectedUnitList)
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
        int totalUnits = rtsController.SelectionController.SelectedUnitList.Count();

        if (totalUnits == 0) return positionList;

        Vector2 groupCenter = Vector2.zero;
        foreach (UnitController unit in rtsController.SelectionController.SelectedUnitList)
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
}
