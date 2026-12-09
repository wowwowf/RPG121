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
    /// 第三人称角色移动：相机相对方向 + 走/跑 + 跳跃 + 重力 + 空中微调。
    /// 挂法：挂在玩家 Capsule 上（CharacterController 由 [RequireComponent] 自动添加）。
    /// 相机跟随见 CameraOrbit.cs，两者配合才是「自由视角」。
    /// 按键：WASD 移动 · 按住 Shift 冲刺 · 空格跳跃（不分轻重，站着也能跳）
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMove : MonoBehaviour
    {
        [Header("移动")]
        [SerializeField] private float walkSpeed = 2.35f;      // 米/秒
        [SerializeField] private float runSpeed = 5.60f;         // 按住 Shift 时的速度
        [SerializeField] private float acceleration = 16f;    // 起步/收步的加速，越大越"跟手"
        [SerializeField] private float rotateSpeed = 620f;    // 度/秒，转身速度
        [SerializeField, Range(0f, 1f)] private float airControl = 0.4f;  // 空中还能按多大比例改变方向

        [Header("跳跃")]
        [SerializeField] private float jumpHeight = 1.2f;      // 米，每次都跳这么高
        [SerializeField] private float gravity = -22f;         // 负数；绝对值越大落地越"实"
        [SerializeField] private float groundGrace = 0.2f;     // 秒，地面判定的宽容（防"有时候跳不了"）
        [SerializeField] private float jumpBuffer = 0.15f;     // 秒，落地前一点点按下也算数

        [Header("相机（留空自动取 Camera.main）")]
        [SerializeField] private Transform cameraTransform;

        [Header("调试")]
        [SerializeField] private bool showJumpDebug;           // 勾上后屏幕左上角显示跳跃各环节状态

        private CharacterController controller;
        private float verticalSpeed;      // 竖直速度，正数向上
        private float currentSpeed;       // 当前水平速度，平滑加减速用
        private float lastGroundedTime = -99f;   // 上一次确认站在地上的时刻
        private float jumpPressedTime = -99f;    // 上一次按跳跃键的时刻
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

            // 跳跃键走两条通道：Input Manager 里的 Jump 轴万一被改坏，KeyCode 这条还能兜住
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Jump"))
                jumpPressedTime = Time.time;

            // 关键差异：方向不再按世界轴算，而是"相机朝向投影到地面"
            // 镜头朝哪，W 就往哪走——自由视角必须这么算，否则转完镜头 WASD 就错位
            Vector3 dir = PlayerInputOverride.Active && PlayerInputOverride.UseWorldDirection
                ? PlayerInputOverride.WorldDirection
                : CameraRelative(h, v);

            // 地面判定全流程只做一次，后面每一处都用这个结果，避免各问一次、答案不一样
            grounded = CheckGrounded();

            // 空中只保留一部分推力：跳起来还能微调落点，但不会像踩在地上那样"说改就改"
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

            ApplyJump(horizontal);
        }

        /// <summary>
        /// 跳跃与重力。规则只有一条：**只要不是在空中，按空格就跳，每次跳一样高**。
        /// 「站不站在地上」不看当帧的 isGrounded，而看两段时间窗口：
        ///   groundGrace —— 最近 0.2 秒内脚下有过地，就算"还能跳"（走下台阶也不会漏）
        ///   jumpBuffer  —— 最近 0.15 秒内按过跳，就算"按了"（落地前一点按下也算数）
        /// 顺序很关键：先判定起跳，再压贴地速度，否则同一帧会把刚算好的起跳速度覆盖成 -2。
        /// </summary>
        private void ApplyJump(Vector3 horizontal)
        {
            if (grounded) lastGroundedTime = Time.time;

            bool canJump = Time.time - lastGroundedTime <= groundGrace;
            bool pressedRecently = Time.time - jumpPressedTime <= jumpBuffer;

            if (canJump && pressedRecently)
            {
                // 由目标高度反推起跳速度：v = sqrt(2 * g * h)，每次都是同一个高度
                verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
                lastGroundedTime = -99f;   // 用掉地面判定 → 空中绝对跳不起来（没有二段跳）
                jumpPressedTime = -99f;    // 用掉这次按键 → 不会连跳
                grounded = false;          // 这一帧不再按"贴地"处理，否则起跳被当场吃掉
            }
            else if (grounded && verticalSpeed <= 0f)
            {
                verticalSpeed = -2f;       // 贴地时压成小负数，走下坡也一直算"站在地上"
            }

            verticalSpeed += gravity * SimClock.Delta;

            // 一帧只调一次 Move：水平与竖直合成后一次移动。
            // 分两次调会让 controller.isGrounded 在两次数值之间抖动，正是"偶尔跳不了"的来源。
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

        private void OnGUI()
        {
            if (!showJumpDebug) return;

            float sinceGround = Time.time - lastGroundedTime;
            float sincePress = Time.time - jumpPressedTime;

            GUI.Label(new Rect(10f, 10f, 560f, 22f),
                $"Grounded={grounded}  GroundAge={sinceGround:F2}s  " +
                $"JumpAge={sincePress:F2}s  VSpeed={verticalSpeed:F1}");
        }
    }
}
