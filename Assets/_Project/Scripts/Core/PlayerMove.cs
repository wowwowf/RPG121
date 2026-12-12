using UnityEngine;

namespace RPG.Core
{
    /// <summary>
    /// Lets a test drive the character without a keyboard. Off by default, so normal
    /// play is untouched; the editor probes set it to walk a character in a straight
    /// line and measure gait while nobody is holding a key.
    /// </summary>
    public static class PlayerInputOverride
    {
        public static bool Active;
        public static float Horizontal;
        public static float Vertical;
        public static bool Run;
        /// <summary>Skip camera-relative input and steer along a fixed world axis.</summary>
        public static bool UseWorldDirection;
        public static Vector3 WorldDirection;
    }

    /// <summary>
    /// 第三人称角色移动：相机相对方向 + 走/跑 + 重力 + 踏空时的有限控制。
    /// 挂法：挂在玩家 Capsule 上（CharacterController 由 [RequireComponent] 自动添加）。
    /// 相机跟随见 CameraOrbit.cs，两者配合才是「自由视角」。
    /// 按键：WASD 移动 · 按住 Shift 冲刺
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMove : MonoBehaviour
    {
        [Header("移动")]
        [SerializeField] private float walkSpeed = 2.35f;      // 米/秒
        [SerializeField] private float runSpeed = 5.60f;         // 按住 Shift 时的速度
        [SerializeField] private float acceleration = 16f;    // 起步/收步的加速，越大越"跟手"
        [SerializeField] private float rotateSpeed = 620f;    // 度/秒，转身速度
        [SerializeField, Range(0f, 1f)] private float airControl = 0.4f;  // 踏空时保留的方向控制比例

        [Header("重力")]
        [SerializeField] private float gravity = -22f;         // 负数；绝对值越大落地越"实"

        [Header("相机（留空自动取 Camera.main）")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private float verticalSpeed;      // 竖直速度，正数向上
        private float currentSpeed;       // 当前水平速度，平滑加减速用
        private bool grounded;                   // 本帧脚下是否有地

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (CheckpointMenu.IsOpen) return;
            float h, v;
            bool running;

            if (PlayerInputOverride.Active)
            {
                // Probe path: the same code below runs, only the source of the two
                // axes changes, so measurements are of the real movement stack.
                h = PlayerInputOverride.Horizontal;
                v = PlayerInputOverride.Vertical;
                running = PlayerInputOverride.Run;
            }
            else
            {
                h = Input.GetAxisRaw("Horizontal");   // A/D
                v = Input.GetAxisRaw("Vertical");     // W/S
                running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }

            // 关键差异：方向不再按世界轴算，而是"相机朝向投影到地面"
            // 镜头朝哪，W 就往哪走——自由视角必须这么算，否则转完镜头 WASD 就错位
            Vector3 dir = PlayerInputOverride.Active && PlayerInputOverride.UseWorldDirection
                ? PlayerInputOverride.WorldDirection
                : CameraRelative(h, v);

            // 地面判定全流程只做一次，后面每一处都用这个结果，避免各问一次、答案不一样
            grounded = CheckGrounded();

            // 空中只保留一部分推力：踏空时还能微调落点，但不会像踩在地上那样"说改就改"
            float accel = acceleration * (grounded ? 1f : airControl);
            float targetSpeed = dir.sqrMagnitude > 0.001f ? (running ? runSpeed : walkSpeed) : 0f;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, accel * SimClock.Delta);

            // 朝移动方向转身；松开键时保持最后朝向（转镜头不带动角色转身）
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotateSpeed * SimClock.Delta);
            }

            Vector3 horizontal = (dir.sqrMagnitude > 0.001f ? dir : transform.forward) * currentSpeed;

            ApplyGravity(horizontal);
        }

        private void ApplyGravity(Vector3 horizontal)
        {
            // 小幅向下移动，维持斜坡和台阶上的接地。
            if (grounded) verticalSpeed = -2f;
            verticalSpeed += gravity * SimClock.Delta;
            controller.Move((horizontal + Vector3.up * verticalSpeed) * SimClock.Delta);
        }

        /// <summary>
        /// 脚下有没有地。优先信 CharacterController.isGrounded，它漏报时（斜坡、刚落地、
        /// 站在盒子边缘）再用一条向下的短射线兜底——射线起点在胶囊内部，不会打到自己。
        /// </summary>
        private bool CheckGrounded()
        {
            if (controller.isGrounded) return true;

            float distance = controller.height * 0.5f + 0.15f;
            return Physics.Raycast(transform.position + Vector3.up * 0.05f, Vector3.down,
                                   distance, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// 把 WASD 转成相机相对方向。相机几乎垂直朝下时 forward 投影会趋近 0，兜底用世界 Z 轴。
        /// </summary>
        private Vector3 CameraRelative(float h, float v)
        {
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up);

                if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
                forward.Normalize();
                right.Normalize();
            }

            Vector3 dir = forward * v + right * h;
            if (dir.sqrMagnitude > 1f) dir.Normalize();   // 斜着走不能比直着走快
            return dir;
        }

    }
}
