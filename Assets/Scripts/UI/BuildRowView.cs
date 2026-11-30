using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 빌드 목록의 강화 한 줄 (아이콘, 이름, 단계 칸)
public class BuildRowView : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private UIPips _pips;

    public void Set(UpgradeData u, int level)
    {
        UIStyle.Category(u, out _, out Color color);
        _icon.sprite = u.Icon;
        _name.text = Loc.Name(u);
        _pips.Set(level, level, u.MaxLevel, color);
    }
}
