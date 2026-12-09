using Unity.Netcode;
using UnityEngine;
using WaterParty.Gameplay;
using WaterParty.Network;

namespace WaterParty.Player
{
    public class WaterPartyBotAI : NetworkBehaviour
    {
        private SlipperyPlayerMotor _motor;
        private WaterHoseController _hose;
        private float _thinkTimer;
        private Vector3 _targetPos;
        private bool _shouldFire;
        private Vector3 _aimDir;

        private void Awake()
        {
            _motor = GetComponent<SlipperyPlayerMotor>();
            _hose = GetComponent<WaterHoseController>();
        }

        public override void OnNetworkSpawn()
        {
            ApplyTeamBadge();
        }

        private void ApplyTeamBadge()
        {
            bool isOrange = _motor != null && _motor.TeamIndex.Value == 0;
            Color teamCol = isOrange ? new Color(1f, 0.45f, 0.12f) : new Color(0.15f, 0.72f, 1f);
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TeamMarker";
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ring.transform.localScale = new Vector3(1.25f, 0.03f, 1.25f);
            Destroy(ring.GetComponent<Collider>());
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s); m.color = teamCol;
            ring.GetComponent<Renderer>().sharedMaterial = m;
        }

        private void Update()
        {
            if (!IsServer || _motor == null || _hose == null) return;

            _thinkTimer -= Time.deltaTime;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = Random.Range(0.15f, 0.3f);
                DecideAction();
            }

            Vector3 toTarget = _targetPos - transform.position;
            toTarget.y = 0f;
            float yaw = toTarget.sqrMagnitude > 0.1f ? Quaternion.LookRotation(toTarget).eulerAngles.y : transform.eulerAngles.y;
            Vector2 move = toTarget.magnitude > 1.1f ? new Vector2(0f, 0.88f) : Vector2.zero;

            _motor.SetBotInput(move, yaw);
            _hose.SetBotFiring(_shouldFire, _aimDir);
        }

        private void DecideAction()
        {
            bool isOrange = _motor.TeamIndex.Value == 0;
            Vector3 enemyGoal = isOrange ? new Vector3(9.2f, 0f, 0f) : new Vector3(-9.2f, 0f, 0f);
            _shouldFire = false;

            if (_hose.CurrentPressure.Value < 0.7f)
            {
                _targetPos = FindNearestHydrant();
                _aimDir = (_targetPos - transform.position).normalized;
                return;
            }

            DonutBall donut = FindFirstObjectByType<DonutBall>();
            if (_motor.HasDonut.Value)
            {
                _targetPos = enemyGoal;
                _aimDir = (enemyGoal - transform.position).normalized;
                return;
            }

            if (donut != null)
            {
                _targetPos = donut.transform.position;
                Vector3 toDonut = (donut.transform.position - transform.position);
                float dist = toDonut.magnitude;
                _aimDir = toDonut.normalized;
                if (dist < 7.5f && !donut.IsCarried.Value)
                {
                    _targetPos = donut.transform.position - (enemyGoal - donut.transform.position).normalized * 2.2f;
                    _aimDir = (enemyGoal - donut.transform.position).normalized;
                    _shouldFire = dist < 5.5f;
                }
                else if (donut.IsCarried.Value && dist < 8f)
                {
                    _shouldFire = true;
                }
            }
            else
            {
                _targetPos = Vector3.zero;
            }
        }

        private Vector3 FindNearestHydrant()
        {
            Vector3 best = Vector3.zero;
            float minD = float.MaxValue;
            foreach (var col in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (col.name.Contains("Hydrant"))
                {
                    float d = Vector3.Distance(transform.position, col.transform.position);
                    if (d < minD) { minD = d; best = col.transform.position; }
                }
            }
            return best;
        }
    }
}