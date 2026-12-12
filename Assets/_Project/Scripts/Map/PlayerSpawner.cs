using UnityEngine;
using RPG.Core;

namespace RPG.Map
{
    public class PlayerSpawner : MonoBehaviour
    {
        public Transform player;
        public Transform portalArrival;
        public Transform[] additionalArrivals;

        private void Start()
        {
            if (!player || !GameManager.I) return;
            var session = GameManager.I;
            var save = session.Save;
            if (save.sceneName == gameObject.scene.name)
            {
                var arrival = FindArrival(save.arrivalId);
                if (arrival)
                    Place(arrival.position, arrival.eulerAngles.y);
                else if (save.hasPos && float.IsFinite(save.px) && float.IsFinite(save.py) &&
                         float.IsFinite(save.pz) && float.IsFinite(save.facing))
                    Place(new Vector3(save.px, save.py, save.pz), save.facing);
            }
            session.FinishArrival(player);
        }

        private Transform FindArrival(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (portalArrival && portalArrival.name == id) return portalArrival;
            if (additionalArrivals != null)
                foreach (var arrival in additionalArrivals)
                    if (arrival && arrival.name == id) return arrival;
            return null;
        }

        private void Place(Vector3 position, float yaw)
        {
            var controller = player.GetComponent<CharacterController>();
            bool wasEnabled = controller && controller.enabled;
            if (wasEnabled) controller.enabled = false;
            player.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            if (wasEnabled) controller.enabled = true;
        }
    }
}
