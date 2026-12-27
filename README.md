# MidnightHeist

博物馆潜入 · 守卫行为树

## 打开工程

使用 Unity 2022.3.62f3c1。先补齐下列依赖，再用 Unity Hub 打开仓库根目录。等待包解析和脚本编译完成后，打开 Assets/Midnight/MidnightHeist.unity，点击 Play。

## 需要自行补齐的资源

Assets/Easy Primitive People 角色资源。请从原工程恢复 Assets/Models、Assets/Textures、Assets/Materials 和 Assets/BTree 中引用的课程资源。

公开版本未附带这些资源。请使用有权使用的原始副本并保留对应的 .meta 文件和目录结构，否则场景可能丢失引用。若导入版本的 GUID 不同，请在 Inspector 中重新绑定。内嵌的 Unity MCP 编辑器工具未随仓库分发。

## 行为树实验与游戏操作

在 MidnightHeist 中选择行为树实验，默认由两名警卫分区巡逻，小偷根据警卫视野选择等待或绕行。按 Tab 俯视，F1 查看节点和避险次数，C 接管或交还警卫，R 重开。按 B 切回基础实验，空格将余额降到 400，数字 1 和 2 切换门锁。

F9 在 MidnightHeist 和 NightGallery 两个场景之间切换。请保留 Build Settings 中这两个已启用的场景。界面切片已放入 Assets/Midnight/Resources/Engravings。编辑器的 Import UI ornaments 菜单仅用于从外部设计稿重新生成切片，正常运行无需执行。
