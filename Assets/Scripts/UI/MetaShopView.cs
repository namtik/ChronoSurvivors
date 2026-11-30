using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 영구 강화 화면: 크로노 조각으로 다음 판부터 적용되는 능력치를 올림 (언제든 전체 환불 가능)
public class MetaShopView : MonoBehaviour
{
    [SerializeField] private TMP_Text _shards;
    [SerializeField] private MetaCardView _cardTemplate;
    [SerializeField] private Button _refund;
    [SerializeField] private TMP_Text _refundLabel;
    [SerializeField] private Button _back;

    private UIPool<MetaCardView> _cards;

    private void Awake()
    {
        _cards = new UIPool<MetaCardView>(_cardTemplate);
        _refund.onClick.AddListener(() => { UIStyle.Click(); MetaProgress.RefundAll(); });
        _back.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.CloseMeta(); });
    }

    private void Update()
    {
        _shards.text = Loc.F("meta.shards", MetaProgress.Shards);
        MetaUpgradeDef[] defs = MetaProgress.Upgrades;
        IReadOnlyList<MetaCardView> cards = _cards.Show(defs.Length);
        for (int i = 0; i < defs.Length; i++) cards[i].Set(defs[i]);

        int spent = MetaProgress.SpentShards();
        _refund.interactable = spent > 0;
        _refundLabel.text = Loc.F("meta.refund", spent);
    }
}
