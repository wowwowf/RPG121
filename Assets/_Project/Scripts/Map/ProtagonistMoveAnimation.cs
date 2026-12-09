using UnityEngine;

/// <summary>
/// Drives the humanoid locomotion of the protagonist: playback rate from ground
/// speed, a small procedural forward lean, a closed loop that measures how much
/// the planted foot slides and corrects the rate from it, and two-bone foot IK so
/// the feet meet the ground on steps and slopes.
///
/// The three parts depend on each other in that order: the rate sets how fast the
/// legs swing, the loop decides whether that rate is right by watching the foot
/// that is on the ground, and the IK only fixes the last few centimetres.
/// </summary>
[RequireComponent(typeof(Animator))]
public sealed class ProtagonistMoveAnimation : MonoBehaviour
{
    private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");

    [Header("Cadence (ground speed the clips are authored for, m/s)")]
    // These are Unity's own numbers for the imported clips, not the FBX's:
    //   Walking   1.033 s cycle, apparentSpeed 1.680
    //   run.001   1.250 s cycle, apparentSpeed 4.231
    // The old values (1.57 / 5.20) came from measuring stride on X Bot and scaling
    // by leg length, which ignored that Unity already applies the avatar's scale.
    // Playing 1.18x too fast is exactly "the feet skate forward", so the constant
    // is the first half of the fix and the loop below is the second.
    [SerializeField] private float walkCadence = 1.68f;
    [SerializeField] private float runCadence = 4.23f;
    [SerializeField] private float minPlayback = 0.45f;
    [SerializeField] private float maxPlayback = 2.5f;

    [Header("Cadence loop")]
    // A planted foot must not move relative to the ground. Whatever it does move
    // is skate, in metres per second: positive means the clip is running ahead of
    // the body, so the cadence estimate is too small. Integrating that error
    // learns the real stride instead of trusting a constant.
    [SerializeField] private bool cadenceLoop = true;
    [SerializeField] private float loopGain = 1.2f;        // how fast the estimate moves
    [SerializeField] private float loopRange = 0.45f;       // estimate may sit this far either side
    [SerializeField] private float contactHeight = 0.03f;   // a foot this close to the ground is planted

    [Header("Procedural posture (extra forward lean, degrees)")]
    // Mixamo's generic gaits hold the spine neutral so they can retarget onto any character:
    // measured -6.8 deg (leaning slightly BACK) for Walking and 8.8 deg for Running. The old
    // hand-made run had 27.5 deg, which read as "leaning" but also dropped the head and left
    // the arms hanging - two things that made it look drunk rather than fast.
    // Offsets are split across two spine bones and partly undone at the neck, so the torso
    // pitches without the head following it down.
    [SerializeField] private float walkLean = 6f;
    [SerializeField] private float runLean = 18f;
    [SerializeField] private float neckCompensation = 0.75f;

    [Header("Foot IK")]
    // Deliberately a narrow correction. A clip that lifts a foot 25 cm is doing that
    // on purpose; yanking it back down would fight the animation. So the IK only
    // engages while the foot is within a hand's width of where it should be, which
    // covers landing errors, steps and slopes - the cases where a foot reads as
    // buried or floating.
    [SerializeField] private bool footIK = true;
    [SerializeField] private float ankleHeight = 0.085f;    // sole to ankle joint
    [SerializeField] private float ikRange = 0.16f;         // beyond this the foot is left alone
    [SerializeField] private float ikFadeFrom = 0.10f;      // full weight below this, zero above ikRange
    [SerializeField] private float ikSmooth = 20f;
    [SerializeField] private float footRoll = 0.35f;        // how much of the ground normal the sole takes
    [SerializeField] private LayerMask groundMask = ~0;

    private Animator animator;
    private CharacterController movement;
    private Transform spine;
    private Transform spine1;
    private Transform neck;

    private Transform hipL, kneeL, ankleL, toeL;
    private Transform hipR, kneeR, ankleR, toeR;

    private Vector3 lastFootL, lastFootR;
    private float cadenceTrim = 1f;      // learned multiplier on the base cadence
    private float ikWeightL, ikWeightR;  // smoothed, so the legs do not pop
    private bool calibrated;             // ankleHeight measured from this rig, not assumed

    /// <summary>Support-foot slide in m/s, for probes. Positive = clip ahead of body.</summary>
    public float SupportSlide { get; private set; }
    /// <summary>Learned cadence multiplier, 1 = the clips are exactly right.</summary>
    public float CadenceTrim => cadenceTrim;
    /// <summary>Diagnostics for probes.</summary>
    public int IKTicks { get; private set; }
    public float IKWeightL => ikWeightL;
    public float IKWeightR => ikWeightR;
    public float AnkleHeightUsed => ankleHeight;
    public float GapL { get; private set; }
    public float GapR { get; private set; }
    public float RawSlideL { get; private set; }
    public float RawSlideR { get; private set; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponentInParent<CharacterController>();
        if (movement != null) return;

        Debug.LogWarning("Place ProtagonistMoveAnimation on a model under the player CharacterController.", this);
        enabled = false;
    }

    private void Start()
    {
        // Resolved lazily: the Humanoid avatar must be ready before bone lookup works.
        spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        spine1 = animator.GetBoneTransform(HumanBodyBones.Chest);
        neck = animator.GetBoneTransform(HumanBodyBones.Neck);

        hipL = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        kneeL = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        ankleL = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        toeL = animator.GetBoneTransform(HumanBodyBones.LeftToes);
        hipR = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        kneeR = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        ankleR = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        toeR = animator.GetBoneTransform(HumanBodyBones.RightToes);

        if (ankleL) lastFootL = ankleL.position;
        if (ankleR) lastFootR = ankleR.position;
    }

    private void LateUpdate()
    {
        Vector3 velocity = movement.velocity;
        float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;
        animator.SetFloat(MoveSpeed, horizontalSpeed);

        if (horizontalSpeed < 0.05f)
        {
            animator.speed = 1f;
            cadenceTrim = Mathf.MoveTowards(cadenceTrim, 1f, RPG.Core.SimClock.Delta * 0.5f);
            ApplyLean(0f);
            MeasureSlide(horizontalSpeed);
            if (footIK) ApplyFootIK(0f);
            return;
        }

        // Walk and run are two states with 0.2 s transitions, not a blend tree, so
        // the cadence has to switch with them. Interpolating it by speed put the
        // walking cadence at 1.85 for a 1.85 m/s walk - identical to the speed - and
        // the playback rate came out exactly 1.0, i.e. no compensation at all, even
        // though the clip is authored for 1.68 m/s.
        float cadence = horizontalSpeed < (walkCadence + runCadence) * 0.5f
            ? walkCadence
            : runCadence;

        MeasureSlide(cadence);

        animator.speed = Mathf.Clamp(horizontalSpeed / (cadence * cadenceTrim), minPlayback, maxPlayback);
        ApplyLean(horizontalSpeed);
        if (footIK) ApplyFootIK(horizontalSpeed);
    }

    // ------------------------------------------------------------------ skate

    /// <summary>
    /// How far the planted foot moved relative to the ground this frame, expressed
    /// as a speed along the body's facing. Fed back into the cadence estimate.
    /// </summary>
    private void MeasureSlide(float speed)
    {
        Vector3 fL = ankleL.position, fR = ankleR.position;

        // Skate is the planted foot moving over the ground - its world delta, not
        // its delta relative to the body. Relative to the body a planted foot is
        // supposed to slide backwards at exactly the walking speed; measuring that
        // gives a large number for a perfectly good gait.
        //
        // The reference axis is the direction of travel, not transform.forward: this
        // model root is rotated 180 degrees against the character's facing (the FBX
        // was authored facing +Z), so dotting against it flips the sign and the loop
        // then drives the playback rate the wrong way.
        Vector3 travel = Vector3.ProjectOnPlane(movement.velocity, Vector3.up);
        Vector3 fwd = travel.sqrMagnitude > 0.001f ? travel.normalized : movement.transform.forward;
        float slideL = Vector3.Dot(Vector3.ProjectOnPlane(fL - lastFootL, Vector3.up), fwd);
        float slideR = Vector3.Dot(Vector3.ProjectOnPlane(fR - lastFootR, Vector3.up), fwd);
        lastFootL = fL;
        lastFootR = fR;

        if (speed < 0.4f || RPG.Core.SimClock.Delta <= 0f) { SupportSlide = 0f; return; }

        // Only the lower foot can be the planted one; the other is swinging.
        // Heights are measured against the foot's own sole-to-ankle distance, not
        // against the ground: the ankle sits ~16 cm up on this rig, so an absolute
        // "within 6 cm of the ground" test never fires and no foot is ever planted.
        float gapL = fL.y - GroundY(fL) - ankleHeight;
        float gapR = fR.y - GroundY(fR) - ankleHeight;
        float slide;
        if (gapL <= gapR)
            slide = gapL < contactHeight ? slideL : 0f;
        else
            slide = gapR < contactHeight ? slideR : 0f;

        GapL = gapL; GapR = gapR;
        RawSlideL = slideL; RawSlideR = slideR;
        SupportSlide = slide / RPG.Core.SimClock.Delta;

        // Measurement stays live even with the loop off, so a probe can tell the
        // two apart: a zero here with the loop disabled means the clips are right,
        // not that nothing was measured.
        if (!cadenceLoop) return;

        // Sign, measured not assumed: a foot that creeps FORWARD means the clip is
        // covering more ground per step than the body does, so playback has to fall,
        // which means the cadence estimate has to grow. Both signs were tried in the
        // probe; this is the one that actually shrinks the slide.
        float step = loopGain * SupportSlide / Mathf.Max(speed, 0.1f) * RPG.Core.SimClock.Delta;
        cadenceTrim = Mathf.Clamp(cadenceTrim + step, 1f - loopRange, 1f + loopRange);
    }

    private float GroundY(Vector3 p)
    {
        var origin = new Vector3(p.x, p.y + 0.4f, p.z);
        var hits = Physics.RaycastAll(origin, Vector3.down, 1.2f, groundMask, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(movement.transform)) continue;
            if (h.point.y > best) best = h.point.y;
        }
        return best == float.NegativeInfinity ? p.y - 0.5f : best;
    }

    // ------------------------------------------------------------------ lean

    // Runs after the Animator has written this frame's pose, so the offset multiplies onto
    // the clip instead of fighting it - and it never accumulates, because the Animator
    // overwrites localRotation from scratch on the next frame.
    //
    // The rotation is applied in world space around the body's own right axis, not around
    // each bone's local X. Measured on this rig: every spine bone's local X sits 90 deg
    // away from the character's right (it runs along the bone's forward), so rotating
    // about it rolled the torso sideways instead of pitching it forward - which is what
    // showed up as "the upper body tilts right when walking". A rotation about the
    // horizontal right axis cannot introduce roll at all, whatever the clip is doing.
    private void ApplyLean(float speed)
    {
        if (spine == null) return;

        float lean = speed <= walkCadence
            ? Mathf.Lerp(0f, walkLean, speed / walkCadence)
            : Mathf.Lerp(walkLean, runLean, Mathf.InverseLerp(walkCadence, runCadence, speed));

        Vector3 axis = movement.transform.right;   // upright, yaws with the body
        float half = lean * 0.5f;

        // Split across two bones: a single joint taking the whole angle visibly kinks the back.
        spine.rotation = Quaternion.AngleAxis(half, axis) * spine.rotation;
        if (spine1 != null) spine1.rotation = Quaternion.AngleAxis(half, axis) * spine1.rotation;

        // Pitch the torso, not the face. Without this the head follows the lean down and the
        // character reads as staring at his own feet.
        if (neck != null) neck.rotation = Quaternion.AngleAxis(-lean * neckCompensation, axis) * neck.rotation;
    }

    // ------------------------------------------------------------------ foot IK

    private void ApplyFootIK(float speed)
    {
        if (hipL == null || hipR == null) return;
        IKTicks++;

        // The sole-to-ankle height depends on the mesh, and guessing it either
        // buried the feet or left them hovering. Measure it once, standing still,
        // from whichever foot is lower.
        if (!calibrated && speed < 0.1f)
        {
            float dL = ankleL.position.y - GroundY(ankleL.position);
            float dR = ankleR.position.y - GroundY(ankleR.position);
            float d = Mathf.Min(dL, dR);
            if (d > 0.02f && d < 0.40f) { ankleHeight = d; calibrated = true; }
        }

        float groundL = GroundY(ankleL.position), groundR = GroundY(ankleR.position);
        float wantL = 0f, wantR = 0f;
        var normalL = Vector3.up; var normalR = Vector3.up;

        Check(ankleL, groundL, out wantL, out normalL);
        Check(ankleR, groundR, out wantR, out normalR);

        ikWeightL = Mathf.MoveTowards(ikWeightL, wantL, ikSmooth * RPG.Core.SimClock.Delta);
        ikWeightR = Mathf.MoveTowards(ikWeightR, wantR, ikSmooth * RPG.Core.SimClock.Delta);

        SolveLeg(hipL, kneeL, ankleL, groundL, ikWeightL, normalL);
        SolveLeg(hipR, kneeR, ankleR, groundR, ikWeightR, normalR);
    }

    /// <summary>How much of the correction this foot should take, 0..1.</summary>
    private void Check(Transform ankle, float groundY, out float weight, out Vector3 normal)
    {
        normal = Vector3.up;
        weight = 0f;

        float target = groundY + ankleHeight;
        float delta = target - ankle.position.y;
        if (Mathf.Abs(delta) > ikRange) return;

        weight = 1f - Mathf.InverseLerp(ikFadeFrom, ikRange, Mathf.Abs(delta));

        var origin = new Vector3(ankle.position.x, groundY + 0.3f, ankle.position.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit g, 0.6f, groundMask, QueryTriggerInteraction.Ignore)
            && !g.collider.transform.IsChildOf(movement.transform))
            normal = g.normal;
    }

    private void SolveLeg(Transform hip, Transform knee, Transform ankle, float groundY, float weight, Vector3 normal)
    {
        if (knee == null || ankle == null || weight <= 0.001f) return;

        Vector3 H = hip.position, K = knee.position, A = ankle.position;
        float l1 = Vector3.Distance(H, K), l2 = Vector3.Distance(K, A);
        if (l1 < 0.01f || l2 < 0.01f) return;

        Vector3 target = new Vector3(A.x, groundY + ankleHeight, A.z);
        Vector3 toTarget = target - H;
        float dist = Mathf.Clamp(toTarget.magnitude, 0.05f, l1 + l2 - 0.002f);
        Vector3 dir = toTarget.normalized;

        // Law of cosines: where the knee has to sit along the hip-to-target line.
        float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
        float sinA = Mathf.Sqrt(1f - cosA * cosA);

        // Keep the knee bending the way the clip bends it, rather than guessing a plane.
        Vector3 bend = Vector3.Cross(K - H, A - H);
        if (bend.sqrMagnitude < 1e-6f) bend = transform.right;
        bend.Normalize();
        Vector3 bendDir = Vector3.Cross(bend, dir).normalized;
        if (Vector3.Dot(bendDir, K - H) < 0f) bendDir = -bendDir;

        Vector3 want = H + dir * (l1 * cosA) + bendDir * (l1 * sinA);

        Quaternion hipFix = Quaternion.FromToRotation(K - H, want - H);
        hip.rotation = Quaternion.Slerp(Quaternion.identity, hipFix, weight) * hip.rotation;

        // The shin's endpoints moved with the hip, so read them again before aiming.
        Vector3 K2 = knee.position, A2 = ankle.position;
        Quaternion kneeFix = Quaternion.FromToRotation(A2 - K2, target - K2);
        knee.rotation = Quaternion.Slerp(Quaternion.identity, kneeFix, weight) * knee.rotation;

        // Sole follows the ground, but only by a fraction: a full normal alignment
        // under a foot that is also being height-corrected reads as a wobble.
        if (normal != Vector3.up && footRoll > 0f)
        {
            Quaternion roll = Quaternion.FromToRotation(ankle.up, normal);
            ankle.rotation = Quaternion.Slerp(Quaternion.identity, roll, weight * footRoll) * ankle.rotation;
        }
    }
}
