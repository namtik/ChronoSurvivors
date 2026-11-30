using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 타이틀 화면
public class TitleView : MonoBehaviour
{
    [SerializeField] private Button _start;
    [SerializeField] private Button _meta;
    [SerializeField] private Button _settings;
    [SerializeField] private Button _quit;
    [SerializeField] private TMP_Text _shards;

    private void Awake()
    {
        _start.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.OpenSelect(); });
        _meta.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.OpenMeta(); });
        _settings.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.OpenSettings(); });
        _quit.onClick.AddListener(() => { UIStyle.Click(); GameManager.Instance.QuitGame(); });
    }

    private void Update() => _shards.text = Loc.F("meta.shards", MetaProgress.Shards);
}
