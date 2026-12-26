# AE: Beyond Dimensions · 更新日志 / Changelog

## AE 0.1.65

### 简体中文

- 终端指南的「自动合成」分类新增「无限水槽」页面，介绍制作配方、安装方法、流体显示和可替代的材料。
- 将鼠标悬停在无限水槽上，长按物品指南快捷键（默认 G）即可打开该页。

### English

- Added an Infinite Sink page under Autocrafting in the terminal guide. It covers the recipe, installation, fluid display and supported ingredients.
- Hover over the Infinite Sink and hold the item guide key (G by default) to open its page.

## AE 0.1.64

### 简体中文

- 新增无限水槽。装入终端工作方块栏后，手动合成和自动订单都能使用水、蜂蜜和熔岩，无需靠近液体。
- 无限水槽可替代水桶、蜂蜜桶、熔岩桶、瓶装水和瓶装蜂蜜，不消耗已有的对应物品。三种流体各显示 2,147,483,647，使用时不减少，不能直接取出。
- 修复专用服务器启用 Recipe Browser 0.12 或 0.12.0.3 时，终端手动合成和自动订单可能失败的问题。
- 修复多人模式下靠近水源仍无法合成瓶装水的问题，并修复切换队伍时的库存同步警告。

### English

- Added the Infinite Sink. Install it in a terminal station slot to supply water, honey and lava for manual crafting and automatic orders without standing near liquids.
- The sink supplies Water Buckets, Honey Buckets, Lava Buckets, Bottled Water and Bottled Honey without consuming your own items. Each fluid shows 2,147,483,647, never runs out and cannot be withdrawn directly.
- Fixed manual crafting and automatic orders failing on dedicated servers with Recipe Browser 0.12 or 0.12.0.3 enabled.
- Fixed crafting Bottled Water near water in multiplayer and inventory sync warnings when switching teams.

## AE 0.1.62

### 简体中文

- 自动合成优先使用已有材料，在可行配方中优先选择步骤较少的路线。手动指定的配方和材料仍然优先。
- 减少多模组环境下不必要的材料互转和循环合成。部分路线的材料数量溢出时，会继续查找其他可行配方。
- 联机单笔订单上限从 999 件提高到 100000 件。
- 大额订单自动分批合成，订单列表显示剩余数量。可以暂停、取消或读档后继续制作。取消时保留已完成的产物。
- 更新自动合成指南和相关提示。

### English

- Autocrafting now favors available materials and viable recipes with fewer steps. Manually selected recipes and ingredients still take priority.
- Reduced unnecessary material conversions and circular crafting chains when multiple mods are installed. If ingredient counts overflow on one route, the planner continues looking for alternatives.
- Increased the multiplayer limit from 999 to 100,000 items per order.
- Large orders now run in batches. The order list shows the remaining quantity. You can pause, cancel or resume after reloading a save. Cancelling keeps finished items.
- Updated the autocrafting guide and related tooltips.

## AE 0.1.61

### 简体中文

- 新增战斗维度。安装并启用 [Subworld Library](https://steamcommunity.com/sharedfiles/filedetails/?id=2785100219) 后，击败血肉墙即可在秘银砧或山铜砧旁用 8 个秘银锭或山铜锭、5 颗坠落之星和 10 个玻璃制作传送器。
- 可自选发光平台，双击间距数字可输入 4 至 256 格。只换平台会保留缺口，调整间距会重新铺设。进入维度后，右键传送器可切换原版或模组群落、调整昼夜或返回主世界。
- 新增量子环与量子卡。将奇点和暗黑碎块放在爆炸中心 8 格内，可合成一对同频道的量子纠缠奇点。装好量子卡后，将两颗奇点分别放入终端和量子环中心。
- 配对后可用终端快捷键跨维度存取主世界仓库。联机时请保持同一队伍，取物前留一个背包空位。合成和重铸仍需返回主世界。
- 指南新增战斗维度、量子网络和量子环搭建图。悬停物品并长按 G，可在物品提示中查看进度并打开对应条目。
- 磁卡可取消全部拾取选项，恢复普通拾取。高级卡每次合成由 4 张调整为 1 张。

### English

- Added the Battle Dimension. With [Subworld Library](https://steamcommunity.com/sharedfiles/filedetails/?id=2785100219) enabled, defeat the Wall of Flesh and craft the teleporter at a Mythril or Orichalcum Anvil using 8 Mythril or Orichalcum Bars, 5 Fallen Stars and 10 Glass.
- Choose a glowing platform and double-click the spacing to enter 4–256 tiles. Changing only the platform type preserves gaps. Changing the spacing rebuilds the platforms. Right-click the teleporter inside the dimension to select vanilla or modded biomes, change the time of day or return home.
- Added Quantum Rings and Quantum Cards. Place a Singularity and a Dark Shard within 8 tiles of an explosion’s center to create a matched pair of Quantum Entangled Singularities. Install a Quantum Card, then put one singularity in the terminal and the other in the center of the ring.
- Use the terminal hotkey to access main-world storage across dimensions. In multiplayer, stay on the same team and leave an inventory slot free for withdrawals. Return to the main world to craft or reforge.
- Added guide entries for the Battle Dimension and quantum network, including a ring assembly diagram. Hover over a supported item and hold G to see progress in its tooltip and open its guide entry.
- Clear all Magnet Card pickup options to restore normal pickup. Advanced Cards now yield 1 per craft, down from 4.

## AE 0.1.42

### 简体中文

- 在终端的合成列表中，左键点击物品可将配方放入工作台。材料齐全时会自动装填，点击产物格才会合成并取出一份。中键点击仍可打开下单界面。
- 工作台沿用 JEI 的缺料提示：缺少但能合成的材料显示蓝底，当前无法补齐的材料显示红底。
- 材料确认页新增「终端 / 背包」快捷选择，沿用原有的产物去向设置。每笔订单记住提交时的选择，背包装不下的部分会存入终端。
- 修复单人模式下拆下无色 ME 控制器、换位置放回后看不到原仓库的问题。重新放置后可继续使用原来的库存和工作站。
- Boss 战期间会阻止常规拆除 ME 控制器。模组设置新增控制器防爆开关，默认开启，也会保护控制器脚下的支撑方块免受爆炸破坏。

### English (machine translation)

- Left-click an item in the terminal’s crafting list to load its recipe into the workbench. If all ingredients are available, the slots fill automatically. Click the output slot to craft and pick up one batch. Middle-click still opens the order screen.
- Missing ingredients on the workbench use the same colors as JEI. Blue means you can craft the missing amount. Red means you cannot make up the shortfall yet.
- The material review screen now has Terminal and Inventory shortcuts for the existing delivery setting. Each order remembers the destination selected when you submit it. Any items that do not fit in your inventory go to the terminal.
- Fixed a single-player issue where moving an uncolored ME Controller could make its original storage appear empty. Placing it again restores access to its items and crafting stations.
- ME Controllers resist normal mining during boss fights. A new explosion protection setting, enabled by default, protects controllers and the blocks directly beneath them from blasts.

## AE 0.1.41

### 简体中文

- 在 AE 工作台左键点击产物格，一次取出一份配方产物到鼠标上。例如，制作一次火把会拿到 3 根。按住左键会按原版节奏逐渐加快，松开即停。鼠标上的物品无法堆叠或剩余空间不足时，会保留材料。
- 下单时，输入数量后按 Enter 即可查看所有材料。确认材料后，再按一次 Enter 提交订单。
- 重铸历史重新显示每个词缀的具体加成，例如防御和伤害数值。

### English (machine translation)

- Left-click the output slot on the AE workbench to pick up one recipe batch on your cursor. For example, crafting torches once gives you three. Hold the button to craft progressively faster at the vanilla rate, and release to stop. If the output cannot stack with the item on your cursor or the whole batch will not fit, you keep the ingredients.
- When placing an order, enter a quantity and press Enter to review all materials. Press Enter again to submit the order.
- Reforge history once again shows each modifier’s bonuses, including defense and damage values.

## AE 0.1.38

### 简体中文

- 终端搜索框旁新增可展开的分类栏。点击材料、武器、家具或 Boss 召唤物等图标，即可在当前搜索结果中筛选。切换分类会保留已输入的物品名。
- 空手右击仓库里的装备聚合格，或点击右下角的加号，可以展开明细。同名同词缀的武器和饰品也能逐件选择、取出或送去重铸。多人终端同样支持展开。
- 离开重铸页或关闭终端时，重铸栏里的物品会自动归仓，保留词缀和重铸记录。旧存档中留在重铸栏的物品也会归仓。
- 修复书架等家具重复占用工作方块栏的问题。不同外观但合成功能相同的书架只需安装一个。打开旧存档的终端时，多余的书架会移入仓库。

### English (machine translation)

- Expand the category bar beside the terminal search box to filter the current results by materials, weapons, furniture, boss summons, and more. Switching categories keeps the item name you typed.
- With an empty cursor, right-click a grouped equipment slot or click its plus sign to expand it. You can select, withdraw, or reforge individual weapons and accessories even when their names and prefixes match. This also works in team terminals.
- Leaving the reforge page or closing the terminal returns the item to storage with its prefix and reforge history intact. Items left in the reforge slot in older saves are also returned to storage.
- Fixed bookcases and other furniture taking up duplicate crafting-station slots. One bookcase is enough when different styles provide the same crafting functions. Opening a terminal from an older save moves surplus bookcases to storage.

## AE 0.1.31

### 简体中文

- 仓库可按入库先后排序，最近存入或最早存入的物品都能排在前面。合成订单送回仓库时，会单独标出本次交付的数量。
- 重铸卡可以免费换回这件物品曾经获得的词缀。饰品同类效果保留已出现过的最高档，也能读取《更好的体验》已有的重铸记录。使用升级卡可付费选择尚未获得的适用词缀。
- 终端可分别隐藏钱币栏和弹药栏，也可对调两栏的位置。通过终端装备翅膀时，会优先使用可用的翅膀专用栏。
- 优化大量物品堆叠时的仓库列表刷新，减少浏览大型仓库时重复整理物品的开销。

### English (machine translation)

- Sort storage by deposit order, with either the newest or oldest items first. When a crafting order sends items to storage, the terminal marks the quantity delivered in that batch.
- The Reforge Card can restore a prefix previously rolled on that item for free. For accessories, the list keeps the best recorded tier for each effect. It also reads existing reforge history from ImproveGame. With the upgraded card, you can pay to select an eligible prefix the item has never rolled.
- Hide the coin and ammo columns independently or swap their positions. Equipping wings through the terminal now prefers an available dedicated wing slot.
- Large storage lists now reuse grouped item stacks, reducing repeated work while browsing.

## AE 0.1.26

### 简体中文

搭配《更好的体验》（ImproveGame）使用 AE 磁卡时，开启自动收纳的旗帜盒和药水袋会优先接收对应物品。即使容器没有空格，只要已有物品还能堆叠，就可以继续收纳；剩余物品按磁卡的拾取设置处理。

这套优先顺序也适用于领取开袋奖励和用魔杖拆箱时取出的物品。多人游戏中的团队终端现在也会考虑玩家容器的剩余空间。

### English (machine translation)

When using the AE Magnet Card with ImproveGame (Quality of Terraria), the Banner Chest and Potion Bag take priority for matching items if auto-storage is enabled. Even with no empty slots, a container can still top up an existing stack. Any remainder follows your Magnet Card pickup settings.

The same priority applies when claiming bag rewards or breaking a chest with the wand. In multiplayer, the team terminal also takes the available space in each player's containers into account.

## AE 0.1.25

### 简体中文

终端仓库和待合成订单的数量改用原版字体，在格子右下角按宽度缩放。1000 以内显示完整数字，更大的数量使用 K、M 等缩写，例如 1500 显示为 1.5K。合成状态按钮只在有待处理订单时显示数量。

在 Windows 上点进终端搜索框时默认使用英文直输。需要中文时可以照常切换输入法，系统候选窗会跟随光标，离开搜索框时恢复原输入模式。

### English (machine translation)

Storage slots and pending crafting orders now show counts in the vanilla font, sized to fit the lower-right corner of each slot. Counts up to 1,000 are shown in full. Larger counts use K, M and other abbreviations, so 1,500 appears as 1.5K. The crafting status button only shows a count when orders are pending.

On Windows, the terminal search field starts in direct English input mode. You can switch back to Chinese while typing. The system IME candidate window follows the caret, and leaving the field restores the previous input mode.

## 0.1.21（含 0.1.20）

### 简体中文

- 改善终端文字在不同界面缩放下的清晰度。仓库格和订单格按可用宽度显示数量，有多个词缀变体的装备格会为展开标记留出空间。
- 中文输入法组字时，终端搜索框会显示尚未确认的文字，候选栏显示在搜索框旁。方向键用于选词，确认后才更新搜索。
- 大型合成树跳过可视区域外的分支绘制，并保留穿过视口的连线。终端指南调整了标题、行距和换行，让窄窗口里的说明更易阅读。

### English (machine translation)

- Improved terminal text clarity at different UI scales. Stack counts fit the available width in storage and order slots. Equipment with multiple prefixes leaves room for the expand indicator.
- The terminal search field displays Chinese IME composition text, with the candidate list beside the field. Arrow keys select candidates, and the search updates when you confirm the text.
- Large crafting trees skip off-screen branches while retaining connectors that cross the viewport. The terminal guide uses revised headings, line spacing, and wrapping for narrower windows.

## 0.1.19

### 简体中文

- ME 控制器新增信号塔（6×12 格）、中继桥（14×6 格）和通量环（10×10 格）。三款均按 AE2 控制器的连接规则排布，加上大型和紧凑型，共有五种造型。
- 在「模组配置 → 通用配置 → ME 控制器结构」中点击预览图并保存，即可选择下一台控制器的造型。每张图标有占地尺寸。已放置的控制器保留原样，旧版大小开关会自动迁移到对应造型。
- 补全工作台的英文缺料提示。悬停材料格可查看缺少的数量，悬停成品格可查看蓝底和红底的含义。
- 补全物品详情中的英文 Shift 提示。磁卡的中英文说明现在会介绍掉落物吸引和拾取去向，并修正了配置中磁力拾取范围的名称与说明。

### English

- Added three ME Controller designs: Signal Tower (6×12 tiles), Relay Bridge (14×6), and Flux Ring (10×10). All three follow AE2’s controller connection rules. Together with Large and Compact, there are now five designs.
- Open **Mod Configuration → General Settings → ME Controller design**, select a preview, and save. Each picture shows the footprint of the next controller you place. Existing controllers retain their shape, and your previous Large or Compact setting carries over automatically.
- Added English workbench tooltips for missing ingredients. Hover over an ingredient to see how many more you need, or over the output to find out what the blue and red slot backgrounds mean.
- Added the English “Hold Shift” hint for full item details. The Magnet Card tooltip now explains item attraction and pickup destinations in both languages. Fixed the magnet pickup range label and description in the mod settings.
