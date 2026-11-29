using UnityEngine;

/// <summary>
/// Điều khiển Popup Thất Bại trong MainScene:
/// hiển thị Wave đạt được và 2 nút Chơi Lại / Về Trang Chủ (qua PrepareScene).
/// </summary>
public class LosePopupUI : EndGamePopupBase
{
    public void ShowLose(int reachedWave, int totalWaves)
    {
        AutoResolveBaseReferences();

        if (titleText != null)
        {
            titleText.text = "THẤT BẠI";
        }

        if (subtitleText != null)
        {
            int clampedWave = Mathf.Clamp(reachedWave, 1, Mathf.Max(1, totalWaves));
            subtitleText.text = $"Dừng bước tại Wave {clampedWave} / {Mathf.Max(1, totalWaves)}";
        }

        if (replayButton != null)
        {
            replayButton.gameObject.SetActive(true);
        }

        OpenAnimated();
    }
}
