using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class AncientForestDeepWater : MonoBehaviour
{
    [SerializeField] private MeshFilter creekSurface;
    [SerializeField, Min(0.1f)] private float maximumWadingDepth = 0.9f;

    private CharacterController controller;
    private Vector3[] banks;
    private Vector3 lastDryPosition;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        lastDryPosition = transform.position;
        if (creekSurface != null && creekSurface.sharedMesh != null)
            banks = creekSurface.sharedMesh.vertices;
    }

    private void LateUpdate()
    {
        if (!controller.enabled || creekSurface == null || banks == null ||
            banks.Length < 4 || banks.Length % 2 != 0)
            return;

        Vector3 feet = controller.bounds.center;
        feet.y = controller.bounds.min.y;
        float depth = GetWaterDepth(feet);
        if (depth <= 0f && controller.isGrounded)
            lastDryPosition = transform.position;

        if (depth <= maximumWadingDepth)
            return;

        controller.enabled = false;
        transform.position = lastDryPosition;
        controller.enabled = true;
    }

    // The full creek mesh has evenly spaced pairs of bank vertices at matching heights.
    private float GetWaterDepth(Vector3 feet)
    {
        Transform surface = creekSurface.transform;
        Vector3 local = surface.InverseTransformPoint(feet);
        float first = banks[0].x;
        float last = banks[banks.Length - 2].x;
        if (last <= first || local.x < first || local.x > last)
            return 0f;

        int segments = banks.Length / 2 - 1;
        float section = Mathf.InverseLerp(first, last, local.x) * segments;
        int index = Mathf.Min(Mathf.FloorToInt(section), segments - 1) * 2;
        float blend = section - index / 2;
        Vector3 south = Vector3.Lerp(banks[index], banks[index + 2], blend);
        Vector3 north = Vector3.Lerp(banks[index + 1], banks[index + 3], blend);
        if (local.z < south.z || local.z > north.z)
            return 0f;

        return surface.TransformPoint(new Vector3(local.x, south.y, local.z)).y - feet.y;
    }
}
