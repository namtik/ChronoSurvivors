using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 결과 화면 피해 기록의 한 줄
public class DamageRowView : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _value;
    [SerializeField] private Image _bar;

    public void Set(Sprite icon, string name, float value, float max)
    {
        _icon.sprite = icon;
        _icon.enabled = icon != null;
        _name.text = name;
        _value.text = value.ToString("N0");
        _bar.fillAmount = max > 0f ? value / max : 0f;
    }
}
