using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 원형 메달 (어두운 원판, 색 테두리, 가운데 그림)
public class UIMedallion : MonoBehaviour
{
    [SerializeField] private Image _disc;
    [SerializeField] private Image _ring;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _letter; // 그림 대신 글자를 쓰는 경우 (없어도 됨)

    public void Set(Sprite icon, Color ring, string letter = null)
    {
        _disc.color = UIStyle.DiscFill;
        _ring.color = ring;
        _icon.sprite = icon;
        _icon.enabled = icon != null;
        if (_letter != null)
        {
            _letter.gameObject.SetActive(!string.IsNullOrEmpty(letter));
            _letter.text = letter;
        }
    }

    public void SetDim(bool dim) => _icon.color = dim ? new Color(0.45f, 0.45f, 0.5f, 1f) : Color.white;
}
