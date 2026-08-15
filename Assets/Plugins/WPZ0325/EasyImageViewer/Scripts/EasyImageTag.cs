using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WPZ0325.EasyImageViewer
{
    /// <summary>
    /// EasyImageViewer 标记组件触发模式
    /// </summary>
    public enum EnEasyImageTriggerMode
    {
        /// <summary>
        /// 单击触发
        /// </summary>
        Click = 0,
        /// <summary>
        /// 双击触发（单击无动作）
        /// </summary>
        DoubleClick = 1,
        /// <summary>
        /// 长按触发
        /// </summary>
        LongPress = 2,
    }

    /// <summary>
    /// EasyImageViewer 标记组件：挂在任意带 Image/RawImage 的 UI 对象上标记该图片可查看，
    /// 按触发模式（单击/双击/长按）呼出场景中的查看器并显示该 UI 组件引用的图片纹理
    /// </summary>
    public class EasyImageTag : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler
    {
        [Header("触发设置")]
        [Tooltip("触发模式：单击/双击/长按")]
        [SerializeField] EnEasyImageTriggerMode _triggerMode = EnEasyImageTriggerMode.Click;
        [Tooltip("双击触发时两次点击的最大间隔（秒）")]
        [SerializeField] float _doubleClickInterval = 0.3f;
        [Tooltip("长按触发所需时长（秒）")]
        [SerializeField] float _longPressSeconds = 0.5f;
        [Tooltip("长按期间指针移动超过该像素距离则触发失效")]
        [SerializeField] float _longPressMoveThreshold = 10.0f;

        /// <summary>
        /// 上一次单击时间（秒），-1 表示未记录
        /// </summary>
        private float _lastClickTime = -1.0f;

        /// <summary>
        /// 当前是否处于长按计时中
        /// </summary>
        private bool _isPressing = false;
        /// <summary>
        /// 本次长按是否已触发（防止重复触发）
        /// </summary>
        private bool _longPressTriggered = false;
        /// <summary>
        /// 按下时刻（秒）
        /// </summary>
        private float _pressStartTime = 0.0f;
        /// <summary>
        /// 按下时的指针编号（触摸为 fingerId，鼠标为 -1）
        /// </summary>
        private int _pressPointerId = -1;
        /// <summary>
        /// 按下时的指针屏幕位置
        /// </summary>
        private Vector2 _pressScreenPosition = Vector2.zero;

        private void Update()
        {
            if (_triggerMode != EnEasyImageTriggerMode.LongPress)
            {
                return;
            }
            if (!_isPressing || _longPressTriggered)
            {
                return;
            }

            // 长按期间指针移动超过像素阈值则触发失效
            Vector2 currentPosition = GetPointerScreenPosition(_pressPointerId);
            if (Vector2.Distance(currentPosition, _pressScreenPosition) > _longPressMoveThreshold)
            {
                _isPressing = false;
                return;
            }

            if (Time.time - _pressStartTime >= _longPressSeconds)
            {
                _longPressTriggered = true;
                _isPressing = false;
                OpenViewer();
            }
        }

        /// <summary>
        /// 点击回调：单击模式直接触发，双击模式记录首击并在间隔内次击触发，长按模式无动作
        /// </summary>
        /// <param name="eventData"></param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_triggerMode == EnEasyImageTriggerMode.Click)
            {
                OpenViewer();
            }
            else if (_triggerMode == EnEasyImageTriggerMode.DoubleClick)
            {
                float currentTime = Time.time;
                if (_lastClickTime >= 0.0f && currentTime - _lastClickTime <= _doubleClickInterval)
                {
                    _lastClickTime = -1.0f;
                    OpenViewer();
                }
                else
                {
                    _lastClickTime = currentTime;
                }
            }
        }

        /// <summary>
        /// 按下回调：长按模式开始计时并记录指针位置
        /// </summary>
        /// <param name="eventData"></param>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (_triggerMode != EnEasyImageTriggerMode.LongPress)
            {
                return;
            }
            _isPressing = true;
            _longPressTriggered = false;
            _pressStartTime = Time.time;
            _pressPointerId = eventData.pointerId;
            _pressScreenPosition = eventData.position;
        }

        /// <summary>
        /// 抬起回调：长按模式取消计时
        /// </summary>
        /// <param name="eventData"></param>
        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressing = false;
        }

        /// <summary>
        /// 开始拖动回调：拖动（如在可滚动容器中滚动）时取消长按计时，防止误触发
        /// </summary>
        /// <param name="eventData"></param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            _isPressing = false;
        }

        /// <summary>
        /// 获取指定指针的当前屏幕位置：触摸按 fingerId 匹配，鼠标用 Input.mousePosition
        /// </summary>
        /// <param name="pointerId"></param>
        /// <returns></returns>
        private Vector2 GetPointerScreenPosition(int pointerId)
        {
            if (pointerId >= 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.fingerId == pointerId)
                    {
                        return touch.position;
                    }
                }
                return Vector2.zero;
            }
            return Input.mousePosition;
        }

        /// <summary>
        /// 呼出查看器：场景中存在 EasyImageViewerCore 实例时打开，不存在时无反应
        /// </summary>
        private void OpenViewer()
        {
            Texture2D texture = GetTexture();
            if (texture == null)
            {
                Debug.LogError($"[EasyImageViewer] {name} 上未找到可用图片纹理，请先挂载引用了纹理的 Image 或 RawImage 组件");
                return;
            }

            EasyImageViewerCore viewer = Object.FindObjectOfType(typeof(EasyImageViewerCore), true) as EasyImageViewerCore;
            if (viewer == null)
            {
                return;
            }
            viewer.Open(texture);
        }

        /// <summary>
        /// 获取所挂对象上 UI 组件引用的图片纹理：优先 RawImage.texture，其次 Image.sprite.texture
        /// </summary>
        /// <returns></returns>
        private Texture2D GetTexture()
        {
            RawImage rawImage = GetComponent<RawImage>();
            if (rawImage != null && rawImage.texture != null)
            {
                return rawImage.texture as Texture2D;
            }

            Image image = GetComponent<Image>();
            if (image != null && image.sprite != null)
            {
                return image.sprite.texture;
            }

            return null;
        }
    }
}
