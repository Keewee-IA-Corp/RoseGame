using UnityEngine;

/// <summary>
/// Reçoit les événements des animations Starter Assets (OnFootstep, OnLand) sur le modèle animé
/// et joue les bruits de pas. Sans ce récepteur, Unity signale « AnimationEvent has no receiver ».
/// </summary>
public class CharacterAnimationEvents : MonoBehaviour
{
    public AudioClip[] footsteps;
    public AudioClip landing;
    [Range(0f, 1f)] public float volume = 0.4f;

    void OnFootstep(AnimationEvent e)
    {
        if (e.animatorClipInfo.weight < 0.5f || footsteps == null || footsteps.Length == 0) return;
        AudioSource.PlayClipAtPoint(footsteps[Random.Range(0, footsteps.Length)], transform.position + Vector3.up * 0.1f, volume);
    }

    void OnLand(AnimationEvent e)
    {
        if (e.animatorClipInfo.weight < 0.5f || landing == null) return;
        AudioSource.PlayClipAtPoint(landing, transform.position + Vector3.up * 0.1f, volume);
    }
}
