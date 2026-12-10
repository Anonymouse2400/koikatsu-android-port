using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityStandardAssets.ImageEffects;

public static class StaticChineseCompat
{
    private static readonly Dictionary<string, string> UiTextMap = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        { "なし", "无" },
        { "髪", "头发" },
        { "頭", "头部" },
        { "顔", "脸部" },
        { "首", "颈部" },
        { "胴", "躯干" },
        { "腰", "腰部" },
        { "脚", "腿部" },
        { "腕", "手臂" },
        { "手", "手部" },
        { "股間周り", "裆部周围" },
        { "寝間着", "睡衣" },
        { "水着", "泳装" },
        { "私服", "便服" },
        { "風呂場", "浴室" },
        { "唇", "嘴唇" },
        { "胸", "胸部" },
        { "股間", "裆部" },
        { "アナル", "后穴" },
        { "尻", "臀部" },
        { "乳首", "乳头" },
        { "カメラ", "相机" },
        { "アニメ", "动画" },
        { "デフォルト", "默认" },
        { "パターン", "模式" },
        { "通常", "普通" },
        { "拡大", "放大" },
        { "縮小", "缩小" },
        { "回転", "旋转" },
        { "移動", "移动" },
        { "髪色", "发色" },
        { "肌", "皮肤" },
        { "瞳", "瞳孔" },
        { "目", "眼睛" },
        { "眉", "眉毛" },
        { "鼻", "鼻子" },
        { "口", "嘴" },
        { "耳", "耳朵" },
        { "輪郭", "轮廓" },
        { "身長", "身高" },
        { "体型", "体型" },
        { "胸囲", "胸围" },
        { "腰囲", "腰围" },
        { "臀囲", "臀围" },
        { "肩幅", "肩宽" },
        { "腕長", "臂长" },
        { "脚長", "腿长" },
        { "決定", "确定" },
        { "戻る", "返回" },
        { "閉じる", "关闭" },
        { "保存", "保存" },
        { "読込", "读取" },
        { "キャンセル", "取消" },
        { "初期化", "重置" },
        { "全て", "全部" },
        { "表示", "显示" },
        { "非表示", "隐藏" },
        { "有効", "启用" },
        { "無効", "禁用" },
        { "マップ移動設定", "地图移动设置" },
        { "セーブ", "保存" },
        { "ロード", "读取" },
        { "タイトルへ", "返回标题" },
        { "タイトル", "标题" },
        { "ゲーム設定", "游戏设置" },
        { "画面設定", "画面设置" },
        { "音量設定", "音量设置" },
        { "操作設定", "操作设置" },
        { "キャラメイク", "角色编辑" },
        { "コーディネート", "搭配" },
        { "アクセサリー", "饰品" },
        { "パラメータ", "参数" },
        { "システム", "系统" },
        { "ボディ", "身体" },
        { "フェイス", "脸部" },
        { "ヘア", "头发" },
        { "衣装", "服装" },
        { "体操着", "体操服" },
        { "部活", "社团" },
    };

    public static string FixUiText(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }
        string result;
        if (UiTextMap.TryGetValue(value, out result))
        {
            return result;
        }
        string trimmed = value.Trim();
        if (trimmed.Length != value.Length && UiTextMap.TryGetValue(trimmed, out result))
        {
            int start = value.IndexOf(trimmed, StringComparison.Ordinal);
            return value.Substring(0, start) + result + value.Substring(start + trimmed.Length);
        }
        if (KksJapaneseTranslator.TryTranslate(value, out result))
        {
            return result;
        }
        return value;
    }

    public static string FixCustomOption(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }
        return FixUiText(value);
    }

    public static void ApplyBundle(AssetBundle bundle)
    {
        if (bundle != null)
        {
            StaticChineseCompatBehaviour.RequestApply();
        }
    }

    public static void RequestApply()
    {
        StaticChineseCompatBehaviour.RequestApply();
    }

    public static void ApplyCharacterMaterials(ChaControl chaCtrl)
    {
        StaticChineseCompatBehaviour.SetCurrentCharacter(chaCtrl);
        StaticChineseCompatBehaviour compat = StaticChineseCompatBehaviour.FindCompatBehaviour();
        if (compat != null)
        {
            compat.ApplyCharacterMaterialsInternal(chaCtrl);
        }
    }

    public static void FixMaterialExact(Material material)
    {
        StaticChineseCompatBehaviour compat = StaticChineseCompatBehaviour.FindCompatBehaviour();
        if (compat != null)
        {
            compat.ApplyMaterialExact(material);
        }
    }

    public static void FixActiveDropdowns()
    {
        StaticChineseCompatBehaviour compat = StaticChineseCompatBehaviour.FindCompatBehaviour();
        if (compat != null)
        {
            compat.FixActiveDropdownsInternal();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        GameObject go = new GameObject("StaticChineseCompat");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<StaticChineseCompatBehaviour>();
    }
}

public class StaticChineseCompatBehaviour : MonoBehaviour
{
    private static ChaControl currentCharacter;
    public static StaticChineseCompatBehaviour Instance { get; private set; }

    private TMP_FontAsset _tmpFont;
    private Font _legacyFont;
    private Shader _tmpShader;
    private Shader _uiShader;
    private Shader _spriteShader;
    private readonly Dictionary<string, string> _materialShaderNames = new Dictionary<string, string>();
    private readonly Dictionary<string, Shader> _koikanoShaders = new Dictionary<string, Shader>(StringComparer.Ordinal);
    private readonly HashSet<int> _checkedMaterials = new HashSet<int>();
    private readonly HashSet<int> _loggedTexts = new HashSet<int>();
    private int _materialLogCount;
    private float _lastRequestTime;
    private float _nextRuntimeTextGuard;
    private bool _requested;
    private bool _applyRunning;
    private int _repairGeneration;
    private bool _allMaterialsScanned;

    private static readonly Dictionary<string, string> BaseMaterialShaders =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "cf_m_body", "Koikano/main_skin" },
            { "cf_m_body_low", "Koikano/low_skin" },
            { "cf_m_face_00", "Koikano/main_skin" },
            { "cf_m_face_02", "Koikano/main_skin" },
            { "cf_m_face_03", "Koikano/main_skin" },
            { "cf_m_face_create", "Koikano/create_skinface" },
            { "cf_m_body_create", "Koikano/create_skinbody" },
            { "cf_m_eye_create", "Koikano/create_eye" },
            { "cf_m_eyewhite_create", "Koikano/create_eyew" },
            { "cf_m_hair_create", "Shader Forge/create_hair" },
            { "cf_m_clothesN_create", "Koikano/create_topN" },
            { "cf_m_hitomi_00", "Koikano/main_eye" },
            { "cf_m_sirome_00", "Koikano/main_eyew_back" },
            { "cf_m_mayuge_00", "Koikano/main_eyeb" },
            { "cf_m_eyeline_00_up", "Koikano/main_eyew" },
            { "cf_m_eyeline_down", "Koikano/main_eyew" },
            { "cf_m_eyeline_kage", "Koikano/main_eyew" },
            { "cf_m_noseline_00", "Koikano/main_nose" },
            { "cf_m_gageye_00", "Koikano/sub_texture_animation" },
            { "cf_m_gageye_01", "Koikano/sub_texture_animation" },
            { "cf_m_gageye_02", "Koikano/sub_texture_animation" },
            { "cf_m_tooth", "Koikano/main_clothes_item" },
            { "cf_m_namida_00", "Koikano/main_clothes_item_glasses" },
            { "cf_m_bra_un", "Shader Forge/main_opaque" },
            { "cf_m_shorts_un", "Shader Forge/main_opaque" },
            { "cf_m_tang", "Shader Forge/main_opaque" },
        };

    private void Awake()
    {
        Instance = this;
        _tmpFont = Resources.Load<TMP_FontAsset>("fonts/notosanssc sdf");
        _legacyFont = Resources.Load<Font>("fonts/notosanssc-regular");
        _tmpShader = Resources.Load<Shader>("shaders/tmp_sdf");
        _uiShader = Shader.Find("UI/Default");
        _spriteShader = Shader.Find("Sprites/Default");
        LoadMaterialShaderMap();
        LoadKoikanoShaders();
        if (_tmpFont == null)
        {
            Debug.LogError("StaticChineseCompat: NotoSansSC SDF is not loadable");
        }
        else if (_tmpFont.material != null && _tmpShader != null
                 && (_tmpFont.material.shader == null || !_tmpFont.material.shader.isSupported))
        {
            _tmpFont.material.shader = _tmpShader;
        }
        if (_legacyFont == null)
        {
            Debug.LogError("StaticChineseCompat: NotoSansSC-Regular is not loadable");
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        Request();
    }

    private void LateUpdate()
    {
        if (!Application.isMobilePlatform)
        {
            return;
        }
        if (Time.unscaledTime < _nextRuntimeTextGuard)
        {
            return;
        }
        _nextRuntimeTextGuard = Time.unscaledTime + 0.25f;
        ApplyActiveCanvasTextPass();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Request();
    }

    public static StaticChineseCompatBehaviour FindCompatBehaviour()
    {
        StaticChineseCompatBehaviour compat = Instance;
        if (compat != null)
        {
            return compat;
        }
        StaticChineseCompatBehaviour[] all = Resources.FindObjectsOfTypeAll<StaticChineseCompatBehaviour>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.scene.IsValid())
            {
                return all[i];
            }
        }
        return null;
    }

    public static void SetCurrentCharacter(ChaControl chaCtrl)
    {
        currentCharacter = chaCtrl;
    }

    public static void RequestApply()
    {
        StaticChineseCompatBehaviour compat = StaticChineseCompatBehaviour.FindCompatBehaviour();
        if (compat != null)
        {
            compat.Request();
        }
    }

    private void Request()
    {
        _lastRequestTime = Time.realtimeSinceStartup;
        _requested = true;
        _allMaterialsScanned = false;
        if (!_applyRunning)
        {
            StartCoroutine(ApplyDebounced());
        }
    }

    private IEnumerator ApplyDebounced()
    {
        _applyRunning = true;
        while (true)
        {
            _requested = false;
            yield return new WaitForEndOfFrame();
            while (Time.realtimeSinceStartup < _lastRequestTime + 0.15f)
            {
                yield return null;
            }
            if (_requested)
            {
                continue;
            }
            ApplyLoadedObjects();
            break;
        }
        _applyRunning = false;
        if (_requested)
        {
            StartCoroutine(ApplyDebounced());
        }
    }

    private void ApplyLoadedObjects()
    {
        if (_tmpFont != null && _tmpFont.material != null && _tmpShader != null
            && (_tmpFont.material.shader == null || !_tmpFont.material.shader.isSupported))
        {
            _tmpFont.material.shader = _tmpShader;
        }
        FixAllFontAssets();
        RepairKnownUiMaterials();

        if (Application.platform == RuntimePlatform.Android)
        {
            ApplyActiveCanvasTextPass();
        }
        else
        {
            ApplyTextComponentsPass();
        }

        ApplyMaterialPass();

        if (Application.platform == RuntimePlatform.Android)
        {
            DisableBrokenPostEffects();
        }
    }

    private void ApplyTextComponentsPass(bool includeText = true)
    {
        if (includeText)
        {
        TMP_Text[] tmpTexts = Resources.FindObjectsOfTypeAll<TMP_Text>();
        int textBudget = 400;
        for (int i = 0; i < tmpTexts.Length && textBudget > 0; i++)
        {
            TMP_Text text = tmpTexts[i];
            if (text == null || string.IsNullOrEmpty(text.text) || !IsVisibleText(text))
            {
                continue;
            }
            textBudget--;
            string fixedText = StaticChineseCompat.FixUiText(text.text);
            if (!string.Equals(fixedText, text.text, StringComparison.Ordinal))
            {
                text.text = fixedText;
                text.SetAllDirty();
            }
        }

        }

        TMP_Dropdown[] tmpDropdowns = Resources.FindObjectsOfTypeAll<TMP_Dropdown>();
        int tmpDropdownBudget = 120;
        for (int i = 0; i < tmpDropdowns.Length && tmpDropdownBudget > 0; i++)
        {
            TMP_Dropdown dropdown = tmpDropdowns[i];
            if (dropdown == null || dropdown.options == null)
            {
                continue;
            }
            tmpDropdownBudget--;
            bool changed = false;
            for (int j = 0; j < dropdown.options.Count; j++)
            {
                TMP_Dropdown.OptionData option = dropdown.options[j];
                if (option == null || string.IsNullOrEmpty(option.text))
                {
                    continue;
                }
                string fixedText = StaticChineseCompat.FixUiText(option.text);
                if (!string.Equals(fixedText, option.text, StringComparison.Ordinal))
                {
                    option.text = fixedText;
                    changed = true;
                }
            }
            if (changed)
            {
                dropdown.RefreshShownValue();
            }
            FixDropdownCaption(dropdown);
            EnsureDropdownSync(dropdown);
        }

        if (includeText)
        {
        Text[] texts = Resources.FindObjectsOfTypeAll<Text>();
        int legacyBudget = 120;
        for (int i = 0; i < texts.Length && legacyBudget > 0; i++)
        {
            Text text = texts[i];
            if (text == null || string.IsNullOrEmpty(text.text) || !IsVisibleText(text))
            {
                continue;
            }
            legacyBudget--;
            string fixedText = StaticChineseCompat.FixUiText(text.text);
            if (!string.Equals(fixedText, text.text, StringComparison.Ordinal))
            {
                text.text = fixedText;
            }
        }

        }

        Dropdown[] dropdowns = Resources.FindObjectsOfTypeAll<Dropdown>();
        int dropdownBudget = 120;
        for (int i = 0; i < dropdowns.Length && dropdownBudget > 0; i++)
        {
            Dropdown dropdown = dropdowns[i];
            if (dropdown == null || dropdown.options == null)
            {
                continue;
            }
            dropdownBudget--;
            bool changed = false;
            for (int j = 0; j < dropdown.options.Count; j++)
            {
                Dropdown.OptionData option = dropdown.options[j];
                if (option == null || string.IsNullOrEmpty(option.text))
                {
                    continue;
                }
                string fixedText = StaticChineseCompat.FixUiText(option.text);
                if (!string.Equals(fixedText, option.text, StringComparison.Ordinal))
                {
                    option.text = fixedText;
                    changed = true;
                }
            }
            if (changed)
            {
                dropdown.RefreshShownValue();
            }
            FixDropdownCaption(dropdown);
            EnsureDropdownSync(dropdown);
        }
    }

    private void FixDropdownCaption(TMP_Dropdown dropdown)
    {
        if (dropdown == null || dropdown.options == null || dropdown.options.Count == 0)
        {
            return;
        }
        int index = Mathf.Clamp(dropdown.value, 0, dropdown.options.Count - 1);
        TMP_Dropdown.OptionData option = dropdown.options[index];
        string expected = option != null ? StaticChineseCompat.FixUiText(option.text) : "";
        if (dropdown.captionText != null)
        {
            dropdown.captionText.enabled = true;
            EnsureTextFont(dropdown.captionText);
            if (!string.Equals(dropdown.captionText.text, expected, StringComparison.Ordinal))
            {
                dropdown.captionText.text = expected;
                dropdown.captionText.SetAllDirty();
            }
        }
        if (dropdown.captionImage != null)
        {
            dropdown.captionImage.enabled = option != null && option.image != null;
        }
    }

    private void FixDropdownCaption(Dropdown dropdown)
    {
        if (dropdown == null || dropdown.options == null || dropdown.options.Count == 0)
        {
            return;
        }
        int index = Mathf.Clamp(dropdown.value, 0, dropdown.options.Count - 1);
        Dropdown.OptionData option = dropdown.options[index];
        string expected = option != null ? StaticChineseCompat.FixUiText(option.text) : "";
        if (dropdown.captionText != null)
        {
            dropdown.captionText.enabled = true;
            if (!string.Equals(dropdown.captionText.text, expected, StringComparison.Ordinal))
            {
                dropdown.captionText.text = expected;
            }
        }
        if (dropdown.captionImage != null)
        {
            dropdown.captionImage.enabled = option != null && option.image != null;
        }
    }

    private void RepairKnownUiMaterials()
    {
        if (_uiShader == null && _spriteShader == null && _tmpShader == null)
        {
            return;
        }
        Material[] materials = Resources.FindObjectsOfTypeAll<Material>();
        int repaired = 0;
        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (material == null)
            {
                continue;
            }
            string name = BaseMaterialName(material.name);
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }
            Shader expected = null;
            if (name.IndexOf("NotoSansSC SDF Material", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                expected = _tmpShader;
            }
            else if (name.IndexOf("Default UI Material", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                expected = _uiShader;
            }
            else if (name.IndexOf("Default-Sprite", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                expected = _spriteShader;
            }
            if (expected != null && material.shader != expected)
            {
                material.shader = expected;
                repaired++;
            }
        }
        if (repaired > 0)
        {
            Debug.Log("[KKSMat] repaired UI/TMP materials count=" + repaired);
        }
    }

    private void ApplyMaterialPass()
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            if (currentCharacter != null)
            {
                ApplyCharacterMaterialsInternal(currentCharacter);
            }
            return;
        }
        Renderer[] renderers = Resources.FindObjectsOfTypeAll<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !IsCharacterRenderer(renderer))
            {
                continue;
            }
            Material[] shared = renderer.sharedMaterials;
            if (shared == null)
            {
                continue;
            }
            for (int j = 0; j < shared.Length; j++)
            {
                ApplyMaterial(shared[j]);
            }
        }
    }

    private void EnsureTextFont(TMP_Text text)
    {
        if (text == null || _tmpFont == null)
        {
            return;
        }
        TMP_FontAsset font = text.font;
        Material material = font != null ? font.material : null;
        bool broken = font == null || material == null || material.shader == null || !material.shader.isSupported;
        if (broken)
        {
            text.font = _tmpFont;
            if (_tmpFont.material != null)
            {
                text.fontSharedMaterial = _tmpFont.material;
            }
            text.SetAllDirty();
            return;
        }
        EnsureFallback(font);
        if (ContainsCjk(text.text) && HasMissingCjk(font, text.text))
        {
            text.SetAllDirty();
        }
    }

    private void ApplyActiveCanvasTextPass()
    {
        Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
        HashSet<int> seen = new HashSet<int>();
        HashSet<int> seenText = new HashSet<int>();
        HashSet<int> seenDropdown = new HashSet<int>();
        for (int c = 0; c < canvases.Length; c++)
        {
            Canvas canvas = canvases[c];
            if (canvas == null || !canvas.gameObject.activeInHierarchy || !seen.Add(canvas.GetInstanceID()))
            {
                continue;
            }
            TMP_Text[] tmpTexts = canvas.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < tmpTexts.Length; i++)
            {
                TMP_Text text = tmpTexts[i];
                if (text == null || !text.gameObject.activeInHierarchy)
                {
                    continue;
                }
                if (!seenText.Add(text.GetInstanceID()))
                {
                    continue;
                }
                EnsureTextFont(text);
                if (!string.IsNullOrEmpty(text.text))
                {
                    string fixedText = StaticChineseCompat.FixUiText(text.text);
                    if (!string.Equals(fixedText, text.text, StringComparison.Ordinal))
                    {
                        text.text = fixedText;
                        text.SetAllDirty();
                    }
                }
            }
            TMP_Dropdown[] tmpDropdowns = canvas.GetComponentsInChildren<TMP_Dropdown>(true);
            for (int i = 0; i < tmpDropdowns.Length; i++)
            {
                TMP_Dropdown dropdown = tmpDropdowns[i];
                if (dropdown == null || dropdown.options == null)
                {
                    continue;
                }
                if (!seenDropdown.Add(dropdown.GetInstanceID()))
                {
                    continue;
                }
                for (int j = 0; j < dropdown.options.Count; j++)
                {
                    TMP_Dropdown.OptionData option = dropdown.options[j];
                    if (option != null)
                    {
                        option.text = StaticChineseCompat.FixUiText(option.text);
                    }
                }
                FixDropdownCaption(dropdown);
                EnsureDropdownSync(dropdown);
            }
            if (_legacyFont != null)
            {
                Text[] texts = canvas.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    Text text = texts[i];
                    if (text == null || !text.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    if (!seenText.Add(text.GetInstanceID()))
                    {
                        continue;
                    }
                    if (text.font == null || ContainsNonAscii(text.text))
                    {
                        text.font = _legacyFont;
                    }
                    if (!string.IsNullOrEmpty(text.text))
                    {
                        string fixedText = StaticChineseCompat.FixUiText(text.text);
                        if (!string.Equals(fixedText, text.text, StringComparison.Ordinal))
                        {
                            text.text = fixedText;
                        }
                    }
                }
            }
            Dropdown[] dropdowns = canvas.GetComponentsInChildren<Dropdown>(true);
            for (int i = 0; i < dropdowns.Length; i++)
            {
                Dropdown dropdown = dropdowns[i];
                if (dropdown == null || dropdown.options == null)
                {
                    continue;
                }
                if (!seenDropdown.Add(dropdown.GetInstanceID()))
                {
                    continue;
                }
                for (int j = 0; j < dropdown.options.Count; j++)
                {
                    Dropdown.OptionData option = dropdown.options[j];
                    if (option != null)
                    {
                        option.text = StaticChineseCompat.FixUiText(option.text);
                    }
                }
                FixDropdownCaption(dropdown);
                EnsureDropdownSync(dropdown);
            }
        }
    }

    private void FixAllFontAssets()
    {
        if (_tmpShader == null)
        {
            return;
        }
        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        int shaderFixes = 0;
        int fallbackAdds = 0;
        for (int i = 0; i < fonts.Length; i++)
        {
            TMP_FontAsset font = fonts[i];
            if (font == null)
            {
                continue;
            }
            Material material = font.material;
            if (material != null && material.shader != _tmpShader)
            {
                material.shader = _tmpShader;
                shaderFixes++;
            }
            if (font != _tmpFont && EnsureFallback(font))
            {
                fallbackAdds++;
            }
        }
        if (shaderFixes > 0 || fallbackAdds > 0)
        {
            Debug.Log("[KKSTMP] font assets shaderFixes=" + shaderFixes
                + " fallbackAdds=" + fallbackAdds + " total=" + fonts.Length);
        }
    }

    private void EnsureDropdownSync(TMP_Dropdown dropdown)
    {
        if (dropdown != null && dropdown.GetComponent<DropdownCaptionSync>() == null)
        {
            dropdown.gameObject.AddComponent<DropdownCaptionSync>();
        }
    }

    private void EnsureDropdownSync(Dropdown dropdown)
    {
        if (dropdown != null && dropdown.GetComponent<DropdownCaptionSync>() == null)
        {
            dropdown.gameObject.AddComponent<DropdownCaptionSync>();
        }
    }

    public void SyncDropdownCaption(TMP_Dropdown dropdown)
    {
        FixDropdownCaption(dropdown);
    }

    public void SyncDropdownCaption(Dropdown dropdown)
    {
        FixDropdownCaption(dropdown);
    }

    private void ApplyAllLoadedCharacterMaterialsOnce()
    {
        _allMaterialsScanned = true;
        Material[] materials = Resources.FindObjectsOfTypeAll<Material>();
        int applied = 0;
        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (material == null)
            {
                continue;
            }
            string baseName = BaseMaterialName(material.name);
            if (!BaseMaterialShaders.ContainsKey(baseName)
                && !_materialShaderNames.ContainsKey(baseName))
            {
                continue;
            }
            string shaderName = FindMaterialShaderName(material);
            if (!string.IsNullOrEmpty(shaderName) && _koikanoShaders.ContainsKey(shaderName))
            {
                ApplyMaterial(material);
                applied++;
            }
        }
        if (applied > 0)
        {
            Debug.Log("[KKSMat] loaded character materials scanned=" + materials.Length + " applied=" + applied);
        }
    }

    public void FixActiveDropdownsInternal()
    {
        int fixedCount = 0;
        Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
        for (int c = 0; c < canvases.Length; c++)
        {
            Canvas canvas = canvases[c];
            if (canvas == null || !canvas.gameObject.activeInHierarchy)
            {
                continue;
            }
            TMP_Dropdown[] tmpDropdowns = canvas.GetComponentsInChildren<TMP_Dropdown>(true);
            for (int i = 0; i < tmpDropdowns.Length; i++)
            {
                TMP_Dropdown dropdown = tmpDropdowns[i];
                if (dropdown == null || dropdown.options == null)
                {
                    continue;
                }
                for (int j = 0; j < dropdown.options.Count; j++)
                {
                    TMP_Dropdown.OptionData option = dropdown.options[j];
                    if (option != null)
                    {
                        option.text = StaticChineseCompat.FixUiText(option.text);
                    }
                }
                FixDropdownCaption(dropdown);
                EnsureDropdownSync(dropdown);
                fixedCount++;
            }
            Dropdown[] legacy = canvas.GetComponentsInChildren<Dropdown>(true);
            for (int i = 0; i < legacy.Length; i++)
            {
                Dropdown dropdown = legacy[i];
                if (dropdown == null || dropdown.options == null)
                {
                    continue;
                }
                for (int j = 0; j < dropdown.options.Count; j++)
                {
                    Dropdown.OptionData option = dropdown.options[j];
                    if (option != null)
                    {
                        option.text = StaticChineseCompat.FixUiText(option.text);
                    }
                }
                FixDropdownCaption(dropdown);
                EnsureDropdownSync(dropdown);
                fixedCount++;
            }
        }
        Debug.Log("[KKSTMP] active dropdowns fixed=" + fixedCount);
    }

    public void ApplyCharacterMaterialsInternal(ChaControl chaCtrl)
    {
        if (chaCtrl == null)
        {
            return;
        }
        float start = Time.realtimeSinceStartup;
        Renderer[] renderers = chaCtrl.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null)
            {
                continue;
            }
            Material[] shared = renderer.sharedMaterials;
            if (shared == null)
            {
                continue;
            }
            for (int j = 0; j < shared.Length; j++)
            {
                ApplyMaterial(shared[j]);
            }
        }
        Debug.Log("[KKSMat] character materials applied renderers=" + renderers.Length
            + " seconds=" + (Time.realtimeSinceStartup - start).ToString("0.000"));
    }

    public void ApplyMaterialExact(Material material)
    {
        ApplyMaterial(material);
    }

    private static bool IsCharacterRenderer(Renderer renderer)
    {
        if (renderer is SkinnedMeshRenderer)
        {
            return true;
        }
        string name = renderer.name.ToLowerInvariant();
        if (name.Contains("body") || name.Contains("face") || name.Contains("eye")
            || name.Contains("hair") || name.Contains("cloth") || name.Contains("head")
            || name.Contains("tongue") || name.Contains("tooth") || name.Contains("mouth")
            || name.Contains("eyebrow") || name.Contains("nose") || name.Contains("sirome")
            || name.Contains("hitomi") || name.Contains("mayuge") || name.Contains("eyeline"))
        {
            return true;
        }
        Transform parent = renderer.transform.parent;
        while (parent != null)
        {
            string pn = parent.name.ToLowerInvariant();
            if (pn.Contains("chacontrol") || pn.Contains("chara") || pn.Contains("character"))
            {
                return true;
            }
            parent = parent.parent;
        }
        return false;
    }

    private void FixCharacterMaterialColors(Renderer[] renderers = null)
    {
        if (renderers == null)
        {
            renderers = Resources.FindObjectsOfTypeAll<Renderer>();
        }
        Color skin = new Color(0.98f, 0.87f, 0.80f, 1f);
        bool foundSkin = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.gameObject.activeInHierarchy
                || !IsCharacterRenderer(renderer))
            {
                continue;
            }
            Material[] materials = renderer.sharedMaterials;
            if (materials == null)
            {
                continue;
            }
            for (int j = 0; j < materials.Length; j++)
            {
                Material material = materials[j];
                if (material == null || !material.HasProperty("_Color"))
                {
                    continue;
                }
                string name = BaseMaterialName(material.name).ToLowerInvariant();
                if (!name.Contains("body"))
                {
                    continue;
                }
                Color color = material.color;
                if (color.a > 0.5f && color.r + color.g + color.b > 0.1f)
                {
                    skin = color;
                    foundSkin = true;
                }
            }
        }
        int fixedCount = 0;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.gameObject.activeInHierarchy
                || !IsCharacterRenderer(renderer))
            {
                continue;
            }
            Material[] materials = renderer.sharedMaterials;
            if (materials == null)
            {
                continue;
            }
            for (int j = 0; j < materials.Length; j++)
            {
                Material material = materials[j];
                if (material == null || !material.HasProperty("_Color"))
                {
                    continue;
                }
                string name = BaseMaterialName(material.name).ToLowerInvariant();
                if (!name.Contains("body"))
                {
                    continue;
                }
                if (material.color.a <= 0.01f)
                {
                    material.SetColor("_Color", skin);
                    if (material.HasProperty("_Cutoff"))
                    {
                        material.SetFloat("_Cutoff", 0.001f);
                    }
                    fixedCount++;
                }
            }
        }
        if (fixedCount > 0)
        {
            Debug.Log("[KKSMat] repaired transparent body/face colors count=" + fixedCount
                + " skin=" + skin + " foundSkin=" + foundSkin);
        }
    }

    private static bool IsVisibleText(TMP_Text text)
    {
        if (text == null || !text.gameObject.activeInHierarchy || !text.enabled
            || text.color.a <= 0.01f)
        {
            return false;
        }
        Transform t = text.transform;
        while (t != null)
        {
            CanvasGroup group = t.GetComponent<CanvasGroup>();
            if (group != null && group.enabled && group.alpha <= 0.01f)
            {
                return false;
            }
            t = t.parent;
        }
        return true;
    }

    private static bool IsVisibleText(Text text)
    {
        if (text == null || !text.gameObject.activeInHierarchy || !text.enabled
            || text.color.a <= 0.01f)
        {
            return false;
        }
        Transform t = text.transform;
        while (t != null)
        {
            CanvasGroup group = t.GetComponent<CanvasGroup>();
            if (group != null && group.enabled && group.alpha <= 0.01f)
            {
                return false;
            }
            t = t.parent;
        }
        return true;
    }

    private void ApplyText(TMP_Text text)
    {
        if (text == null || _tmpFont == null)
        {
            return;
        }
        TMP_FontAsset font = text.font;
        Material material = text.fontSharedMaterial;
        bool brokenFont = font == null || (font.material != null && IsBrokenMaterial(font.material));
        bool brokenMaterial = IsBrokenMaterial(material);
        bool nonAscii = ContainsNonAscii(text.text);
        bool mustUseNoto = font != _tmpFont
            && (brokenFont || brokenMaterial || nonAscii || font != null && !HasAnyCjk(font));

        if (font == _tmpFont && (material == null || brokenMaterial))
        {
            mustUseNoto = true;
        }

        if (mustUseNoto)
        {
            if (brokenFont || brokenMaterial || nonAscii)
            {
                int id = text.GetInstanceID();
                if (_loggedTexts.Add(id))
                {
                    Debug.Log("[KKSTMP] repair name=" + text.name
                        + " font=" + (font != null ? font.name : "null")
                        + " mat=" + (material != null ? material.name : "null")
                        + " shader=" + (material != null && material.shader != null ? material.shader.name : "null")
                        + " text=" + ShortText(text.text));
                }
            }
            text.font = _tmpFont;
            if (_tmpFont.material != null)
            {
                text.fontSharedMaterial = _tmpFont.material;
            }
            text.SetAllDirty();
            return;
        }

        bool missing = HasMissingCjk(font, text.text);
        EnsureFallback(font);
        if (missing)
        {
            text.SetAllDirty();
        }
    }

    private static string ShortText(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }
        value = value.Replace("\n", " ");
        return value.Length <= 40 ? value : value.Substring(0, 40);
    }

    private static bool ContainsNonAscii(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (c > 0x7f)
            {
                return true;
            }
        }
        return false;
    }

    private static bool ContainsCjk(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }
        for (int i = 0; i < value.Length; i++)
        {
            if (IsCjk(value[i]))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsCjk(char c)
    {
        return (c >= 0x3400 && c <= 0x9fff) || (c >= 0xf900 && c <= 0xfaff)
            || (c >= 0x3040 && c <= 0x30ff) || (c >= 0x31f0 && c <= 0x31ff)
            || (c >= 0xff66 && c <= 0xff9d);
    }

    private static bool HasMissingCjk(TMP_FontAsset font, string value)
    {
        if (font == null || string.IsNullOrEmpty(value))
        {
            return false;
        }
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (IsCjk(c) && !font.HasCharacter(c))
            {
                return true;
            }
        }
        return false;
    }

    private static bool HasAnyCjk(TMP_FontAsset font)
    {
        return font != null && (font.HasCharacter('中') || font.HasCharacter('漢') || font.HasCharacter('あ'));
    }

    private bool EnsureFallback(TMP_FontAsset font)
    {
        if (_tmpFont == null || font == null || font == _tmpFont)
        {
            return false;
        }
        if (_tmpFont.fallbackFontAssetTable != null
            && _tmpFont.fallbackFontAssetTable.Contains(font))
        {
            return false;
        }
        List<TMP_FontAsset> fallbacks = font.fallbackFontAssetTable;
        if (fallbacks == null)
        {
            fallbacks = new List<TMP_FontAsset>();
            font.fallbackFontAssetTable = fallbacks;
        }
        if (!fallbacks.Contains(_tmpFont))
        {
            fallbacks.Add(_tmpFont);
            return true;
        }
        return false;
    }

    private static bool IsBrokenMaterial(Material material)
    {
        return material == null || material.shader == null || !material.shader.isSupported;
    }

    public static string GetExpectedShaderName(Material material)
    {
        StaticChineseCompatBehaviour compat = Instance;
        if (compat == null || material == null)
        {
            return "";
        }
        return compat.FindMaterialShaderName(material);
    }

    private void ApplyMaterial(Material material)
    {
        if (material == null)
        {
            return;
        }
        if (IsUiMaterial(material))
        {
            return;
        }
        string baseName = BaseMaterialName(material.name);
        if (!IsCharacterMaterialName(baseName))
        {
            return;
        }
        Shader current = material.shader;
        string originalShader = FindMaterialShaderName(material);
        if (string.IsNullOrEmpty(originalShader))
        {
            return;
        }
        Shader target;
        if (!_koikanoShaders.TryGetValue(originalShader, out target) || target == null)
        {
            if (_materialLogCount < 60)
            {
                _materialLogCount++;
                UnityEngine.Debug.LogError("[KKSMat] no ported shader for " + material.name
                    + " original=" + originalShader);
            }
            return;
        }
        if (current == target)
        {
            return;
        }
        int id = material.GetInstanceID();
        material.shader = target;
        _checkedMaterials.Add(id);
        if (_materialLogCount < 60)
        {
            _materialLogCount++;
            UnityEngine.Debug.Log("[KKSMat] " + material.name + " -> " + target.name
                + " (original=" + originalShader + ")");
        }
    }

    private void LoadMaterialShaderMap()
    {
        TextAsset map = Resources.Load<TextAsset>("chara_shader_map");
        if (map == null)
        {
            UnityEngine.Debug.LogError("StaticChineseCompat: chara_shader_map is not loadable");
            return;
        }
        string[] lines = map.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            int split = line.IndexOf('=');
            if (split <= 0 || split >= line.Length - 1)
            {
                continue;
            }
            _materialShaderNames[line.Substring(0, split)] = line.Substring(split + 1);
        }
        UnityEngine.Debug.Log("[KKSMat] character material shader map loaded: " + _materialShaderNames.Count);
    }

    private void LoadKoikanoShaders()
    {
        string[] files = new string[]
        {
            "Koikano_main_skin", "Koikano_low_skin",
            "Koikano_main_clothes_opaque", "Koikano_low_clothes_opaque",
            "Koikano_main_clothes_alpha", "Koikano_low_clothes_alpha",
            "Koikano_main_clothes_item", "Koikano_main_clothes_item_glasses",
            "Koikano_main_clothes_emblem", "Koikano_main_eye", "Koikano_main_eyew",
            "Koikano_main_eyew_back",
            "Koikano_main_eyeb", "Koikano_main_nose",
            "Koikano_hair_main_sun_front", "Koikano_hair_main_low_sun",
            "Koikano_main_add", "Koikano_create_skinface", "Koikano_create_skinbody",
            "Koikano_create_eye", "Koikano_create_eyew", "Koikano_create_topN",
            "ShaderForge_create_hair", "ShaderForge_main_opaque",
            "Koikano_hair_main_sun", "Koikano_main_clothes_matcap",
            "Koikano_main_color", "Koikano_main_item_map",
            "Koikano_sub_add_cullfront", "Koikano_sub_effect_cutout",
            "Koikano_sub_effect_transparent", "Koikano_sub_liquid",
            "Koikano_sub_texture_animation", "Koikano_sub_texture_cutout",
            "Koikano_sub_texture_subblendcutout"
        };
        for (int i = 0; i < files.Length; i++)
        {
            Shader shader = Resources.Load<Shader>("shaders/koikano/" + files[i]);
            if (shader == null)
            {
                UnityEngine.Debug.LogError("[KKSMat] missing Koikano shader " + files[i]);
                continue;
            }
            if (!_koikanoShaders.ContainsKey(shader.name))
            {
                _koikanoShaders[shader.name] = shader;
            }
        }
        UnityEngine.Debug.Log("[KKSMat] Koikano Android shaders loaded=" + _koikanoShaders.Count);
    }

    private string FindMaterialShaderName(Material material)
    {
        if (IsUiMaterial(material))
        {
            return "";
        }
        string baseName = BaseMaterialName(material.name);
        string expected;
        if (BaseMaterialShaders.TryGetValue(baseName, out expected))
        {
            return expected;
        }
        if (_materialShaderNames.TryGetValue(baseName, out expected))
        {
            return expected;
        }
        return InferMaterialShaderName(baseName);
    }

    private static string BaseMaterialName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }
        int instance = name.IndexOf(" (Instance)", StringComparison.Ordinal);
        if (instance < 0)
        {
            instance = name.IndexOf(" (Clone)", StringComparison.Ordinal);
        }
        return instance >= 0 ? name.Substring(0, instance) : name;
    }

    private static string InferMaterialShaderName(string name)
    {
        string lower = name.ToLowerInvariant();
        if (!IsCharacterMaterialName(name))
        {
            return "";
        }
        if (lower.Contains("face_create")) return "Koikano/create_skinface";
        if (lower.Contains("body_create")) return "Koikano/create_skinbody";
        if (lower.Contains("eyewhite_create")) return "Koikano/create_eyew";
        if (lower.Contains("eye_create")) return "Koikano/create_eye";
        if (lower.Contains("hair_create")) return "Shader Forge/create_hair";
        if (lower.Contains("clothesn_create")) return "Koikano/create_topN";
        if (lower.Contains("hitomi")) return "Koikano/main_eye";
        if (lower.Contains("eyewhite")) return "Koikano/main_eyew";
        if (lower.Contains("eye")) return "Koikano/main_eye";
        if (lower.Contains("sirome"))
            return "Koikano/main_eyew_back";
        if (lower.Contains("eyeline"))
            return "Koikano/main_eyew";
        if (lower.Contains("mayuge") || lower.Contains("eyebrow")) return "Koikano/main_eyeb";
        if (lower.Contains("nose")) return "Koikano/main_nose";
        if (lower.Contains("face") || lower.Contains("body") || lower.Contains("skin"))
            return "Koikano/main_skin";
        if (lower.Contains("hair")) return "Koikano/hair_main_sun_front";
        if (lower.Contains("add") || lower.Contains("glow")) return "Koikano/main_add";
        if (lower.Contains("item") || lower.Contains("acc") || lower.Contains("acs"))
            return "Koikano/main_clothes_item";
        if (lower.Contains("cloth") || lower.Contains("top") || lower.Contains("bot")
            || lower.Contains("bra") || lower.Contains("shoe") || lower.Contains("sock")
            || lower.Contains("shorts") || lower.Contains("skirt") || lower.Contains("pants"))
            return lower.Contains("low") ? "Koikano/low_clothes_opaque" : "Koikano/main_clothes_opaque";
        return "";
    }

    private static bool IsCharacterMaterialName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }
        string lower = name.ToLowerInvariant();
        if (lower.StartsWith("stencil", StringComparison.Ordinal)
            || lower.StartsWith("default ", StringComparison.Ordinal)
            || lower.Contains("notosans")
            || lower.StartsWith("matconfigrt", StringComparison.Ordinal))
        {
            return false;
        }
        if (lower.StartsWith("matconfig", StringComparison.Ordinal))
        {
            return true;
        }
        return lower.StartsWith("cf_m_", StringComparison.Ordinal)
            || lower.StartsWith("cm_m_", StringComparison.Ordinal)
            || lower.StartsWith("acs_", StringComparison.Ordinal)
            || lower.StartsWith("m_acs", StringComparison.Ordinal)
            || lower.StartsWith("bat_", StringComparison.Ordinal)
            || lower.StartsWith("cf_hair", StringComparison.Ordinal)
            || lower.StartsWith("bo_hair", StringComparison.Ordinal)
            || lower.StartsWith("cpo_", StringComparison.Ordinal)
            || lower.StartsWith("vch_", StringComparison.Ordinal)
            || lower.StartsWith("cf_face", StringComparison.Ordinal)
            || lower.StartsWith("cf_body", StringComparison.Ordinal);
    }

    private static bool IsUiMaterial(Material material)
    {
        if (material == null)
        {
            return false;
        }
        string name = BaseMaterialName(material.name);
        if (!string.IsNullOrEmpty(name))
        {
            string lower = name.ToLowerInvariant();
            if (lower.StartsWith("stencil ", StringComparison.Ordinal)
                || lower.Contains("notosanssc sdf material")
                || lower.Contains("default ui material")
                || lower.Contains("default-sprite")
                || lower.Contains("tmp_sdf"))
            {
                return true;
            }
        }
        Shader shader = material.shader;
        if (shader != null && !string.IsNullOrEmpty(shader.name))
        {
            string shaderName = shader.name;
            if (shaderName.StartsWith("UI/", StringComparison.Ordinal)
                || shaderName.StartsWith("TextMeshPro/", StringComparison.Ordinal)
                || shaderName.StartsWith("Sprites/", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private void DisableBrokenPostEffects()
    {
        BloomAndFlares[] blooms = Resources.FindObjectsOfTypeAll<BloomAndFlares>();
        for (int i = 0; i < blooms.Length; i++)
        {
            BloomAndFlares bloom = blooms[i];
            if (bloom != null && bloom.enabled)
            {
                bloom.enabled = false;
            }
        }
        AmplifyColorBase[] colors = Resources.FindObjectsOfTypeAll<AmplifyColorBase>();
        for (int i = 0; i < colors.Length; i++)
        {
            AmplifyColorBase color = colors[i];
            if (color != null && color.enabled)
            {
                color.enabled = false;
            }
        }
        PostEffectsBase[] postEffects = Resources.FindObjectsOfTypeAll<PostEffectsBase>();
        for (int i = 0; i < postEffects.Length; i++)
        {
            PostEffectsBase effect = postEffects[i];
            if (effect != null && effect.enabled)
            {
                effect.enabled = false;
            }
        }
    }

}

public class DropdownCaptionSync : MonoBehaviour
{
    private TMP_Dropdown _tmpDropdown;
    private Dropdown _legacyDropdown;

    private void Awake()
    {
        _tmpDropdown = GetComponent<TMP_Dropdown>();
        _legacyDropdown = GetComponent<Dropdown>();
    }

    private void OnEnable()
    {
        Sync();
    }

    private void LateUpdate()
    {
        Sync();
    }

    private void Sync()
    {
        StaticChineseCompatBehaviour compat = StaticChineseCompatBehaviour.FindCompatBehaviour();
        if (compat != null)
        {
            if (_tmpDropdown != null)
            {
                compat.SyncDropdownCaption(_tmpDropdown);
            }
            else if (_legacyDropdown != null)
            {
                compat.SyncDropdownCaption(_legacyDropdown);
            }
        }
    }
}
