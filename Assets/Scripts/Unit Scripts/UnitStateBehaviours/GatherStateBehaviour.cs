using UnityEngine;

public class GatherStateBehaviour : StateMachineBehaviour
{
    [Range(0f, 1f)]
    public float impactTime = 0.8f;
    private bool hasGathered;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        hasGathered = false;
    }

    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!hasGathered && stateInfo.normalizedTime >= impactTime)
        {
            hasGathered = true;
            UnitWorkController workController = animator.GetComponentInParent<UnitWorkController>();
            if (workController != null)
            {
                workController.TakeResource();
            }
        }
    }

    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        UnitWorkController workController = animator.GetComponentInParent<UnitWorkController>();
        if (workController != null)
        {
            workController.OnGatherEnd();
        }
    }
}
