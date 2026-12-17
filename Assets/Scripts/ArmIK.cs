using UnityEngine;

// Two-bone inverse kinematics (IK) for one arm.
// Normal animation says "rotate the shoulder and elbow, see where the hand ends up".
// IK does the reverse: "the hand must be HERE, find the shoulder and elbow rotations".
// With two bones of known length this is just a triangle, solved with the law of cosines.
public class ArmIK : MonoBehaviour
{
    public Transform upperArm;            // shoulder joint
    public Transform lowerArm;            // elbow joint
    public Transform hand;                // wrist joint
    public Transform target;              // where the hand should go (and which way it should face)
    [Range(0f, 1f)] public float weight;  // 0 = keep the normal pose, 1 = hand exactly on the target

    Quaternion upperRest, lowerRest, handRest; // the normal (baked) pose, saved at the start

    void Start()
    {
        upperRest = upperArm.localRotation;
        lowerRest = lowerArm.localRotation;
        handRest = hand.localRotation;
    }

    // LateUpdate runs after every Update, so the gun has already moved this frame.
    void LateUpdate()
    {
        // Always start from the normal pose, then bend towards the target.
        upperArm.localRotation = upperRest;
        lowerArm.localRotation = lowerRest;
        hand.localRotation = handRest;
        if (weight <= 0f) return;

        // Blend the goal between "where the hand is now" and the target.
        Vector3 goal = Vector3.Lerp(hand.position, target.position, weight);
        Quaternion goalRotation = Quaternion.Slerp(hand.rotation, target.rotation, weight);

        // The triangle: side a = upper arm, side b = forearm, side d = shoulder to goal.
        Vector3 shoulder = upperArm.position;
        float a = Vector3.Distance(shoulder, lowerArm.position);
        float b = Vector3.Distance(lowerArm.position, hand.position);
        Vector3 toGoal = goal - shoulder;
        float d = Mathf.Clamp(toGoal.magnitude, 0.01f, a + b - 0.001f); // an arm can't stretch past its length
        Vector3 direction = toGoal.normalized;

        // Law of cosines: b^2 = a^2 + d^2 - 2ad*cos(angle)  ->  the angle at the shoulder.
        float cosAngle = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
        float sinAngle = Mathf.Sqrt(1f - cosAngle * cosAngle);

        // Put the elbow on the same side it bends to in the normal pose.
        Vector3 bendSide = Vector3.ProjectOnPlane(lowerArm.position - shoulder, direction).normalized;
        Vector3 elbow = shoulder + direction * (a * cosAngle) + bendSide * (a * sinAngle);

        // Turn the upper arm to point at the new elbow, then the forearm to point at the goal.
        upperArm.rotation = Quaternion.FromToRotation(lowerArm.position - shoulder, elbow - shoulder) * upperArm.rotation;
        lowerArm.rotation = Quaternion.FromToRotation(hand.position - lowerArm.position, goal - lowerArm.position) * lowerArm.rotation;
        hand.rotation = goalRotation;
    }
}
