# 打僵尸 · 第三人称塔防射击 Demo

Unity 2022.3 + C# 制作的第三人称「塔防 + 割草射击」小游戏：选角色 → 进关卡 → 清怪守基地 → 建炮塔协同防守 → 结算。

> 演示视频：[demo/demo.mp4](demo/demo.mp4)（49 秒实机，720p）　｜　立即试玩：[下载 Windows 包 v1.0](https://github.com/kykyky8-s/Portfolio/releases/tag/v1.0)（140 MB，解压即玩）

> ⚠️ 本仓库是**源码快照**：`Assets/ArtRes` 里的美术资源没有完整提交（体积原因），
> clone 下来用 Unity 打开会缺资源、跑不起来。想直接玩请下载上面的 Windows 包。

---

## 快速开始

1. 用 **Unity 2022.3.62f3c1** 打开本工程（`Unity Hub → Add project from disk`）
2. 打开场景 `Assets/Scenes/BeginScene.unity`
3. 点 Play

### 操作

| 按键 | 功能 |
| --- | --- |
| `W` `A` `S` `D` | 移动 |
| 鼠标移动 | 转视角 |
| 鼠标左键 | 攻击（近战 / 射击） |
| `Shift` | 翻滚 |
| `C` | 蹲下 |
| `1` `2` `3` | 在塔位上建造对应炮塔 |
| `空格` | 升级当前炮塔 |
| `Esc` | 暂停 |

---

## 我负责的部分

> 关卡玩法框架与美术资源来自唐老狮的 Unity 教学课程 **《丧尸围城》** 工程（波次、出怪、炮塔、结算的原型）。
> 下表为本人**独立编写或因需求重写**的模块。

| 模块 | 内容 |
| --- | --- |
| **输入层** | 从旧 Input Manager 迁移到 Input System（`.inputactions` + 纯代码订阅）；全局输入开关 `SetInputEnabled` |
| **第三人称相机** | 帧率无关的指数平滑跟随、绕角色本地轴俯仰、以准星射线命中点为注视点 |
| **动态准心** | 四段分离（上下左右四张图）实现，按角色移动速度张开、开火时变亮 |
| **动画 IK 瞄准** | 反解手骨旋转，让枪口（firepoint）对准准星命中的点 |
| **UI 框架** | `PanelBase` + `UIManger`，按类名从 `Resources/UI` 加载，CanvasGroup 淡入淡出 |
| **数据层** | JSON 配表（角色/怪物/炮塔/关卡）+ 本地存档，含默认值兜底与类型校验 |
| **关卡内经济** | 局内金币从角色剥离、归属 `GameLevelMgr`，统一由关卡管理器结算 |
| **怪物对象池** | 按预制体路径分桶复用，池容器常驻；复用前统一复位动画/碰撞/寻路状态，消除刷怪时的 GC 尖峰 |
| **缺陷修复** | 波次推进、命中判定、暂停/结束输入管理、UI 框架合并等 20+ 处（见下） |

---

## 技术要点

### 1. 帧率无关的指数平滑

所有"跟随/过渡"类表现（相机位置、准心张开、IK 权重）统一用同一个写法：

```csharp
float k = 1f - Mathf.Exp(-Time.deltaTime / tau);
value = Mathf.Lerp(value, target, k);
```

`Lerp(a, b, 0.1f)` 这类固定比例的写法既依赖帧率、又永远到不了目标；`1 - e^(-Δt/τ)` 是微分方程 `dx/dt = (B-x)/τ` 的离散精确解，`τ` 直接就是"时间常数"，60fps 和 144fps 手感一致。

### 2. 相机：位置平滑，朝向不平滑

- 位置用上面的指数平滑（`τ = 0.03s`）
- **朝向直接赋值**：平滑朝向等于引入输入延迟，鼠标停下后镜头还在"回弹"，主观上就是不跟手
- 俯仰绕 **角色自己的右轴**转（`AngleAxis(pitch, target.right) * target.forward`），不能绕世界 X 轴，否则角色转向后俯仰会失效
- 注视点 = 相机正前方 `RaycastNonAlloc` 的命中点（跳过自己），同时喂给相机朝向和 IK 瞄准

### 3. 准心为什么不用九宫格 Sliced

九宫格改变的是「图片如何填满矩形」，四角固定、边和中心被拉伸，**没有任何一段会相对中心往外跑**，原理上就不成立。本项目把原图按连通块精确切成 4 张 64×64，父节点尺寸设为 0，子物体只改 `anchoredPosition`，代码里只有一个 `spread` 数。

### 4. IK 瞄准：反解手骨而不是直接设目标

IK 目标控制的是**手骨**，而枪口是手骨下的子节点，两者之间有固定相对旋转。要枪口指向 `W`：

```csharp
Quaternion handToFirepoint = Quaternion.Inverse(hand.rotation) * firepoint.rotation;
animator.SetIKRotation(AvatarIKGoal.RightHand, W * Quaternion.Inverse(handToFirepoint));
```

这样美术把 firepoint 摆在手上任意位置都能自动对齐。

### 5. 输入 Map 与 UI 的联动

暂停面板、结算面板弹出时，整张 `Gaming` map 一次性 `Disable`，同时清掉移动/视角缓存值、把动画速度参数归零；返回时重新 `Enable`。不用在每个回调里各写一遍 `if (paused) return`。

代价是 `Esc` 本身也在 `Gaming` 里，暂停中按 Esc 关不掉面板 —— 有意的取舍，避免同一个键既开又关的时序问题。

### 6. 两个工程的合并方法论

底座是成品工程，我自己的模块要增量并入。核对分四层：场景层（物体树 / 脚本 guid）、预制体层（序列化字段是否为空）、脚本层（同名不同实现以功能为准）、数据层（JSON 字段名与类型必须和 C# 类一致）。合并期最大的坑不是逻辑，是**命名与 guid**。

### 7. 怪物对象池

僵尸是全场数量最多、创建销毁最频繁的对象。原来每只都走 `Instantiate` + `Destroy`，一波刷怪就是一次 GC 尖峰，帧时间明显抖一下。

池按预制体路径分桶（`Dictionary<string, Stack<MonsterObject>>`），池容器 `[MonsterPool]` 挂 `DontDestroyOnLoad` 常驻；`GetMonster` 优先复用，桶空了才真正实例化，`Release` 只失活不销毁。

难点不在池本身，而在**复用前必须把状态复位干净**——漏一项就是"新刷出来的怪是尸体"这种玄学 bug：

| 复位项 | 漏掉的后果 | 做法 |
| --- | --- | --- |
| `isDead` / `curHp` / 攻击冷却 | 新怪一出生就被判定为死亡，或血量是上一只的残血 | 在 `InitInfo` 里全部重置 |
| Animator 参数与状态机 | `Rebind()` **不会清参数**，上一只的 `Dead` / `Run` 会带过来 | 换状态机后手动 `SetBool` 归位，再 `Update(0f)` 立即生效 |
| 碰撞体 | `Dead()` 里为防尸体挡枪已全部关闭，复用后打不中 | 重新 `enabled = true` |
| `NavMeshAgent` | 仍停在上一只死亡的位置，或被 `enabled = false` 停用 | `enabled = true` → `ResetPath()` → `Warp(transform.position)` |
| 父节点与激活状态 | 释放时挂在池容器下且失活 | 取出时 `SetParent(null)` + `SetActive(true)`，再摆到出怪点 |

释放时机也要卡准：`DeadEvent` 里必须**先** `RemoveMonster(this)` 把它从关卡怪物列表摘掉、**再** `Release`。反过来的话，下一帧遍历列表仍会拿到一只已失活的怪，直接抛空引用。

还有一个很隐蔽的点：池容器是 `DontDestroyOnLoad` 的，从池里取出的怪如果只 `SetParent(null)`，它**仍然属于那个常驻场景**——`SetParent` 只改父子关系、不改对象所属的 scene。于是切关卡时它不会被销毁，变成满地图游荡的残留对象。正解是取出时 `SceneManager.MoveGameObjectToScene` 搬回当前场景，同时池在 `sceneLoaded` 时整体清空，避免跨关累积。

---

## 修过的典型缺陷

| 现象 | 根因 | 修法 |
| --- | --- | --- |
| 波数显示 -1、清完怪也不判胜利 | 先刷怪后扣波数，异步 Invoke 读到扣减前的旧值 | 调整自增自减顺序 |
| 对准僵尸开枪完全打不中 | 受击盒是 Trigger，射线用了 `QueryTriggerInteraction.Ignore` | 改 `Collide` |
| 僵尸靠近基地就打不中 | 死亡后碰撞体未关闭，尸体挡住射线 | `Dead()` 里关掉全部 Collider，射线跳过尸体 |
| 按 Esc 不弹暂停面板 | Action Map 有绑定，但 `Awake` 里漏订阅 `Menu` | 补订阅 |
| 僵尸路过塔位自动弹造塔界面 | 触发器未过滤调用者 | `GetComponentInParent<PlayerObject>()` 判空 |
| 鼠标上下移动镜头不转、IK 不生效 | `cameraMove` 字段声明了但从未赋值 | Awake 里补赋值 |
| UI 从 Text 换成 TMP 后引用全变 null | 脚本字段类型未同步，序列化按类型匹配 | 同步改字段类型 |

---

## 目录结构

```
Assets/
├── Scenes/            BeginScene、GameScene1~3
├── Scripts/
│   ├── Main.cs              启动入口
│   ├── PlayerControls.cs    Input System 生成的包装类
│   ├── Menu/                UI 框架与各面板（UIManger / PanelBase / 各 Panel）
│   ├── GameScene/
│   │   ├── GameLevelMgr.cs  关卡管理器（波次、怪物、金币、胜负）
│   │   ├── CameraMove.cs    第三人称相机
│   │   ├── MonsterPoint.cs  出怪点
│   │   ├── MonsterPool.cs   怪物对象池（按预制体路径分桶）
│   │   ├── TowerPoint.cs    塔位
│   │   ├── UI/              GamePanel / Crosshair / TowerBtn / GameOverPanel
│   │   └── Object/          PlayerObject / MonsterObject / TowerObject / MainTowerObject
│   ├── Data/                配表数据类
│   └── Json/                LitJson 与读写封装
├── Resources/         UI 预制体、角色、怪物、炮塔、动画控制器、音乐
├── StreamingAssets/   JSON 配表（运行时只读）
└── ArtRes/            美术与特效资源
```

---

## 已知限制

- 关卡玩法框架、模型、动画、特效资源来自唐老狮《丧尸围城》教学工程，不是原创设计
- 准心只有表现，尚未接入弹道散布（真实射击项目里这两者应共用同一个数）
- 怪物对象池只做了复用与状态复位，没有容量上限、也没有预热首波；波次峰值仍会创建新实例
- 池只覆盖怪物，死亡特效与子弹仍是即用即销毁
- 存档为明文 JSON，未做加密与版本迁移
- 无自动化测试，逻辑验证依赖手动跑图
- UI 点击仍由旧版 `StandaloneInputModule` 处理（`Active Input Handling` 为 `Both`）

---

## 资源来源

- 关卡框架与美术资源：唐老狮 Unity 教学课程《丧尸围城》工程
- 第三方资源包位于 `Assets/ArtRes/`，各自遵循其原始许可（详见对应目录内的 LICENSE / 说明文件）
- 本项目仅用于学习与个人作品展示
