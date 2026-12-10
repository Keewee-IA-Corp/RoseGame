using System.Collections.Generic;
using UnityEngine;

// Fait bouger la robe et la cape (os "Jupe_*") : elles s'écartent quand une jambe avance,
// traînent derrière pendant la course et se soulèvent pendant les chutes.
// Léger, sans physique : compatible WebGL et mobile.
[DefaultExecutionOrder(100)]
public class SkirtDynamics : MonoBehaviour
{
    [Tooltip("Part du mouvement des cuisses reprise par la robe.")]
    public float legFollow = 0.9f;
    [Tooltip("Degrés d'écartement par m/s de vitesse (la cape traîne derrière).")]
    public float speedLag = 2.0f;
    [Tooltip("Degrés d'écartement par m/s de chute.")]
    public float fallLift = 4f;
    public float maxAngle = 40f;
    public float smoothTime = 0.09f;
    [Tooltip("Courbure supplémentaire des os du bas de la chaîne (part de l'angle de la racine).")]
    public float bend = 0.25f;

    class Chain
    {
        public Transform root;
        public Transform[] bones;
        public Quaternion[] rest;
        public Vector3 outwardHips; // direction horizontale de la chaîne, en espace bassin
        public float angle, vel;
    }

    Animator animator;
    Transform hips;
    Transform[] thighs = new Transform[2], knees = new Transform[2];
    Vector3[] restThighHips = new Vector3[2];
    readonly List<Chain> chains = new List<Chain>();
    Vector3 lastPos;
    bool ready;

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator == null || !animator.isHuman) return;
        hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        thighs[0] = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        thighs[1] = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        knees[0] = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        knees[1] = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        if (hips == null || thighs[0] == null || thighs[1] == null) return;
        // pose de repos (avant la première mise à jour de l'Animator)
        for (int i = 0; i < 2; i++)
            restThighHips[i] = hips.InverseTransformDirection((knees[i].position - thighs[i].position).normalized);
        foreach (Transform child in hips)
        {
            if (!child.name.StartsWith("Jupe_") || !child.name.EndsWith("_1")) continue;
            var list = new List<Transform>();
            for (var t = child; t != null; t = t.childCount > 0 ? t.GetChild(0) : null) list.Add(t);
            var c = new Chain { root = child, bones = list.ToArray(), rest = new Quaternion[list.Count] };
            for (int i = 0; i < list.Count; i++) c.rest[i] = list[i].localRotation;
            Vector3 dir = list[list.Count - 1].position - hips.position;
            dir.y = 0f;
            c.outwardHips = hips.InverseTransformDirection(dir.normalized);
            chains.Add(c);
        }
        lastPos = hips.position;
        ready = chains.Count > 0;
    }

    void LateUpdate()
    {
        if (!ready) return;
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        Vector3 vel = (hips.position - lastPos) / dt;
        lastPos = hips.position;
        if (vel.sqrMagnitude > 400f) vel = Vector3.zero; // téléportation

        foreach (var c in chains)
        {
            Vector3 d = hips.TransformDirection(c.outwardHips);
            d.y = 0f;
            d.Normalize();
            // jambes qui poussent la robe vers l'extérieur
            float push = 0f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 thigh = (knees[i].position - thighs[i].position).normalized;
                Vector3 rest = hips.TransformDirection(restThighHips[i]);
                push = Mathf.Max(push, Vector3.Dot(thigh - rest, d));
            }
            float target = Mathf.Asin(Mathf.Clamp01(push)) * Mathf.Rad2Deg * legFollow;
            // la cape traîne à l'opposé du déplacement et se soulève en tombant
            Vector3 hv = new Vector3(vel.x, 0f, vel.z);
            target += Mathf.Max(0f, -Vector3.Dot(hv, d)) * speedLag;
            target += Mathf.Max(0f, -vel.y) * fallLift;
            target = Mathf.Clamp(target, 0f, maxAngle);
            c.angle = Mathf.SmoothDamp(c.angle, target, ref c.vel, smoothTime);

            // on repart de la pose de repos (l'Animator humanoïde ne touche pas ces os)
            for (int i = 0; i < c.bones.Length; i++) c.bones[i].localRotation = c.rest[i];
            Vector3 boneDir = (c.bones[c.bones.Length - 1].position - c.root.position).normalized;
            Vector3 axis = Vector3.Cross(boneDir, d);
            if (axis.sqrMagnitude < 1e-6f) continue;
            axis.Normalize();
            c.root.rotation = Quaternion.AngleAxis(c.angle, axis) * c.root.rotation;
            for (int i = 1; i < c.bones.Length; i++)
                c.bones[i].rotation = Quaternion.AngleAxis(c.angle * bend, axis) * c.bones[i].rotation;
        }
    }
}
