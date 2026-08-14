using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WPZ0325.EasyImageViewer
{
    /// <summary>
    /// EasyImageViewer 标记组件：挂在任意带 Image/RawImage 的 UI 对象上标记该图片可查看，
    /// 点击时呼出场景中的查看器并显示该 UI 组件引用的图片纹理
    /// </summary>
    public class EasyImageTag : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>
        /// 点击标记图片：场景中存在 EasyImageViewerCore 实例时呼出查看器，不存在时无反应
        /// </summary>
        /// <param name="eventData"></param>
        public void OnPointerClick(PointerEventData eventData)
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
