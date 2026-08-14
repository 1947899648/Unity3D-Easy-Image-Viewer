using UnityEngine;
using UnityEngine.EventSystems;

namespace WPZ0325.EasyImageViewer
{
    /// <summary>
    /// 小地图交互组件：由用户手动挂载到 Image map all 上，
    /// 处理可视区域指示框的拖动与地图点击导航，拖动/点击均实时跳转主图
    /// </summary>
    public class EasyImageViewerMap : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerClickHandler
    {
        [Tooltip("所属查看器核心（请手动拖拽）")]
        [SerializeField] EasyImageViewerCore _viewerCore;

        /// <summary>
        /// 本次按压是否已发生拖动（拖动后不再响应点击导航）
        /// </summary>
        private bool _isDragging = false;

        /// <summary>
        /// 开始拖动指示框
        /// </summary>
        /// <param name="eventData"></param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            _isDragging = true;
            Navigate(eventData);
        }

        /// <summary>
        /// 拖动指示框过程中实时导航主图
        /// </summary>
        /// <param name="eventData"></param>
        public void OnDrag(PointerEventData eventData)
        {
            Navigate(eventData);
        }

        /// <summary>
        /// 点击小地图任意位置跳转主图（拖动结束时不触发）
        /// </summary>
        /// <param name="eventData"></param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_isDragging)
            {
                return;
            }
            Navigate(eventData);
        }

        /// <summary>
        /// 将指针位置转换为小地图本地坐标并导航
        /// </summary>
        /// <param name="eventData"></param>
        private void Navigate(PointerEventData eventData)
        {
            if (_viewerCore == null)
            {
                return;
            }

            RectTransform mapRect = transform as RectTransform;
            Vector2 localPoint = Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(mapRect, eventData.position, null, out localPoint);
            _viewerCore.NavigateMapTo(localPoint - mapRect.rect.center);
        }
    }
}
