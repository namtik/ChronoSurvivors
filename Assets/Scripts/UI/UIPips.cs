using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 강화 단계를 칸으로 표시 (얻은 칸, 이번에 오를 칸, 남은 칸)
public class UIPips : MonoBehaviour
{
    [SerializeField] private Image _template;
    private readonly List<Image> _pips = new List<Image>();

    public void Set(int owned, int next, int max, Color color)
    {
        while (_pips.Count < max)
        {
            Image pip = Instantiate(_template, _template.transform.parent);
            pip.gameObject.SetActive(true);
            _pips.Add(pip);
        }
        for (int i = 0; i < _pips.Count; i++)
        {
            _pips[i].gameObject.SetActive(i < max);
            _pips[i].color = i < owned ? color : i < next ? Color.Lerp(color, Color.white, 0.55f) : new Color(0f, 0f, 0f, 0.22f);
        }
    }
}
