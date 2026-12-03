using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Điều khiển Popup Thất Bại trong MainScene:
/// hiển thị Wave đạt được và 2 nút Chơi Lại / Về Trang Chủ (qua PrepareScene).
/// </summary>
public class LosePopupUI : EndGamePopupBase
{
    [SerializeField] private RectTransform waveProgressRoot;
    [SerializeField] private TMP_Text waveProgressText;
    [SerializeField] private Sprite waveUnreachedSprite;
    [SerializeField] private Sprite waveCompletedSprite;
    [SerializeField] private Sprite waveReachedSprite;

    private readonly List<Image> waveCells = new();

    public void ShowLose(int reachedWave, int totalWaves)
    {
        AutoResolveBaseReferences();
        int waveCount = Mathf.Max(1, totalWaves);
        int clampedWave = Mathf.Clamp(reachedWave, 1, waveCount);

        if (titleText != null)
        {
            titleText.text = "THẤT BẠI";
        }

        if (subtitleText != null)
        {
            subtitleText.text = $"Dừng bước tại Wave {clampedWave} / {waveCount}";
        }

        if (replayButton != null)
        {
            replayButton.gameObject.SetActive(true);
        }

        UpdateWaveProgress(clampedWave, waveCount);
        OpenAnimated();
    }

    private void UpdateWaveProgress(int reachedWave, int totalWaves)
    {
        if (waveProgressText != null)
            waveProgressText.SetText("Wave {0}", reachedWave);
        if (waveProgressRoot == null)
            return;

        while (waveCells.Count < totalWaves)
        {
            var cell = new GameObject("Wave Cell", typeof(RectTransform), typeof(Image));
            cell.transform.SetParent(waveProgressRoot, false);
            var image = cell.GetComponent<Image>();
            image.raycastTarget = false;
            waveCells.Add(image);
        }

        for (int i = 0; i < waveCells.Count; i++)
        {
            var cell = waveCells[i];
            cell.gameObject.SetActive(i < totalWaves);
            cell.sprite = i < reachedWave - 1 ? waveCompletedSprite :
                i == reachedWave - 1 ? waveReachedSprite : waveUnreachedSprite;
        }
    }
}
