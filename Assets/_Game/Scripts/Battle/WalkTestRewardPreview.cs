using UnityEngine;
using S.World;

namespace S.Battle
{
    [RequireComponent(typeof(BattleSession))]
    internal sealed class WalkTestRewardPreview : MonoBehaviour
    {
        [SerializeField] Animator nearStation, farStation, chest;
        [SerializeField] Vector3 elitePosition;

        BattleSession game;
        LandscapeDayNight environment;

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F6)) { game.Restart(); return; }
            if (!game.Playing) return;
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.N))
                environment.SetNight(!environment.TargetIsNight);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                environment.SetGreen(!environment.TargetIsGreen);
            if (Input.GetKeyDown(KeyCode.E)) game.CycleWeapon(1);
            else if (Input.GetKeyDown(KeyCode.Q)) game.CycleWeapon(-1);
        }

        internal void SetUp(BattleSession game, BattleWorldRewards rewards)
        {
            this.game = game;
            environment = game.ground.GetComponent<LandscapeDayNight>();
            foreach (var station in new[] { nearStation, farStation })
                rewards.RegisterStation(station);
            rewards.RegisterChest(chest);
            game.SpawnAt(game.roster[0], false, elitePosition);
        }
    }
}
