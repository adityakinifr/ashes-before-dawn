using UnityEngine;

namespace WWIIFPS
{
    public sealed class TankDamageZone : MonoBehaviour
    {
        [SerializeField] private TankDuelController duel;
        [SerializeField] private bool rearArmor;

        public bool IsRearArmor => rearArmor;

        public void Configure(TankDuelController tankDuel, bool isRearArmor)
        {
            duel = tankDuel;
            rearArmor = isRearArmor;
        }

        public void ReceivePiatHit()
        {
            duel?.RegisterPiatHit(rearArmor);
        }

        public void ReceiveTankShellHit()
        {
            duel?.RegisterPlayerTankHit();
        }
    }
}
