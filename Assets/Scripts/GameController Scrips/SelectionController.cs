using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class SelectionController : MonoBehaviour
{
    [SerializeField] private Transform selectionAreaTransform; //Selection Area Box
    [SerializeField] private List<UnitController> selectedUnitList; //list of currently selected units
    public IReadOnlyList<UnitController> SelectedUnitList => selectedUnitList;

    private Vector2 startCursorPosition;
    private Vector2 endCursorPosition;

    private bool isShiftHeld;
    private bool isCtrlHeld;

    private void Awake()
    {
        selectionAreaTransform = GameObject.Find("SelectionArea").transform;

        selectedUnitList = new List<UnitController>();
        selectionAreaTransform.gameObject.SetActive(false);
    }

    public void LeftClickManager()
    {
        isShiftHeld = Keyboard.current.shiftKey.isPressed;
        isCtrlHeld = Keyboard.current.ctrlKey.isPressed;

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

                GameObject front = Utils.GetFrontTarget(collider2DArray, "Player");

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

    public void DeselectUnit(UnitController unit)
    {
        if (unit != null && selectedUnitList.Contains(unit))
        {
            unit.SetSelectedVisible(false);
            selectedUnitList.Remove(unit);
        }
    }
}
