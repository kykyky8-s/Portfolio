using UnityEngine;

public class CameraMove : MonoBehaviour//第三人称跟随摄像机
{
    public Transform target;//摄像机绑定的角色
    public Vector3 offsetPos = new Vector3(0.75f, 2.8f, -1.8f);//相对角色的偏移 x右 y上 z后(z取负才是身后)
    public float bodyHeight = 1.4f;//注视点的高度

    [Min(0f)] public float followTime = 0.03f;//跟随平滑的时间常数(秒) 0=硬跟随

    public float focusLength = 10f;//注视点与角色的距离
    public float focusPitch;//俯仰角 由 PlayerObject 根据鼠标上下输入改写
    [SerializeField] private float focusRayLength = 200f;//焦点射线的最远距离
    [SerializeField] private LayerMask aimMask = ~0;//焦点射线检测哪些层

    public Vector3 FocusPosition { get; private set; }//IK 瞄准用的焦点(正前方射线打到的东西)

    private Vector3 targetPos;
    private bool snapped;

    private static readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    //用 LateUpdate 等 PlayerObject 在 Update 里写完 focusPitch 再读
    private void LateUpdate()
    {
        if (target == null)
            return;

        //位置:角色本地坐标下的偏移
        targetPos = target.position
                  + target.forward * offsetPos.z
                  + target.up * offsetPos.y
                  + target.right * offsetPos.x;

        //帧率无关的指数平滑 k = 1 - e^(-dt/τ)
        float k = followTime > 0f ? 1f - Mathf.Exp(-Time.deltaTime / followTime) : 1f;
        if (!snapped)
        {
            //刚绑定角色 第一帧直接瞬移到位 否则相机会从旧位置飞过来
            snapped = true;
            k = 1f;
        }
        transform.position = Vector3.Lerp(transform.position, targetPos, k);

        //朝向:角色上方 bodyHeight 处 沿角色前方俯仰 focusPitch 后前进 focusLength
        Vector3 focusDir = Quaternion.AngleAxis(focusPitch, target.right) * target.forward;
        Vector3 lookAt = target.position + target.up * bodyHeight + focusDir * focusLength;

        Vector3 lookDir = lookAt - transform.position;
        if (lookDir.sqrMagnitude > 1e-6f)
            transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);

        //焦点要在朝向设好之后算 要用刚设置的 forward
        FocusPosition = ComputeFocusPoint();
    }

    private Vector3 ComputeFocusPoint()//摄像机正前方射线打到的点 打不到就取最远处
    {
        Vector3 origin = transform.position;
        Vector3 dir = transform.forward;

        int count = Physics.RaycastNonAlloc(origin, dir, hitBuffer, focusRayLength, aimMask, QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        Vector3 point = origin + dir * focusRayLength;

        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hitBuffer[i];
            //摄像机在角色身后 第一个命中的往往是自己 跳过
            if (h.collider.transform.IsChildOf(target))
                continue;
            if (h.distance < nearest)
            {
                nearest = h.distance;
                point = h.point;
            }
        }

        return point;
    }

    public void SetTarget(Transform player)//设置摄像机跟随的目标
    {
        target = player;
        snapped = false;
    }
}
