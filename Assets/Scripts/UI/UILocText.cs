using TMPro;
using UnityEngine;

// 고정 문구를 문자열 파일의 키로 채움 (프리팹에는 키만 저장)
[RequireComponent(typeof(TMP_Text))]
public class UILocText : MonoBehaviour
{
    [SerializeField] private string _key;

    public string Key { get => _key; set => _key = value; }

    private void OnEnable() => GetComponent<TMP_Text>().text = Loc.T(_key);
}
