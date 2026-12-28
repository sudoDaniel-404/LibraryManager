using UnityEngine;
using UnityEngine.EventSystems;

// Makes a button shrink a little while it is pressed.
public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public void OnPointerDown(PointerEventData e) { transform.localScale = new Vector3(0.96f, 0.96f, 1f); }
    public void OnPointerUp(PointerEventData e) { transform.localScale = Vector3.one; }
    public void OnPointerExit(PointerEventData e) { transform.localScale = Vector3.one; }
    void OnDisable() { transform.localScale = Vector3.one; }
}
