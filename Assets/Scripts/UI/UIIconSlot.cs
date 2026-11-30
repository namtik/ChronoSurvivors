using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 아이콘 한 칸과 오른쪽 아래 레벨 숫자
public class UIIconSlot : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _level;

    public void Set(Sprite icon, string level)
    {
        _icon.sprite = icon;
        _icon.enabled = icon != null;
        _level.gameObject.SetActive(!string.IsNullOrEmpty(level));
        _level.text = level;
    }
}
