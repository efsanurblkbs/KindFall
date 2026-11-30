using UnityEngine;

namespace KindFall.Player.Princess
{
    /// <summary>
    /// Prenses karakterinin S tuşuna basılıyken eğilme (Crouch) durumu.
    /// Boyu ve çarpışma alanı küçülür, yavaşça hareket edebilir ve üstü açıksa ayağa kalkar.
    /// </summary>
    public class PrincessCrouchState : PrincessGroundedState
    {
        public PrincessCrouchState(PrincessController controller, PrincessStateMachine stateMachine, string animBoolName = "Crouch")
            : base(controller, stateMachine, animBoolName)
        {
        }

        public override void Enter()
        {
            base.Enter();
            controller.SetCrouching(true);
        }

        public override void Exit()
        {
            controller.SetCrouching(false);
            base.Exit();
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();
            if (stateMachine.CurrentState != this) return;

            if (!controller.CrouchInputHeld && controller.CanStandUp())
            {
                if (Mathf.Abs(controller.MoveInput.x) > 0.05f)
                {
                    stateMachine.ChangeState(controller.RunState);
                }
                else
                {
                    stateMachine.ChangeState(controller.IdleState);
                }
            }
        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            if (Mathf.Abs(controller.MoveInput.x) > 0.05f)
            {
                controller.CheckFlip(controller.MoveInput.x);
                controller.SetVelocityX(controller.MoveInput.x * controller.MoveSpeed * controller.CrouchSpeedMultiplier);
            }
            else
            {
                controller.ApplyGroundFriction();
            }
        }
    }
}
