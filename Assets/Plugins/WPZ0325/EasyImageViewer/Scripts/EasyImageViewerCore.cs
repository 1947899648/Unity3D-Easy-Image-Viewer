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

        [Header("小地图导航（请手动拖拽）")]
        [Tooltip("小地图整图显示组件（Image map all）")]
        [SerializeField] RawImage _mapAll;
        [Tooltip("小地图可视区域指示框（Image map show）")]
        [SerializeField] RawImage _mapShow;
        [Tooltip("查看器滚动视图")]
        [SerializeField] ScrollRect _scrollRect;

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

            BindEvents();
            ApplyTransform();

            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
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
            if (_mapAll == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _mapAll（小地图整图显示组件）"); return false; }
            if (_mapShow == null) { Debug.LogError("[EasyImageViewer] 请手动指定 _mapShow（小地图可视区域指示框）"); return false; }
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
        public void Open(Texture texture)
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
            if (_mapAll == null)
            {
                Debug.LogError("[EasyImageViewer] _mapAll 未绑定，无法打开查看器");
                return;
            }

            _rawImage.texture = texture;
            _baseSize = new Vector2(texture.width, texture.height);
            _mapAll.texture = texture;

            ResetView();
            _scrollRect.normalizedPosition = new Vector2(0.5f, 0.5f);
            gameObject.SetActive(true);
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
            gameObject.SetActive(false);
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
        /// 倍率通过宽高值 sizeDelta 实现（保证 ScrollView 的 Content 尺寸随图片变化），
        /// 旋转 90/270 度时交换宽高值使布局与视觉一致，localScale 仅负责翻转镜像（不参与尺寸计算）
        /// </summary>
        private void ApplyTransform()
        {
            bool isRotated = _rotationZ == 90.0f || _rotationZ == 270.0f;
            float baseWidth = isRotated ? _baseSize.y : _baseSize.x;
            float baseHeight = isRotated ? _baseSize.x : _baseSize.y;

            _rawImage.rectTransform.sizeDelta = new Vector2(baseWidth * _zoomRatio, baseHeight * _zoomRatio);
            _rawImage.rectTransform.localRotation = Quaternion.Euler(0.0f, 0.0f, _rotationZ);
            _rawImage.rectTransform.localScale = new Vector3(_flipX ? -1.0f : 1.0f, _flipY ? -1.0f : 1.0f, 1.0f);

            _slider.SetValueWithoutNotify(_zoomRatio);
            _scaleText.text = $"x{_zoomRatio:0.0}";

            SyncMap();
        }

        #endregion

        #region 小地图导航

        /// <summary>
        /// 同步小地图：整图显示跟随主图的旋转与翻转，并刷新可视区域指示框
        /// </summary>
        private void SyncMap()
        {
            if (_mapAll == null || _mapShow == null)
            {
                return;
            }

            _mapAll.rectTransform.localRotation = _rawImage.rectTransform.localRotation;
            _mapAll.rectTransform.localScale = _rawImage.rectTransform.localScale;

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
        /// 刷新可视区域指示框：将当前可视区域（ScrollView 视口）映射到小地图上
        /// </summary>
        private void UpdateMapShow()
        {
            if (_mapAll == null || _mapShow == null || _scrollRect == null)
            {
                return;
            }

            Vector2 imageSize = _rawImage.rectTransform.sizeDelta;
            if (imageSize.x <= 0.0f || imageSize.y <= 0.0f)
            {
                return;
            }

            Vector2 mapSize = _mapAll.rectTransform.rect.size;
            float mapScale = Mathf.Min(mapSize.x / imageSize.x, mapSize.y / imageSize.y);
            Vector2 viewportSize = _scrollRect.viewport.rect.size;

            _mapShow.rectTransform.sizeDelta = new Vector2(viewportSize.x * mapScale, viewportSize.y * mapScale);

            Vector2 contentPosition = _scrollRect.content.anchoredPosition;
            _mapShow.rectTransform.anchoredPosition = new Vector2(
                -contentPosition.x * mapScale,
                -contentPosition.y * mapScale
            );
        }

        /// <summary>
        /// 小地图导航：将地图上的位置换算为滚动目标并跳转主图（由小地图交互组件调用）
        /// </summary>
        /// <param name="mapPosition">以 Image map all 矩形中心为原点的坐标</param>
        public void NavigateMapTo(Vector2 mapPosition)
        {
            if (_mapAll == null || _scrollRect == null)
            {
                return;
            }

            Vector2 imageSize = _rawImage.rectTransform.sizeDelta;
            if (imageSize.x <= 0.0f || imageSize.y <= 0.0f)
            {
                return;
            }

            Vector2 mapSize = _mapAll.rectTransform.rect.size;
            float mapScale = Mathf.Min(mapSize.x / imageSize.x, mapSize.y / imageSize.y);
            Vector2 viewportSize = _scrollRect.viewport.rect.size;

            float targetX = -mapPosition.x / mapScale;
            float targetY = -mapPosition.y / mapScale;

            float extentX = (imageSize.x - viewportSize.x) * 0.5f;
            float extentY = (imageSize.y - viewportSize.y) * 0.5f;
            float normalizedX = extentX > 0.0f ? Mathf.Clamp01(0.5f + targetX / (2.0f * extentX)) : 0.5f;
            float normalizedY = extentY > 0.0f ? Mathf.Clamp01(0.5f + targetY / (2.0f * extentY)) : 0.5f;

            _scrollRect.normalizedPosition = new Vector2(normalizedX, normalizedY);
        }

        #endregion
    }
}
