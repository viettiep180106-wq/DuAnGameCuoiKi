using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Tạo hiệu ứng nảy nhịp nhàng cho nút Xuất Phát tại HomeScene bằng DOTween.
/// </summary>
public class HomePlayButtonAnimator : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Idle Bounce Settings")]
    [SerializeField] private float peakScale = 1.07f;
    [SerializeField] private float reboundScale = 1.035f;
    [SerializeField] private float compressScale = 0.985f;
    [SerializeField] private float pauseBetweenCycles = 0.65f;

    [Header("Press Feedback")]
    [SerializeField] private float pressedScale = 0.93f;

    private Sequence _idleSequence;
    private Tween _pressTween;
    private bool _isPressed;

    private void OnEnable()
    {
        StartIdleBounce();
    }

    private void OnDisable()
    {
        _isPressed = false;
        KillAllTweens();
        transform.localScale = Vector3.one;
    }

    private void OnDestroy()
    {
        KillAllTweens();
    }

    public void StartIdleBounce()
    {
        KillAllTweens();
        transform.localScale = Vector3.one;

        _idleSequence = DOTween.Sequence()
            .Append(transform.DOScale(peakScale, 0.24f).SetEase(Ease.OutQuad))
            .Append(transform.DOScale(compressScale, 0.14f).SetEase(Ease.InQuad))
            .Append(transform.DOScale(reboundScale, 0.16f).SetEase(Ease.OutBack))
            .Append(transform.DOScale(1.0f, 0.18f).SetEase(Ease.InOutSine))
            .AppendInterval(pauseBetweenCycles)
            .SetLoops(-1)
            .SetUpdate(true);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _isPressed = true;
        _idleSequence?.Pause();
        _pressTween?.Kill();
        _pressTween = transform.DOScale(pressedScale, 0.08f).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_isPressed) return;
        _isPressed = false;
        ReleaseToBounce();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!_isPressed) return;
        _isPressed = false;
        ReleaseToBounce();
    }

    private void ReleaseToBounce()
    {
        _pressTween?.Kill();
        _pressTween = transform.DOScale(1.06f, 0.14f).SetEase(Ease.OutBack).SetUpdate(true).OnComplete(() =>
        {
            if (isActiveAndEnabled && !_isPressed)
            {
                StartIdleBounce();
            }
        });
    }

    private void KillAllTweens()
    {
        _idleSequence?.Kill();
        _idleSequence = null;
        _pressTween?.Kill();
        _pressTween = null;
    }
}
