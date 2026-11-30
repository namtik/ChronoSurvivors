using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 이름, 막대, 값이 한 줄인 능력치 행
public class UIStatRow : MonoBehaviour
{
    [SerializeField] private TMP_Text _label;
    [SerializeField] private UIBar _bar;
    [SerializeField] private TMP_Text _value;

    public void Set(string label, float ratio, string value, Color color)
    {
        _label.text = label;
        _bar.Set(ratio, color);
        _value.text = value;
    }
}
