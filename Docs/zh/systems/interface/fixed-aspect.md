# 固定画幅与界面适配

**中文** · [English](../../../en/systems/interface/fixed-aspect.md)

无论玩家把窗口拉得多宽，办公室和教学界面都按 16:9 显示。多余的空间由黑边填充，这样场景里的角色、题目和对话框保持原来的比例。

## 功能与接入

`Assets/Scripts/UI/Layout/FixedAspectLetterbox.cs` 将游戏相机画幅固定为 16:9，使不同窗口比例下的画面不被拉伸。它在首个场景加载前自动创建隐藏的常驻对象，无需为每个场景添加组件。

目标比例是代码常量 `TargetAspect = 16f / 9f`，不是 Inspector 参数。宽窗口在左右留边，窄窗口在上下留边；渲染到 RenderTexture 的相机不参与调整。

## 相机与 Canvas 的协作

1. `CalculateViewport()` 根据窗口宽高计算居中的归一化 viewport。
2. `Apply()` 在场景加载和屏幕尺寸变化时更新相机 `rect` 与 `aspect`。URP 的渲染前回调及普通相机的预裁剪回调也会同步 viewport。
3. `ApplyToOverlayCanvases()` 查找根 Canvas，将 Screen Space Overlay 改为 Screen Space Camera 并绑定主相机；已有相机模式但未绑定相机的 Canvas 也会补齐引用。World Space Canvas 保持原模式。
4. 屏幕尺寸不变时，每 0.5 秒刷新 Canvas 绑定，以接入后来创建的 UI。该刷新使用未缩放时间。

优先使用 `Camera.main`，完整应用时可回退到启用且未绑定 RenderTexture 的相机。Canvas 的 `planeDistance` 按主相机近裁剪面设置。组件禁用时注销场景和渲染回调。

## 对话框可见范围

相机留边后，Yarn 对话框由 `ChangeDialoguePosition` 在布局结束时约束到实际 Camera/Canvas 可见区域，黑条不计入可显示空间。过大的台词框和选项框可以临时缩小。定位参数和专项验证见 [Yarn 对话 UI 样式](../dialogue/yarn-ui.md#不同屏幕比例下的对话框可见区域)。

## 验证

- 在 16:9、16:10 和超宽窗口下检查画面比例、留边位置和 UI 对齐。
- 切换场景或运行中改变窗口尺寸，确认相机与后来创建的 Canvas 都使用有效画幅。
- 检查顶部长台词、选项和继续箭头完整可见；切回短内容后恢复正常尺寸。
- RenderTexture 相机和 World Space Canvas 不应被强制改成屏幕 UI。
