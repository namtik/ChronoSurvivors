using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 프리팹 안의 비활성 템플릿을 복제해 목록을 채우는 도구
public class UIPool<T> where T : Component
{
    private readonly T _template;
    private readonly List<T> _items = new List<T>();

    public UIPool(T template)
    {
        _template = template;
        _template.gameObject.SetActive(false);
    }

    public IReadOnlyList<T> Items => _items;

    // count개만 보이게 하고 그 목록을 돌려줌
    public IReadOnlyList<T> Show(int count)
    {
        while (_items.Count < count)
        {
            T item = Object.Instantiate(_template, _template.transform.parent);
            _items.Add(item);
        }
        for (int i = 0; i < _items.Count; i++) _items[i].gameObject.SetActive(i < count);
        return _items;
    }
}
