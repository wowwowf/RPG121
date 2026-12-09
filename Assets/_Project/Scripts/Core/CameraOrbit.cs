using UnityEngine;

namespace RPG.Core
{
    /// <summary>
    /// 第三人称环绕相机：移动鼠标就能绕角色转，滚轮拉近拉远，遇障碍自动收近。
    /// 挂法：挂在 Main Camera 上；target 留空会自动找 Tag = Player 的物体。
    /// 操作：默认鼠标常驻（不用按键）；光标被锁在屏幕中心，按 Esc 松开，再点一下游戏画面重新锁住。
    /// 注意：不用 Cinemachine，这是几十行的自写实现，够用且可读。
    /// </summary>
    public class CameraOrbit : MonoBehaviour
    {
        [Header("跟随目标")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.35f, 0f);  // 角色根在脚下，所以这里填的是离地高度：1.35 ≈ 胸口

        [Header("距离")]
        [SerializeField] private float distance = 4.5f;
        [SerializeField] private float minDistance = 1.2f;
        [SerializeField] private float maxDistance = 9f;

        [Header("角度限制")]
        [SerializeField] private float minPitch = -20f;   // 负数=从下往上看
        [SerializeField] private float maxPitch = 70f;    // 70=接近俯视

        [Header("鼠标")]
        [SerializeField] private float sensitivity = 2f;   // 1.5=偏慢、2=温和、3.5=原来偏快；只影响转视角速度，不影响移动
        [SerializeField] private bool invertY = false;     // 勾上则"鼠标上推=视角向下"，给习惯反转 Y 的人
        [SerializeField] private bool holdToLook = false;  // false=鼠标常驻（默认）；true=按住右键才转，方便在编辑器里点按钮

        [Header("光标")]
        [SerializeField] private bool lockCursor = true;   // 锁在屏幕中心，否则鼠标滑到屏幕边缘就转不动了；Esc 可松开

        [Header("平滑与避让")]
        [SerializeField] private float followSmooth = 12f;
        [SerializeField] private float collisionRadius = 0.28f;
        [SerializeField] private float minCameraHeight = 1.2f;   // 离地最低高度：俯角为负时也不许镜头钻进草丛/地面

        private float yaw;
        [SerializeField, Tooltip("Starting pitch in degrees. Mouse input takes over after startup.")]
        private float pitch = 14f;

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) target = player.transform;
            }

            yaw = transform.eulerAngles.y;   // 沿用场景里摆好的水平朝向，开局不会突然甩镜头

            // 自愈：场景里存下来的支点/俯角可能已经被写成坏值（俯角为负=从下往上看，
            // 镜头会沉到膝盖高度，画面全是草丛）。这里启动时纠正一次，不用重载场景也能恢复。
            if (pivotOffset.y < 0.9f)
            {
                Debug.LogWarning($"[CameraOrbit] pivotOffset.y={pivotOffset.y:F2} 太低，已抬到 1.35（角色胸口）。场景里存的是旧值，重载场景后会保存正确值。");
                pivotOffset = new Vector3(pivotOffset.x, 1.35f, pivotOffset.z);
            }
            if (pitch < 0f)
            {
                Debug.LogWarning($"[CameraOrbit] pitch={pitch:F1} 为负（镜头从下往上看），已改成 14。");
                pitch = 14f;
            }

            if (lockCursor) SetCursorLocked(true);
        }

        /// <summary>
        /// 用 LateUpdate：等玩家在 Update 里走完再决定相机位置，否则相机永远慢一帧、走起来会抖。
        /// </summary>
        private void LateUpdate()
        {
            UpdateCursor();

            if (target == null) return;

            // 光标被 Esc 松开时不要再转镜头，否则放开鼠标后画面还在乱转
            bool cursorFree = lockCursor && Cursor.lockState != CursorLockMode.Locked;
            bool looking = !cursorFree && (!holdToLook || Input.GetMouseButton(1));

            if (looking)
            {
                float mouseY = Input.GetAxis("Mouse Y") * (invertY ? -1f : 1f);
                yaw += Input.GetAxis("Mouse X") * sensitivity;
                pitch -= mouseY * sensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
                distance = Mathf.Clamp(distance - scroll * 3f, minDistance, maxDistance);

            // 环绕中心：玩家位置 + 抬高
            Vector3 pivot = target.position + pivotOffset;

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rot * Vector3.back;   // 从中心指向相机的方向

            // 障碍避让：从环绕中心往后打一条球射线，撞到东西就把相机拉到碰撞点前面
            int routeBoundary = LayerMask.NameToLayer("RouteBoundary");
            int cameraCollisionMask = routeBoundary < 0 ? ~0 : ~(1 << routeBoundary);
            float finalDistance = distance;
            if (Physics.SphereCast(pivot, collisionRadius, back, out RaycastHit hit, distance, cameraCollisionMask, QueryTriggerInteraction.Ignore))
            {
                // 射线起点在玩家胶囊内部，可能命中玩家自己——命中玩家就忽略
                if (!hit.collider.transform.IsChildOf(target))
                {
                    // 贴着墙时允许比滚轮下限更近。用 minDistance 当下限的话，小房间里
                    // 镜头会被顶在墙外面那 0.1 米，直接看到墙的内部。
                    finalDistance = Mathf.Clamp(hit.distance - 0.05f, 0.45f, distance);
                }
            }

            // 地面夹位。俯角是序列化字段，只要它被存成负数，镜头就会沉到膝盖高度，
            // 画面里全是草丛和地表，人根本看不见——所以位置算完再兜一次底。
            Vector3 desired = pivot + back * finalDistance;
            Vector3 probe = new Vector3(desired.x, desired.y + 2.5f, desired.z);
            int n = Physics.RaycastNonAlloc(probe, Vector3.down, groundHits, 12f, cameraCollisionMask, QueryTriggerInteraction.Ignore);
            float floor = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var h = groundHits[i];
                if (h.collider.transform.IsChildOf(target)) continue;   // 别把玩家自己当地面
                if (h.point.y > desired.y) continue;                    // 只看相机下方的面
                if (h.point.y > floor) floor = h.point.y;
            }
            if (floor > float.NegativeInfinity && desired.y < floor + minCameraHeight)
                desired.y = floor + minCameraHeight;

            transform.position = Vector3.Lerp(transform.position, desired, followSmooth * Time.deltaTime);
            transform.rotation = rot;

            if (!loggedPose)
            {
                loggedPose = true;
                Debug.Log($"[CameraOrbit] pose cam={transform.position:F2} pivot={pivot:F2} pitch={pitch:F0} dist={finalDistance:F2} 离地={transform.position.y - pivot.y + pivotOffset.y:F2}");
            }
        }

        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private bool loggedPose;

        /// <summary>
        /// 光标锁：Esc 松开（编辑器里要点停止按钮时用），点一下画面再锁回去。
        /// </summary>
        private void UpdateCursor()
        {
            if (!lockCursor) return;

            if (Input.GetKeyDown(KeyCode.Escape))
                SetCursorLocked(false);
            else if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
                SetCursorLocked(true);
        }

        private void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

