using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 채워지는 막대 (체력, 경험치, 게이지, 능력치)
public class UIBar : MonoBehaviour
{
    [SerializeField] private Image _fill;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private RectTransform _marker; // 능력 비용 위치 표시선 (없어도 됨)

    public void Set(float ratio, Color color, string text = null)
    {
        _fill.fillAmount = Mathf.Clamp01(ratio);
        _fill.color = color;
        if (_label != null)
        {
            _label.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (!string.IsNullOrEmpty(text)) _label.text = text;
        }
    }

    public void SetMarker(float ratio)
    {
        if (_marker == null) return;
        _marker.gameObject.SetActive(ratio >= 0f);
        if (ratio < 0f) return;
        _marker.anchorMin = _marker.anchorMax = new Vector2(Mathf.Clamp01(ratio), 0.5f);
    }
}
