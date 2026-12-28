using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The rider the avalanche has gone over: upright in the snow, turned to whoever looks on, and waving (BuriedPose).
    /// Whatever they were doing, a wipeout too, is over. The mound that hides the rest of them is AvalancheBurial's.
    /// </summary>
    public partial class RiderAnimator
    {
        // Turned to the camera while the white is over the picture, then left alone
        private const float TurnSeconds = 0.7f;

        private bool _buried;
        private float _buriedFor;
        private float _buriedYaw;       // degrees the rig is turned round, on the player

        /// <summary>Stuck in the snow, until the next run or the title.</summary>
        public bool IsBuried => _buried;

        /// <summary>The snow has come down on the rider.</summary>
        public void Bury()
        {
            if (_solver == null || _body == null) return;
            ResetPose();
            _buried = true;
            _buriedFor = 0f;
            _buriedYaw = 0f;
        }

        // Standing still on the flat, looking at the lens
        private RiderPoseInput BuriedInput()
        {
            var state = new RiderPoseInput { Grounded = true, Switch = RidingSwitch };
            if (_view != null) state.AimDirection = _rig.InverseTransformPoint(_view.AimRay.origin) - CurrentPose.Head;
            return state;
        }

        // Which way the chest is turned in the rig: to the toe edge on a board, ahead on the bike
        private Vector3 Chest => _onBike ? Vector3.forward : RidingSwitch ? Vector3.left : Vector3.right;

        private void StickOut(ref RiderPose pose, float dt)
        {
            _buriedFor += dt;
            if (_view != null && _buriedFor < TurnSeconds)
            {
                Vector3 to = transform.InverseTransformPoint(_view.AimRay.origin);
                Vector3 chest = Chest;
                if (to.x * to.x + to.z * to.z > 0.25f)
                    _buriedYaw = (Mathf.Atan2(to.x, to.z) - Mathf.Atan2(chest.x, chest.z)) * Mathf.Rad2Deg;
            }
            BuriedPose.Apply(ref pose, _buriedFor, Chest);
            Quaternion turned = Quaternion.Euler(0f, _buriedYaw, 0f);
            pose.RigRotation = turned * pose.RigRotation;
            pose.RigPosition = turned * pose.RigPosition;
        }
    }
}
