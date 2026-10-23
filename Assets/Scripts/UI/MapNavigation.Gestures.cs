using System.Collections.Generic;
using OnlineMaps;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class MapNavigation
{
    private CameraOrbit orbit;
    private bool pinching, mouseRotating;
    private Vector2 previousMouse;
    private Vector2 previousSpan, previousMidpoint;
    private readonly List<RaycastResult> hits = new();

    private void SetupView()
    {
        owner.mapCamera.rect = new Rect(0, 0, 1, 1);
        orbit = owner.firstPersonMap.GetComponent<CameraOrbit>();
        // This surface owns input; CameraOrbit still positions the camera in LateUpdate.
        if (orbit) orbit.maxRotationX = 55;
        SetupOverview();
    }
    public void OnEndDrag(PointerEventData data) => dragging = false;
    public void OnScroll(PointerEventData data)
    {
        // Desktop wheel input is read directly, independent of overview forwarding.
    }
    public void Zoom(float amount)
    {
        owner.firstPersonMap.view.zoom = Mathf.Clamp(owner.firstPersonMap.view.zoom + amount, 16, 20.9f);
    }
    public void Rotate(Vector2 delta)
    {
        if (!orbit) return;
        orbit.rotation += new Vector2(-delta.y, delta.x) * .2f;
        orbit.rotation.x = Mathf.Clamp(orbit.rotation.x, 0, orbit.maxRotationX);
    }
    private bool OnSurface(Vector2 position)
    {
        var pointer = new PointerEventData(EventSystem.current) { position = position };
        hits.Clear();
        EventSystem.current.RaycastAll(pointer, hits);
        return hits.Count > 0 && hits[0].gameObject == gameObject;
    }
    private void UpdateMouse()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null || owner.IsInXRView || owner.IsAuthoring)
        { mouseRotating = false; return; }
        Vector2 point = mouse.position.ReadValue();
        bool active = OnSurface(point);
        if (mouse.rightButton.isPressed && active)
        {
            if (mouseRotating) Rotate(point - previousMouse);
            previousMouse = point;
            mouseRotating = true;
        }
        else mouseRotating = false;
        if (active) Zoom(mouse.scroll.ReadValue().y / 120f * .25f);
    }
    private void UpdateGestures()
    {
        UpdateMouse();
        if (owner.IsInXRView || owner.IsAuthoring || InputManager.GetRawTouchCount() != 2)
        { pinching = false; return; }
        var first = InputManager.GetTouch(0).position;
        var second = InputManager.GetTouch(1).position;
        var span = second - first;
        var midpoint = (first + second) * .5f;
        if (!OnSurface(first) || !OnSurface(second)) { pinching = false; return; }
        if (pinching && previousSpan.magnitude > 1 && span.magnitude > 1)
        {
            Zoom(Mathf.Log(span.magnitude / previousSpan.magnitude, 2));
            if (orbit) orbit.rotation.y += Vector2.SignedAngle(previousSpan, span);
            Rotate(new Vector2(0, midpoint.y - previousMidpoint.y));
        }
        previousSpan = span;
        previousMidpoint = midpoint;
        pinching = true;
        dragging = false;
    }
}
