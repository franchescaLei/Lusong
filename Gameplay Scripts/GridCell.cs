// GridCell.cs
using UnityEngine;
using UnityEngine.EventSystems;

public class GridCell : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public int gx, gy;
    public InventoryUI ui;

    float downTime;
    bool pressed;
    const float LongPressSeconds = 0.4f;

    public void Init(int x, int y, InventoryUI owner) { gx = x; gy = y; ui = owner; }

    void Update()
    {
        if (pressed && (Time.time - downTime) >= LongPressSeconds)
        {
            pressed = false;
            ui?.OnCellLongPressed(gx, gy); // <- long-press = start drag
        }
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.clickCount >= 2) ui?.OnCellDoubleTapped(gx, gy); // <- rotate in place
        else ui?.OnCellTapped(gx, gy);                         // <- tap to select / place
    }

    public void OnPointerDown(PointerEventData e) { pressed = true; downTime = Time.time; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }
    public void OnPointerExit(PointerEventData e) { pressed = false; }
}
