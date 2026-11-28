using UnityEngine;

public class Crosshair : MonoBehaviour
{
    [SerializeField] private RectTransform top;
    [SerializeField] private RectTransform bottom;
    [SerializeField] private RectTransform left;
    [SerializeField] private RectTransform right;

    private Animator playerAnimator;

    private float baseSpread = 2f;//间距与过渡时间
    private float maxSpread = 18f;
    private float spreadTime = 0.06f;

    private CanvasGroup canvasGroup;//开火透明度
    private float idleAlpha = 0.5f;
    private float attackAlpha = 1f;

    private int atkLayer = -1;//记录准心当前状态
    private float currentSpread;
    private float currentAlpha;
    private bool layerWarned;

    private void Awake()
    {
        if (!TryGetComponent<CanvasGroup>(out canvasGroup))
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        currentSpread = baseSpread;
        currentAlpha = idleAlpha;
        ApplySpread(currentSpread);
        canvasGroup.alpha = currentAlpha;
    }

    /// <summary>
    /// 由 CrosshairBootstrap 在运行时装配四个方向的贴图
    /// </summary>
    public void Init(RectTransform topBar, RectTransform bottomBar, RectTransform leftBar, RectTransform rightBar)
    {
        top = topBar;
        bottom = bottomBar;
        left = leftBar;
        right = rightBar;
        ApplySpread(currentSpread);
    }

    private void Update()
    {
        if (playerAnimator == null) ResolveAnimator();//角色实例化

        float targetSpread = baseSpread;
        currentAlpha = idleAlpha;

        if (playerAnimator != null)
        {
            Vector2 move = new Vector2(
                playerAnimator.GetFloat("HSpeed"),
                playerAnimator.GetFloat("VSpeed"));

            float moveFactor = Mathf.Clamp01(move.magnitude);
            targetSpread = Mathf.Lerp(baseSpread, maxSpread, moveFactor);

            if (IsAttacking()) currentAlpha = attackAlpha;
        }

        currentSpread = Approach(currentSpread, targetSpread, spreadTime);
        ApplySpread(currentSpread);
        
        canvasGroup.alpha = currentAlpha;
    }
    
    private bool IsAttacking()//判断是否攻击
    {
        if (atkLayer < 0 || playerAnimator.runtimeAnimatorController == null)
            return false;

        if (playerAnimator.GetCurrentAnimatorStateInfo(atkLayer).IsName("Fire"))
            return true;
        
        return playerAnimator.IsInTransition(atkLayer) && playerAnimator.GetNextAnimatorStateInfo(atkLayer).IsName("Fire");//判断动画是否处于过渡状态
    }

    private void ApplySpread(float s)//调整准心
    {
        if (top != null) top.anchoredPosition = new Vector2(0f, s);
        if (bottom != null) bottom.anchoredPosition = new Vector2(0f, -s);
        if (left != null) left.anchoredPosition = new Vector2(-s, 0f);
        if (right != null) right.anchoredPosition = new Vector2(s, 0f);
    }

    /// <summary>
    ///单个采用线性会让准星永远到不了终点 采取线性插值+指数运算 让准心看起来跟自然
    /// </summary>
    private static float Approach(float current, float target, float duration)
    {
        if (duration <= 0f) return target;

        float k = 1f - Mathf.Exp(-Time.deltaTime / duration);
        return Mathf.Lerp(current, target, k);
    }

    private void ResolveAnimator()//获取状态机和攻击动画层索引
    {
        PlayerObject player = FindObjectOfType<PlayerObject>();
        if (player != null)
            playerAnimator = player.GetComponent<Animator>();

        atkLayer = playerAnimator != null ? playerAnimator.GetLayerIndex("Fire Layer") : -1;
        if (playerAnimator != null && atkLayer < 0 && !layerWarned)
        {
            layerWarned = true;
            Debug.LogWarning("[Crosshair] 状态机里找不到层 \"" + "Fire Layer" + "\"，攻击时不会变亮。", this);
        }//找不到对应动画攻击层
    }
}
