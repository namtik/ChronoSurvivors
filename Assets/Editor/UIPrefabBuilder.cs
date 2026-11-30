using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// uGUI 화면 프리팹, TMP 한글 폰트, UI 스프라이트를 만들어 Resources/UI/UIRoot.prefab으로 묶음
public static class UIPrefabBuilder
{
    private const string FontDir = "Assets/Fonts/TMP";
    private const string SpriteDir = "Assets/Art/UI/Generated";
    private const string ScreenDir = "Assets/Prefabs/UI";
    private const string RootPath = "Assets/Resources/UI/UIRoot.prefab";

    private static TMP_FontAsset _small, _body, _title;
    private static Material _smallShadow, _bodyShadow, _titleShadow;
    private static Sprite _white, _disc, _ring, _glow, _vignette, _panel, _card, _cardHover, _button, _buttonHover, _buttonPressed, _crosshair;

    [MenuItem("Chrono/Build UI Prefabs")]
    public static void Build()
    {
        Directory.CreateDirectory(FontDir);
        Directory.CreateDirectory(SpriteDir);
        Directory.CreateDirectory(ScreenDir);
        Directory.CreateDirectory("Assets/Resources/UI");

        BuildFonts();
        BuildSprites();

        GameObject root = new GameObject("UIRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UIRoot));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        var ui = root.GetComponent<UIRoot>();
        Wire(ui, "_hud", Nest(BuildHud(), root));
        Wire(ui, "_levelUp", Nest(BuildLevelUp(), root));
        Wire(ui, "_pause", Nest(BuildPause(), root));
        Wire(ui, "_results", Nest(BuildResults(), root));
        Wire(ui, "_settings", Nest(BuildSettings(), root));
        Wire(ui, "_title", Nest(BuildTitle(), root));
        Wire(ui, "_select", Nest(BuildSelect(), root));
        Wire(ui, "_meta", Nest(BuildMeta(), root));

        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        es.transform.SetParent(root.transform, false);
        es.GetComponent<EventSystem>().sendNavigationEvents = false;

        PrefabUtility.SaveAsPrefabAsset(root, RootPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[UIPrefabBuilder] done");
    }

    public static void BuildCI()
    {
        Build();
        EditorApplication.Exit(0);
    }

    // ---------- 폰트와 스프라이트 ----------

    private static void BuildFonts()
    {
        string chars = File.ReadAllText("Assets/Resources/Localization/strings.txt") + "0123456789:%+-.,/()<>[]!?ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ";
        _body = Font("Galmuri11", chars);
        _small = Font("Galmuri9", chars);
        _title = Font("Galmuri14", chars);
        foreach (TMP_FontAsset f in new[] { _small, _title })
        {
            f.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { _body };
            EditorUtility.SetDirty(f);
        }
        _bodyShadow = Shadow(_body);
        _smallShadow = Shadow(_small);
        _titleShadow = Shadow(_title);
    }

    private static TMP_FontAsset Font(string name, string chars)
    {
        string path = $"{FontDir}/{name} SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;

        var source = AssetDatabase.LoadAssetAtPath<Font>($"Assets/Fonts/{name}.ttf");
        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(source, 36, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        fa.name = $"{name} SDF";
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = $"{name} Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = $"{name} Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.TryAddCharacters(chars);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    private static Material Shadow(TMP_FontAsset fa)
    {
        string path = $"{FontDir}/{fa.name} Shadow.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(fa.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.CopyPropertiesFromMaterial(fa.material);
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.75f));
        mat.SetFloat("_UnderlayOffsetX", 0.7f);
        mat.SetFloat("_UnderlayOffsetY", -0.7f);
        mat.SetFloat("_UnderlayDilate", 0.2f);
        mat.SetFloat("_UnderlaySoftness", 0f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void BuildSprites()
    {
        _white = Generated("White", 4, d => 1f, true);
        _disc = Generated("Disc", 64, d => d <= 0.94f ? 1f : 0f, false);
        _ring = Generated("Ring", 64, d => d > 0.82f && d <= 0.97f ? 1f : 0f, false);
        _glow = Generated("Glow", 128, d => Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f), true);
        _vignette = Generated("Vignette", 128, d => Mathf.Pow(Mathf.SmoothStep(0f, 1f, (d - 0.62f) / 0.6f), 1.6f), true);

        GameAssets a = Resources.Load<GameAssets>("GameAssets");
        _panel = Sliced(a.PanelTexture, a.PanelBorder);
        _card = Sliced(a.CardTexture, a.CardBorder);
        _cardHover = Sliced(a.CardHoverTexture, a.CardBorder);
        _button = Sliced(a.ButtonTexture, a.ButtonBorder);
        _buttonHover = Sliced(a.ButtonHoverTexture, a.ButtonBorder);
        _buttonPressed = Sliced(a.ButtonPressedTexture, a.ButtonBorder);
        _crosshair = Sliced(a.CrosshairTexture, 0);
    }

    private static Sprite Generated(string name, int size, System.Func<float, float> alpha, bool smooth)
    {
        string path = $"{SpriteDir}/{name}.png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half)) / half;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(d)));
            }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite Sliced(Texture2D tex, int border)
    {
        string path = AssetDatabase.GetAssetPath(tex);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100;
        imp.spriteBorder = new Vector4(border, border, border, border);
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(settings);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- 배치 도구 ----------

    private static GameObject Go(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    // 부모의 왼쪽 위 기준 좌표 (IMGUI 좌표를 그대로 옮김)
    private static RectTransform TL(GameObject go, float x, float y, float w, float h)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    private static RectTransform Anchor(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform Stretch(GameObject go, float inset = 0f)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    private static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = false, bool raycast = false)
    {
        var img = Go(name, parent).AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = raycast;
        return img;
    }

    private static Image ImgTL(Transform p, string name, Sprite s, Color c, float x, float y, float w, float h, bool sliced = false)
    {
        Image img = Img(p, name, s, c, sliced);
        TL(img.gameObject, x, y, w, h);
        return img;
    }

    private static Image Fill(Transform p, string name, Color c, float x, float y, float w, float h) => ImgTL(p, name, _white, c, x, y, w, h);

    private static TMP_FontAsset FontFor(int size, bool title) => title ? _title : size <= 20 ? _small : _body;

    private static TextMeshProUGUI Txt(Transform parent, string name, string key, int size, Color color, TextAlignmentOptions align,
        bool title = false, bool shadow = false, bool wrap = false)
    {
        var t = Go(name, parent).AddComponent<TextMeshProUGUI>();
        t.font = FontFor(size, title);
        if (shadow) t.fontSharedMaterial = title ? _titleShadow : size <= 20 ? _smallShadow : _bodyShadow;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = true;
        t.raycastTarget = false;
        t.margin = Vector4.zero;
        if (!string.IsNullOrEmpty(key))
        {
            t.gameObject.AddComponent<UILocText>().Key = key;
            t.text = Loc.T(key);
        }
        return t;
    }

    private static TextMeshProUGUI TxtTL(Transform p, string name, string key, int size, Color c, TextAlignmentOptions align,
        float x, float y, float w, float h, bool title = false, bool shadow = false, bool wrap = false)
    {
        TextMeshProUGUI t = Txt(p, name, key, size, c, align, title, shadow, wrap);
        TL(t.gameObject, x, y, w, h);
        return t;
    }

    private static Button Btn(Transform parent, string name, string key, float x, float y, float w, float h, bool small = false)
    {
        Image img = ImgTL(parent, name, _button, Color.white, x, y, w, h, true);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.SpriteSwap;
        b.targetGraphic = img;
        b.spriteState = new SpriteState { highlightedSprite = _buttonHover, pressedSprite = _buttonPressed, selectedSprite = _button, disabledSprite = _buttonPressed };
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        TextMeshProUGUI label = Txt(img.transform, "Label", key, small ? 24 : 30, UIStyle.PanelText, TextAlignmentOptions.Center, !small);
        Stretch(label.gameObject);
        return b;
    }

    private static void Dim(Transform p, float a)
    {
        Image d = Img(p, "Dim", _white, new Color(0f, 0f, 0f, a), false, true);
        Stretch(d.gameObject);
    }

    private static Transform Frame(Transform p)
    {
        GameObject f = Go("Frame", p);
        Anchor(f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
        return f.transform;
    }

    private static GameObject Screen(string name)
    {
        GameObject s = new GameObject(name, typeof(RectTransform));
        Stretch(s);
        return s;
    }

    private static UIBar Bar(Transform p, string name, float x, float y, float w, float h, bool label, float bgAlpha = 0.6f, bool marker = false)
    {
        GameObject go = Go(name, p);
        TL(go, x, y, w, h);
        Image bg = Img(go.transform, "Back", _white, new Color(0f, 0f, 0f, bgAlpha));
        Stretch(bg.gameObject);
        Image fill = Img(go.transform, "Fill", _white, Color.white);
        Stretch(fill.gameObject);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        var bar = go.AddComponent<UIBar>();
        Wire(bar, "_fill", fill);
        if (marker)
        {
            Image m = Img(go.transform, "Cost", _white, new Color(1f, 1f, 1f, 0.5f));
            Anchor(m.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, h));
            Wire(bar, "_marker", m.rectTransform);
        }
        if (label)
        {
            TextMeshProUGUI t = Txt(go.transform, "Label", null, 24, Color.white, TextAlignmentOptions.Center, false, true);
            Stretch(t.gameObject);
            Wire(bar, "_label", t);
        }
        return bar;
    }

    private static UIPips Pips(Transform p, float x, float y, float w, float h)
    {
        GameObject go = Go("Pips", p);
        TL(go, x, y, w, h);
        var layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 6;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        Image pip = Img(go.transform, "Pip", _white, Color.white);
        var pips = go.AddComponent<UIPips>();
        Wire(pips, "_template", pip);
        pip.gameObject.SetActive(false);
        return pips;
    }

    private static UIMedallion Medal(Transform p, string name, float x, float y, float size, float inset, bool letter = false)
    {
        GameObject go = Go(name, p);
        TL(go, x, y, size, size);
        Image disc = Img(go.transform, "Disc", _disc, UIStyle.DiscFill); Stretch(disc.gameObject);
        Image ring = Img(go.transform, "Ring", _ring, Color.white); Stretch(ring.gameObject);
        Image icon = Img(go.transform, "Icon", null, Color.white); Stretch(icon.gameObject, inset);
        icon.preserveAspect = true;
        var m = go.AddComponent<UIMedallion>();
        Wire(m, "_disc", disc); Wire(m, "_ring", ring); Wire(m, "_icon", icon);
        if (letter)
        {
            TextMeshProUGUI t = Txt(go.transform, "Letter", null, 45, Color.white, TextAlignmentOptions.Center, true);
            Stretch(t.gameObject);
            Wire(m, "_letter", t);
        }
        return m;
    }

    private static UIStatRow StatRow(Transform p, string name, float x, float y, float w, float h)
    {
        GameObject go = Go(name, p);
        TL(go, x, y, w, h);
        var row = go.AddComponent<UIStatRow>();
        Wire(row, "_label", TxtTL(go.transform, "Label", null, 24, UIStyle.SubText, TextAlignmentOptions.Left, 0, 0, 124, h));
        Wire(row, "_bar", Bar(go.transform, "Bar", 124, 9, w - 190, h - 18, false, 0.25f));
        Wire(row, "_value", TxtTL(go.transform, "Value", null, 24, UIStyle.SubText, TextAlignmentOptions.Right, w - 60, 0, 60, h));
        return row;
    }

    private static UIIconSlot IconSlot(Transform p)
    {
        GameObject go = Go("Slot", p);
        TL(go, 0, 0, 40, 40);
        Image bg = Img(go.transform, "Back", _white, new Color(0f, 0f, 0f, 0.45f)); Stretch(bg.gameObject);
        Image icon = ImgTL(go.transform, "Icon", null, Color.white, 4, 4, 32, 32);
        icon.preserveAspect = true;
        TextMeshProUGUI lv = TxtTL(go.transform, "Level", null, 24, Color.white, TextAlignmentOptions.Right, 0, 16, 38, 24, false, true);
        var slot = go.AddComponent<UIIconSlot>();
        Wire(slot, "_icon", icon); Wire(slot, "_level", lv);
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = le.preferredHeight = 40;
        return slot;
    }

    private static GameObject List(Transform p, string name, float x, float y, float w, float h, bool vertical, float spacing, TextAnchor align)
    {
        GameObject go = Go(name, p);
        TL(go, x, y, w, h);
        HorizontalOrVerticalLayoutGroup g = vertical ? go.AddComponent<VerticalLayoutGroup>() : (HorizontalOrVerticalLayoutGroup)go.AddComponent<HorizontalLayoutGroup>();
        g.spacing = spacing;
        g.childAlignment = align;
        g.childControlWidth = g.childControlHeight = false;
        g.childForceExpandWidth = g.childForceExpandHeight = false;
        return go;
    }

    private static T Save<T>(GameObject go, string file) where T : Component
    {
        string path = $"{ScreenDir}/{file}.prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<T>();
    }

    private static Component Nest(Component prefab, GameObject root)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, root.transform);
        Stretch(go);
        go.SetActive(false);
        return go.GetComponent(prefab.GetType());
    }

    private static void Wire(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null) { Debug.LogError($"[UIPrefabBuilder] {target.GetType().Name}.{field} not found"); return; }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WireInt(Object target, string field, int value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static readonly TextAlignmentOptions C = TextAlignmentOptions.Center, L = TextAlignmentOptions.Left, R = TextAlignmentOptions.Right;
    private static readonly Color Black28 = new Color(0f, 0f, 0f, 0.28f);

    // ---------- 화면 ----------

    private static Component BuildTitle()
    {
        GameObject s = Screen("TitleScreen");
        Dim(s.transform, 0.55f);
        Transform f = Frame(s.transform);
        var v = s.AddComponent<TitleView>();
        TxtTL(f, "Title", "title.name", 75, new Color(0.55f, 0.85f, 1f), C, 0, 270, 1920, 110, true, true);
        Wire(v, "_start", Btn(f, "Start", "title.start", 740, 440, 440, 80));
        Wire(v, "_meta", Btn(f, "Meta", "title.meta", 740, 534, 440, 80));
        Wire(v, "_settings", Btn(f, "Settings", "title.settings", 740, 628, 440, 80));
        Wire(v, "_quit", Btn(f, "Quit", "title.quit", 740, 722, 440, 80));
        TextMeshProUGUI shards = Txt(s.transform, "Shards", null, 30, UIStyle.Gold, R, true, true);
        Anchor(shards.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40, -36), new Vector2(480, 44));
        Wire(v, "_shards", shards);
        TxtTL(f, "Controls", "title.controls", 24, Color.white, C, 0, 900, 1920, 32, false, true);
        TxtTL(f, "PressEnter", "title.press_enter", 24, Color.white, C, 0, 938, 1920, 32, false, true);
        return Save<TitleView>(s, "TitleScreen");
    }

    private static Component BuildSelect()
    {
        GameObject s = Screen("CharacterSelectScreen");
        Dim(s.transform, 0.66f);
        Transform f = Frame(s.transform);
        var v = s.AddComponent<CharacterSelectView>();
        TxtTL(f, "Title", "select.title", 45, Color.white, C, 0, 56, 1920, 60, true, true);
        TxtTL(f, "Hint", "select.hint", 24, Color.white, C, 0, 116, 1920, 32, false, true);

        GameObject roster = List(f, "Roster", 180, 196, 480, 552, true, 16, TextAnchor.UpperLeft);
        Wire(v, "_slotTemplate", RosterSlot(roster.transform));

        Image glow = ImgTL(f, "Glow", _glow, Color.white, 720, 396, 480, 480);
        Image baseGlow = ImgTL(f, "BaseGlow", _glow, Color.white, 770, 716, 380, 80);
        Image baseRing = ImgTL(f, "BaseRing", _ring, Color.white, 810, 730, 300, 52);
        Image character = ImgTL(f, "Character", null, Color.white, 770, 376, 380, 380);
        character.preserveAspect = true;
        Wire(v, "_glow", glow); Wire(v, "_baseGlow", baseGlow); Wire(v, "_baseRing", baseRing); Wire(v, "_character", character);
        Wire(v, "_showName", TxtTL(f, "ShowName", null, 45, UIStyle.Gold, C, 680, 202, 560, 64, true, true));
        Wire(v, "_weaponChip", Medal(f, "WeaponChip", 1080, 606, 110, 20));

        Image panel = ImgTL(f, "Detail", _panel, Color.white, 1260, 196, 620, 636, true);
        Transform d = panel.transform;
        Wire(v, "_desc", TxtTL(d, "Desc", null, 24, UIStyle.PanelText, C, 48, 36, 524, 70, false, false, true));
        Fill(d, "RecordBack", new Color(0f, 0f, 0f, 0.2f), 48, 116, 524, 36);
        TxtTL(d, "RecordLabel", "select.record", 24, UIStyle.PanelText, L, 62, 116, 120, 36);
        Wire(v, "_record", TxtTL(d, "Record", null, 24, UIStyle.SubText, L, 180, 116, 384, 36));
        TxtTL(d, "BaseHeader", "select.base", 24, UIStyle.PanelText, L, 48, 168, 524, 34);
        Fill(d, "BaseBack", Black28, 48, 208, 524, 88);
        Wire(v, "_hp", StatRow(d, "Hp", 68, 218, 484, 32));
        Wire(v, "_speed", StatRow(d, "Speed", 68, 254, 484, 32));

        GameObject weapon = Go("Weapon", d); TL(weapon, 0, 316, 620, 148);
        Wire(v, "_weaponBlock", weapon);
        Wire(v, "_weaponHeader", TxtTL(weapon.transform, "Header", null, 24, UIStyle.PanelText, L, 48, 0, 524, 34));
        Fill(weapon.transform, "Back", Black28, 48, 40, 524, 88);
        Wire(v, "_damage", StatRow(weapon.transform, "Damage", 68, 50, 484, 32));
        Wire(v, "_rate", StatRow(weapon.transform, "Rate", 68, 86, 484, 32));

        GameObject ability = Go("Ability", d); TL(ability, 48, 464, 524, 136);
        Wire(v, "_abilityBlock", ability);
        Image ab = Img(ability.transform, "Back", _white, Color.white); Stretch(ab.gameObject);
        Wire(v, "_abilityBg", ab);
        Wire(v, "_abilityStripe", Fill(ability.transform, "Stripe", Color.white, 0, 0, 6, 136));
        Fill(ability.transform, "KeyBack", new Color(0f, 0f, 0f, 0.45f), 24, 14, 40, 36);
        TxtTL(ability.transform, "Key", null, 24, UIStyle.PanelText, C, 24, 14, 40, 36).text = "Q";
        Wire(v, "_abilityHeader", TxtTL(ability.transform, "Header", null, 24, UIStyle.PanelText, L, 78, 14, 434, 36));
        Wire(v, "_abilityDesc", TxtTL(ability.transform, "Desc", null, 24, UIStyle.PanelText, C, 24, 60, 484, 66, false, false, true));

        Wire(v, "_start", Btn(f, "Start", "select.start", 1260, 856, 380, 84));
        Wire(v, "_back", Btn(f, "Back", "common.back", 1660, 856, 220, 84));
        return Save<CharacterSelectView>(s, "CharacterSelectScreen");
    }

    private static RosterSlotView RosterSlot(Transform p)
    {
        GameObject go = Go("Slot", p); TL(go, 0, 0, 480, 168);
        Image hit = Img(go.transform, "Hit", _white, new Color(0f, 0f, 0f, 0f), false, true); Stretch(hit.gameObject);
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        var group = go.AddComponent<CanvasGroup>();
        var v = go.AddComponent<RosterSlotView>();
        GameObject content = Go("Content", go.transform); Stretch(content);
        Image glow = Img(content.transform, "Glow", _white, Color.white); Stretch(glow.gameObject, -2);
        Image card = Img(content.transform, "Card", _card, Color.white, true); Stretch(card.gameObject);
        UIMedallion medal = Medal(content.transform, "Medal", 34, 28, 112, 18);
        Image keyBg = Fill(content.transform, "KeyBack", Color.white, 30, 106, 36, 36);
        TextMeshProUGUI key = TxtTL(content.transform, "Key", null, 24, UIStyle.PanelText, C, 30, 106, 36, 36);
        Wire(v, "_button", btn); Wire(v, "_content", content.transform); Wire(v, "_card", card); Wire(v, "_glow", glow);
        Wire(v, "_medal", medal); Wire(v, "_keyBg", keyBg); Wire(v, "_key", key); Wire(v, "_group", group);
        Wire(v, "_name", TxtTL(content.transform, "Name", null, 30, UIStyle.Gold, L, 164, 38, 280, 44, true));
        Wire(v, "_sub", TxtTL(content.transform, "Sub", null, 24, UIStyle.SubText, L, 164, 88, 270, 32));
        Wire(v, "_cardSprite", _card); Wire(v, "_cardSelectedSprite", _cardHover);
        return v;
    }

    private static Component BuildMeta()
    {
        GameObject s = Screen("MetaShopScreen");
        Dim(s.transform, 0.85f);
        Transform f = Frame(s.transform);
        var v = s.AddComponent<MetaShopView>();
        TxtTL(f, "Title", "meta.title", 45, Color.white, C, 0, 56, 1920, 60, true, true);
        TxtTL(f, "Hint", "meta.hint", 24, Color.white, C, 0, 116, 1920, 32, false, true);
        Wire(v, "_shards", TxtTL(f, "Shards", null, 30, UIStyle.Gold, C, 0, 158, 1920, 48, true, true));

        GameObject grid = Go("Cards", f); TL(grid, 138, 214, 1644, 722);
        var g = grid.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(390, 352);
        g.spacing = new Vector2(28, 18);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 4;
        Wire(v, "_cardTemplate", MetaCard(grid.transform));

        Button refund = Btn(f, "Refund", null, 580, 956, 360, 72);
        Wire(v, "_refund", refund);
        Wire(v, "_refundLabel", refund.GetComponentInChildren<TextMeshProUGUI>());
        Wire(v, "_back", Btn(f, "Back", "common.back", 980, 956, 360, 72));
        return Save<MetaShopView>(s, "MetaShopScreen");
    }

    private static MetaCardView MetaCard(Transform p)
    {
        Image card = Img(p, "Card", _card, Color.white, true);
        var v = card.gameObject.AddComponent<MetaCardView>();
        Transform c = card.transform;
        Wire(v, "_medal", Medal(c, "Medal", 139, 30, 112, 20, true));
        Wire(v, "_name", TxtTL(c, "Name", null, 30, UIStyle.Gold, C, 20, 146, 350, 44, true));
        Wire(v, "_pips", Pips(c, 60, 194, 270, 14));
        Fill(c, "StatBack", Black28, 34, 216, 322, 38);
        Wire(v, "_statLabel", TxtTL(c, "StatLabel", null, 24, UIStyle.PanelText, L, 44, 216, 180, 38));
        Wire(v, "_statLine", TxtTL(c, "StatLine", null, 24, UIStyle.SubText, R, 46, 216, 298, 38));
        Button buy = Btn(c, "Buy", null, 60, 264, 270, 52, true);
        Wire(v, "_buy", buy);
        Wire(v, "_buyLabel", buy.GetComponentInChildren<TextMeshProUGUI>());
        return v;
    }

    private static Component BuildSettings()
    {
        GameObject s = Screen("SettingsScreen");
        Dim(s.transform, 0.62f);
        Transform f = Frame(s.transform);
        var v = s.AddComponent<SettingsView>();
        ImgTL(f, "Panel", _panel, Color.white, 550, 100, 820, 880, true);
        TxtTL(f, "Title", "settings.title", 45, UIStyle.PanelText, C, 550, 130, 820, 60, true);

        string[] keys = { "settings.resolution", "settings.fullscreen", "settings.vsync", "settings.aim", "settings.shake", "settings.damage_numbers", "settings.volume" };
        for (int i = 0; i < keys.Length; i++) TxtTL(f, "Label" + i, keys[i], 30, UIStyle.PanelText, L, 610, 216 + 78 * i, 270, 60, true);
        Wire(v, "_prev", Btn(f, "Prev", "settings.prev", 890, 216, 100, 60, true));
        Wire(v, "_resolution", TxtTL(f, "Resolution", null, 30, UIStyle.PanelText, C, 990, 216, 220, 60, true));
        Wire(v, "_next", Btn(f, "Next", "settings.next", 1210, 216, 100, 60, true));
        Wire(v, "_fullscreen", Btn(f, "Fullscreen", null, 890, 294, 420, 60, true));
        Wire(v, "_vsync", Btn(f, "VSync", null, 890, 372, 420, 60, true));
        Wire(v, "_aim", Btn(f, "Aim", null, 890, 450, 420, 60, true));
        Wire(v, "_shake", Btn(f, "Shake", null, 890, 528, 420, 60, true));
        Wire(v, "_numbers", Btn(f, "Numbers", null, 890, 606, 420, 60, true));

        GameObject sliderGo = Go("Volume", f); TL(sliderGo, 890, 704, 334, 20);
        Image track = Img(sliderGo.transform, "Track", _white, new Color(0f, 0f, 0f, 0.45f)); Stretch(track.gameObject);
        GameObject fillArea = Go("FillArea", sliderGo.transform); Stretch(fillArea);
        Image fill = Img(fillArea.transform, "Fill", _white, UIStyle.Gold); Stretch(fill.gameObject);
        GameObject handleArea = Go("HandleArea", sliderGo.transform); Stretch(handleArea);
        Image handle = Img(handleArea.transform, "Handle", _white, UIStyle.PanelText, false, true);
        ((RectTransform)handle.transform).sizeDelta = new Vector2(16, 32);
        var slider = sliderGo.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        Wire(v, "_volume", slider);
        Wire(v, "_volumeValue", TxtTL(f, "VolumeValue", null, 30, UIStyle.PanelText, C, 1236, 684, 74, 60, true));

        TextMeshProUGUI note = TxtTL(f, "EditorNote", "settings.editor_note", 24, UIStyle.SubText, C, 550, 830, 820, 34);
        Wire(v, "_editorNote", note.gameObject);
        Wire(v, "_apply", Btn(f, "Apply", "settings.apply", 610, 868, 330, 72));
        Wire(v, "_back", Btn(f, "Back", "common.back", 980, 868, 330, 72));
        return Save<SettingsView>(s, "SettingsScreen");
    }

    private static BuildListView BuildList(Transform p, string name, float x, float y, float w, float h)
    {
        Image panel = ImgTL(p, name, _panel, Color.white, x, y, w, h, true);
        var v = panel.gameObject.AddComponent<BuildListView>();
        TxtTL(panel.transform, "Title", "build.title", 45, UIStyle.PanelText, C, 0, 30, w, 60, true);
        Wire(v, "_empty", TxtTL(panel.transform, "Empty", "build.empty", 30, UIStyle.PanelText, C, 0, 124, w, 44, true).gameObject);
        GameObject list = List(panel.transform, "Rows", 0, 108, w, h - 150, true, 0, TextAnchor.UpperLeft);
        GameObject row = Go("Row", list.transform); TL(row, 0, 0, w, 56);
        var r = row.AddComponent<BuildRowView>();
        Image icon = ImgTL(row.transform, "Icon", null, Color.white, 40, 12, 32, 32);
        icon.preserveAspect = true;
        Wire(r, "_icon", icon);
        Wire(r, "_name", TxtTL(row.transform, "Name", null, 30, UIStyle.PanelText, L, 86, 0, 240, 56, true));
        Wire(r, "_pips", Pips(row.transform, 334, 20, w - 374, 16));
        Wire(v, "_rowTemplate", r);
        WireInt(v, "_maxRows", Mathf.FloorToInt((h - 178f) / 56f) + 1);
        return v;
    }

    private static Component BuildPause()
    {
        GameObject s = Screen("PauseScreen");
        Dim(s.transform, 0.6f);
        Transform f = Frame(s.transform);
        var v = s.AddComponent<PauseView>();
        ImgTL(f, "Menu", _panel, Color.white, 415, 230, 480, 620, true);
        TxtTL(f, "Title", "pause.title", 45, UIStyle.PanelText, C, 415, 260, 480, 60, true);
        Wire(v, "_resume", Btn(f, "Resume", "pause.resume", 471, 346, 368, 76));
        Wire(v, "_settings", Btn(f, "Settings", "pause.settings", 471, 436, 368, 76));
        Wire(v, "_restart", Btn(f, "Restart", "pause.restart", 471, 526, 368, 76));
        Wire(v, "_menu", Btn(f, "Menu", "pause.menu", 471, 616, 368, 76));
        Wire(v, "_quit", Btn(f, "Quit", "pause.quit", 471, 706, 368, 76));
        BuildList(f, "Build", 925, 230, 580, 620);
        return Save<PauseView>(s, "PauseScreen");
    }

    private static Component BuildResults()
    {
        GameObject s = Screen("ResultsScreen");
        Dim(s.transform, 0.7f);
        Transform f = Frame(s.transform);
        var v = s.AddComponent<ResultsView>();
        Wire(v, "_unlocked", TxtTL(f, "Unlocked", null, 30, UIStyle.Gold, C, 0, 82, 1920, 50, true, true));

        Image info = ImgTL(f, "Info", _panel, Color.white, 154, 140, 500, 800, true);
        Transform i = info.transform;
        Wire(v, "_title", TxtTL(i, "Title", null, 45, UIStyle.PanelText, C, 0, 30, 500, 60, true));
        Image portrait = ImgTL(i, "Portrait", null, Color.white, 196, 96, 108, 108);
        portrait.preserveAspect = true;
        Wire(v, "_portrait", portrait);
        Wire(v, "_characterName", TxtTL(i, "CharacterName", null, 30, UIStyle.PanelText, C, 0, 210, 500, 42, true));
        string[] keys = { "over.survived", "over.level", "over.kills", "over.bosses" };
        string[] fields = { "_survived", "_level", "_kills", "_bosses" };
        string[] best = { "_bestTime", "_bestLevel", "_bestKills", null };
        for (int k = 0; k < 4; k++)
        {
            float y = 266 + 46 * k;
            TxtTL(i, "Label" + k, keys[k], 30, UIStyle.PanelText, L, 56, y, 388, 40, true);
            Wire(v, fields[k], TxtTL(i, "Value" + k, null, 30, UIStyle.PanelText, R, 56, y, 388, 40, true));
            if (best[k] == null) continue;
            Image tag = Fill(i, "NewBest" + k, new Color(0.75f, 0.5f, 0.1f, 0.9f), 206, y + 6, 76, 28);
            Stretch(TxtTL(tag.transform, "Text", "over.new_best", 24, Color.white, C, 0, 0, 76, 28, false, true).gameObject);
            Wire(v, best[k], tag.gameObject);
        }
        Fill(i, "RewardBack", new Color(0f, 0f, 0f, 0.3f), 44, 456, 412, 44);
        TxtTL(i, "RewardLabel", "over.reward", 30, UIStyle.PanelText, L, 56, 456, 388, 44, true);
        Wire(v, "_reward", TxtTL(i, "Reward", null, 30, UIStyle.Gold, R, 56, 456, 388, 44, true));
        Wire(v, "_retry", Btn(i, "Retry", "over.retry", 64, 508, 372, 72));
        Wire(v, "_menu", Btn(i, "Menu", "pause.menu", 64, 592, 372, 72));
        Wire(v, "_quit", Btn(i, "Quit", "pause.quit", 64, 676, 372, 72));

        Image dmg = ImgTL(f, "Damage", _panel, Color.white, 680, 140, 560, 800, true);
        Transform d = dmg.transform;
        TxtTL(d, "Title", "over.damage", 45, UIStyle.PanelText, C, 0, 30, 560, 60, true);
        Wire(v, "_damageEmpty", TxtTL(d, "Empty", "over.damage_empty", 30, UIStyle.PanelText, C, 0, 124, 560, 44, true).gameObject);
        GameObject rows = List(d, "Rows", 0, 112, 560, 640, true, 0, TextAnchor.UpperLeft);
        GameObject row = Go("Row", rows.transform); TL(row, 0, 0, 560, 78);
        var r = row.AddComponent<DamageRowView>();
        Image icon = ImgTL(row.transform, "Icon", null, Color.white, 44, 6, 32, 32);
        icon.preserveAspect = true;
        Wire(r, "_icon", icon);
        Wire(r, "_name", TxtTL(row.transform, "Name", null, 30, UIStyle.PanelText, L, 88, 0, 260, 44, true));
        Wire(r, "_value", TxtTL(row.transform, "Value", null, 30, UIStyle.PanelText, R, 320, 0, 196, 44, true));
        Fill(row.transform, "BarBack", new Color(0f, 0f, 0f, 0.3f), 88, 46, 428, 10);
        Image bar = Fill(row.transform, "Bar", new Color(1f, 0.78f, 0.35f), 88, 46, 428, 10);
        bar.type = Image.Type.Filled;
        bar.fillMethod = Image.FillMethod.Horizontal;
        Wire(r, "_bar", bar);
        Wire(v, "_damageTemplate", r);
        GameObject total = Go("Total", rows.transform); TL(total, 0, 0, 560, 60);
        Fill(total.transform, "Line", new Color(1f, 1f, 1f, 0.15f), 44, 4, 472, 2);
        TxtTL(total.transform, "Label", "over.total", 30, UIStyle.PanelText, L, 44, 14, 472, 44, true);
        Wire(v, "_total", TxtTL(total.transform, "Value", null, 30, UIStyle.PanelText, R, 44, 14, 472, 44, true));
        Wire(v, "_totalRow", total);

        BuildList(f, "Build", 1266, 140, 500, 800);
        return Save<ResultsView>(s, "ResultsScreen");
    }

    private static Component BuildLevelUp()
    {
        GameObject s = Screen("LevelUpScreen");
        Dim(s.transform, 0.45f);
        Transform f = Frame(s.transform);
        var v = s.AddComponent<LevelUpView>();
        TxtTL(f, "BuildLabel", "levelup.build", 24, Color.white, C, 0, 96, 1920, 30, false, true);
        GameObject owned = List(f, "Owned", 0, 128, 1920, 40, false, 6, TextAnchor.UpperCenter);
        Wire(v, "_ownedTemplate", IconSlot(owned.transform));
        Wire(v, "_title", TxtTL(f, "Title", null, 45, new Color(0.75f, 0.92f, 1f), C, 0, 180, 1920, 64, true, true));
        TxtTL(f, "Hint", "levelup.hint", 24, Color.white, C, 0, 240, 1920, 34, false, true);

        GameObject cards = List(f, "Cards", 0, 346, 1920, 500, false, 40, TextAnchor.UpperCenter);
        Wire(v, "_cardTemplate", UpgradeCard(cards.transform));

        Button reroll = Btn(f, "Reroll", null, 750, 872, 420, 84);
        Wire(v, "_reroll", reroll);
        Wire(v, "_rerollLabel", reroll.GetComponentInChildren<TextMeshProUGUI>());
        return Save<LevelUpView>(s, "LevelUpScreen");
    }

    private static UpgradeCardView UpgradeCard(Transform p)
    {
        GameObject go = Go("Card", p); TL(go, 0, 0, 400, 500);
        Image hit = Img(go.transform, "Hit", _white, new Color(0f, 0f, 0f, 0f), false, true); Stretch(hit.gameObject);
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        var group = go.AddComponent<CanvasGroup>();
        var v = go.AddComponent<UpgradeCardView>();
        GameObject content = Go("Content", go.transform); Stretch(content);
        Transform c = content.transform;
        Image glow = Img(c, "Glow", _white, Color.white); Stretch(glow.gameObject, -6);
        Image card = Img(c, "Card", _card, Color.white, true); Stretch(card.gameObject);
        Wire(v, "_button", btn); Wire(v, "_group", group); Wire(v, "_content", content.transform);
        Wire(v, "_glow", glow); Wire(v, "_card", card); Wire(v, "_cardSprite", _card); Wire(v, "_cardHoverSprite", _cardHover);
        Wire(v, "_medal", Medal(c, "Medal", 126, -56, 148, 10));
        Image badge = Fill(c, "Badge", Color.white, 240, 98, 112, 32);
        Wire(v, "_badgeBg", badge);
        Wire(v, "_badge", TxtTL(badge.transform, "Text", null, 24, Color.white, C, 0, 0, 112, 32, false, true));
        Wire(v, "_category", TxtTL(c, "Category", null, 24, Color.white, L, 50, 98, 190, 32));
        Wire(v, "_name", TxtTL(c, "Name", null, 45, UIStyle.Gold, C, 20, 128, 360, 60, true));
        Wire(v, "_pips", Pips(c, 56, 196, 288, 16));
        GameObject stat = Go("Stat", c); TL(stat, 44, 226, 312, 42);
        Image sb = Img(stat.transform, "Back", _white, Black28); Stretch(sb.gameObject);
        Wire(v, "_statRow", stat);
        Wire(v, "_statLabel", TxtTL(stat.transform, "Label", null, 24, UIStyle.PanelText, L, 12, 0, 170, 42));
        Wire(v, "_statLine", TxtTL(stat.transform, "Line", null, 24, UIStyle.SubText, R, 12, 0, 288, 42));
        TextMeshProUGUI desc = TxtTL(c, "Desc", null, 24, UIStyle.PanelText, C, 44, 280, 312, 136, false, false, true);
        Wire(v, "_desc", desc.rectTransform); Wire(v, "_descText", desc);
        Wire(v, "_number", TxtTL(c, "Number", null, 24, UIStyle.PanelText, C, 0, 420, 400, 40));
        return v;
    }

    private static Component BuildHud()
    {
        GameObject s = Screen("HudScreen");
        var v = s.AddComponent<HudView>();
        Transform t = s.transform;

        UIBar exp = Bar(t, "Exp", 0, 0, 0, 32, false);
        RectTransform er = (RectTransform)exp.transform;
        er.anchorMin = new Vector2(0f, 1f); er.anchorMax = new Vector2(1f, 1f); er.pivot = new Vector2(0.5f, 1f);
        er.anchoredPosition = Vector2.zero; er.sizeDelta = new Vector2(0f, 32f);
        Wire(v, "_exp", exp);
        TextMeshProUGUI level = Txt(t, "Level", null, 24, Color.white, R, false, true);
        Anchor(level.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20, 0), new Vector2(200, 32));
        Wire(v, "_level", level);
        TextMeshProUGUI timer = Txt(t, "Timer", null, 45, Color.white, C, true, true);
        Anchor(timer.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -32), new Vector2(400, 60));
        Wire(v, "_timer", timer);
        TextMeshProUGUI kills = Txt(t, "Kills", null, 30, Color.white, R, true, true);
        Anchor(kills.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20, -44), new Vector2(340, 44));
        Wire(v, "_kills", kills);
        TextMeshProUGUI objective = Txt(t, "Objective", null, 24, UIStyle.Gold, R, false, true);
        Anchor(objective.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20, -90), new Vector2(460, 34));
        Wire(v, "_objective", objective);

        ImgTL(t, "Panel", _panel, Color.white, 16, 40, 580, 152, true);
        Image portrait = ImgTL(t, "Portrait", null, Color.white, 36, 62, 108, 108);
        portrait.preserveAspect = true;
        Wire(v, "_portrait", portrait);
        Wire(v, "_hp", Bar(t, "Hp", 156, 66, 412, 44, true));
        Wire(v, "_time", Bar(t, "Time", 156, 122, 412, 44, true, 0.6f, true));

        GameObject owned = Go("Owned", t); TL(owned, 16, 202, 460, 140);
        var g = owned.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(40, 40);
        g.spacing = new Vector2(6, 6);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 10;
        Wire(v, "_ownedTemplate", IconSlot(owned.transform));

        GameObject boss = Go("Boss", t);
        Anchor(boss, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 42), new Vector2(800, 80));
        Wire(v, "_bossGroup", boss);
        Fill(boss.transform, "Border", new Color(0f, 0f, 0f, 0.7f), -3, 47, 806, 36);
        Wire(v, "_bossBar", Bar(boss.transform, "Bar", 0, 50, 800, 30, false));
        Wire(v, "_bossName", TxtTL(boss.transform, "Name", null, 30, Color.white, C, 0, 4, 800, 42, true, true));

        GameObject play = Go("PlayOnly", t); Stretch(play);
        Transform pt = play.transform;
        Wire(v, "_playOnly", play);
        Image vignette = Img(pt, "Vignette", _vignette, Color.white); Stretch(vignette.gameObject);
        Wire(v, "_vignette", vignette);
        Image tint = Img(pt, "StopTint", _white, Color.white); Stretch(tint.gameObject);
        Wire(v, "_stopTint", tint);
        TextMeshProUGUI banner = Txt(pt, "StopBanner", null, 45, Color.white, C, true, true);
        Anchor(banner.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(1400, 60));
        Wire(v, "_stopBanner", banner);
        TextMeshProUGUI warning = Txt(pt, "BossWarning", null, 45, Color.white, C, true, true);
        Anchor(warning.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -180), new Vector2(1400, 60));
        Wire(v, "_bossWarning", warning);
        GameObject numbers = Go("Numbers", pt); Stretch(numbers);
        TextMeshProUGUI number = Txt(numbers.transform, "Number", null, 24, Color.white, C, false, true);
        Anchor(number.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 40));
        Wire(v, "_numberTemplate", number);
        UIBar playerHp = Bar(pt, "PlayerHp", 0, 0, 68, 8, false);
        Anchor(playerHp.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(68, 8));
        Image hpBorder = Img(playerHp.transform, "Border", _white, new Color(0f, 0f, 0f, 0.6f));
        Stretch(hpBorder.gameObject, -2);
        hpBorder.transform.SetAsFirstSibling();
        Wire(v, "_playerHp", playerHp);
        Image cross = Img(pt, "Crosshair", _crosshair, Color.white);
        Anchor(cross.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44));
        Wire(v, "_crosshair", cross);
        return Save<HudView>(s, "HudScreen");
    }
}
