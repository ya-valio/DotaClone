using UnityEngine;
using Dota.Core;

namespace Dota.Adapters
{
    // ВЬЮ. Только гонит данные в Animator. Ничего не решает.
    public sealed class UnitView : MonoBehaviour, IUnitView
    {
        [SerializeField] private Animator animator;

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
        }

        public void Render(UnitData data)
        {
            if (animator == null)
                return;

            Vector3 v = data.DesiredVelocity;
            v.y = 0f;
            animator.SetFloat("Speed", v.magnitude);

            if (data.WantsAttackAnim)
                animator.SetTrigger("Attack");
        }
    }
}
