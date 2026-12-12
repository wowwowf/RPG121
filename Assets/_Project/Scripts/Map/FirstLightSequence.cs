using RPG.Core;
using UnityEngine;

namespace RPG.Map
{
    public sealed class FirstLightSequence : MonoBehaviour
    {
        public const string Agreement = "borrow_spring_agreed";
        public const string Locked = "borrow_spring_third_notch";
        public const string Witnessed = "borrow_spring_witnessed";
        public Transform player, altar, lever, pin, view, exit, records, wheat, door;
        public Camera gameplayCamera;
        public Light aperture, channel, wall, sun;
        public Renderer[] channelSurfaces;
        public Material illuminatedStone;
        public AudioClip detent;
        public GameObject courtyardWitnesses;

        private int stage;
        private int notch;
        private float angle, hold, nextTurn, revealAt;
        private bool inspecting, doorOpen, revealing;
        private string note;
        private float noteUntil;
        private Vector3 pinRest, doorRest;
        private Color ambient;
        private Font font;
        private MaterialPropertyBlock glow;
        private CameraOrbit orbit;
        private PlayerMove move;
        private const float ThirdNotch = 90f;

        private GameManager Session => GameManager.I;
        private bool Near(Transform target, float radius = 2f) =>
            (target.position - player.position).sqrMagnitude < radius * radius;
        private bool Has(string flag) => Session && Session.HasFlag(flag);

        private void Start()
        {
            glow = new MaterialPropertyBlock();
            ambient = RenderSettings.ambientLight;
            pinRest = pin.localPosition;
            doorRest = door.localEulerAngles;
            move = player.GetComponent<PlayerMove>();
            orbit = gameplayCamera.GetComponent<CameraOrbit>();
            bool locked = Has(Locked);
            angle = locked ? ThirdNotch : 0;
            notch = locked ? 3 : 0;
            stage = locked ? 4 : Has(Agreement) ? 1 : 0;
            courtyardWitnesses.SetActive(locked);
            if (locked) { wall.intensity = 670f; sun.intensity = 14000f; }
            if (Has(Witnessed)) BeginReveal(false);
            UpdateLighting();
        }

        private void Update()
        {
            if (CheckpointMenu.IsOpen) return;
            if (revealing)
            {
                if (Time.unscaledTime - revealAt >= 5f && Input.GetKeyDown(KeyCode.E) && Session)
                    Session.Travel(SceneLoader.NorthGate, null);
                return;
            }
            if (!inspecting)
            {
                UpdateLighting();
                if (doorOpen && stage == 4 && player.position.z < exit.position.z - 1.25f)
                {
                    BeginReveal(true);
                    return;
                }
                if (!Input.GetKeyDown(KeyCode.E)) return;
                if (stage == 4 && !doorOpen && Near(exit)) OpenDoor();
                else if (stage == 0 && Near(records)) ReadAgreement();
                else if (stage < 4 && Near(altar))
                {
                    if (stage == 0) Show("先听师傅读完北境的回信。");
                    else EnterInspection();
                }
                else if (Near(wheat, 1.7f)) Show("种麦已经冒出几根细白的芽。");
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ExitInspection();
                return;
            }
            if (stage == 1)
            {
                hold = Input.GetKey(KeyCode.E) ? hold + Time.deltaTime : 0f;
                if (hold >= .65f) ReleasePin();
            }
            else if (stage == 2)
            {
                if (Time.time >= nextTurn)
                {
                    int direction = Input.GetKey(KeyCode.D) ? 1 : Input.GetKey(KeyCode.A) ? -1 : 0;
                    if (direction != 0) Turn(direction);
                }
                if (Input.GetKeyDown(KeyCode.E) && !Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.D))
                    Confirm();
            }
            if (inspecting)
            {
                float blend = 1f - Mathf.Exp(-8f * Time.deltaTime);
                gameplayCamera.transform.position = Vector3.Lerp(gameplayCamera.transform.position, view.position, blend);
                gameplayCamera.transform.rotation = Quaternion.Slerp(gameplayCamera.transform.rotation, view.rotation, blend);
            }
            UpdateLighting();
        }

        public void ReadAgreement()
        {
            if (stage != 0) return;
            stage = 1;
            Remember(Agreement);
            Show("师傅：北边答应了。七天，第三道刻度。\n迦尔：只有七天？\n师傅：先让麦子活下来吧。", 6);
        }

        public void EnterInspection()
        {
            if (stage != 1 && stage != 2) return;
            inspecting = true;
            hold = 0;
            move.enabled = false;
            orbit.enabled = false;
            Show(stage == 1 ? "师傅：先把旁边的插销拔起来。" : "师傅：握住把手，慢慢往右推。记住，第三道。");
        }

        public void ReleasePin()
        {
            if (!inspecting || stage != 1) return;
            stage = 2;
            PlayClick();
            Show("师傅：握住把手，慢慢往右推。记住，第三道。");
        }

        public void Turn(int direction)
        {
            if (!inspecting || stage != 2) return;
            nextTurn = Time.time + .47f;
            int step = Mathf.Clamp(notch + System.Math.Sign(direction), 0, 4);
            if (step == notch) return;
            notch = step;
            PlayClick();
            if (notch == 2) Show("师傅：再往前一点。");
            if (notch == 3) Show("师傅：停。就是这里。");
            if (notch > 3) Show("师傅：过了，往回一点。多借一分，北边就少一分。");
        }

        public bool Confirm()
        {
            if (!inspecting || stage != 2) return false;
            if (notch != 3 || Mathf.Abs(angle - ThirdNotch) > 1f)
            {
                Show(notch == 3 ? "等铜盖停稳，再压下插销。" : "师傅：北境答应的是第三道。");
                return false;
            }
            stage = 4;
            PlayClick();
            courtyardWitnesses.SetActive(true);
            Remember(Locked);
            ExitInspection();
            Show("师傅：走吧，出去看看。");
            return true;
        }

        public void ExitInspection()
        {
            if (!inspecting) return;
            inspecting = false;
            hold = 0;
            orbit.enabled = true;
            move.enabled = true;
        }

        public void BeginReveal(bool remember)
        {
            if (stage != 4 || revealing) return;
            revealing = true;
            revealAt = Time.unscaledTime - (remember ? 0 : 5);
            OpenDoor();
            if (remember) Remember(Witnessed);
        }

        public void OpenDoor()
        {
            if (stage != 4 || doorOpen) return;
            doorOpen = true;
            door.localEulerAngles = doorRest + new Vector3(0, 100, 0);
        }

        private void Remember(string flag)
        {
            if (!Session) return;
            Session.SetFlag(flag);
            Session.SavePlayerCheckpoint(player);
        }

        private void PlayClick()
        {
            if (detent) AudioSource.PlayClipAtPoint(detent, altar.position, .65f);
        }

        private void UpdateLighting()
        {
            angle = Mathf.MoveTowards(angle, notch * 30f, Time.deltaTime * 83f);
            lever.localRotation = Quaternion.Euler(0, angle, 0);
            pin.localPosition = pinRest + Vector3.up * (stage == 2 ? .17f : 0f);
            float opening = angle / 90f;
            aperture.intensity = stage == 2 || stage == 4 ? 8f + 205f * opening : 0;
            channel.intensity = 170f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(28, 90, angle));
            wall.intensity = stage == 4 ? Mathf.MoveTowards(wall.intensity, 670f, Time.deltaTime * 420) : 0;
            sun.intensity = stage == 4 ? Mathf.MoveTowards(sun.intensity, 14000f, Time.deltaTime * 8500) : 0;
            RenderSettings.ambientLight = Color.Lerp(ambient, new Color(.38f, .29f, .19f), Mathf.Clamp01(sun.intensity / 14000f));
            for (int i = 0; i < channelSurfaces.Length; i++)
            {
                float progress = i < 5 ? Mathf.InverseLerp(28 + i * 8, 62 + i * 6, angle)
                    : Mathf.InverseLerp(0, 670, wall.intensity) * Mathf.Clamp01((wall.intensity - (i - 5) * 55) / 210);
                glow.SetColor("_EmissiveColor", new Color(1, .48f, .12f) * (progress * 5f));
                channelSurfaces[i].SetPropertyBlock(glow);
            }
        }

        private void Show(string text, float seconds = 4) { note = text; noteUntil = Time.unscaledTime + seconds; }

        private void OnGUI()
        {
            if (CheckpointMenu.IsOpen || !player) return;
            if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
            var style = new GUIStyle(GUI.skin.label) { font = font, fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            float w = Mathf.Min(Screen.width - 32, 750);
            var box = new Rect((Screen.width - w) / 2, Screen.height - 152, w, 128);
            var mission = stage == 0 ? "借春 · 听师傅读回信" : stage < 4 ? "借春 · 将引光台开到第三道" : "借春 · 出去看看";
            if (revealing)
            {
                float elapsed = Time.unscaledTime - revealAt;
                if (elapsed < .8f)
                {
                    GUI.color = new Color(1, .95f, .81f, 1 - elapsed / .8f);
                    GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                if (elapsed > 3.3f)
                {
                    GUI.color = new Color(0,0,0,Mathf.InverseLerp(3.3f,4.5f,elapsed));
                    GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                mission = elapsed < 4.5f ? "借春 · 已借得七天晨光\n师傅把那碟发芽的种麦放进阳光里。" : "六年后。\n[E] 继续";
            }
            else if (inspecting)
                mission = stage == 1 ? "按住 [E] 拔起插销    [Esc] 松手" :
                    $"刻度 {notch} / 6    约定刻度 3\n[A] 逆时针    [D] 顺时针    [E] 确认    [Esc] 松手";
            else if (stage == 4 && !doorOpen && Near(exit)) mission += "\n[E] 推开石门";
            else if (stage == 0 && Near(records)) mission += "\n[E] 听回信";
            else if (stage < 4 && Near(altar)) mission += "\n[E] 检查引光台";
            else if (Near(wheat, 1.7f)) mission += "\n[E] 查看种麦";
            GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x + 12, box.y + 2, w - 24, 65), mission, style);
            if (Time.unscaledTime < noteUntil)
                GUI.Label(new Rect(box.x + 12, box.y + 57, w - 24, 69), note, style);
        }
    }
}





