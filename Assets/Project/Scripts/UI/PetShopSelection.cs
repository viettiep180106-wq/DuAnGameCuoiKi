using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PetShopSelection : MonoBehaviour
{
    [Serializable]
    private sealed class PetTab
    {
        public Toggle toggle;
        public Sprite portrait;
        public string displayName;
        public Sprite skillIcon;
        public string skillName;
        [TextArea] public string skillDescription;
        public Sprite statIcon;
        public string statText;
        [Min(0)] public int gemPrice;
    }

    [SerializeField] private PetTab[] tabs;
    [SerializeField] private Image portrait;
    [SerializeField] private TMP_Text petName;
    [SerializeField] private Image skillIcon;
    [SerializeField] private TMP_Text skillName;
    [SerializeField] private TMP_Text skillDescription;
    [SerializeField] private Image statIcon;
    [SerializeField] private TMP_Text statText;
    [SerializeField] private TMP_Text priceLabel;

    private int selectedIndex = -1;

    private void OnEnable()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            if (tabs[i].toggle.isOn)
            {
                ShowDetails(i);
                return;
            }
        }
    }

    // Wired to the toggles in HomeScene. Both the old and new tabs can fire on a switch.
    public void OnPetSelected(int index)
    {
        if (index == selectedIndex || !tabs[index].toggle.isOn)
            return;

        ShowDetails(index);
        if (AudioManager.HasInstance)
            AudioManager.Instance.PlaySfx(AudioId.UI_Bar_Switch);
    }

    private void ShowDetails(int index)
    {
        selectedIndex = index;
        PetTab pet = tabs[index];
        portrait.sprite = pet.portrait;
        petName.text = pet.displayName;
        skillIcon.sprite = pet.skillIcon;
        skillName.text = pet.skillName;
        skillDescription.text = pet.skillDescription;
        statIcon.sprite = pet.statIcon;
        statText.text = pet.statText;
        priceLabel.SetText("Mua {0:0}", pet.gemPrice);
    }
}
