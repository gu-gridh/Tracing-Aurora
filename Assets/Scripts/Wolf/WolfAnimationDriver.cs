using UnityEngine;

[DisallowMultipleComponent]
public class WolfAnimationDriver : MonoBehaviour
{
    private Animator animator;
    private bool walking;
    private float nextIdle;
    private int previousIdle = 1;
    private readonly int[] idleNumbers = { 1, 2, 3, 4, 6, 7 };

    private void Awake() => Initialize();
    private void OnEnable()
    {
        Initialize();
        if (animator) animator.Play(walking ? "Base Layer.Walk" : "Base Layer.Idle1");
    }

    public void Initialize()
    {
        if (animator) return;
        animator = GetComponentInChildren<Animator>(true);
        if (!animator) { enabled = false; return; }
        var controller = Resources.Load<RuntimeAnimatorController>("AuroraWolf");
        if (controller) animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.keepAnimatorStateOnDisable = true;
        ScheduleIdle();
    }

    private void Update()
    {
        if (!walking && Time.time >= nextIdle) PlayIdle();
    }

    public void SetWalking(bool value)
    {
        Initialize();
        if (!animator || walking == value) return;
        walking = value;
        CrossFade(value ? "Walk" : "Idle1");
        ScheduleIdle();
    }

    public void PlayIdle()
    {
        if (!animator || walking) return;
        int index = Random.Range(0, idleNumbers.Length - 1);
        int chosen = idleNumbers[index];
        if (chosen == previousIdle) chosen = idleNumbers[idleNumbers.Length - 1];
        previousIdle = chosen;
        if (!CrossFade("Idle" + chosen))
            foreach (var parameter in animator.parameters)
                if (parameter.name == "Action" && parameter.type == AnimatorControllerParameterType.Trigger)
                    animator.SetTrigger(parameter.nameHash);
        ScheduleIdle();
    }

    private bool CrossFade(string state)
    {
        int hash = Animator.StringToHash("Base Layer." + state);
        if (!animator.HasState(0, hash)) return false;
        animator.CrossFadeInFixedTime(hash, 0.35f);
        return true;
    }

    private void ScheduleIdle() => nextIdle = Time.time + Random.Range(8f, 14f);
}
