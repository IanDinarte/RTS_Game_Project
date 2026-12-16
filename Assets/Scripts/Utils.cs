
using UnityEngine;
using UnityEngine.InputSystem;

public static class Utils
{

    public static Vector3 GetWorldMousePosition()
    {
        if (Mouse.current == null || Camera.main == null)
            return Vector3.zero;

        Vector3 mouseScreenPosition = Mouse.current.position.ReadValue();
        return Camera.main.ScreenToWorldPoint(mouseScreenPosition);
    }

    public static bool IsMouseOnScreen()
    {
        if (Mouse.current == null || Camera.main == null) return false;

        Vector3 mousePos = Mouse.current.position.ReadValue();
        if (mousePos.x < 0 || mousePos.x > Screen.width || mousePos.y < 0 || mousePos.y > Screen.height)
        {
            return false;
        }

        return true;
    }

    public static int MitigateDamage(int damage, int armor)
    {
        float mitigation;

        if (armor > 100)
        {
            int difference = armor - 100;

            mitigation = (float)((armor - difference) * 0.6f) / 100;

            mitigation += (float)(difference * 0.3f) / 100;
        }
        else
        {
            mitigation = (float)(armor * 0.6f) / 100;
        }

        if (mitigation > 0.9f)
        {
            mitigation = 0.9f;
        }

        return damage - (int)(damage * mitigation);
    }
}