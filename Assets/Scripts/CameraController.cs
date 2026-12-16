using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [SerializeField] private float panningSpeed = 15f;
    [SerializeField] private float panAreaPercent = 0.03f;

    [SerializeField] private Tilemap tilemap;
    private Bounds mapBounds;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        tilemap = GameObject.Find("Tilemap").GetComponent<Tilemap>();

        Bounds local = tilemap.localBounds;
        mapBounds = new Bounds(tilemap.transform.TransformPoint(local.center), local.size);

        Cursor.lockState = CursorLockMode.Confined;
    }

    private void Update()
    {
        CameraPanning();
    }

    private void LateUpdate()
    {
        float halfH = Camera.main.orthographicSize;
        float halfW = halfH * Camera.main.aspect;

        Vector3 pos = Camera.main.transform.position;
        pos.x = ClampAxis(pos.x, mapBounds.min.x + halfW, mapBounds.max.x - halfW, mapBounds.center.x);
        pos.y = ClampAxis(pos.y, mapBounds.min.y + halfH, mapBounds.max.y - halfH, mapBounds.center.y);
        Camera.main.transform.position = pos;
    }

    private float ClampAxis(float value, float min, float max, float center)
    {
        return min > max ? center : Mathf.Clamp(value, min, max);
    }

    public void WarpCamera(Vector2 warpPos)
    {
        Camera.main.transform.position = warpPos;
    }

    private void CameraPanning()
    {
        Vector2 moveDirection = Vector2.zero;

        Vector2 cursorPosition = Mouse.current.position.ReadValue();

        if (Keyboard.current.rightArrowKey.isPressed) moveDirection.x += 1;
        if (Keyboard.current.leftArrowKey.isPressed) moveDirection.x -= 1;
        if (Keyboard.current.upArrowKey.isPressed) moveDirection.y += 1;
        if (Keyboard.current.downArrowKey.isPressed) moveDirection.y -= 1;

        if (Utils.IsMouseOnScreen())
        {
            int min = Mathf.Min(Screen.width, Screen.height);
            float panArea = min * panAreaPercent;

            if (cursorPosition.x > (Screen.width - panArea)) moveDirection.x += 1;
            if (cursorPosition.x < panArea) moveDirection.x -= 1;
            if (cursorPosition.y > (Screen.height - panArea)) moveDirection.y += 1;
            if (cursorPosition.y < panArea) moveDirection.y -= 1;
        }

        Camera.main.transform.position += (Vector3)(moveDirection.normalized * panningSpeed * Time.deltaTime);
    }
}