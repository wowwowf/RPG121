using RPG.Core;
using UnityEngine;

namespace RPG.Map
{
    public sealed class ExplorationEntrance : MonoBehaviour
    {
        public string destinationScene;
        public string destinationArrival;
        private Transform player;
        private Font font;

        private void Start()
        {
            var actor = GameObject.FindGameObjectWithTag("Player");
            if (actor) player = actor.transform;
        }

        private bool IsNearby => player && (player.position - transform.position).sqrMagnitude < 2.1f * 2.1f;
        private bool IsReady => SceneLoader.CanLoad(destinationScene);

        private void Update()
        {
            if (IsNearby && IsReady && !CheckpointMenu.IsOpen &&
                Input.GetKeyDown(KeyCode.E) && GameManager.I)
                GameManager.I.Travel(destinationScene, destinationArrival);
        }

        private void OnGUI()
        {
            if (!IsNearby || CheckpointMenu.IsOpen) return;
            if (!font) font = Font.CreateDynamicFontFromOSFont(new[] {"Microsoft YaHei","SimHei","Arial"},22);
            var style = new GUIStyle(GUI.skin.label) { font=font,fontSize=20,alignment=TextAnchor.MiddleCenter };
            var rect = new Rect(Screen.width*.5f-160,Screen.height-112,320,54);
            GUI.Box(rect,GUIContent.none);
            GUI.Label(rect,IsReady ? "[E] 进入暮根幽谷" : "暮根幽谷 · 小径暂未开放",style);
        }
    }
}
