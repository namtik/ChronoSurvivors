using UnityEngine;
using UnityEngine.UI;

// 일시정지 화면 (메뉴 + 현재 빌드)
public class PauseView : MonoBehaviour
{
    [SerializeField] private Button _resume;
    [SerializeField] private Button _settings;
    [SerializeField] private Button _restart;
    [SerializeField] private Button _menu;
    [SerializeField] private Button _quit;

    private void Awake()
    {
        _resume.onClick.AddListener(() => { UIStyle.Click(); GameManager.Instance.ChangeState(GameState.Playing); });
        _settings.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.OpenSettings(); });
        _restart.onClick.AddListener(() => { UIStyle.Click(); GameManager.Instance.StartGame(); });
        _menu.onClick.AddListener(() => { UIStyle.Click(); UIRoot.Instance.ReturnToTitle(); });
        _quit.onClick.AddListener(() => { UIStyle.Click(); GameManager.Instance.QuitGame(); });
    }
}
