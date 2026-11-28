using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerObject : MonoBehaviour//玩家角色
{
    private Animator animator;
    private int atk;//攻击力

    public Transform gunPoint;//枪口节点(备用)

    [Header("视角")]
    [SerializeField] private float mouseSensitivity = 0.15f;//左右转视角灵敏度
    [SerializeField] private float pitchSensitivity = 0.15f;//上下转视角灵敏度
    [SerializeField] private float minPitch = -30f, maxPitch = 30f;//俯仰角限制
    private float pitch, yaw;

    private CameraMove cameraMove;
    private PlayerControls controls;
    private Vector2 look, move;

    [Header("IK 瞄准")]
    [SerializeField] private Transform firepoint;//枪口节点 拿刀的角色没有 留空自动跳过
    [SerializeField] private AvatarIKGoal aimGoal = AvatarIKGoal.RightHand;
    [SerializeField] private float aimIKWeight = 1f;//目标权重
    [SerializeField] private float aimIKBlendTime = 0.15f;//权重过渡时间(秒)
    [SerializeField] private Vector3 aimOffsetEuler;//枪口基线微调(度)
    [SerializeField] private float lookAtWeight = 0f;//顺带转头看向焦点的权重 0=不转
    [SerializeField] private float idleMoveThreshold = 0.1f;//移动量小于它算"静止"(IK 只在静止/开火时启用)
    [SerializeField] private bool aimByHandForward = false;//勾上=直接把手骨前方当枪管方向
    [SerializeField] private bool debugAim = false;//勾上=Console 每秒打一行夹角
    private float currentIKWeight;//当前 IK 权重
    private int ikFrame = -1;
    private bool ikLogged;
    private float lastAimLog;
    private bool ikWarned;

    //射击射线复用的结果缓冲 避免每次开火都分配数组
    private static readonly RaycastHit[] hits = new RaycastHit[16];

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        //绑定角色身上的开火点 IK 使用
        if (firepoint == null) firepoint = FindDeepChild(transform, "firepoint");
        if (firepoint == null) firepoint = gunPoint;

        //初始朝向记录下来 否则第一帧会被 yaw=0 拉回正前方
        yaw = transform.eulerAngles.y;

        //拿场景里的摄像机 鼠标上下要靠它改俯仰角
        cameraMove = Camera.main != null ? Camera.main.GetComponent<CameraMove>() : null;

        //InputAction添加对应事件
        controls = new PlayerControls();
        controls.Gaming.Attack.performed += OnAttack;
        controls.Gaming.Roll.performed += OnRoll;
        controls.Gaming.Crouch.performed += OnCrouch;
        controls.Gaming.Menu.performed += OnMenu;//Esc 呼出暂停菜单
    }
    public void InitPlayerInfo(int atk) => this.atk = atk;//初始化玩家基础属性

    //打开/关闭玩家输入(暂停、结算时用)
    public void SetInputEnabled(bool on)
    {
        if (controls == null) return;

        if (on)
        {
            controls.Gaming.Enable();
            return;
        }

        controls.Gaming.Disable();//整张表关掉 所有回调静默
        look = move = Vector2.zero;//清掉缓存的输入
        animator.SetFloat("HSpeed", 0f);//停掉跑步动画
        animator.SetFloat("VSpeed", 0f);
    }

    //玩家控制
    private void Start()//锁定鼠标
    {
        Cursor.lockState = CursorLockMode.Locked;//防止鼠标跑出窗口导致截断
        Cursor.visible = false;
    }
    private void OnEnable()
    {
        if (controls != null) controls.Gaming.Enable();
    }
    private void OnDisable()
    {
        if (controls != null) controls.Gaming.Disable();
    }
    void Update()
    {
        look = controls.Gaming.Look.ReadValue<Vector2>();

        //旋转:左右移动鼠标让人物转向
        yaw += look.x * mouseSensitivity;
        this.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        //上下移动改变摄像机焦点(俯仰)
        if (cameraMove != null)
        {
            pitch -= look.y * pitchSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            cameraMove.focusPitch = pitch;
        }

        //wasd控制人物移动
        move = controls.Gaming.Move.ReadValue<Vector2>();
        animator.SetFloat("HSpeed", move.x);
        animator.SetFloat("VSpeed", move.y);
    }

    //InputAction调用相关
    private void OnAttack(InputAction.CallbackContext context) => animator.SetTrigger("Fire");
    private void OnRoll(InputAction.CallbackContext context) => animator.SetTrigger("Roll");
    private void OnMenu(InputAction.CallbackContext context) => UIManger.Instance.CreatePanel<PausePanel>();
    private void OnCrouch(InputAction.CallbackContext context)//切换蹲下动画层
    {
        int layer = animator.GetLayerIndex("New Layer");
        if (layer < 0) return;

        bool on = animator.GetLayerWeight(layer) < 0.5f;
        animator.SetLayerWeight(layer, on ? 1f : 0f);
    }

    //动画命中帧调用
    public void KnifeEvent()//近战攻击判定
    {
        Collider[] colliders = Physics.OverlapSphere(this.transform.position + this.transform.forward + this.transform.up, 1, 1 << LayerMask.NameToLayer("Monster"));
        GameDataMgr.Instance.PlaySound("Music/Knife");
        for (int i = 0; i < colliders.Length; i++)
        {
            MonsterObject monster = colliders[i].gameObject.GetComponentInParent<MonsterObject>();
            if (monster != null && !monster.isDead)
            {
                monster.Wound(this.atk);
                break;
            }
        }
    }
    public void ShootEvent()//开枪 从屏幕中心打一条射线
    {
        GameDataMgr.Instance.PlaySound("Music/Gun");

        Camera cam = Camera.main; if (cam == null) return;
        Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f));

        int monsterMask = 1 << LayerMask.NameToLayer("Monster");
        int count = Physics.RaycastNonAlloc(ray, hits, 1000f, monsterMask, QueryTriggerInteraction.Collide);//怪物的受击盒是Trigger 必须查Trigger
        //从近到远找第一个还活着的怪物 跳过尸体
        float nearest = float.MaxValue;
        int nearestIndex = -1;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance >= nearest) continue;
            MonsterObject m = hits[i].collider.GetComponentInParent<MonsterObject>();
            if (m == null || m.isDead) continue;
            nearest = hits[i].distance;
            nearestIndex = i;
        }
        if (nearestIndex < 0) return;//没命中活怪 返回

        RaycastHit hit = hits[nearestIndex];
        MonsterObject monster = hit.collider.GetComponentInParent<MonsterObject>();

        GameObject effObj = Instantiate(Resources.Load<GameObject>(GameDataMgr.Instance.nowSelRole.hitEff));//创建命中特效
        effObj.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
        effObj.transform.position = hit.point;
        effObj.transform.rotation = Quaternion.LookRotation(hit.normal);
        Destroy(effObj, 0.5f);

        monster.Wound(this.atk);//造成伤害
    }

    //动画 IK 相关
    private void LateUpdate()
    {
        if (!debugAim || firepoint == null || cameraMove == null) return;

        Vector3 toFocus = cameraMove.FocusPosition - firepoint.position;
        float err = Vector3.Angle(firepoint.forward, toFocus);

        Debug.DrawLine(firepoint.position, firepoint.position + firepoint.forward * 20f, Color.red);
        Debug.DrawLine(firepoint.position, cameraMove.FocusPosition, Color.green);

        if (Time.unscaledTime - lastAimLog >= 1f)
        {
            lastAimLog = Time.unscaledTime;
            Debug.Log("[Aim] ik权重=" + currentIKWeight.ToString("F2") +
                      " 枪口与焦点夹角=" + err.ToString("F1") + "°" +
                      " 枪口到焦点=" + toFocus.magnitude.ToString("F1") + "m" +
                      " 焦点=" + cameraMove.FocusPosition, this);
        }
    }

    //只有"静止"或"开火中"才启用 IK 瞄准 跑动时枪口跟随动画
    private bool ShouldAim()
    {
        if (firepoint == null || cameraMove == null) return false;
        if (animator.GetCurrentAnimatorStateInfo(0).IsName("Roll")) return false;

        //1) 静止:移动输入几乎为 0
        float h = animator.GetFloat("HSpeed");
        float v = animator.GetFloat("VSpeed");
        if (h * h + v * v <= idleMoveThreshold * idleMoveThreshold) return true;

        //2) 开火中
        int fireLayer = animator.GetLayerIndex("Fire Layer");
        if (fireLayer < 0) return false;
        if (animator.GetCurrentAnimatorStateInfo(fireLayer).IsName("Fire")) return true;
        if (animator.IsInTransition(fireLayer) &&
            animator.GetNextAnimatorStateInfo(fireLayer).IsName("Fire")) return true;

        return false;
    }

    //动画 IK:让 firepoint 指向摄像机焦点
    private void OnAnimatorIK(int layerIndex)
    {
        if (debugAim && !ikLogged)
        {
            ikLogged = true;
            Debug.Log("[Aim] OnAnimatorIK 已触发,layerIndex=" + layerIndex, this);
        }

        //每帧会被"带 IK Pass 的每个层"各调一次 权重只更新一次
        if (Time.frameCount != ikFrame)
        {
            ikFrame = Time.frameCount;
            bool canAim = ShouldAim();
            float k = aimIKBlendTime > 0f ? 1f - Mathf.Exp(-Time.deltaTime / aimIKBlendTime) : 1f;
            currentIKWeight = Mathf.Lerp(currentIKWeight, canAim ? aimIKWeight : 0f, k);
        }

        if (currentIKWeight <= 0.001f) return;

        HumanBodyBones bone = aimGoal == AvatarIKGoal.LeftHand ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;
        Transform hand = animator.GetBoneTransform(bone);
        if (hand == null)//Generic rig 没有骨骼映射 IK 用不了
        {
            WarnIKOnce();
            return;
        }

        Vector3 aimAt = cameraMove.FocusPosition;
        Vector3 dir = aimAt - firepoint.position;
        if (dir.sqrMagnitude < 1e-6f) return;

        Quaternion handGoal;
        if (aimByHandForward)
        {
            handGoal = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(aimOffsetEuler);
        }
        else
        {
            //先算出"firepoint 应该转到哪" 再反推骨骼该转到哪
            Quaternion wantFirepoint = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(aimOffsetEuler);
            Quaternion handToFirepoint = Quaternion.Inverse(hand.rotation) * firepoint.rotation;
            handGoal = wantFirepoint * Quaternion.Inverse(handToFirepoint);
        }

        animator.SetIKRotationWeight(aimGoal, currentIKWeight);
        animator.SetIKRotation(aimGoal, handGoal);

        if (lookAtWeight > 0f)
        {
            animator.SetLookAtWeight(currentIKWeight * lookAtWeight, 0f, 1f, 0f, 0.5f);
            animator.SetLookAtPosition(aimAt);
        }
    }

    private void WarnIKOnce()//拿不到骨骼时只提示一次
    {
        if (ikWarned) return;
        ikWarned = true;
        Debug.LogWarning("[PlayerObject] 拿不到 " + aimGoal + " 骨骼,IK 瞄准不会生效(Rig 必须是 Humanoid)。", this);
    }

    private static Transform FindDeepChild(Transform parent, string childName)//按名字递归找子物体(不区分大小写)
    {
        Transform[] all = parent.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            if (string.Equals(all[i].name, childName, StringComparison.OrdinalIgnoreCase))
                return all[i];
        return null;
    }
}
