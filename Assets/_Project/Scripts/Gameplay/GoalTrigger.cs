using Unity.Netcode;
using UnityEngine;
using WaterParty.Network;
using WaterParty.Player;

namespace WaterParty.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public class GoalTrigger : NetworkBehaviour
    {
        [SerializeField] private TeamSide defendingTeam = TeamSide.Orange;
        private float _lastGoalTimestamp;

        public TeamSide DefendingTeam { get => defendingTeam; set => defendingTeam = value; }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsServer || Time.time - _lastGoalTimestamp < 2f) return;

            var donut = other.GetComponentInParent<DonutBall>();
            var player = other.GetComponentInParent<SlipperyPlayerMotor>();

            if (donut != null && !donut.IsCarried.Value)
            {
                _lastGoalTimestamp = Time.time;
                NetworkMatchManager.Instance?.OnGoalScored(defendingTeam, false);
            }
            else if (player != null && player.HasDonut.Value)
            {
                _lastGoalTimestamp = Time.time;
                player.HasDonut.Value = false;
                NetworkMatchManager.Instance?.OnGoalScored(defendingTeam, true);
            }
        }
    }
}