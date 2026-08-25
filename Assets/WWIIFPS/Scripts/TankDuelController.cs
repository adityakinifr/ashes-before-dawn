using System.Collections;
using UnityEngine;

namespace WWIIFPS
{
    public sealed class TankDuelController : MonoBehaviour
    {
        [SerializeField] private TankActor sherman;
        [SerializeField] private TankActor panzer;
        [SerializeField] private Level1Director missionDirector;
        [SerializeField] private Vector3 shermanFiringPosition = new Vector3(-4.5f, 0f, 73f);
        [SerializeField] private Vector3 panzerFiringPosition = new Vector3(4.5f, 0f, 105f);

        private bool duelStarted;
        private bool acceptingPiatHit;
        private bool duelFinished;
        private int playerTankHits;

        public Transform PanzerTransform => panzer != null ? panzer.transform : null;

        public void Configure(TankActor alliedTank, TankActor germanTank, Level1Director director,
            Vector3 alliedDestination, Vector3 germanDestination)
        {
            sherman = alliedTank;
            panzer = germanTank;
            missionDirector = director;
            shermanFiringPosition = alliedDestination;
            panzerFiringPosition = germanDestination;
        }

        public void BeginDuel()
        {
            if (!duelStarted)
            {
                duelStarted = true;
                StartCoroutine(DuelSequence());
            }
        }

        public void RegisterPiatHit(bool rearArmor)
        {
            if (!acceptingPiatHit || duelFinished)
            {
                return;
            }

            if (!rearArmor)
            {
                missionDirector.ReportArmorDeflection();
                return;
            }

            acceptingPiatHit = false;
            StartCoroutine(FinishDuel());
        }

        public void RegisterPlayerTankHit()
        {
            if (duelFinished)
            {
                return;
            }

            if (!duelStarted)
            {
                BeginDuel();
            }

            playerTankHits++;
            if (playerTankHits == 1)
            {
                panzer.SetDamaged();
                missionDirector.ShowStory("SERGEANT VALE",
                    "Good strike! Loader, another armor-piercing round—same plate!", 5f);
                return;
            }

            acceptingPiatHit = false;
            duelFinished = true;
            StopAllCoroutines();
            StartCoroutine(FinishPlayerTankDuel());
        }

        private IEnumerator DuelSequence()
        {
            missionDirector.ShowStory("SERGEANT VALE", "Briar Rose entering the square. Infantry, keep your heads down!", 6f);

            PlayerTankController playerControl = sherman.GetComponent<PlayerTankController>();
            bool playerDriving = playerControl != null && playerControl.IsDriving;
            if (!playerDriving) sherman.SetAimTarget(panzer.AimPoint);
            panzer.SetAimTarget(sherman.AimPoint);
            if (!playerDriving) StartCoroutine(sherman.DriveTo(shermanFiringPosition));
            StartCoroutine(panzer.DriveTo(panzerFiringPosition));
            yield return new WaitForSeconds(4.2f);

            if (duelFinished) yield break;

            playerDriving = playerControl != null && playerControl.IsDriving;
            if (!playerDriving) sherman.FireAt(panzer.AimPoint);
            yield return new WaitForSeconds(1.7f);

            if (duelFinished) yield break;

            panzer.FireAt(sherman.AimPoint);
            yield return new WaitForSeconds(0.18f);
            sherman.SetDamaged();
            missionDirector.ShowStory("SERGEANT VALE", "Hit! Turret is jammed—Rao, get behind that Panzer!", 7f);
            acceptingPiatHit = true;
        }

        private IEnumerator FinishPlayerTankDuel()
        {
            missionDirector.ShowStory("SERGEANT VALE", "Penetration! Panzer is burning—Briar Rose holds the square!", 6f);
            panzer.DestroyVehicle();
            yield return new WaitForSeconds(2.8f);
            missionDirector.CompleteMission();
        }

        private IEnumerator FinishDuel()
        {
            panzer.SetDamaged();
            missionDirector.ReportRearArmorHit();
            yield return new WaitForSeconds(1.8f);

            sherman.FireAt(panzer.AimPoint);
            yield return new WaitForSeconds(0.22f);
            panzer.DestroyVehicle();
            duelFinished = true;
            yield return new WaitForSeconds(2.5f);

            missionDirector.CompleteMission();
        }
    }
}
