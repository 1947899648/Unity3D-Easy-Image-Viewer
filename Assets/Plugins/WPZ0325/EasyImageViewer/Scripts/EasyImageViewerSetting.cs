using UnityEngine;

namespace WPZ0325.EasyImageViewer
{
    /// <summary>
    /// EasyImageViewer 查看器参数配置，可控制 Canvas-image viewer 预制体相关参数
    /// </summary>
    [CreateAssetMenu(fileName = "EasyImageViewerSetting", menuName = "WPZ0325/Create SO/EasyImageViewer/EasyImageViewerSetting")]
    public class EasyImageViewerSetting : ScriptableObject
    {
        [Header("------倍率------")]
        [Tooltip("放大倍率最小值")]
        public float MinZoom = 0.1f;
        [Tooltip("放大倍率最大值")]
        public float MaxZoom = 10.0f;
        [Tooltip("打开图片时的初始倍率，1 表示图片以原始尺寸呈现")]
        public float InitialZoom = 1.0f;
    }
}
