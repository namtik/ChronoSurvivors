using System.Collections.Generic;
using UnityEngine;

// 이번 판에서 얻은 강화 목록 (일시정지, 결과 화면 공용)
public class BuildListView : MonoBehaviour
{
    [SerializeField] private BuildRowView _rowTemplate;
    [SerializeField] private GameObject _empty;
    [SerializeField] private int _maxRows = 11;

    private UIPool<BuildRowView> _rows;

    private void Awake() => _rows = new UIPool<BuildRowView>(_rowTemplate);

    private void Update()
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        int count = upgrades != null ? Mathf.Min(upgrades.AcquiredUpgrades.Count, _maxRows) : 0;
        _empty.SetActive(count == 0);
        IReadOnlyList<BuildRowView> rows = _rows.Show(count);
        int i = 0;
        if (upgrades == null) return;
        foreach (KeyValuePair<UpgradeData, int> pair in upgrades.AcquiredUpgrades)
        {
            if (i >= count) break;
            rows[i++].Set(pair.Key, pair.Value);
        }
    }
}
