using UnityEngine;

/// <summary>Owns the shared backdrop and displays one Main Scene popup at a time.</summary>
[RequireComponent(typeof(CanvasGroup))]
public sealed class MainScenePopupLayer : MonoBehaviour
{
    [SerializeField] private CanvasGroup[] views = System.Array.Empty<CanvasGroup>();
    private CanvasGroup layer;
    private CanvasGroup current;

    private void Awake()
    {
        layer = GetComponent<CanvasGroup>();
        foreach (var view in views)
            SetVisible(view, false);
        SetVisible(layer, false);
    }

    public bool IsShowing(GameObject popup) => current != null && current.gameObject == popup;

    public void Show(GameObject popup)
    {
        var view = popup.GetComponent<CanvasGroup>();
        if (current != null && current != view)
            SetVisible(current, false);

        current = view;
        transform.SetAsLastSibling();
        SetVisible(current, true);
        SetVisible(layer, true);
    }

    public void BeginClose(GameObject popup)
    {
        if (IsShowing(popup))
            current.interactable = false;
    }

    public void Hide(GameObject popup)
    {
        if (!IsShowing(popup))
            return;

        SetVisible(current, false);
        current = null;
        SetVisible(layer, false);
    }

    private static void SetVisible(CanvasGroup group, bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
