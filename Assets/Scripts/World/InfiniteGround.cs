using System.Collections.Generic;
using UnityEngine;

// 카메라를 따라 재배치되는 무한 바닥
public class InfiniteGround : MonoBehaviour
{
    [SerializeField] private Sprite _chunkSprite;
    [SerializeField] private int _sortingOrder = -100;
    [SerializeField] private int _decorSortingOrder = -50;
    [Tooltip("바닥과 장식에 곱할 색. 밝은 Cainos 돌을 게임 분위기에 맞게 조금 어둡게")]
    [SerializeField] private Color _tint = new Color(0.78f, 0.78f, 0.88f);
    [Tooltip("장식끼리 떨어뜨릴 최소 간격 (청크 경계를 넘어서도 유지)")]
    [SerializeField] private float _decorGap = 1.5f;

    private const int PlaceAttempts = 30;
    private readonly List<Rect> _placed = new List<Rect>(); // 이번 청크에 놓인 장식 영역 (청크 중심 기준)

    private Transform[] _chunks;
    private Vector2Int[] _chunkCells;
    private List<SpriteRenderer>[] _decor;
    private float _chunkSize;
    private Vector2Int _currentCell = new Vector2Int(int.MinValue, int.MinValue);

    private void Awake()
    {
        if (_chunkSprite == null)
        {
            Debug.LogWarning("InfiniteGround: chunk sprite is not assigned.");
            enabled = false;
            return;
        }

        _chunkSize = _chunkSprite.bounds.size.x;
        _chunks = new Transform[9];
        _chunkCells = new Vector2Int[9];
        _decor = new List<SpriteRenderer>[9];
        for (int i = 0; i < _chunks.Length; i++)
        {
            var go = new GameObject($"Ground Chunk {i}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _chunkSprite;
            sr.sortingOrder = _sortingOrder;
            sr.color = _tint;
            _chunks[i] = go.transform;
            _chunkCells[i] = new Vector2Int(int.MinValue, int.MinValue);
            _decor[i] = new List<SpriteRenderer>();
        }
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 p = cam.transform.position;
        var cell = new Vector2Int(Mathf.FloorToInt(p.x / _chunkSize + 0.5f), Mathf.FloorToInt(p.y / _chunkSize + 0.5f));
        if (cell == _currentCell) return;
        _currentCell = cell;

        int i = 0;
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                var c = new Vector2Int(cell.x + x, cell.y + y);
                _chunks[i].position = new Vector3(c.x * _chunkSize, c.y * _chunkSize, 0f);
                if (_chunkCells[i] != c)
                {
                    _chunkCells[i] = c;
                    PlaceDecor(i, c);
                }
                i++;
            }
        }
    }

    private void PlaceDecor(int index, Vector2Int cell)
    {
        GameAssets assets = GameAssets.Instance;
        Sprite[] sprites = assets != null ? assets.GroundDecor : null;
        int count = sprites != null && sprites.Length > 0 ? assets.DecorPerChunk : 0;
        List<SpriteRenderer> list = _decor[index];

        var rng = new System.Random(cell.x * 73856093 ^ cell.y * 19349663);
        Vector3 origin = _chunks[index].position;
        _placed.Clear();

        int used = 0;
        for (int k = 0; k < count; k++)
        {
            Sprite sprite = sprites[rng.Next(sprites.Length)];
            bool flip = rng.NextDouble() < 0.5;
            Vector2 size = sprite.bounds.size;
            if (!TryFindSpot(rng, cell, size, out Vector2 offset)) continue;

            if (list.Count <= used)
            {
                var go = new GameObject("Decor");
                go.transform.SetParent(_chunks[index], false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = _decorSortingOrder;
                sr.color = _tint;
                list.Add(sr);
            }

            SpriteRenderer d = list[used++];
            d.enabled = true;
            d.sprite = sprite;
            d.flipX = flip;
            Vector2 pivotToCenter = sprite.bounds.center;
            if (flip) pivotToCenter.x = -pivotToCenter.x;
            d.transform.position = origin + (Vector3)(offset - pivotToCenter);
            _placed.Add(new Rect(offset - size / 2f, size));
        }
        for (int k = used; k < list.Count; k++) list[k].enabled = false;
    }

    // 청크 경계와 이미 놓인 장식에서 간격을 두는 위치 (청크 중심 기준)
    private bool TryFindSpot(System.Random rng, Vector2Int cell, Vector2 size, out Vector2 offset)
    {
        Vector2 half = new Vector2(_chunkSize, _chunkSize) / 2f - size / 2f - Vector2.one * (_decorGap / 2f);
        offset = Vector2.zero;
        if (half.x <= 0f || half.y <= 0f) return false;

        for (int attempt = 0; attempt < PlaceAttempts; attempt++)
        {
            offset = new Vector2((float)(rng.NextDouble() * 2.0 - 1.0) * half.x, (float)(rng.NextDouble() * 2.0 - 1.0) * half.y);
            var area = new Rect(offset - size / 2f - Vector2.one * _decorGap, size + Vector2.one * (_decorGap * 2f));
            if (cell == Vector2Int.zero && area.Overlaps(new Rect(-2.5f, -2.5f, 5f, 5f))) continue;

            bool clear = true;
            foreach (Rect other in _placed)
            {
                if (area.Overlaps(other)) { clear = false; break; }
            }
            if (clear) return true;
        }
        return false;
    }
}
