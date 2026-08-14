# Unity3D-Easy-Image-Viewer

<p align="center">
  <a href="README.md"><b>中文</b></a> | <a href="README_EN.md"><b>English</b></a>
</p>

---

> A fast, lightweight, and simple UGUI image viewer plugin

---

<p align="center">
  <img src="overview_三种类型图片.png" alt="types" width="45%" />&nbsp;&nbsp;
  <img src="overview_图片查看效果.png" alt="overview" width="45%" />
</p>

<p align="center"><sub>Viewing Effect & Three Types of Images</sub></p>

---

## Features

- Click any UI image with a texture to summon the fullscreen viewer
- Zoom control (slider with real-time ratio display)
- Rotate 90° clockwise / counter-clockwise
- Flip horizontally / vertically
- One-click reset to initial state
- Scroll to explore any area of the image after zooming
- Minimap: normalized full-image overview + current visible area indicator (visualization only)
- Compatible with Android / PC platforms (pure UGUI, no platform differences)

---

## Quick Start

### Step 1 · Place the Viewer

Drag the prefab `Assets/Plugins/WPZ0325/EasyImageViewer/Resources/Canvas-image viewer.prefab` into the scene (**only one instance per scene is allowed**; it hides automatically at runtime and is summoned by clicking an image).

### Step 2 · Mark Viewable Images

Attach the `EasyImageTag` component to any UI object with an `Image` / `RawImage` in the scene. The image becomes "viewable": clicking it at runtime summons the viewer and displays its referenced texture.

> Note: The image texture does not need to be loaded from Resources/StreamingAssets; direct references are fine.

Run! Click a marked image to view it; buttons and slider work out of the box.

---

## Components

| Component | Where to Attach | Responsibility |
| --- | --- | --- |
| `EasyImageTag` | Any UI object with Image/RawImage | Marks an image as viewable and summons the viewer on click |
| `EasyImageViewerCore` | Viewer prefab root | Viewer core: display, zoom, rotate, flip, reset, close, minimap |
| `EasyImageViewerSetting` | ScriptableObject asset | Viewer parameter configuration |

### Setting

`EasyImageViewerSetting` (creation path: `Assets/Create/WPZ0325/Create SO/EasyImageViewer/EasyImageViewerSetting`), configurable:

| Parameter | Default | Description |
| --- | --- | --- |
| `MinZoom` | 0.1 | Minimum zoom ratio |
| `MaxZoom` | 10 | Maximum zoom ratio |
| `InitialZoom` | 1 | Initial zoom ratio when opening an image (1 = original size) |

The plugin ships with a default config asset `EasyImageViewerSetting.asset`; drag it to `_setting` directly, or built-in defaults are used if unset.
