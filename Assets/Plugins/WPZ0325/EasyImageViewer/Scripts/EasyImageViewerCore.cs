using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WPZ0325.EasyImageViewer
{
    /// <summary>
    /// EasyImageViewer 查看器核心控制器：挂在 Canvas-image viewer 预制体根节点，
    /// 负责图片显示、放大倍率、旋转翻转、复位与关闭，所有 UI 组件需在 Inspector 中手动拖拽绑定
    /// </summary>
    public class EasyImageViewerCore : MonoBehaviour
    {
        #region 序列化字段

        [Header("参数配置")]
        [Tooltip("查看器参数配置（可空，空则使用内置默认值：0.1~10 倍，初始 1 倍）")]
        [SerializeField] EasyImageViewerSetting _setting;

        [Header("组件绑定（请手动拖拽）")]
        [Tooltip("图片显示组件")]
        [SerializeField] RawImage _rawImage;
        [Tooltip("放大倍率滑条")]
        [SerializeField] Slider _slider;
        [Tooltip("当前倍率文本")]
        [SerializeField] TMP_Text _scaleText;
        [Tooltip("顺时针旋转按钮")]
        [SerializeField] Button _buttonRotateCW;
        [Tooltip("逆时针旋转按钮")]
        [SerializeField] Button _buttonRotateCCW;
        [Tooltip("水平翻转按钮")]
        [SerializeField] Button _buttonFlipH;
        [Tooltip("垂直翻转按钮")]
        [SerializeField] Button _buttonFlipV;
        [Tooltip("恢复初始状态按钮")]
        [SerializeField] Button _buttonReset;
        [Tooltip("关闭按钮")]
        [SerializeField] Button _buttonClose;

        [Header("小地图可视化（请手动拖拽）")]
        [Tooltip("小地图图片本体（Image map image body）")]
        [SerializeField] Image _mapBody;
        [Tooltip("小地图可视区域指示框（Image map image show region）")]
        [SerializeField] RawImage _mapShow;
        [Tooltip("查看器滚动视图")]
        [SerializeField] ScrollRect _scrollRect;
        [Tooltip("面板显隐控制（Panel 上的 Canvas Group）")]
        [SerializeField] CanvasGroup _panelCanvasGroup;

        #endregion

        #region 静态实例

        /// <summary>
        /// 场景中的唯一查看器实例（一个场景禁止放置多个实例）
        /// </summary>
        private static EasyImageViewerCore _instance;

        #endregion

        #region 参数缓存

        private float _minZoom;
        private float _maxZoom;
        private float _initialZoom;

        #endregion

        #region 查看状态

        /// <summary>
        /// 图片原始像素尺寸（打开图片时记录，倍率通过宽高值调整）
        /// </summary>
        private Vector2 _baseSize;
        /// <summary>
        /// 当前放大倍率
        /// </summary>
        private float _zoomRatio = 1.0f;
        /// <summary>
        /// 当前旋转角度（度，0/90/180/270）
        /// </summary>
        private float _rotationZ = 0.0f;
        /// <summary>
        /// 是否水平翻转
        /// </summary>
        private bool _flipX = false;
        /// <summary>
        /// 是否垂直翻转
        /// </summary>
        private bool _flipY = false;
        /// <summary>
        /// 小地图图片本体当前显示的动态 Sprite（打开图片时创建）
        /// </summary>
        private Sprite _mapBodySprite = null;

        #endregion

        #region 生命周期

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Debug.LogError("[EasyImageViewer] 场景中已存在 EasyImageViewerCore 实例，一个场景仅允许一个查看器，多余实例已销毁");
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void Start()
        {
            if (!CheckComponentsBound())
            {
                return;
            }

            _minZoom = _setting != null ? _setting.MinZoom : 0.1f;
            _maxZoom = _setting != null ? _setting.MaxZoom : 10.0f;
            _initialZoom = _setting != null ? _setting.InitialZoom : 1.0f;

            _slider.minValue = _minZoom;
            _slider.maxValue = _maxZoom;

            // Content 尺寸由代码按图片视觉包围盒控制，禁用自动适配
            ContentSizeFitter contentFitter = _scrollRect.content.GetComponent<ContentSizeFitter>();
            if (contentFitter != null)
            {
                contentFitter.enabled = false;
            }

            BindEvents();
            ApplyTransform();

            SetPanelVisible(false);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
            DestroyMapBodySprite();
        }

        #endregion

        #region 组件校验与事件绑定

        /// <summary>
        /// 校验必填组件是否已全部在 Inspector 中手动拖拽绑定，缺失时返回 false 并提示
        /// </summary>
        /// <returns></returns>
        private bool CheckComponentsBound()
        {
            if (_rawImage == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _rawImage（图片显示组件）"); return false; }
            if (_slider == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _slider（放大倍率滑条）"); return false; }
            if (_scaleText == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _scaleText（当前倍率文本）"); return false; }
            if (_buttonRotateCW == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _buttonRotateCW（顺时针旋转按钮）"); return false; }
            if (_buttonRotateCCW == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _buttonRotateCCW（逆时针旋转按钮）"); return false; }
            if (_buttonFlipH == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _buttonFlipH（水平翻转按钮）"); return false; }
            if (_buttonFlipV == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _buttonFlipV（垂直翻转按钮）"); return false; }
            if (_buttonReset == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _buttonReset（恢复初始状态按钮）"); return false; }
            if (_buttonClose == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _buttonClose（关闭按钮）"); return false; }
            if (_mapBody == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _mapBody（小地图图片本体）"); return false; }
            if (_mapShow == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _mapShow（小地图可视区域指示框）"); return false; }
            if (_panelCanvasGroup == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _panelCanvasGroup（面板显隐控制）"); return false; }
            if (_scrollRect == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _scrollRect（查看器滚动视图）"); return false; }
            return true;
        }

        /// <summary>
        /// 绑定滑条与全部按钮事件
        /// </summary>
        private void BindEvents()
        {
            _slider.onValueChanged.AddListener(OnSliderValueChanged);
            _buttonRotateCW.onClick.AddListener(RotateCW);
            _buttonRotateCCW.onClick.AddListener(RotateCCW);
            _buttonFlipH.onClick.AddListener(FlipHorizontal);
            _buttonFlipV.onClick.AddListener(FlipVertical);
            _buttonReset.onClick.AddListener(ResetView);
            _buttonClose.onClick.AddListener(Close);
            _scrollRect.onValueChanged.AddListener(OnScrollValueChanged);
        }

        #endregion

        #region 公有接口

        /// <summary>
        /// 打开查看器显示指定纹理：按纹理原始像素尺寸呈现，倍率恢复初始值
        /// </summary>
        /// <param name="texture"></param>
        public void Open(Texture2D texture)
        {
            if (texture == null)
            {
                Debug.LogError("[EasyImageViewer] Open 传入纹理为空");
                return;
            }
            if (_rawImage == null)
            {
                Debug.LogError("[EasyImageViewer] _rawImage 未绑定，无法打开查看器");
                return;
            }
            if (_mapBody == null)
            {
                Debug.LogError("[EasyImageViewer] _mapBody 未绑定，无法打开查看器");
                return;
            }

            _rawImage.texture = texture;
            _baseSize = new Vector2(texture.width, texture.height);

            DestroyMapBodySprite();
            _mapBodySprite = Sprite.Create(texture, new Rect(0.0f, 0.0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            _mapBody.sprite = _mapBodySprite;

            // 显示面板并重置视图：content 位置直接置零居中（锚点中心对齐，与 ScrollRect 缓存 bounds 无关）
            SetPanelVisible(true);
            _scrollRect.content.anchoredPosition = Vector2.zero;
            ResetView();
        }

        #endregion

        #region 查看操作

        /// <summary>
        /// 顺时针旋转 90 度
        /// </summary>
        private void RotateCW()
        {
            _rotationZ += 90.0f;
            if (_rotationZ >= 360.0f)
            {
                _rotationZ -= 360.0f;
            }
            ApplyTransform();
        }

        /// <summary>
        /// 逆时针旋转 90 度
        /// </summary>
        private void RotateCCW()
        {
            _rotationZ -= 90.0f;
            if (_rotationZ < 0.0f)
            {
                _rotationZ += 360.0f;
            }
            ApplyTransform();
        }

        /// <summary>
        /// 水平翻转
        /// </summary>
        private void FlipHorizontal()
        {
            _flipX = !_flipX;
            ApplyTransform();
        }

        /// <summary>
        /// 垂直翻转
        /// </summary>
        private void FlipVertical()
        {
            _flipY = !_flipY;
            ApplyTransform();
        }

        /// <summary>
        /// 恢复初始状态：初始倍率、无旋转、无翻转
        /// </summary>
        private void ResetView()
        {
            _zoomRatio = _initialZoom;
            _rotationZ = 0.0f;
            _flipX = false;
            _flipY = false;
            ApplyTransform();
        }

        /// <summary>
        /// 关闭查看器
        /// </summary>
        private void Close()
        {
            SetPanelVisible(false);
        }

        /// <summary>
        /// 面板显隐控制：通过 Canvas Group 的透明度与交互开关实现，面板保持激活状态
        /// </summary>
        /// <param name="visible"></param>
        private void SetPanelVisible(bool visible)
        {
            if (_panelCanvasGroup == null)
            {
                return;
            }
            _panelCanvasGroup.alpha = visible ? 1.0f : 0.0f;
            _panelCanvasGroup.interactable = visible;
            _panelCanvasGroup.blocksRaycasts = visible;
        }

        /// <summary>
        /// 滑条倍率变化回调
        /// </summary>
        /// <param name="value"></param>
        private void OnSliderValueChanged(float value)
        {
            _zoomRatio = value;
            ApplyTransform();
        }

        /// <summary>
        /// 将倍率/旋转/翻转组合应用到图片：
        /// 倍率通过宽高值 sizeDelta 实现，图片 sizeDelta 恒为原始比例（旋转不交换，避免布局变形），
        /// 旋转由 localRotation 负责，Content 尺寸手动设置为旋转后的视觉包围盒保证滚动范围正确
        /// </summary>
        private void ApplyTransform()
        {
            bool isRotated = _rotationZ == 90.0f || _rotationZ == 270.0f;
            float baseWidth = _baseSize.x * _zoomRatio;
            float baseHeight = _baseSize.y * _zoomRatio;

            _rawImage.rectTransform.sizeDelta = new Vector2(baseWidth, baseHeight);
            _rawImage.rectTransform.localRotation = Quaternion.Euler(0.0f, 0.0f, _rotationZ);
            _rawImage.rectTransform.localScale = new Vector3(_flipX ? -1.0f : 1.0f, _flipY ? -1.0f : 1.0f, 1.0f);

            // Content 尺寸 = 旋转后的视觉包围盒（滚动范围与视觉一致）
            float contentWidth = isRotated ? baseHeight : baseWidth;
            float contentHeight = isRotated ? baseWidth : baseHeight;
            _scrollRect.content.sizeDelta = new Vector2(contentWidth, contentHeight);

            _slider.SetValueWithoutNotify(_zoomRatio);
            _scaleText.text = $"x{_zoomRatio:0.0}";

            SyncMap();
        }

        #endregion

        #region 小地图可视化

        /// <summary>
        /// 同步小地图：图片本体按图片尺寸等比适配到背景区域并跟随主图旋转翻转，
        /// 可视区域指示框抵消旋转与翻转保持水平并刷新位置
        /// </summary>
        private void SyncMap()
        {
            if (_mapBody == null || _mapShow == null)
            {
                return;
            }

            Vector2 imageSize = _rawImage.rectTransform.sizeDelta;
            if (imageSize.x > 0.0f && imageSize.y > 0.0f)
            {
                RectTransform parentRect = _mapBody.rectTransform.parent as RectTransform;
                Vector2 mapAreaSize = parentRect != null ? parentRect.rect.size : imageSize;

                // 适配比例基于旋转后的视觉尺寸，本体尺寸用本地尺寸（旋转前）保证视觉一致
                bool isRotated = _rotationZ == 90.0f || _rotationZ == 270.0f;
                float visualWidth = isRotated ? imageSize.y : imageSize.x;
                float visualHeight = isRotated ? imageSize.x : imageSize.y;
                float bodyScale = Mathf.Min(mapAreaSize.x / visualWidth, mapAreaSize.y / visualHeight);
                _mapBody.rectTransform.sizeDelta = new Vector2(imageSize.x * bodyScale, imageSize.y * bodyScale);
            }

            _mapBody.rectTransform.localRotation = _rawImage.rectTransform.localRotation;
            _mapBody.rectTransform.localScale = _rawImage.rectTransform.localScale;
            _mapShow.rectTransform.localRotation = Quaternion.Euler(0.0f, 0.0f, -_rotationZ);

            UpdateMapShow();
        }

        /// <summary>
        /// 滚动视图位置变化回调：刷新可视区域指示框
        /// </summary>
        /// <param name="normalizedPosition"></param>
        private void OnScrollValueChanged(Vector2 normalizedPosition)
        {
            UpdateMapShow();
        }

        /// <summary>
        /// 刷新可视区域指示框：以图片尺寸为基准，白框表示可视区域与图片的交集，
        /// 图片小于视口的方向上白框贴齐图片边界；旋转时交集按视觉包围盒计算，并换算回图片本体布局坐标
        /// </summary>
        private void UpdateMapShow()
        {
            if (_mapBody == null || _mapShow == null || _scrollRect == null)
            {
                return;
            }

            Vector2 imageSize = _rawImage.rectTransform.sizeDelta;
            Vector2 bodySize = _mapBody.rectTransform.sizeDelta;
            if (imageSize.x <= 0.0f || imageSize.y <= 0.0f || bodySize.x <= 0.0f || bodySize.y <= 0.0f)
            {
                return;
            }

            float bodyScale = bodySize.x / imageSize.x;
            Vector2 viewportSize = _scrollRect.viewport.rect.size;
            Vector2 contentPosition = _scrollRect.content.anchoredPosition;

            // 旋转后的视觉包围盒尺寸（中心仍为图片中心）
            bool isRotated = _rotationZ == 90.0f || _rotationZ == 270.0f;
            float visualWidth = isRotated ? imageSize.y : imageSize.x;
            float visualHeight = isRotated ? imageSize.x : imageSize.y;

            // 以视口中心为原点：图片视觉包围盒与视口矩形的交集即可视区域
            float imageLeft = contentPosition.x - visualWidth * 0.5f;
            float imageRight = contentPosition.x + visualWidth * 0.5f;
            float imageBottom = contentPosition.y - visualHeight * 0.5f;
            float imageTop = contentPosition.y + visualHeight * 0.5f;

            float viewHalfWidth = viewportSize.x * 0.5f;
            float viewHalfHeight = viewportSize.y * 0.5f;
            float visibleLeft = Mathf.Max(imageLeft, -viewHalfWidth);
            float visibleRight = Mathf.Min(imageRight, viewHalfWidth);
            float visibleBottom = Mathf.Max(imageBottom, -viewHalfHeight);
            float visibleTop = Mathf.Min(imageTop, viewHalfHeight);
            float visibleWidth = Mathf.Max(0.0f, visibleRight - visibleLeft);
            float visibleHeight = Mathf.Max(0.0f, visibleTop - visibleBottom);

            // 白框在视觉坐标系中的尺寸与中心（相对图片中心）
            float showVisualWidth = visibleWidth * bodyScale;
            float showVisualHeight = visibleHeight * bodyScale;
            float showVisualX = ((visibleLeft + visibleRight) * 0.5f - contentPosition.x) * bodyScale;
            float showVisualY = ((visibleTop + visibleBottom) * 0.5f - contentPosition.y) * bodyScale;

            // 翻转镜像因子：图片本体翻转后白框布局坐标需同步镜像
            float flipFactorX = _flipX ? -1.0f : 1.0f;
            float flipFactorY = _flipY ? -1.0f : 1.0f;

            // 换算为图片本体布局坐标（先抵消旋转，再抵消翻转，白框视觉保持水平）
            if (_rotationZ == 90.0f)
            {
                _mapShow.rectTransform.sizeDelta = new Vector2(showVisualHeight, showVisualWidth);
                _mapShow.rectTransform.anchoredPosition = new Vector2(showVisualY * flipFactorX, -showVisualX * flipFactorY);
            }
            else if (_rotationZ == 270.0f)
            {
                _mapShow.rectTransform.sizeDelta = new Vector2(showVisualHeight, showVisualWidth);
                _mapShow.rectTransform.anchoredPosition = new Vector2(-showVisualY * flipFactorX, showVisualX * flipFactorY);
            }
            else if (_rotationZ == 180.0f)
            {
                _mapShow.rectTransform.sizeDelta = new Vector2(showVisualWidth, showVisualHeight);
                _mapShow.rectTransform.anchoredPosition = new Vector2(-showVisualX * flipFactorX, -showVisualY * flipFactorY);
            }
            else
            {
                _mapShow.rectTransform.sizeDelta = new Vector2(showVisualWidth, showVisualHeight);
                _mapShow.rectTransform.anchoredPosition = new Vector2(showVisualX * flipFactorX, showVisualY * flipFactorY);
            }
        }

        /// <summary>
        /// 销毁小地图动态 Sprite：运行时用 Destroy，编辑器下用 DestroyImmediate
        /// </summary>
        private void DestroyMapBodySprite()
        {
            if (_mapBodySprite == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Destroy(_mapBodySprite);
            }
            else
            {
                DestroyImmediate(_mapBodySprite);
            }
            _mapBodySprite = null;
        }

        #endregion
    }
}
