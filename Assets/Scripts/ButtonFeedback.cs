using UnityEngine;
using UnityEngine.EventSystems;

// Hover / click sound and cursor for UI elements inside scroll lists (e.g. dropdown options).
// Same effect as the EventTrigger setup on the other buttons, but it only listens to pointer
// enter/exit/down/up, so scrolling and dragging still reach the scroll list.
public class ButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public CursorScript cursor;
    public SoundEffectsScript sounds;

    void Awake()
    {
        if (cursor == null) cursor = FindFirstObjectByType<CursorScript>();
        if (sounds == null) sounds = FindFirstObjectByType<SoundEffectsScript>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (cursor != null) cursor.OnButtonCursor();
        if (sounds != null) sounds.Hover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (cursor != null) cursor.DefaultCursor();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (cursor != null) cursor.ClickedButtonCursor();
        if (sounds != null) sounds.Click();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (cursor != null) cursor.OnButtonCursor();
    }
}
